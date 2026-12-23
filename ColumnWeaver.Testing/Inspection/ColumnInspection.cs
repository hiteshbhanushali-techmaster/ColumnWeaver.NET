using System;
using ColumnWeaver.NET.Core.Columns;
using ColumnWeaver.NET.Core.Enums;

namespace ColumnWeaver.Testing.Inspection
{
    /// <summary>
    /// Represents an inspected column value extracted from a generated output record using schema metadata.
    /// </summary>
    public sealed class ColumnInspection
    {
        /// <summary>
        /// Gets the logical name of the column as defined in the schema.
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// Gets the effective display name of the column (alias if set, otherwise name).
        /// </summary>
        public string DisplayName { get; }

        /// <summary>
        /// Gets the ordinal position or order of the column.
        /// </summary>
        public int Order { get; }

        /// <summary>
        /// Gets the extracted string value of the column.
        /// </summary>
        public string Value { get; }

        /// <summary>
        /// Gets the zero-based character index where this column starts in the record.
        /// </summary>
        public int StartIndex { get; }

        /// <summary>
        /// Gets the character length of this column in the record.
        /// </summary>
        public int Length { get; }

        /// <summary>
        /// Gets the schema column definition corresponding to this column.
        /// </summary>
        public ColumnDefinition Definition { get; }

        /// <summary>
        /// Gets a value indicating whether the extracted column value is null or empty.
        /// </summary>
        public bool IsEmpty => string.IsNullOrEmpty(Value);

        /// <summary>
        /// Gets a value indicating whether the extracted column value matches its configured null-handling strategy output.
        /// </summary>
        public bool MatchesNullStrategy
        {
            get
            {
                var nh = Definition.NullHandling;
                if (nh == null) return string.IsNullOrEmpty(Value);

                switch (nh.Strategy)
                {
                    case NullHandlingStrategy.EmptyString:
                        return Value == string.Empty;
                    case NullHandlingStrategy.LiteralNull:
                        return Value == "NULL";
                    case NullHandlingStrategy.UseDefault:
                        return Value == (nh.DefaultValue ?? string.Empty);
                    default:
                        return false;
                }
            }
        }

        /// <summary>
        /// Initializes a new instance of <see cref="ColumnInspection"/>.
        /// </summary>
        public ColumnInspection(
            string name,
            string displayName,
            int order,
            string value,
            int startIndex,
            int length,
            ColumnDefinition definition)
        {
            Name = name ?? string.Empty;
            DisplayName = displayName ?? string.Empty;
            Order = order;
            Value = value ?? string.Empty;
            StartIndex = startIndex;
            Length = length;
            Definition = definition ?? throw new ArgumentNullException(nameof(definition));
        }

        /// <inheritdoc />
        public override string ToString() => $"Column '{DisplayName}' [{StartIndex}..{StartIndex + Length}]: \"{Value}\"";
    }
}
