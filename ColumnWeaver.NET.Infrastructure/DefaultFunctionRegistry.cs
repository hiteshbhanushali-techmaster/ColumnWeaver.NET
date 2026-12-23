using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ColumnWeaver.NET.Application.Abstractions;
using ColumnWeaver.NET.Application.Functions;
using ColumnWeaver.NET.Core.Models;

namespace ColumnWeaver.NET.Infrastructure
{
    /// <summary>
    /// A default implementation of <see cref="ICustomFunctionRegistry"/> that provides
    /// common utility functions for use in <see cref="Core.Columns.CustomFunctionColumn"/>.
    /// </summary>
    /// <remarks>
    /// This registry is automatically used by default.
    /// Extend this class to add or override custom functions for your domain.
    /// <para>
    /// <b>Registry Construction &amp; Concurrency Lifecycle:</b>
    /// <list type="bullet">
    ///   <item>Register all functions before constructing a <c>ColumnWeaverClient</c>.</item>
    ///   <item>Do not register functions concurrently with client construction.</item>
    ///   <item>Do not mutate a registry concurrently with active parsing.</item>
    ///   <item>Exact <see cref="DefaultFunctionRegistry"/> instances are defensively snapshotted by the client at creation time.</item>
    ///   <item>Derived subclasses and third-party implementations are not automatically snapshotted; they retain their runtime type and must provide thread-safe concurrent reads if used concurrently.</item>
    /// </list>
    /// </para>
    /// </remarks>
    public class DefaultFunctionRegistry : ICustomFunctionRegistry
    {
        private readonly Dictionary<string, Func<object?, IReadOnlyList<string>, object?>> _functions
            = new Dictionary<string, Func<object?, IReadOnlyList<string>, object?>>(StringComparer.OrdinalIgnoreCase);

