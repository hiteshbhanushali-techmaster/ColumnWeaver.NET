using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using ColumnWeaver.NET.Application.Abstractions;
using ColumnWeaver.NET.Application.Exceptions;
using ColumnWeaver.NET.Application.Execution;
using ColumnWeaver.NET.Application.Pipeline;
using ColumnWeaver.NET.Application.PostProcessing;
using ColumnWeaver.NET.Application.Validation;
using ColumnWeaver.NET.Core.Columns;
using ColumnWeaver.NET.Core.Enums;
using ColumnWeaver.NET.Core.Interfaces;
using ColumnWeaver.NET.Core.ParserConfiguration;
using AppExecution = ColumnWeaver.NET.Application.Execution;

namespace ColumnWeaver.NET.Application.Engine
{
    /// <summary>
    /// V2.5 high-performance parser engine built on a pre-compiled
    /// <see cref="ExecutionPlan"/>.
    /// </summary>
    /// <remarks>
    /// <b>V2.5 enhancements over V2:</b>
    /// <list type="bullet">
    ///   <item>Structural <see cref="ExecutionPlanCache"/> — plans shared across
    ///         logically identical configurations.</item>
    ///   <item><see cref="ExecutionOptions"/> — DebugMode tracing, timeout support,
    ///         and warning-allowance.</item>
    ///   <item><see cref="ExecutionTrace"/> — per-node timing and value capture
    ///         when DebugMode is enabled (zero overhead otherwise).</item>
    ///   <item>Optimised context reset for <c>ParseMany</c>.</item>
    ///   <item>Thread-safe plan cache.</item>
    /// </list>
    ///
    /// <b>Thread safety:</b> The cached <see cref="ExecutionPlan"/> is immutable and
    /// thread-safe. Multiple threads can call <see cref="Parse"/> concurrently
    /// because each call creates its own <see cref="AppExecution.ExecutionContext"/>.
    /// Do NOT call <see cref="ParseMany"/> from multiple threads on the same instance.
    /// </remarks>
    public sealed class CompiledParserEngine
    {
        private readonly ExecutionPlanCompiler   _compiler;
        private readonly ExecutionPlanCache      _planCache;
        private readonly Formatter               _formatter = new Formatter();
        private readonly NullHandler             _nullHandler = new NullHandler();
        private readonly ReplacementApplicator   _replacementApplicator = new ReplacementApplicator();

        private sealed class PlanCacheSlot
        {
            public readonly ulong Fingerprint;
            public readonly ExecutionPlan Plan;
            public readonly Type? SourceType;

            public PlanCacheSlot(ulong fingerprint, ExecutionPlan plan, Type? sourceType)
            {
                Fingerprint = fingerprint;
                Plan = plan;
                SourceType = sourceType;
            }
        }

        private volatile PlanCacheSlot? _lastSlot;

        [ThreadStatic]
        private static AppExecution.ExecutionContext? _threadContext;
        [ThreadStatic]
        private static StringBuilder? _threadStringBuilder;
        [ThreadStatic]
        private static bool _threadContextInUse;

        /// <summary>
        /// Gets or sets the execution options governing parser execution, such as timeouts, debug mode, and cancellation.
        /// </summary>
        public ExecutionOptions Options { get; set; } = ExecutionOptions.Default;

        /// <summary>
        /// Initializes a new instance of the <see cref="CompiledParserEngine"/> class.
        /// </summary>
        /// <param name="resolver">The property resolver used to resolve model properties.</param>
        /// <param name="engine">The expression engine used to evaluate dynamic formulas and conditions.</param>
        /// <param name="registry">The optional custom function registry for user-defined function columns.</param>
        public CompiledParserEngine(
            IPropertyResolver         resolver,
            IExpressionEngine        engine,
            ICustomFunctionRegistry? registry = null)
        {
            _compiler   = new ExecutionPlanCompiler(resolver, engine, registry);
            _planCache  = new ExecutionPlanCache();
        }

