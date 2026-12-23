using System;
using System.Collections.Generic;
using CoreColumns = ColumnWeaver.NET.Core.Columns;
using ColumnWeaver.NET.Core.Enums;
using ColumnWeaver.NET.Core.ParserConfiguration;

namespace ColumnWeaver.NET
{
    /// <summary>
    /// A fluent builder for creating <see cref="ParserConfiguration"/> instances.
    /// Provides an intuitive API for defining columns and their properties.
    /// </summary>
    /// <example>
    /// <code>
    /// var config = ParserConfigurationBuilder.Create()
    ///     .WithGlobalSeparator("|")
    ///     .AddProperty("Name", "Name")
    ///     .AddFormula("Total", "${Price} * ${Qty}", f => f.WithFormat("N2"))
    ///     .Build();
    /// </code>
    /// </example>
    public sealed class ParserConfigurationBuilder
    {
        private readonly ParserConfiguration _config = new ParserConfiguration();
        private int _order = 0;

        private ParserConfigurationBuilder() { }

        /// <summary>
        /// Creates a new <see cref="ParserConfigurationBuilder"/>.
        /// </summary>
        public static ParserConfigurationBuilder Create()
            => new ParserConfigurationBuilder();

        /// <summary>
        /// Sets the global separator inserted between column outputs.
        /// </summary>
        /// <param name="separator">The separator string.</param>
        public ParserConfigurationBuilder WithGlobalSeparator(string separator)
        {
            _config.GlobalSeparator = separator ?? string.Empty;
            return this;
        }

        /// <summary>
        /// Sets the configuration name for logging purposes.
        /// </summary>
        /// <param name="name">The configuration name.</param>
        public ParserConfigurationBuilder WithName(string name)
        {
            _config.Name = name ?? string.Empty;
            return this;
        }

        /// <summary>
        /// Sets whether columns should be sorted by their Order property.
        /// </summary>
        /// <param name="autoSort">True to auto-sort, false to use insertion order.</param>
        public ParserConfigurationBuilder WithAutoSort(bool autoSort)
        {
            _config.AutoSortByOrder = autoSort;
            return this;
        }

        /// <summary>
        /// Sets whether disabled columns should preserve their separator slot.
        /// </summary>
        /// <param name="preserve">True to preserve separators, false to collapse gaps.</param>
        public ParserConfigurationBuilder WithSeparatorPreservation(bool preserve)
        {
            _config.PreserveSeparatorForDisabledColumns = preserve;
            return this;
        }

        /// <summary>
        /// Adds a property column that resolves a value from the input object.
        /// </summary>
        /// <param name="name">The column display name.</param>
        /// <param name="propertyPath">The dot-separated path to the property.</param>
        /// <param name="configure">Optional action to configure additional column properties.</param>
        public ParserConfigurationBuilder AddProperty(
            string name,
            string propertyPath,
            Action<ColumnBuilder>? configure = null)
        {
            var col = new CoreColumns.PropertyColumn
            {
                Name         = name ?? string.Empty,
                PropertyPath = propertyPath ?? string.Empty,
                Order        = _order++
            };

            var builder = new ColumnBuilder(col);
            configure?.Invoke(builder);

            _config.Columns.Add(col);
            return this;
        }

        /// <summary>
        /// Adds a formula column that evaluates an expression.
        /// </summary>
        /// <param name="name">The column display name.</param>
        /// <param name="expression">The expression to evaluate.</param>
        /// <param name="configure">Optional action to configure additional column properties.</param>
        public ParserConfigurationBuilder AddFormula(
            string name,
            string expression,
            Action<ColumnBuilder>? configure = null)
        {
            var col = new CoreColumns.FormulaColumn
            {
                Name       = name ?? string.Empty,
                Expression = expression ?? string.Empty,
                Order      = _order++
            };

            var builder = new ColumnBuilder(col);
            configure?.Invoke(builder);

            _config.Columns.Add(col);
            return this;
        }