        private readonly Dictionary<string, FunctionMetadata> _metadata
            = new Dictionary<string, FunctionMetadata>(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Initializes a new instance of the <see cref="DefaultFunctionRegistry"/> class and registers default built-in functions.
        /// </summary>
        public DefaultFunctionRegistry()
        {
            RegisterDefaultFunctions();
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="DefaultFunctionRegistry"/> class by creating an isolated
        /// snapshot copy of another registry instance's function handlers and metadata tables.
        /// </summary>
        /// <remarks>
        /// This copy constructor performs non-synchronized shallow copying of internal dictionaries.
        /// Ensure the source registry is not mutated concurrently during copy construction.
        /// </remarks>
        /// <param name="other">The source registry to snapshot. Must not be null.</param>
        /// <exception cref="ArgumentNullException">Thrown if <paramref name="other"/> is null.</exception>
        public DefaultFunctionRegistry(DefaultFunctionRegistry other)
        {
            if (other == null) throw new ArgumentNullException(nameof(other));

            _functions = new Dictionary<string, Func<object?, IReadOnlyList<string>, object?>>(
                other._functions,
                StringComparer.OrdinalIgnoreCase);

            _metadata = new Dictionary<string, FunctionMetadata>(
                other._metadata,
                StringComparer.OrdinalIgnoreCase);
        }

        private void RegisterDefaultFunctions()
        {
            RegisterInternal("Upper", (source, args) =>
            {
                if (args.Count == 0 || string.IsNullOrEmpty(args[0])) return string.Empty;
                return args[0].ToUpperInvariant();
            }, typeof(string), new[] { typeof(string) });

            RegisterInternal("Lower", (source, args) =>
            {
                if (args.Count == 0 || string.IsNullOrEmpty(args[0])) return string.Empty;
                return args[0].ToLowerInvariant();
            }, typeof(string), new[] { typeof(string) });

            RegisterInternal("Trim", (source, args) =>
            {
                if (args.Count == 0 || string.IsNullOrEmpty(args[0])) return string.Empty;
                return args[0].Trim();
            }, typeof(string), new[] { typeof(string) });

            RegisterInternal("Concat", (source, args) =>
            {
                return string.Join("", args);
            }, typeof(string));

            RegisterInternal("Format", (source, args) =>
            {
                if (args.Count < 2) return string.Empty;
                var format = args[0];
                var values = args.Skip(1).ToArray();
                try { return string.Format(format, values); }
                catch { return format; }
            }, typeof(string));

            RegisterInternal("Substring", (source, args) =>
            {
                if (args.Count < 1 || string.IsNullOrEmpty(args[0])) return string.Empty;
                var s = args[0];
                if (args.Count == 2)
                {
                    int.TryParse(args[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int len);
                    return StandardFunctionLibrary.Substring(s, 0, len);
                }
                if (args.Count >= 3)
                {
                    int.TryParse(args[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int start);
                    int.TryParse(args[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int len);
                    return StandardFunctionLibrary.Substring(s, start, len);
                }
                return s;
            }, typeof(string), new[] { typeof(string), typeof(string), typeof(string) });

            RegisterInternal("Replace", (source, args) =>
            {
                if (args.Count < 3) return args.Count > 0 ? args[0] : string.Empty;
                return args[0].Replace(args[1], args[2]);
            }, typeof(string), new[] { typeof(string), typeof(string), typeof(string) });

            RegisterInternal("IIf", (source, args) =>
            {
                if (args.Count < 3) return string.Empty;
                var cond = args[0];
                if (bool.TryParse(cond, out bool b) && b) return args[1];
                return args[2];
            }, typeof(string), new[] { typeof(string), typeof(string), typeof(string) });

            // ── V3.0 Standard Functions ──────────────────────────────────────────

            RegisterInternal("FormatDate", (source, args) =>
            {
                if (args.Count < 2) return string.Empty;
                return StandardFunctionLibrary.FormatDate(args[0], args[1]);
            }, typeof(string), new[] { typeof(object), typeof(string) });

            RegisterInternal("DateAdd", (source, args) =>
            {
                if (args.Count < 3) return string.Empty;
                int.TryParse(args[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int count);
                return StandardFunctionLibrary.DateAdd(args[0], args[1], count);
            }, typeof(object), new[] { typeof(object), typeof(string), typeof(int) });

            RegisterInternal("DateDiff", (source, args) =>
            {
                if (args.Count < 3) return 0L;
                return StandardFunctionLibrary.DateDiff(args[0], args[1], args[2]);
            }, typeof(long), new[] { typeof(string), typeof(object), typeof(object) });

            RegisterInternal("Round", (source, args) =>
            {
                if (args.Count < 1) return 0m;
                int decimals = args.Count >= 2 && int.TryParse(args[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int d) ? d : 0;
                return StandardFunctionLibrary.Round(args[0], decimals);
            }, typeof(decimal), new[] { typeof(object), typeof(int) });

            RegisterInternal("Ceiling", (source, args) =>
            {
                if (args.Count < 1) return 0m;
                return StandardFunctionLibrary.Ceiling(args[0]);
            }, typeof(decimal), new[] { typeof(object) });

            RegisterInternal("Floor", (source, args) =>
            {
                if (args.Count < 1) return 0m;
                return StandardFunctionLibrary.Floor(args[0]);
            }, typeof(decimal), new[] { typeof(object) });

            RegisterInternal("Coalesce", (source, args) =>
            {
                return StandardFunctionLibrary.Coalesce(args.ToArray());
            }, typeof(string));
        }

        private void RegisterInternal(
            string name,
            Func<object?, IReadOnlyList<string>, object?> handler,
            Type returnType,
            Type[]? parameterTypes = null)
        {
            if (string.IsNullOrEmpty(name)) return;
            if (handler == null) return;

            _functions[name] = handler;
            _metadata[name] = new FunctionMetadata
            {
                Name          = name,
                ReturnType    = returnType ?? typeof(object),
                ParameterTypes = parameterTypes ?? Array.Empty<Type>()
            };
        }

        /// <summary>
        /// Registers a custom function with the registry.
        /// </summary>
        /// <remarks>
        /// This method is not thread-safe. Register all functions prior to passing the registry
        /// to a <c>ColumnWeaverClient</c>. Do not call this method concurrently with client construction
        /// or during active parse execution.
        /// </remarks>
        /// <param name="name">The function name.</param>
        /// <param name="handler">The function implementation.</param>
        /// <param name="returnType">The CLR return type.</param>
        /// <param name="parameterTypes">The expected parameter types.</param>
        public virtual void Register(
            string name,
            Func<object?, IReadOnlyList<string>, object?> handler,
            Type returnType,
            Type[]? parameterTypes = null)
        {
            RegisterInternal(name, handler, returnType, parameterTypes);
        }

        /// <inheritdoc />
        public virtual bool IsRegistered(string functionName)
            => string.IsNullOrEmpty(functionName) ? false : _functions.ContainsKey(functionName);

        /// <inheritdoc />
        public virtual string Invoke(string functionName, object? source, IReadOnlyList<string> parameters)
        {
            var result = InvokeRaw(functionName, source, parameters);
            return result?.ToString() ?? string.Empty;
        }

        /// <inheritdoc />
        public virtual object? InvokeRaw(string functionName, object? source, IReadOnlyList<string> parameters)
        {
            if (string.IsNullOrEmpty(functionName)) return null;
            if (!_functions.TryGetValue(functionName, out var handler)) return null;

            try { return handler(source, parameters); }
            catch { return null; }
        }

        /// <inheritdoc />
        public virtual FunctionMetadata? GetMetadata(string functionName)
        {
            if (string.IsNullOrEmpty(functionName)) return null;
            return _metadata.TryGetValue(functionName, out var meta) ? meta : null;
        }

        /// <inheritdoc />
        public virtual IReadOnlyList<string> GetRegisteredFunctionNames()
        {
            return new List<string>(_functions.Keys);
        }
    }
}
