using System;
using ColumnWeaver.NET.Core.Columns;
using ColumnWeaver.NET.Core.Enums;

namespace ColumnWeaver.NET
{
    /// <summary>
    /// A fluent builder for configuring a <see cref="LookupColumn"/>.
    /// Implemented via composition over the encapsulated column instance.
    /// </summary>
    public sealed class LookupColumnBuilder
    {
        private readonly LookupColumn _column;

        internal LookupColumnBuilder(LookupColumn column)
        {
            _column = column ?? throw new ArgumentNullException(nameof(column));
        }

        /// <summary>
        /// Configures the behavior and optional fallback string when a lookup key is missing.
        /// </summary>
        /// <param name="behavior">The behavior when key is not found.</param>
        /// <param name="fallback">Optional fallback string when behavior is <see cref="MissingKeyBehavior.UseFallback"/>.</param>
        /// <returns>This builder instance for fluent chaining.</returns>
        public LookupColumnBuilder WithMissingKeyBehavior(MissingKeyBehavior behavior, string? fallback = null)
        {
            _column.MissingKeyBehavior = behavior;
            if (fallback != null)
            {
                _column.MissingKeyFallback = fallback;
            }
            return this;
        }

        /// <summary>
        /// Sets a fallback string and switches behavior to <see cref="MissingKeyBehavior.UseFallback"/>.
        /// </summary>
        /// <param name="fallback">The fallback string value.</param>
        /// <returns>This builder instance for fluent chaining.</returns>
        public LookupColumnBuilder WithFallback(string fallback)
        {
            _column.MissingKeyBehavior = MissingKeyBehavior.UseFallback;
            _column.MissingKeyFallback = fallback;
            return this;
        }

        /// <summary>
        /// Emits an empty string when the lookup key is missing (<see cref="MissingKeyBehavior.EmitEmpty"/>).
        /// </summary>
        /// <returns>This builder instance for fluent chaining.</returns>
        public LookupColumnBuilder EmitEmptyOnMissingKey()
        {
            _column.MissingKeyBehavior = MissingKeyBehavior.EmitEmpty;
            return this;
        }

        /// <summary>
        /// Emits the original key value when the lookup key is missing (<see cref="MissingKeyBehavior.ReturnKey"/>).
        /// </summary>
        /// <returns>This builder instance for fluent chaining.</returns>
        public LookupColumnBuilder ReturnKeyOnMissingKey()
        {
            _column.MissingKeyBehavior = MissingKeyBehavior.ReturnKey;
            return this;
        }

        /// <summary>
        /// Throws a <see cref="System.Collections.Generic.KeyNotFoundException"/> when the lookup key is missing (<see cref="MissingKeyBehavior.ThrowException"/>).
        /// </summary>
        /// <returns>This builder instance for fluent chaining.</returns>
        public LookupColumnBuilder ThrowOnMissingKey()
        {
            _column.MissingKeyBehavior = MissingKeyBehavior.ThrowException;
            return this;
        }

        /// <summary>
        /// Sets a separator to append after this column's output.
        /// </summary>
        /// <param name="separator">The separator string.</param>
        /// <returns>This builder instance for fluent chaining.</returns>
        public LookupColumnBuilder WithSeparator(string separator)
        {
            _column.SeparatorOverride = separator;
            return this;
        }

        /// <summary>
        /// Sets a format string applied to the value.
        /// </summary>
        /// <param name="format">The CLR format string.</param>
        /// <returns>This builder instance for fluent chaining.</returns>
        public LookupColumnBuilder WithFormat(string format)
        {
            _column.Formatting.FormatString = format;
            return this;
        }

        /// <summary>
        /// Sets a casing transformation.
        /// </summary>
        /// <param name="casing">The casing transform to apply.</param>
        /// <returns>This builder instance for fluent chaining.</returns>
        public LookupColumnBuilder WithCasing(CasingTransform casing)
        {
            _column.Formatting.CasingTransform = casing;
            return this;
        }

        /// <summary>
        /// Sets the maximum length of the output string.
        /// </summary>
        /// <param name="maxLength">The maximum character length.</param>
        /// <returns>This builder instance for fluent chaining.</returns>
        public LookupColumnBuilder WithMaxLength(int maxLength)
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
        public LookupColumnBuilder WithPadding(int width, PaddingAlignment alignment, char padChar = ' ')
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
        public LookupColumnBuilder WithPrefix(string prefix)
        {
            _column.Formatting.Prefix = prefix;
            return this;
        }

        /// <summary>
        /// Sets a suffix appended to the column output.
        /// </summary>
        /// <param name="suffix">The suffix string.</param>
        /// <returns>This builder instance for fluent chaining.</returns>
        public LookupColumnBuilder WithSuffix(string suffix)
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
        public LookupColumnBuilder WhenNull(NullHandlingStrategy strategy, string? defaultValue = null)
        {
            _column.NullHandling.Strategy = strategy;
            _column.NullHandling.DefaultValue = defaultValue;
            return this;
        }

        /// <summary>
        /// Disables this column so it is skipped during parsing.
        /// </summary>
        /// <returns>This builder instance for fluent chaining.</returns>
        public LookupColumnBuilder Disabled()
        {
            _column.IsEnabled = false;
            return this;
        }
    }
}