        /// <summary>
        /// Adds a conditional column that evaluates a condition and outputs one of two values.
        /// </summary>
        /// <param name="name">The column display name.</param>
        /// <param name="condition">The boolean condition expression.</param>
        /// <param name="trueValue">The value when condition is true.</param>
        /// <param name="falseValue">The value when condition is false.</param>
        /// <param name="configure">Optional action to configure additional column properties.</param>
        public ParserConfigurationBuilder AddConditional(
            string name,
            string condition,
            string trueValue,
            string falseValue,
            Action<ColumnBuilder>? configure = null)
        {
            var col = new CoreColumns.ConditionalColumn
            {
                Name                = name ?? string.Empty,
                ConditionExpression = condition ?? string.Empty,
                TrueValue           = trueValue ?? string.Empty,
                FalseValue          = falseValue ?? string.Empty,
                Order               = _order++
            };

            var builder = new ColumnBuilder(col);
            configure?.Invoke(builder);

            _config.Columns.Add(col);
            return this;
        }

        /// <summary>
        /// Adds a fixed text column that outputs a constant value.
        /// </summary>
        /// <param name="name">The column display name.</param>
        /// <param name="text">The constant text value.</param>
        /// <param name="configure">Optional action to configure additional column properties.</param>
        public ParserConfigurationBuilder AddFixedText(
            string name,
            string text,
            Action<ColumnBuilder>? configure = null)
        {
            var col = new CoreColumns.FixedTextColumn
            {
                Name  = name ?? string.Empty,
                Text  = text ?? string.Empty,
                Order = _order++
            };

            var builder = new ColumnBuilder(col);
            configure?.Invoke(builder);

            _config.Columns.Add(col);
            return this;
        }

        /// <summary>
        /// Configures collection expansion for 1:N cardinality transformation.
        /// </summary>
        /// <param name="collectionPath">Dot-separated path to the collection property on the parent source object.</param>
        /// <param name="itemAlias">Contextual alias representing each element in the collection (defaults to "Item").</param>
        /// <param name="emptyBehavior">Strategy when collection is null or empty (defaults to <see cref="EmptyCollectionBehavior.EmitRowWithNulls"/>).</param>
        /// <param name="maxRecordsPerSource">Circuit breaker safeguard against unbounded iteration (defaults to 100,000).</param>
        public ParserConfigurationBuilder WithCollectionExpansion(
            string collectionPath,
            string itemAlias = "Item",
            EmptyCollectionBehavior emptyBehavior = EmptyCollectionBehavior.EmitRowWithNulls,
            int maxRecordsPerSource = 100000)
        {
            if (string.IsNullOrWhiteSpace(collectionPath))
                throw new ArgumentException("Collection path cannot be null or whitespace.", nameof(collectionPath));
            if (maxRecordsPerSource <= 0)
                throw new ArgumentOutOfRangeException(nameof(maxRecordsPerSource), "Max records per source must be greater than zero.");

            _config.CollectionExpansion = new CollectionExpansionConfig
            {
                CollectionPath = collectionPath,
                ItemAlias = string.IsNullOrWhiteSpace(itemAlias) ? "Item" : itemAlias,
                EmptyBehavior = emptyBehavior,
                MaxRecordsPerSource = maxRecordsPerSource
            };

            return this;
        }

        /// <summary>
        /// Registers a named in-memory lookup table for use by <see cref="CoreColumns.LookupColumn"/>.
        /// Creates an isolated defensive copy of the provided values dictionary.
        /// </summary>
        /// <param name="dictionaryName">The unique, case-sensitive lookup table identifier.</param>
        /// <param name="values">The dictionary containing key-value mappings.</param>
        public ParserConfigurationBuilder WithLookupDictionary(
            string dictionaryName,
            IDictionary<string, string> values)
        {
            if (string.IsNullOrWhiteSpace(dictionaryName))
                throw new ArgumentException("Dictionary name cannot be null or whitespace.", nameof(dictionaryName));
            if (values == null)
                throw new ArgumentNullException(nameof(values));

            if (_config.LookupDictionaries == null)
            {
                _config.LookupDictionaries = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
            }

            _config.LookupDictionaries[dictionaryName] = new Dictionary<string, string>(values, StringComparer.OrdinalIgnoreCase);
            return this;
        }