        /// <summary>
        /// Parses a single source object according to the specified configuration.
        /// </summary>
        /// <param name="config">The configuration defining columns, rules, and layout.</param>
        /// <param name="source">The input source object to extract and format data from.</param>
        /// <param name="sourceType">The explicit source type, or <c>null</c> to infer from <paramref name="source"/>.</param>
        /// <returns>The assembled formatted output string.</returns>
        public string Parse(
            ParserConfiguration config,
            object?             source,
            Type?               sourceType = null)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));

            if (config.CollectionExpansion != null)
            {
                throw new InvalidOperationException(
                    $"The configuration '{config.Name}' has collection expansion configured (1:N cardinality). " +
                    "It cannot be executed using Parse() or ParseMany(). Call ParseFlattened() or ParseFlattenedMany() instead.");
            }

            if (sourceType == null && source != null)
                sourceType = source.GetType();

            var plan = GetOrCompilePlan(config, sourceType);
            return ParsePlan(plan, source);
        }

        /// <summary>
        /// Retrieves or compiles the <see cref="ExecutionPlan"/> for the given configuration and source type.
        /// </summary>
        public ExecutionPlan GetPlan(ParserConfiguration config, Type? sourceType = null)
        {
            return GetOrCompilePlan(config, sourceType);
        }

        /// <summary>
        /// Parses a source object using a pre-resolved <see cref="ExecutionPlan"/>,
        /// bypassing configuration fingerprinting and cache lookups.
        /// </summary>
        public string ParsePlan(ExecutionPlan plan, object? source)
        {
            if (plan == null) throw new ArgumentNullException(nameof(plan));

            if (plan.HasCollectionExpansion)
            {
                throw new InvalidOperationException(
                    "The execution plan has collection expansion configured (1:N cardinality). " +
                    "It cannot be executed using Parse() or ParseMany(). Call ParseFlattened() or ParseFlattenedMany() instead.");
            }

            if (plan.FastRowExecutor != null && !Options.DebugMode && Options.Timeout == Timeout.InfiniteTimeSpan && !Options.CancellationToken.CanBeCanceled)
            {
                var sb = _threadStringBuilder ?? (_threadStringBuilder = new StringBuilder(256));
                sb.Clear();
                var fastResult = plan.FastRowExecutor(source, sb);
                if (fastResult != null) return fastResult;
            }

            if (!_threadContextInUse && _threadContext != null && _threadContext.ColumnCount >= plan.TotalColumnCount)
            {
                _threadContextInUse = true;
                try
                {
                    _threadContext.Reset(source, plan.CompiledVariables, plan.VariableIndexes);
                    ExecutePlan(plan, _threadContext, Options, source);

                    var sb = _threadStringBuilder ?? (_threadStringBuilder = new StringBuilder(256));
                    sb.Clear();
                    AssembleOutput(plan, _threadContext, sb, Options, source);
                    return sb.ToString();
                }
                finally
                {
                    _threadContextInUse = false;
                }
            }

            var context = plan.CreateContext();
            if (!_threadContextInUse)
            {
                _threadContext = context;
            }
            context.Reset(source);
            return ExecuteAndAssemble(plan, context, Options, source);
        }

        /// <summary>
        /// Parses a source object with full diagnostic execution tracing enabled.
        /// </summary>
        /// <param name="config">The configuration defining columns, rules, and layout.</param>
        /// <param name="source">The input source object to parse.</param>
        /// <param name="sourceType">The explicit source type, or <c>null</c> to infer from <paramref name="source"/>.</param>
        /// <param name="trace">When this method returns, contains detailed execution timings and per-column records.</param>
        /// <returns>The assembled formatted output string.</returns>
        public string ParseWithTrace(
            ParserConfiguration  config,
            object?               source,
            Type?                sourceType,
            out ExecutionTrace   trace)
        {
            var plan    = GetOrCompilePlan(config, sourceType);
            var context = plan.CreateContext();
            context.Reset(source);

            var opts = new ExecutionOptions { DebugMode = true };
            trace = ExecuteAndAssembleWithTrace(plan, context, opts, source);
            return trace.FinalOutput ?? string.Empty;
        }

        /// <summary>
        /// Validates a configuration structurally without resolving properties or compiling expressions.
        /// </summary>
        /// <param name="config">The configuration to validate.</param>
        /// <param name="sourceType">The optional source type to validate against.</param>
        /// <returns>A <see cref="ValidationResult"/> indicating validity and listing any errors or warnings.</returns>
        public ValidationResult Validate(ParserConfiguration config, Type? sourceType = null)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            return ConfigurationValidator.Validate(config, sourceType, _compiler.Resolver, _compiler.Engine, _compiler.Registry);
        }

        /// <summary>
        /// Fully validates a configuration including property resolution and expression syntax checking.
        /// </summary>
        /// <param name="config">The configuration to validate.</param>
        /// <param name="resolver">The property resolver to check property paths.</param>
        /// <param name="engine">The expression engine to check formula and condition syntax.</param>
        /// <param name="sourceType">The optional source type to validate against.</param>
        /// <returns>A <see cref="ValidationResult"/> indicating validity and listing any errors or warnings.</returns>
        public ValidationResult ValidateFull(
            ParserConfiguration config,
            IPropertyResolver   resolver,
            IExpressionEngine  engine,
            Type?               sourceType = null)
        {
            if (config   == null) throw new ArgumentNullException(nameof(config));
            if (resolver == null) throw new ArgumentNullException(nameof(resolver));
            if (engine   == null) throw new ArgumentNullException(nameof(engine));

            return ConfigurationValidator.Validate(config, sourceType, resolver, engine, _compiler.Registry);
        }

        /// <summary>
        /// Parses a sequence of input objects streaming the resulting formatted strings.
        /// </summary>
        /// <param name="config">The configuration defining columns, rules, and layout.</param>
        /// <param name="inputs">The sequence of input objects to parse.</param>
        /// <param name="sourceType">The optional source type, or <c>null</c> to infer per item.</param>
        /// <returns>An enumerable of formatted row strings.</returns>
        public IEnumerable<string> ParseMany(
            ParserConfiguration  config,
            IEnumerable<object?> inputs,
            Type?                sourceType = null)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            if (inputs == null) throw new ArgumentNullException(nameof(inputs));

            if (config.CollectionExpansion != null)
            {
                throw new InvalidOperationException(
                    $"The configuration '{config.Name}' has collection expansion configured (1:N cardinality). " +
                    "It cannot be executed using Parse() or ParseMany(). Call ParseFlattened() or ParseFlattenedMany() instead.");
            }

            return ParseManyCore(config, inputs, sourceType);
        }

        private IEnumerable<string> ParseManyCore(
            ParserConfiguration  config,
            IEnumerable<object?> inputs,
            Type?                sourceType)
        {
            using (var enumerator = inputs.GetEnumerator())
            {
                if (!enumerator.MoveNext())
                    yield break;

                var first = enumerator.Current;
                var resolvedSourceType = sourceType ?? first?.GetType();
                var plan = GetOrCompilePlan(config, resolvedSourceType);
                var sb = new StringBuilder(256);
                var opts = Options;

                yield return ProcessRow(plan, first, sb, opts);

                while (enumerator.MoveNext())
                {
                    if (opts.CancellationToken.IsCancellationRequested)
                        opts.CancellationToken.ThrowIfCancellationRequested();

                    yield return ProcessRow(plan, enumerator.Current, sb, opts);
                }
            }
        }

        /// <summary>
        /// Parses a batch of input objects using a pre-resolved <see cref="ExecutionPlan"/>,
        /// avoiding per-batch plan compilation or configuration fingerprinting.
        /// Enumerates the input sequence exactly once without buffering.
        /// </summary>
        public IEnumerable<string> ParseManyWithPlan(
            ExecutionPlan        plan,
            IEnumerable<object?> inputs)
        {
            if (plan == null) throw new ArgumentNullException(nameof(plan));
            if (inputs == null) throw new ArgumentNullException(nameof(inputs));

            if (plan.HasCollectionExpansion)
            {
                throw new InvalidOperationException(
                    "The execution plan has collection expansion configured (1:N cardinality). " +
                    "It cannot be executed using Parse() or ParseMany(). Call ParseFlattened() or ParseFlattenedMany() instead.");
            }

            return ParseManyWithPlanCore(plan, inputs);
        }

        /// <summary>
        /// Parses a single source object expanding its driving collection into multiple formatted row strings (1:N cardinality).
        /// </summary>
        /// <param name="config">The configuration defining columns, rules, layout, and collection expansion.</param>
        /// <param name="source">The input source object containing the primary driving collection.</param>
        /// <param name="sourceType">The optional source type, or <c>null</c> to infer from <paramref name="source"/>.</param>
        /// <returns>An enumerable of formatted row strings, one per collection item (or according to empty collection behavior).</returns>
        /// <exception cref="ArgumentNullException">Thrown if <paramref name="config"/> is null.</exception>
        /// <exception cref="InvalidOperationException">Thrown if <paramref name="config"/> does not have collection expansion configured.</exception>
        public IEnumerable<string> ParseFlattened(
            ParserConfiguration config,
            object?             source,
            Type?               sourceType = null)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));

            if (config.CollectionExpansion == null)
            {
                throw new InvalidOperationException(
                    $"The configuration '{config.Name}' does not have collection expansion configured. " +
                    "Call Parse() or ParseMany() for standard 1:1 schemas.");
            }

            return ParseFlattenedCore(config, source, sourceType);
        }

        /// <summary>
        /// Parses a sequence of source objects expanding each object's driving collection into multiple formatted row strings.
        /// Streams rows lazily with constant O(1) memory overhead.
        /// </summary>
        /// <param name="config">The configuration defining columns, rules, layout, and collection expansion.</param>
        /// <param name="inputs">The sequence of input objects to parse.</param>
        /// <param name="sourceType">The optional source type, or <c>null</c> to infer per item.</param>
        /// <returns>A lazily evaluated sequence of formatted row strings.</returns>
        /// <exception cref="ArgumentNullException">Thrown if <paramref name="config"/> or <paramref name="inputs"/> is null.</exception>
        /// <exception cref="InvalidOperationException">Thrown if <paramref name="config"/> does not have collection expansion configured.</exception>
        public IEnumerable<string> ParseFlattenedMany(
            ParserConfiguration  config,
            IEnumerable<object?> inputs,
            Type?                sourceType = null)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            if (inputs == null) throw new ArgumentNullException(nameof(inputs));

            if (config.CollectionExpansion == null)
            {
                throw new InvalidOperationException(
                    $"The configuration '{config.Name}' does not have collection expansion configured. " +
                    "Call Parse() or ParseMany() for standard 1:1 schemas.");
            }

            return ParseFlattenedManyCore(config, inputs, sourceType);
        }

        private IEnumerable<string> ParseManyWithPlanCore(
            ExecutionPlan        plan,
            IEnumerable<object?> inputs)
        {
            using (var enumerator = inputs.GetEnumerator())
            {
                if (!enumerator.MoveNext())
                    yield break;

                var sb = new StringBuilder(256);
                var opts = Options;

                yield return ProcessRow(plan, enumerator.Current, sb, opts);

                while (enumerator.MoveNext())
                {
                    if (opts.CancellationToken.IsCancellationRequested)
                        opts.CancellationToken.ThrowIfCancellationRequested();

                    yield return ProcessRow(plan, enumerator.Current, sb, opts);
                }
            }
        }

        private static string ProcessRow(
            ExecutionPlan    plan,
            object?          source,
            StringBuilder   sb,
            ExecutionOptions opts)
        {
            if (plan.FastRowExecutor != null && !opts.DebugMode && opts.Timeout == Timeout.InfiniteTimeSpan && !opts.CancellationToken.CanBeCanceled)
            {
                sb.Clear();
                var fastResult = plan.FastRowExecutor(source, sb);
                if (fastResult != null) return fastResult;
            }

            var fallbackCtx = plan.CreateContext();
            fallbackCtx.Reset(source);
            ExecutePlan(plan, fallbackCtx, opts, source);
            sb.Clear();
            AssembleOutput(plan, fallbackCtx, sb, opts, source);
            return sb.ToString();
        }

        private ExecutionPlan GetOrCompilePlan(ParserConfiguration config, Type? sourceType)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));

            var fp = ExecutionPlanCache.ComputeFastFingerprint(config, sourceType);
            var slot = _lastSlot;
            if (slot != null && slot.Fingerprint == fp && slot.SourceType == sourceType)
                return slot.Plan;

            var cached = _planCache.TryGet(fp);
            if (cached != null)
            {
                _lastSlot = new PlanCacheSlot(fp, cached, sourceType);
                return cached;
            }

            var plan = _compiler.Compile(config, sourceType);
            _planCache.Put(fp, plan);
            _planCache.Put(config, plan, sourceType);
            _lastSlot = new PlanCacheSlot(fp, plan, sourceType);
            return plan;
        }

        private static string ExecuteAndAssemble(
            ExecutionPlan    plan,
            AppExecution.ExecutionContext context,
            ExecutionOptions opts,
            object?          source)
        {
            ExecutePlan(plan, context, opts, source);

            var sb = new StringBuilder(256);
            AssembleOutput(plan, context, sb, opts, source);
            return sb.ToString();
        }

        private static ExecutionTrace ExecuteAndAssembleWithTrace(
            ExecutionPlan    plan,
            AppExecution.ExecutionContext context,
            ExecutionOptions opts,
            object?          source)
        {
            var tracer = new ExecutionTracer(opts, source, context.Variables);
            ExecutePlanWithTrace(plan, context, opts, tracer);
            var sb = new StringBuilder(256);
            AssembleOutput(plan, context, sb, opts, source);
            var result = sb.ToString();
            tracer.Trace?.Complete(result);
            return tracer.Trace!;
        }

        private static void ExecutePlan(
            ExecutionPlan    plan,
            AppExecution.ExecutionContext context,
            ExecutionOptions opts,
            object?          source)
        {
            var token = opts?.CancellationToken ?? CancellationToken.None;
            if (token.IsCancellationRequested)
                token.ThrowIfCancellationRequested();

            var timeout = opts?.Timeout ?? Timeout.InfiniteTimeSpan;
            DateTime deadline;
            if (timeout == Timeout.InfiniteTimeSpan)
            {
                deadline = DateTime.MaxValue;
            }
            else if (timeout <= TimeSpan.Zero)
            {
                deadline = DateTime.MinValue;
            }
            else
            {
                var now = DateTime.UtcNow;
                deadline = (DateTime.MaxValue - now > timeout) ? now.Add(timeout) : DateTime.MaxValue;
            }

            foreach (var node in plan.EvaluationOrder)
            {
                if (!node.IsEnabled) continue;

                if (token.IsCancellationRequested)
                    token.ThrowIfCancellationRequested();

                if (deadline != DateTime.MaxValue && DateTime.UtcNow >= deadline)
                    throw new TimeoutException(
                        $"Execution timeout of {timeout} exceeded at column '{node.ColumnName}'.");

                ExecuteNode(node, context);

                if (token.IsCancellationRequested)
                    token.ThrowIfCancellationRequested();

                if (deadline != DateTime.MaxValue && DateTime.UtcNow >= deadline)
                    throw new TimeoutException(
                        $"Execution timeout of {timeout} exceeded at column '{node.ColumnName}'.");
            }
        }

        private static void ExecutePlanWithTrace(
            ExecutionPlan     plan,
            AppExecution.ExecutionContext  context,
            ExecutionOptions  opts,
            ExecutionTracer   tracer)
        {
            var token = opts?.CancellationToken ?? CancellationToken.None;
            if (token.IsCancellationRequested)
                token.ThrowIfCancellationRequested();

            var timeout  = opts?.Timeout ?? Timeout.InfiniteTimeSpan;
            DateTime deadline;
            if (timeout == Timeout.InfiniteTimeSpan)
            {
                deadline = DateTime.MaxValue;
            }
            else if (timeout <= TimeSpan.Zero)
            {
                deadline = DateTime.MinValue;
            }
            else
            {
                var now = DateTime.UtcNow;
                deadline = (DateTime.MaxValue - now > timeout) ? now.Add(timeout) : DateTime.MaxValue;
            }

            foreach (var node in plan.EvaluationOrder)
            {
                if (!node.IsEnabled) continue;

                if (token.IsCancellationRequested)
                    token.ThrowIfCancellationRequested();

                if (deadline != DateTime.MaxValue && DateTime.UtcNow >= deadline)
                    throw new TimeoutException(
                        $"Execution timeout of {timeout} exceeded at column '{node.ColumnName}'.");

                var sw = Stopwatch.StartNew();
                object? result = null;
                string? error  = null;

                try
                {
                    tracer.BeginNode(node.ColumnId, node.ColumnName, node.ColumnIndex, "Execute", context.Source);
                    result = node.Execute(context);
                }
                catch (Exceptions.ColumnEvaluationException)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    error = ex.Message;
                }
                finally
                {
                    sw.Stop();
                    if (error != null)
                        tracer.EndWithError(error, result);
                    else
                        tracer.EndNode(result);
                }

                if (token.IsCancellationRequested)
                    token.ThrowIfCancellationRequested();

                if (deadline != DateTime.MaxValue && DateTime.UtcNow >= deadline)
                    throw new TimeoutException(
                        $"Execution timeout of {timeout} exceeded at column '{node.ColumnName}'.");
            }
        }

        private static void ExecuteNode(ExecutionNode node, AppExecution.ExecutionContext context)
        {
            try
            {
                node.Execute(context);
            }
            catch (Exceptions.ColumnEvaluationException)
            {
                throw;
            }
            catch (KeyNotFoundException)
            {
                throw;
            }
            catch (Exception ex)
            {
                throw new Exceptions.ColumnEvaluationException(
                    node.ColumnId, node.ColumnName,
                    $"Unhandled exception during compiled execution: {ex.Message}", ex);
            }
        }

        private static void AssembleOutput(
            ExecutionPlan    plan,
            AppExecution.ExecutionContext context,
            StringBuilder   sb,
            ExecutionOptions opts,
            object?          source)
        {
            var assemblyOrder = plan.AssemblyOrder;
            int count         = assemblyOrder.Count;

            int lastActiveIdx = -1;
            for (int i = count - 1; i >= 0; i--)
            {
                if (!context.IsSkipped(assemblyOrder[i].ColumnIndex))
                {
                    lastActiveIdx = i;
                    break;
                }
            }

            if (lastActiveIdx < 0) return;

            for (int i = 0; i <= lastActiveIdx; i++)
            {
                var node = assemblyOrder[i];
                if (context.IsSkipped(node.ColumnIndex)) continue;

                sb.Append(context.GetFormatted(node.ColumnIndex));

                if (i < lastActiveIdx)
                {
                    var sep = node.SeparatorOverride ?? plan.GlobalSeparator;
                    if (!string.IsNullOrEmpty(sep))
                        sb.Append(sep);
                }
            }
        }

        private IEnumerable<string> ParseFlattenedCore(
            ParserConfiguration config,
            object?             source,
            Type?               sourceType)
        {
            var expansion      = config.CollectionExpansion!;
            var collectionPath = expansion.CollectionPath;
            var itemAlias      = string.IsNullOrWhiteSpace(expansion.ItemAlias) ? "Item" : expansion.ItemAlias;
            var emptyBehavior  = expansion.EmptyBehavior;
            var maxRecords     = expansion.MaxRecordsPerSource > 0 ? expansion.MaxRecordsPerSource : 100000;

            // 1. Collect non-null columns
            var allColumns = new List<ColumnDefinition>(config.Columns.Count);
            foreach (var col in config.Columns)
            {
                if (col != null) allColumns.Add(col);
            }

            if (config.AutoSortByOrder)
                allColumns = allColumns.OrderBy(a => a.Order).ToList();

            var enabledColumns = allColumns.FindAll(c => c.IsEnabled);
            var assemblyOrder  = config.PreserveSeparatorForDisabledColumns ? (IReadOnlyList<ColumnDefinition>)allColumns : enabledColumns;

            // 2. Identify child vs parent columns
            var isChildDependent = DetermineChildDependencies(allColumns, itemAlias);

            // 3. Evaluate and cache parent columns (single evaluation per parent!)
            int total = allColumns.Count;
            var parentFormattedRegisters = new string[total];
            var parentRawRegisters       = new object?[total];
            var parentSkippedRegisters   = new bool[total];

            var parentFormattedDict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var parentRawDict       = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < total; i++)
            {
                var col = allColumns[i];
                if (!isChildDependent[i])
                {
                    if (col.IsEnabled)
                    {
                        object? rawVal = null;
                        switch (col)
                        {
                            case PropertyColumn pc:
                                rawVal = (source != null && !string.IsNullOrWhiteSpace(pc.PropertyPath))
                                    ? ResolvePropertyOrSubPath(_compiler.Resolver, source, pc.PropertyPath)
                                    : null;
                                break;
                            case FixedTextColumn ft:
                                rawVal = ft.Text ?? string.Empty;
                                break;
                            case EnumColumn ec:
                                rawVal = EvaluateEnum(ec, source, null, itemAlias);
                                break;
                            case LookupColumn lc:
                                rawVal = EvaluateLookup(lc, source, null, itemAlias, parentFormattedDict, parentRawDict, config.LookupDictionaries);
                                break;
                            case FormulaColumn fc:
                                rawVal = EvaluateFormula(fc, source, null, itemAlias, parentFormattedDict, parentRawDict, config);
                                break;
                            case ConditionalColumn cc:
                                rawVal = EvaluateConditional(cc, source, null, itemAlias, parentFormattedDict, parentRawDict, config);
                                break;
                            case CustomFunctionColumn cfc:
                                rawVal = EvaluateCustomFunction(cfc, source, null, itemAlias, parentFormattedDict, parentRawDict);
                                break;
                        }

                        parentRawRegisters[i] = rawVal;
                        var formatted = FormatColumnValue(rawVal, col);
                        if (formatted == null)
                        {
                            parentSkippedRegisters[i]   = true;
                            parentFormattedRegisters[i] = string.Empty;
                        }
                        else
                        {
                            parentSkippedRegisters[i]   = false;
                            parentFormattedRegisters[i] = formatted;
                        }

                        if (!string.IsNullOrWhiteSpace(col.Name))
                        {
                            parentFormattedDict[col.Name] = parentFormattedRegisters[i];
                            parentRawDict[col.Name]       = rawVal;
                        }
                        if (!string.IsNullOrWhiteSpace(col.Alias))
                        {
                            parentFormattedDict[col.Alias!] = parentFormattedRegisters[i];
                            parentRawDict[col.Alias!]       = rawVal;
                        }
                    }
                    else
                    {
                        parentFormattedRegisters[i] = string.Empty;
                        parentSkippedRegisters[i]   = !config.PreserveSeparatorForDisabledColumns;
                    }
                }
            }

            // 4. Resolve driving collection
            object? collectionObj = null;
            if (source != null && !string.IsNullOrWhiteSpace(collectionPath))
            {
                collectionObj = ResolvePropertyOrSubPath(_compiler.Resolver, source, collectionPath);
            }

            if (collectionObj == null)
            {
                if (emptyBehavior == EmptyCollectionBehavior.ThrowException)
                {
                    throw new InvalidOperationException(
                        $"Collection path '{collectionPath}' resolved to null or empty collection.");
                }
                if (emptyBehavior == EmptyCollectionBehavior.Skip)
                {
                    yield break;
                }
                if (emptyBehavior == EmptyCollectionBehavior.EmitRowWithNulls)
                {
                    yield return AssembleFlattenedRow(
                        allColumns,
                        assemblyOrder,
                        isChildDependent,
                        parentFormattedRegisters,
                        parentSkippedRegisters,
                        childItem: null,
                        itemAlias,
                        source,
                        config);
                    yield break;
                }
            }

            if (collectionObj is not IEnumerable enumerable)
            {
                throw new InvalidOperationException(
                    $"Collection path '{collectionPath}' did not resolve to an IEnumerable collection.");
            }

            int count = 0;
            var enumerator = enumerable.GetEnumerator();
            try
            {
                if (!enumerator.MoveNext())
                {
                    if (emptyBehavior == EmptyCollectionBehavior.ThrowException)
                    {
                        throw new InvalidOperationException(
                            $"Collection path '{collectionPath}' resolved to null or empty collection.");
                    }
                    if (emptyBehavior == EmptyCollectionBehavior.Skip)
                    {
                        yield break;
                    }
                    if (emptyBehavior == EmptyCollectionBehavior.EmitRowWithNulls)
                    {
                        yield return AssembleFlattenedRow(
                            allColumns,
                            assemblyOrder,
                            isChildDependent,
                            parentFormattedRegisters,
                            parentSkippedRegisters,
                            childItem: null,
                            itemAlias,
                            source,
                            config);
                        yield break;
                    }
                }

                do
                {
                    count++;
                    if (count > maxRecords)
                    {
                        throw new InvalidOperationException(
                            $"Collection expansion exceeded maximum permitted records ({maxRecords}) for a single source object.");
                    }

                    var item = enumerator.Current;
                    yield return AssembleFlattenedRow(
                        allColumns,
                        assemblyOrder,
                        isChildDependent,
                        parentFormattedRegisters,
                        parentSkippedRegisters,
                        item,
                        itemAlias,
                        source,
                        config);

                } while (enumerator.MoveNext());
            }
            finally
            {
                if (enumerator is IDisposable disposable)
                    disposable.Dispose();
            }
        }

        private IEnumerable<string> ParseFlattenedManyCore(
            ParserConfiguration  config,
            IEnumerable<object?> inputs,
            Type?                sourceType)
        {
            foreach (var input in inputs)
            {
                if (Options.CancellationToken.IsCancellationRequested)
                    Options.CancellationToken.ThrowIfCancellationRequested();

                foreach (var row in ParseFlattenedCore(config, input, sourceType))
                {
                    yield return row;
                }
            }
        }

        private string AssembleFlattenedRow(
            List<ColumnDefinition>          allColumns,
            IReadOnlyList<ColumnDefinition> assemblyOrder,
            bool[]                          isChildDependent,
            string[]                        parentFormattedRegisters,
            bool[]                          parentSkippedRegisters,
            object?                         childItem,
            string                          itemAlias,
            object?                         source,
            ParserConfiguration             config)
        {
            int total = allColumns.Count;
            var rowFormatted = new string?[total];
            var rowSkipped   = new bool[total];
            var rowRaw       = new object?[total];

            var rowValuesDict    = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
            var rowFormattedDict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            // 1. First populate all parent registers
            for (int i = 0; i < total; i++)
            {
                if (!isChildDependent[i])
                {
                    rowFormatted[i] = parentFormattedRegisters[i];
                    rowSkipped[i]   = parentSkippedRegisters[i];
                    var col = allColumns[i];
                    if (!string.IsNullOrWhiteSpace(col.Name))
                    {
                        rowFormattedDict[col.Name] = parentFormattedRegisters[i] ?? string.Empty;
                        rowValuesDict[col.Name]    = parentFormattedRegisters[i];
                    }
                    if (!string.IsNullOrWhiteSpace(col.Alias))
                    {
                        rowFormattedDict[col.Alias!] = parentFormattedRegisters[i] ?? string.Empty;
                        rowValuesDict[col.Alias!]    = parentFormattedRegisters[i];
                    }
                }
            }

            // 2. Evaluate child columns
            for (int i = 0; i < total; i++)
            {
                if (isChildDependent[i])
                {
                    var col = allColumns[i];
                    if (!col.IsEnabled)
                    {
                        rowFormatted[i] = string.Empty;
                        rowSkipped[i]   = !config.PreserveSeparatorForDisabledColumns;
                        continue;
                    }

                    object? rawVal = null;
                    switch (col)
                    {
                        case PropertyColumn pc:
                            rawVal = EvaluateProperty(pc, source, childItem, itemAlias);
                            break;
                        case EnumColumn ec:
                            rawVal = EvaluateEnum(ec, source, childItem, itemAlias);
                            break;
                        case LookupColumn lc:
                            rawVal = EvaluateLookup(lc, source, childItem, itemAlias, rowFormattedDict, rowValuesDict, config.LookupDictionaries);
                            break;
                        case FormulaColumn fc:
                            rawVal = EvaluateFormula(fc, source, childItem, itemAlias, rowFormattedDict, rowValuesDict, config);
                            break;
                        case ConditionalColumn cc:
                            rawVal = EvaluateConditional(cc, source, childItem, itemAlias, rowFormattedDict, rowValuesDict, config);
                            break;
                        case CustomFunctionColumn cfc:
                            rawVal = EvaluateCustomFunction(cfc, source, childItem, itemAlias, rowFormattedDict, rowValuesDict);
                            break;
                        case FixedTextColumn ft:
                            rawVal = ft.Text ?? string.Empty;
                            break;
                    }

                    rowRaw[i] = rawVal;
                    var formatted = FormatColumnValue(rawVal, col);
                    if (formatted == null)
                    {
                        rowSkipped[i]   = true;
                        rowFormatted[i] = string.Empty;
                    }
                    else
                    {
                        rowSkipped[i]   = false;
                        rowFormatted[i] = formatted;
                    }

                    if (!string.IsNullOrWhiteSpace(col.Name))
                    {
                        rowFormattedDict[col.Name] = rowFormatted[i] ?? string.Empty;
                        rowValuesDict[col.Name]    = rawVal;
                    }
                    if (!string.IsNullOrWhiteSpace(col.Alias))
                    {
                        rowFormattedDict[col.Alias!] = rowFormatted[i] ?? string.Empty;
                        rowValuesDict[col.Alias!]    = rawVal;
                    }
                }
            }

            // 3. Assemble row according to assemblyOrder
            var outputColumns = new List<(ColumnDefinition Col, int Index)>();
            for (int i = 0; i < assemblyOrder.Count; i++)
            {
                var col = assemblyOrder[i];
                int colIdx = IndexOf(allColumns, col);
                if (colIdx >= 0 && !rowSkipped[colIdx])
                {
                    outputColumns.Add((col, colIdx));
                }
            }

            if (outputColumns.Count == 0) return string.Empty;

            var sb = new StringBuilder(256);
            int lastIdx = outputColumns.Count - 1;
            for (int i = 0; i < outputColumns.Count; i++)
            {
                var item = outputColumns[i];
                sb.Append(rowFormatted[item.Index] ?? string.Empty);
                if (i < lastIdx)
                {
                    var sep = item.Col.SeparatorOverride ?? config.GlobalSeparator;
                    if (!string.IsNullOrEmpty(sep))
                        sb.Append(sep);
                }
            }

            return sb.ToString();
        }

        private static bool[] DetermineChildDependencies(List<ColumnDefinition> allColumns, string itemAlias)
        {
            int total = allColumns.Count;
            var isChild = new bool[total];
            var colNameToIndex = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < total; i++)
            {
                var col = allColumns[i];
                if (!string.IsNullOrWhiteSpace(col.Name)) colNameToIndex[col.Name] = i;
                if (!string.IsNullOrWhiteSpace(col.Alias)) colNameToIndex[col.Alias!] = i;

                if (ColumnReferencesItem(col, itemAlias))
                {
                    isChild[i] = true;
                }
            }

            bool changed = true;
            while (changed)
            {
                changed = false;
                for (int i = 0; i < total; i++)
                {
                    if (isChild[i]) continue;
                    var refs = GetColumnReferences(allColumns[i]);
                    foreach (var r in refs)
                    {
                        if (colNameToIndex.TryGetValue(r, out int depIdx) && isChild[depIdx])
                        {
                            isChild[i] = true;
                            changed    = true;
                            break;
                        }
                    }
                }
            }

            return isChild;
        }

        private static bool ColumnReferencesItem(ColumnDefinition col, string itemAlias)
        {
            if (col == null) return false;

            switch (col)
            {
                case PropertyColumn pc:
                    return IsItemPath(pc.PropertyPath, itemAlias);

                case EnumColumn ec:
                    return IsItemPath(ec.PropertyPath, itemAlias);

                case LookupColumn lc:
                    return IsItemPath(lc.SourcePath, itemAlias);

                case FormulaColumn fc:
                    return ExpressionReferencesItem(fc.Expression, itemAlias);

                case ConditionalColumn cc:
                    return ExpressionReferencesItem(cc.ConditionExpression, itemAlias)
                        || ExpressionReferencesItem(cc.TrueValue, itemAlias)
                        || ExpressionReferencesItem(cc.FalseValue, itemAlias);

                case CustomFunctionColumn cfc:
                    if (cfc.Parameters != null)
                    {
                        foreach (var param in cfc.Parameters)
                        {
                            if (ExpressionReferencesItem(param, itemAlias))
                                return true;
                        }
                    }
                    return false;

                default:
                    return false;
            }
        }

        private static bool IsItemPath(string? path, string itemAlias)
        {
            if (string.IsNullOrWhiteSpace(path)) return false;
            var trimmed = path!.Trim();

            if (trimmed.StartsWith("${" + itemAlias + "}", StringComparison.OrdinalIgnoreCase) ||
                trimmed.StartsWith("${" + itemAlias + ".", StringComparison.OrdinalIgnoreCase) ||
                trimmed.StartsWith(itemAlias + ".", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(trimmed, itemAlias, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(trimmed, "${" + itemAlias + "}", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            return false;
        }

        private static bool ExpressionReferencesItem(string? expr, string itemAlias)
        {
            if (string.IsNullOrWhiteSpace(expr)) return false;

            if (expr!.IndexOf(itemAlias, StringComparison.OrdinalIgnoreCase) < 0)
                return false;

            if (IsItemPath(expr, itemAlias)) return true;

            var refs = ColumnReferenceParser.ExtractColumnReferences(expr);
            foreach (var r in refs)
            {
                if (string.Equals(r, itemAlias, StringComparison.OrdinalIgnoreCase) ||
                    r.StartsWith(itemAlias + ".", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            if (Regex.IsMatch(expr, @"(\$\{" + Regex.Escape(itemAlias) + @"\}|\b" + Regex.Escape(itemAlias) + @")\.", RegexOptions.IgnoreCase))
            {
                return true;
            }

            return false;
        }

        private static IReadOnlyList<string> GetColumnReferences(ColumnDefinition col)
        {
            switch (col)
            {
                case FormulaColumn fc:
                    return ColumnReferenceParser.ExtractColumnReferences(fc.Expression);

                case ConditionalColumn cc:
                {
                    var all = new List<string>();
                    all.AddRange(ColumnReferenceParser.ExtractColumnReferences(cc.ConditionExpression));
                    all.AddRange(ColumnReferenceParser.ExtractColumnReferences(cc.TrueValue));
                    all.AddRange(ColumnReferenceParser.ExtractColumnReferences(cc.FalseValue));
                    var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    var unique = new List<string>(all.Count);
                    foreach (var s in all) if (seen.Add(s)) unique.Add(s);
                    return unique.AsReadOnly();
                }

                case CustomFunctionColumn cfc:
                {
                    if (cfc.Parameters == null || cfc.Parameters.Count == 0)
                        return Array.Empty<string>();
                    var all = new List<string>();
                    foreach (var p in cfc.Parameters)
                        all.AddRange(ColumnReferenceParser.ExtractColumnReferences(p));
                    var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    var unique = new List<string>(all.Count);
                    foreach (var s in all) if (seen.Add(s)) unique.Add(s);
                    return unique.AsReadOnly();
                }

                case LookupColumn lc:
                    return ColumnReferenceParser.ExtractColumnReferences(lc.SourcePath);

                default:
                    return Array.Empty<string>();
            }
        }

        private static string ExtractChildSubPath(string? path, string itemAlias)
        {
            if (string.IsNullOrWhiteSpace(path)) return string.Empty;
            var trimmed = path!.Trim();

            var prefixDot = "${" + itemAlias + "}.";
            if (trimmed.StartsWith(prefixDot, StringComparison.OrdinalIgnoreCase))
            {
                return trimmed.Substring(prefixDot.Length).Trim();
            }

            if (string.Equals(trimmed, "${" + itemAlias + "}", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(trimmed, itemAlias, StringComparison.OrdinalIgnoreCase))
            {
                return string.Empty;
            }

            var prefixBrace = "${" + itemAlias + ".";
            if (trimmed.StartsWith(prefixBrace, StringComparison.OrdinalIgnoreCase) && trimmed.EndsWith("}"))
            {
                return trimmed.Substring(prefixBrace.Length, trimmed.Length - prefixBrace.Length - 1).Trim();
            }

            var prefixPlain = itemAlias + ".";
            if (trimmed.StartsWith(prefixPlain, StringComparison.OrdinalIgnoreCase))
            {
                return trimmed.Substring(prefixPlain.Length).Trim();
            }

            return trimmed;
        }

        private object? EvaluateProperty(
            PropertyColumn pc,
            object?        source,
            object?        childItem,
            string         itemAlias)
        {
            var path = pc.PropertyPath;
            if (string.IsNullOrWhiteSpace(path)) return null;

            if (IsItemPath(path, itemAlias))
            {
                var subPath = ExtractChildSubPath(path, itemAlias);
                if (childItem == null) return null;
                if (string.IsNullOrEmpty(subPath)) return childItem;
                return ResolvePropertyOrSubPath(_compiler.Resolver, childItem, subPath);
            }

            if (source == null) return null;
            return ResolvePropertyOrSubPath(_compiler.Resolver, source, path);
        }

        private object? EvaluateEnum(
            EnumColumn ec,
            object?    source,
            object?    childItem,
            string     itemAlias)
        {
            object? rawValue = null;
            var path = ec.PropertyPath?.Trim() ?? string.Empty;

            if (IsItemPath(path, itemAlias))
            {
                var subPath = ExtractChildSubPath(path, itemAlias);
                rawValue = (childItem != null && !string.IsNullOrEmpty(subPath))
                    ? ResolvePropertyOrSubPath(_compiler.Resolver, childItem, subPath)
                    : (string.IsNullOrEmpty(subPath) ? childItem : null);
            }
            else if (source != null && !string.IsNullOrEmpty(path))
            {
                rawValue = ResolvePropertyOrSubPath(_compiler.Resolver, source, path);
            }

            if (rawValue == null) return null;

            if (rawValue is Enum enumVal)
            {
                switch (ec.Format)
                {
                    case EnumFormat.Name:
                        return enumVal.ToString();

                    case EnumFormat.NumericValue:
                        return Convert.ToInt64(enumVal, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture);

                    case EnumFormat.CustomMap:
                        var name = enumVal.ToString();
                        if (ec.ValueMap != null && ec.ValueMap.TryGetValue(name, out var mapped))
                            return mapped;
                        return ec.FallbackValue ?? string.Empty;

                    default:
                        return enumVal.ToString();
                }
            }

            return rawValue;
        }

        private object? EvaluateLookup(
            LookupColumn                        lc,
            object?                             source,
            object?                             childItem,
            string                              itemAlias,
            IReadOnlyDictionary<string, string> rowFormatted,
            IReadOnlyDictionary<string, object?> rowRaw,
            IDictionary<string, Dictionary<string, string>>? lookupDictionaries)
        {
            string? key = null;
            var srcPath = lc.SourcePath?.Trim() ?? string.Empty;

            if (srcPath.StartsWith("${") && srcPath.EndsWith("}"))
            {
                var token = srcPath.Substring(2, srcPath.Length - 3).Trim();
                if (IsItemPath(token, itemAlias) || token.StartsWith(itemAlias + ".", StringComparison.OrdinalIgnoreCase))
                {
                    var subPath = ExtractChildSubPath(token, itemAlias);
                    var raw = (childItem != null && !string.IsNullOrEmpty(subPath))
                        ? ResolvePropertyOrSubPath(_compiler.Resolver, childItem, subPath)
                        : (string.IsNullOrEmpty(subPath) ? childItem : null);
                    key = raw?.ToString();
                }
                else if (rowFormatted.TryGetValue(token, out var formattedVal))
                {
                    key = formattedVal;
                }
                else if (rowRaw.TryGetValue(token, out var rawVal))
                {
                    key = rawVal?.ToString();
                }
                else if (source != null)
                {
                    var raw = ResolvePropertyOrSubPath(_compiler.Resolver, source, token);
                    key = raw?.ToString();
                }
            }
            else if (IsItemPath(srcPath, itemAlias))
            {
                var subPath = ExtractChildSubPath(srcPath, itemAlias);
                var raw = (childItem != null && !string.IsNullOrEmpty(subPath))
                    ? ResolvePropertyOrSubPath(_compiler.Resolver, childItem, subPath)
                    : (string.IsNullOrEmpty(subPath) ? childItem : null);
                key = raw?.ToString();
            }
            else if (source != null)
            {
                var raw = ResolvePropertyOrSubPath(_compiler.Resolver, source, srcPath);
                key = raw?.ToString();
            }

            if (lookupDictionaries == null || !lookupDictionaries.TryGetValue(lc.LookupDictionaryName, out var dict))
            {
                if (lc.MissingKeyBehavior == MissingKeyBehavior.ThrowException)
                {
                    throw new KeyNotFoundException(
                        $"Lookup dictionary '{lc.LookupDictionaryName}' was not found for column '{lc.Name}'.");
                }
                if (lc.MissingKeyBehavior == MissingKeyBehavior.EmitEmpty)
                {
                    return string.Empty;
                }
                if (lc.MissingKeyBehavior == MissingKeyBehavior.ReturnKey)
                {
                    return key ?? string.Empty;
                }
                return lc.MissingKeyFallback ?? string.Empty;
            }

            if (key != null && dict.TryGetValue(key, out var mappedValue))
            {
                return mappedValue;
            }

            if (lc.MissingKeyBehavior == MissingKeyBehavior.ThrowException)
            {
                throw new KeyNotFoundException(
                    $"Key '{key}' was not found in lookup dictionary '{lc.LookupDictionaryName}' for column '{lc.Name}'.");
            }

            if (lc.MissingKeyBehavior == MissingKeyBehavior.EmitEmpty)
            {
                return string.Empty;
            }

            if (lc.MissingKeyBehavior == MissingKeyBehavior.ReturnKey)
            {
                return key ?? string.Empty;
            }

            return lc.MissingKeyFallback ?? string.Empty;
        }

        private object? EvaluateFormula(
            FormulaColumn                       fc,
            object?                             source,
            object?                             childItem,
            string                              itemAlias,
            IReadOnlyDictionary<string, string> rowFormatted,
            IReadOnlyDictionary<string, object?> rowRaw,
            ParserConfiguration                 config)
        {
            var expr = fc.Expression;
            if (string.IsNullOrWhiteSpace(expr)) return null;

            var flattenedContext = new FlattenedExecutionContext(
                parentSource: source,
                childItem: childItem,
                itemAlias: itemAlias,
                rowValues: rowRaw,
                globalVariables: config.Variables,
                resolver: _compiler.Resolver);

            var expanded = ExpandFormulaTokens(expr, source, childItem, itemAlias, rowFormatted, rowRaw);

            try
            {
                return _compiler.Engine.EvaluateRaw(expanded, flattenedContext);
            }
            catch (Exception ex)
            {
                throw new ColumnEvaluationException(
                    fc.Id, fc.Name,
                    $"Formula evaluation failed for expression '{fc.Expression}': {ex.Message}", ex);
            }
        }

        private object? EvaluateConditional(
            ConditionalColumn                   cc,
            object?                             source,
            object?                             childItem,
            string                              itemAlias,
            IReadOnlyDictionary<string, string> rowFormatted,
            IReadOnlyDictionary<string, object?> rowRaw,
            ParserConfiguration                 config)
        {
            var flattenedContext = new FlattenedExecutionContext(
                parentSource: source,
                childItem: childItem,
                itemAlias: itemAlias,
                rowValues: rowRaw,
                globalVariables: config.Variables,
                resolver: _compiler.Resolver);

            bool condition = false;
            var condExpr = cc.ConditionExpression;
            if (!string.IsNullOrWhiteSpace(condExpr))
            {
                var expandedCond = ExpandFormulaTokens(condExpr, source, childItem, itemAlias, rowFormatted, rowRaw);
                try
                {
                    condition = _compiler.Engine.EvaluateCondition(expandedCond, flattenedContext);
                }
                catch
                {
                    condition = false;
                }
            }

            var branch = condition ? cc.TrueValue : cc.FalseValue;
            if (string.IsNullOrEmpty(branch)) return branch;

            if (branch.StartsWith("=", StringComparison.Ordinal))
            {
                var expr = branch.Substring(1).Trim();
                var expandedExpr = ExpandFormulaTokens(expr, source, childItem, itemAlias, rowFormatted, rowRaw);
                return _compiler.Engine.EvaluateRaw(expandedExpr, flattenedContext);
            }

            return ColumnReferenceParser.ExpandForText(branch, rowFormatted, config.Variables);
        }

        private object? EvaluateCustomFunction(
            CustomFunctionColumn                cfc,
            object?                             source,
            object?                             childItem,
            string                              itemAlias,
            IReadOnlyDictionary<string, string> rowFormatted,
            IReadOnlyDictionary<string, object?> rowRaw)
        {
            if (_compiler.Registry == null || string.IsNullOrWhiteSpace(cfc.FunctionName))
                return null;

            var resolvedParams = new List<string>();
            if (cfc.Parameters != null)
            {
                foreach (var param in cfc.Parameters)
                {
                    if (string.IsNullOrWhiteSpace(param))
                    {
                        resolvedParams.Add(string.Empty);
                        continue;
                    }

                    var trimmed = param.Trim();
                    if (trimmed.StartsWith("${") && trimmed.EndsWith("}"))
                    {
                        var token = trimmed.Substring(2, trimmed.Length - 3).Trim();
                        if (IsItemPath(token, itemAlias))
                        {
                            var subPath = ExtractChildSubPath(token, itemAlias);
                            var raw = (childItem != null && !string.IsNullOrEmpty(subPath))
                                ? ResolvePropertyOrSubPath(_compiler.Resolver, childItem, subPath)
                                : (string.IsNullOrEmpty(subPath) ? childItem : null);
                            resolvedParams.Add(raw?.ToString() ?? string.Empty);
                        }
                        else if (rowRaw.TryGetValue(token, out var rVal))
                        {
                            resolvedParams.Add(rVal?.ToString() ?? string.Empty);
                        }
                        else if (rowFormatted.TryGetValue(token, out var fVal))
                        {
                            resolvedParams.Add(fVal ?? string.Empty);
                        }
                        else if (source != null)
                        {
                            resolvedParams.Add(ResolvePropertyOrSubPath(_compiler.Resolver, source, token)?.ToString() ?? string.Empty);
                        }
                        else
                        {
                            resolvedParams.Add(token);
                        }
                    }
                    else if (IsItemPath(trimmed, itemAlias))
                    {
                        var subPath = ExtractChildSubPath(trimmed, itemAlias);
                        var raw = (childItem != null && !string.IsNullOrEmpty(subPath))
                            ? ResolvePropertyOrSubPath(_compiler.Resolver, childItem, subPath)
                            : (string.IsNullOrEmpty(subPath) ? childItem : null);
                        resolvedParams.Add(raw?.ToString() ?? string.Empty);
                    }
                    else
                    {
                        resolvedParams.Add(trimmed);
                    }
                }
            }

            return _compiler.Registry.InvokeRaw(cfc.FunctionName, childItem ?? source, resolvedParams.AsReadOnly());
        }

        private string ExpandFormulaTokens(
            string                              expression,
            object?                             source,
            object?                             childItem,
            string                              itemAlias,
            IReadOnlyDictionary<string, string> rowFormatted,
            IReadOnlyDictionary<string, object?> rowRaw)
        {
            if (string.IsNullOrWhiteSpace(expression)) return string.Empty;

            var itemDotPattern = new Regex(@"\$\{" + Regex.Escape(itemAlias) + @"\}\.([a-zA-Z0-9_.]+)", RegexOptions.IgnoreCase);
            var result = itemDotPattern.Replace(expression, "[$1]");

            var tokenPattern = new Regex(@"\$\{([^}]+)\}", RegexOptions.IgnoreCase);
            result = tokenPattern.Replace(result, match =>
            {
                var token = match.Groups[1].Value.Trim();

                if (token.StartsWith(itemAlias + ".", StringComparison.OrdinalIgnoreCase))
                {
                    var sub = token.Substring(itemAlias.Length + 1);
                    return $"[{sub}]";
                }

                if (string.Equals(token, itemAlias, StringComparison.OrdinalIgnoreCase))
                {
                    return $"[{itemAlias}]";
                }

                if (rowRaw.ContainsKey(token) || rowFormatted.ContainsKey(token))
                {
                    return $"[{token}]";
                }

                if (source != null)
                {
                    var parentTypeName = source.GetType().Name;
                    if (token.StartsWith(parentTypeName + ".", StringComparison.OrdinalIgnoreCase))
                    {
                        var sub = token.Substring(parentTypeName.Length + 1);
                        return $"[{sub}]";
                    }
                }

                return $"[{token}]";
            });

            // Replace dotted identifier: e.g. Order.Discount or Item.Price
            var dottedPattern = new Regex(@"\b([a-zA-Z_][a-zA-Z0-9_]*)\.([a-zA-Z_][a-zA-Z0-9_]*)\b", RegexOptions.IgnoreCase);
            result = dottedPattern.Replace(result, match =>
            {
                var prefix = match.Groups[1].Value;
                var propName = match.Groups[2].Value;

                if (string.Equals(prefix, itemAlias, StringComparison.OrdinalIgnoreCase))
                {
                    return $"[{propName}]";
                }

                if (source != null && _compiler.Resolver.CanResolve(source.GetType(), propName))
                {
                    return $"[{propName}]";
                }

                if (childItem != null && _compiler.Resolver.CanResolve(childItem.GetType(), propName))
                {
                    return $"[{propName}]";
                }

                return $"[{propName}]";
            });

            return result;
        }

        private string? FormatColumnValue(object? rawValue, ColumnDefinition col)
        {
            var formatString = col.Formatting?.FormatString;
            string? strVal;

            if (rawValue == null)
            {
                strVal = null;
            }
            else if (!string.IsNullOrEmpty(formatString) && rawValue is IFormattable formattable)
            {
                strVal = formattable.ToString(formatString, CultureInfo.InvariantCulture);
            }
            else
            {
                strVal = rawValue.ToString();
            }

            var handled = _nullHandler.Handle(strVal, col);
            if (handled == null) return null;

            var formatted = _formatter.Apply(handled, col);
            var final = _replacementApplicator.Apply(formatted, col.ReplacementRules);
            return final;
        }

        private static object? ResolvePropertyOrSubPath(IPropertyResolver resolver, object source, string path)
        {
            if (source == null || string.IsNullOrWhiteSpace(path)) return null;

            try
            {
                if (resolver.CanResolve(source.GetType(), path))
                {
                    return resolver.Resolve(source, path);
                }

                int dotIndex = path.IndexOf('.');
                if (dotIndex > 0)
                {
                    var subPath = path.Substring(dotIndex + 1);
                    if (resolver.CanResolve(source.GetType(), subPath))
                    {
                        return resolver.Resolve(source, subPath);
                    }
                }

                return resolver.Resolve(source, path);
            }
            catch
            {
                return null;
            }
        }

        private static int IndexOf(List<ColumnDefinition> list, ColumnDefinition item)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].Id == item.Id)
                    return i;
            }
            return -1;
        }

        private sealed class FlattenedExecutionContext : IExecutionContext
        {
            private readonly object?                             _parentSource;
            private readonly object?                             _childItem;
            private readonly string                              _itemAlias;
            private readonly IReadOnlyDictionary<string, object?> _rowValues;
            private readonly IReadOnlyDictionary<string, object?>? _globalVariables;
            private readonly IPropertyResolver                   _resolver;

            public FlattenedExecutionContext(
                object?                             parentSource,
                object?                             childItem,
                string                              itemAlias,
                IReadOnlyDictionary<string, object?> rowValues,
                IReadOnlyDictionary<string, object?>? globalVariables,
                IPropertyResolver                   resolver)
            {
                _parentSource    = parentSource;
                _childItem       = childItem;
                _itemAlias       = itemAlias;
                _rowValues       = rowValues;
                _globalVariables = globalVariables;
                _resolver        = resolver;
            }

            public object? Source => _childItem ?? _parentSource;
            public object?[] Variables { get; } = Array.Empty<object?>();
            public object? GetResult(int index) => null;

            public bool TryGetVariable(string name, out object? value)
            {
                if (_rowValues.TryGetValue(name, out value))
                    return true;

                if (_childItem != null)
                {
                    if (string.Equals(name, _itemAlias, StringComparison.OrdinalIgnoreCase))
                    {
                        value = _childItem;
                        return true;
                    }

                    if (name.StartsWith(_itemAlias + ".", StringComparison.OrdinalIgnoreCase))
                    {
                        var sub = name.Substring(_itemAlias.Length + 1);
                        if (_resolver.CanResolve(_childItem.GetType(), sub))
                        {
                            value = _resolver.Resolve(_childItem, sub);
                            return true;
                        }
                    }

                    if (_resolver.CanResolve(_childItem.GetType(), name))
                    {
                        value = _resolver.Resolve(_childItem, name);
                        return true;
                    }
                }

                if (_parentSource != null)
                {
                    var parentTypeName = _parentSource.GetType().Name;
                    if (name.StartsWith(parentTypeName + ".", StringComparison.OrdinalIgnoreCase))
                    {
                        var sub = name.Substring(parentTypeName.Length + 1);
                        if (_resolver.CanResolve(_parentSource.GetType(), sub))
                        {
                            value = _resolver.Resolve(_parentSource, sub);
                            return true;
                        }
                    }

                    if (_resolver.CanResolve(_parentSource.GetType(), name))
                    {
                        value = _resolver.Resolve(_parentSource, name);
                        return true;
                    }
                }

                if (_globalVariables != null && _globalVariables.TryGetValue(name, out value))
                    return true;

                value = null;
                return false;
            }
        }
    }
}
