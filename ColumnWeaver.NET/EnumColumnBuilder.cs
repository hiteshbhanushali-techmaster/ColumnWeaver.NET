using System;
using System.Collections.Generic;
using ColumnWeaver.NET.Core.Columns;
using ColumnWeaver.NET.Core.Enums;

namespace ColumnWeaver.NET
{
    /// <summary>
    /// A fluent builder for configuring an <see cref="EnumColumn"/>.
    /// Implemented via composition over the encapsulated column instance.
    /// </summary>
    public sealed class EnumColumnBuilder
    {
        private readonly EnumColumn _column;

        internal EnumColumnBuilder(EnumColumn column)
        {
            _column = column ?? throw new ArgumentNullException(nameof(column));
        }

        /// <summary>
        /// Sets the enum formatting mode (<see cref="EnumFormat.Name"/>, <see cref="EnumFormat.NumericValue"/>, or <see cref="EnumFormat.CustomMap"/>).
        /// </summary>
        /// <param name="format">The enum formatting mode.</param>
        /// <returns>This builder instance for fluent chaining.</returns>
        public EnumColumnBuilder WithFormat(EnumFormat format)
        {
            _column.Format = format;
            return this;
        }

        /// <summary>
        /// Sets a dictionary mapping enum member names to output strings.
        /// Automatically sets the enum format to <see cref="EnumFormat.CustomMap"/>.
        /// Creates an isolated defensive copy of the dictionary.
        /// </summary>
        /// <param name="valueMap">The member-to-output dictionary.</param>
        /// <returns>This builder instance for fluent chaining.</returns>
        /// <exception cref="ArgumentNullException">Thrown if <paramref name="valueMap"/> is null.</exception>
        public EnumColumnBuilder WithValueMap(IDictionary<string, string> valueMap)
        {
            if (valueMap == null) throw new ArgumentNullException(nameof(valueMap));
            _column.ValueMap = new Dictionary<string, string>(valueMap, StringComparer.OrdinalIgnoreCase);
            _column.Format = EnumFormat.CustomMap;
            return this;
        }

        /// <summary>
        /// Maps an enum member name to a custom output string.
        /// Automatically sets the enum format to <see cref="EnumFormat.CustomMap"/>.
        /// </summary>
        /// <param name="memberName">The case-insensitive enum member name.</param>
        /// <param name="mappedValue">The custom string value to emit.</param>
        /// <returns>This builder instance for fluent chaining.</returns>
        /// <exception cref="ArgumentException">Thrown if <paramref name="memberName"/> is null or empty.</exception>
        public EnumColumnBuilder WithMapEntry(string memberName, string mappedValue)
        {
            if (string.IsNullOrEmpty(memberName))
                throw new ArgumentException("Member name cannot be null or empty.", nameof(memberName));

            if (_column.ValueMap == null)
            {
                _column.ValueMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            }

            _column.ValueMap[memberName] = mappedValue ?? string.Empty;
            _column.Format = EnumFormat.CustomMap;
            return this;
        }

        /// <summary>
        /// Sets the fallback output string used when an enum member is not found in the custom map.
        /// </summary>
        /// <param name="fallback">The fallback output string.</param>
        /// <returns>This builder instance for fluent chaining.</returns>
        public EnumColumnBuilder WithFallback(string fallback)
        {
            _column.FallbackValue = fallback;
            return this;
        }

        /// <summary>
        /// Sets a separator to append after this column's output.
        /// </summary>
        /// <param name="separator">The separator string.</param>
        /// <returns>This builder instance for fluent chaining.</returns>
        public EnumColumnBuilder WithSeparator(string separator)
        {
            _column.SeparatorOverride = separator;
            return this;
        }

        /// <summary>
        /// Sets a format string applied to the value.
        /// </summary>
        /// <param name="format">The CLR format string.</param>
        /// <returns>This builder instance for fluent chaining.</returns>
        public EnumColumnBuilder WithFormat(string format)
        {
            _column.Formatting.FormatString = format;
            return this;
        }

        /// <summary>
        /// Sets a casing transformation.
        /// </summary>
        /// <param name="casing">The casing transform to apply.</param>
        /// <returns>This builder instance for fluent chaining.</returns>
        public EnumColumnBuilder WithCasing(CasingTransform casing)
        {
            _column.Formatting.CasingTransform = casing;
            return this;
        }

        /// <summary>
        /// Sets the maximum length of the output string.
        /// </summary>
        /// <param name="maxLength">The maximum character length.</param>
        /// <returns>This builder instance for fluent chaining.</returns>
        public EnumColumnBuilder WithMaxLength(int maxLength)
        {
            _column.Formatting.MaxLength = maxLength;
            return this;
        }

        /// <summary>
        /// Sets fixed-width padding.
        /// </summary>
        /// <param name="width">Total padded width in characters.</param>
        /// <param name="alignment">Left or right alignment.</param>
        /// <param name="padChar">Padding character (defaults to space).</param>
        /// <returns>This builder instance for fluent chaining.</returns>
        public EnumColumnBuilder WithPadding(int width, PaddingAlignment alignment, char padChar = ' ')
        {
            _column.Formatting.PaddedWidth = width;
            _column.Formatting.PaddingAlignment = alignment;
            _column.Formatting.PaddingChar = padChar;
            return this;
        }

        /// <summary>
        /// Sets a prefix prepended to the column output.
        /// </summary>
        /// <param name="prefix">The prefix string.</param>
        /// <returns>This builder instance for fluent chaining.</returns>
        public EnumColumnBuilder WithPrefix(string prefix)
        {
            _column.Formatting.Prefix = prefix;
            return this;
        }

        /// <summary>
        /// Sets a suffix appended to the column output.
        /// </summary>
        /// <param name="suffix">The suffix string.</param>
        /// <returns>This builder instance for fluent chaining.</returns>
        public EnumColumnBuilder WithSuffix(string suffix)
        {
            _column.Formatting.Suffix = suffix;
            return this;
        }

        /// <summary>
        /// Sets the null handling strategy and optional default value.
        /// </summary>
        /// <param name="strategy">The null handling strategy.</param>
        /// <param name="defaultValue">Optional default value when strategy is <see cref="NullHandlingStrategy.UseDefault"/>.</param>
        /// <returns>This builder instance for fluent chaining.</returns>
        public EnumColumnBuilder WhenNull(NullHandlingStrategy strategy, string? defaultValue = null)
        {
            _column.NullHandling.Strategy = strategy;
            _column.NullHandling.DefaultValue = defaultValue;
            return this;
        }

        /// <summary>
        /// Disables this column so it is skipped during parsing.
        /// </summary>
        /// <returns>This builder instance for fluent chaining.</returns>
        public EnumColumnBuilder Disabled()
        {
            _column.IsEnabled = false;
            return this;
        }
    }
}