        /// <summary>
        /// Sets a global configuration variable accessible in formulas and expressions via ${VariableName}.
        /// </summary>
        /// <param name="name">The variable name.</param>
        /// <param name="value">The variable value.</param>
        public ParserConfigurationBuilder WithVariable(string name, object? value)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Variable name cannot be null or whitespace.", nameof(name));

            if (_config.Variables == null)
            {
                _config.Variables = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
            }

            _config.Variables[name] = value;
            return this;
        }

        /// <summary>
        /// Batch registers global configuration variables.
        /// </summary>
        /// <param name="variables">Dictionary containing variable names and values.</param>
        public ParserConfigurationBuilder WithVariables(IDictionary<string, object?> variables)
        {
            if (variables == null) throw new ArgumentNullException(nameof(variables));

            if (_config.Variables == null)
            {
                _config.Variables = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
            }

            foreach (var kvp in variables)
            {
                if (!string.IsNullOrWhiteSpace(kvp.Key))
                {
                    _config.Variables[kvp.Key] = kvp.Value;
                }
            }

            return this;
        }

        /// <summary>
        /// Adds a declarative custom function column that invokes a named function with parameter expressions.
        /// </summary>
        /// <remarks>
        /// This method defines schema metadata. Executable function delegates must be registered
        /// with an <see cref="Application.Abstractions.ICustomFunctionRegistry"/> provided at client creation.
        /// </remarks>
        /// <param name="name">The column display name.</param>
        /// <param name="functionName">The registered custom function name.</param>
        /// <param name="parameters">The parameter expressions passed to the function.</param>
        /// <param name="configure">Optional action to configure formatting and column options.</param>
        public ParserConfigurationBuilder AddCustomFunction(
            string name,
            string functionName,
            IEnumerable<string> parameters,
            Action<ColumnBuilder>? configure = null)
        {
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Column name cannot be null or whitespace.", nameof(name));
            if (string.IsNullOrWhiteSpace(functionName)) throw new ArgumentException("Function name cannot be null or whitespace.", nameof(functionName));

            var col = new CoreColumns.CustomFunctionColumn
            {
                Name = name,
                FunctionName = functionName,
                Parameters = parameters != null ? new List<string>(parameters) : new List<string>(),
                Order = _order++
            };

            var builder = new ColumnBuilder(col);
            configure?.Invoke(builder);

            _config.Columns.Add(col);
            return this;
        }

        /// <summary>
        /// Adds a declarative custom function column using a params parameter array.
        /// </summary>
        public ParserConfigurationBuilder AddCustomFunction(
            string name,
            string functionName,
            params string[] parameters)
        {
            return AddCustomFunction(name, functionName, (IEnumerable<string>)parameters, null);
        }

        /// <summary>
        /// Adds an enum mapping column that formats enum properties as Name, NumericValue, or CustomMap.
        /// </summary>
        /// <param name="name">The column display name.</param>
        /// <param name="propertyPath">The dot-separated path to the enum property.</param>
        /// <param name="format">The formatting strategy (defaults to <see cref="CoreColumns.EnumFormat.Name"/>).</param>
        /// <param name="configure">Optional action to configure value maps, fallbacks, and formatting.</param>
        public ParserConfigurationBuilder AddEnum(
            string name,
            string propertyPath,
            CoreColumns.EnumFormat format = CoreColumns.EnumFormat.Name,
            Action<EnumColumnBuilder>? configure = null)
        {
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Column name cannot be null or whitespace.", nameof(name));
            if (string.IsNullOrWhiteSpace(propertyPath)) throw new ArgumentException("Property path cannot be null or whitespace.", nameof(propertyPath));

            var col = new CoreColumns.EnumColumn
            {
                Name = name,
                PropertyPath = propertyPath,
                Format = format,
                Order = _order++
            };

            var builder = new EnumColumnBuilder(col);
            configure?.Invoke(builder);

            _config.Columns.Add(col);
            return this;
        }

