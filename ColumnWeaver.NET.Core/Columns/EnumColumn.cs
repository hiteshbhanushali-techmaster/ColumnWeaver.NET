using System;
using System.Collections.Generic;

namespace ColumnWeaver.NET.Core.Columns
{
    /// <summary>
    /// A column that resolves and formats a CLR enumeration property.
    /// </summary>
    public sealed class EnumColumn : ColumnDefinition
    {
        /// <summary>
        /// Gets or sets the dot-separated path to the enum property on the source object.
        /// </summary>
        public string PropertyPath { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets how the enum value is rendered into text.
        /// Default is <see cref="EnumFormat.Name"/>.
        /// </summary>
        public EnumFormat Format { get; set; } = EnumFormat.Name;

        private Dictionary<string, string> _valueMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Gets or sets an explicit mapping dictionary between enum member names and output strings.
        /// Used when <see cref="Format"/> is set to <see cref="EnumFormat.CustomMap"/>.
        /// Keys are case-insensitive.
        /// </summary>
        public Dictionary<string, string> ValueMap
        {
            get => _valueMap;
            set => _valueMap = value != null
                ? new Dictionary<string, string>(value, StringComparer.OrdinalIgnoreCase)
                : new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Gets or sets the fallback value emitted if the source value is not defined in the enum
        /// or not found in <see cref="ValueMap"/>.
        /// </summary>
        public string? FallbackValue { get; set; }

        [System.Runtime.Serialization.OnDeserialized]
        private void OnDeserialized(System.Runtime.Serialization.StreamingContext context)
        {
            if (_valueMap != null && _valueMap.Comparer != StringComparer.OrdinalIgnoreCase)
            {
                _valueMap = new Dictionary<string, string>(_valueMap, StringComparer.OrdinalIgnoreCase);
            }
        }

        /// <inheritdoc />
        public override ColumnDefinition Clone()
        {
            var copy = new EnumColumn
            {
                PropertyPath = this.PropertyPath,
                Format = this.Format,
                FallbackValue = this.FallbackValue,
                ValueMap = this.ValueMap != null
                    ? new Dictionary<string, string>(this.ValueMap, StringComparer.OrdinalIgnoreCase)
                    : new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            };
            CopyBasePropertiesTo(copy);
            return copy;
        }
    }
}