        /// <summary>
        /// Adds a dictionary lookup column that resolves keys against an in-memory lookup table.
        /// </summary>
        /// <param name="name">The column display name.</param>
        /// <param name="sourcePath">The property path or expression yielding the lookup key.</param>
        /// <param name="lookupDictionaryName">The name of the lookup dictionary defined in <see cref="ParserConfiguration.LookupDictionaries"/>.</param>
        /// <param name="configure">Optional action to configure missing key behavior, fallbacks, and formatting.</param>
        public ParserConfigurationBuilder AddLookup(
            string name,
            string sourcePath,
            string lookupDictionaryName,
            Action<LookupColumnBuilder>? configure = null)
        {
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Column name cannot be null or whitespace.", nameof(name));
            if (string.IsNullOrWhiteSpace(sourcePath)) throw new ArgumentException("Source path cannot be null or whitespace.", nameof(sourcePath));
            if (string.IsNullOrWhiteSpace(lookupDictionaryName)) throw new ArgumentException("Lookup dictionary name cannot be null or whitespace.", nameof(lookupDictionaryName));

            var col = new CoreColumns.LookupColumn
            {
                Name = name,
                SourcePath = sourcePath,
                LookupDictionaryName = lookupDictionaryName,
                Order = _order++
            };

            var builder = new LookupColumnBuilder(col);
            configure?.Invoke(builder);

            _config.Columns.Add(col);
            return this;
        }

        /// <summary>
        /// Builds the final <see cref="ParserConfiguration"/>.
        /// </summary>
        public ParserConfiguration Build() => _config;
    }

    /// <summary>
    /// Builder for configuring column properties like formatting, null handling, and separators.
    /// Used with <see cref="ParserConfigurationBuilder"/> method callbacks.
    /// </summary>
    public sealed class ColumnBuilder
    {
        private readonly CoreColumns.ColumnDefinition _column;

        internal ColumnBuilder(CoreColumns.ColumnDefinition column) => _column = column;

        /// <summary>
        /// Sets a separator to append after this column's output.
        /// </summary>
        public ColumnBuilder WithSeparator(string separator)
        {
            _column.SeparatorOverride = separator;
            return this;
        }

        /// <summary>
        /// Sets a format string (e.g., "N2", "yyyy-MM-dd") applied to the value.
        /// </summary>
        public ColumnBuilder WithFormat(string format)
        {
            _column.Formatting.FormatString = format;
            return this;
        }

        /// <summary>
        /// Sets a casing transformation.
        /// </summary>
        public ColumnBuilder WithCasing(CasingTransform casing)
        {
            _column.Formatting.CasingTransform = casing;
            return this;
        }

        /// <summary>
        /// Sets the maximum length of the output.
        /// </summary>
        public ColumnBuilder WithMaxLength(int maxLength)
        {
            _column.Formatting.MaxLength = maxLength;
            return this;
        }

        /// <summary>
        /// Sets fixed-width padding.
        /// </summary>
        public ColumnBuilder WithPadding(int width, PaddingAlignment alignment, char padChar = ' ')
        {
            _column.Formatting.PaddedWidth       = width;
            _column.Formatting.PaddingAlignment = alignment;
            _column.Formatting.PaddingChar      = padChar;
            return this;
        }

        /// <summary>
        /// Sets a prefix prepended to the value.
        /// </summary>
        public ColumnBuilder WithPrefix(string prefix)
        {
            _column.Formatting.Prefix = prefix;
            return this;
        }

        /// <summary>
        /// Sets a suffix appended to the value.
        /// </summary>
        public ColumnBuilder WithSuffix(string suffix)
        {
            _column.Formatting.Suffix = suffix;
            return this;
        }

        /// <summary>
        /// Sets null handling strategy and optional default value.
        /// </summary>
        public ColumnBuilder WhenNull(NullHandlingStrategy strategy, string? defaultValue = null)
        {
            _column.NullHandling.Strategy    = strategy;
            _column.NullHandling.DefaultValue = defaultValue;
            return this;
        }

        /// <summary>
        /// Disables this column so it is skipped during parsing.
        /// </summary>
        public ColumnBuilder Disabled()
        {
            _column.IsEnabled = false;
            return this;
        }
    }
}
