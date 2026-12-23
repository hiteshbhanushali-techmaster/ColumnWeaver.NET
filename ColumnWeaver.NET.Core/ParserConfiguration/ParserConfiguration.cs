using System;
using System.Collections.Generic;
using ColumnWeaver.NET.Core.Columns;

namespace ColumnWeaver.NET.Core.ParserConfiguration
{
    /// <summary>
    /// Root configuration object for a single parser pipeline.
    /// Holds the ordered set of column definitions and global output settings.
    /// </summary>
    /// <remarks>
    /// A <see cref="ParserConfiguration"/> instance is passed to an
    /// <see cref="Interfaces.IColumnEvaluator"/> implementation to drive the
    /// serialisation of a source object into a final string.
    /// </remarks>
    public sealed class ParserConfiguration
    {
        private int _schemaVersion = 2;

        /// <summary>
        /// Gets or sets the explicit schema version of this configuration.
        /// Defaults to 2 for newly constructed V3.0 configurations.
        /// Legacy unversioned configurations deserialize with version 1 via deserialization callbacks.
        /// </summary>
        public int SchemaVersion
        {
            get => _schemaVersion;
            set => _schemaVersion = value;
        }

        [System.Runtime.Serialization.OnDeserializing]
        private void OnDeserializing(System.Runtime.Serialization.StreamingContext context)
        {
            _schemaVersion = 1;
        }

        /// <summary>
        /// Gets or sets the unique name identifying this configuration,
        /// used for logging and diagnostic purposes.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the ordered list of column definitions that form the
        /// evaluation pipeline. Columns with <see cref="ColumnDefinition.IsEnabled"/>
        /// set to false are skipped at runtime.
        /// </summary>
        public IList<ColumnDefinition> Columns { get; set; } = new List<ColumnDefinition>();

        /// <summary>
        /// Gets or sets the default separator string inserted between column outputs.
        /// Individual columns may override this via
        /// <see cref="ColumnDefinition.SeparatorOverride"/>.
        /// Default is an empty string (no separator).
        /// </summary>
        public string GlobalSeparator { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether columns are sorted by
        /// <see cref="ColumnDefinition.Order"/> before evaluation.
        /// When false, columns are evaluated in list-insertion order.
        /// Default is true.
        /// </summary>
        public bool AutoSortByOrder { get; set; } = true;

        /// <summary>
        /// Gets or sets a value indicating whether disabled columns should still
        /// consume their separator slot, preserving positional output structure.
        /// Default is false (gaps are collapsed).
        /// </summary>
        public bool PreserveSeparatorForDisabledColumns { get; set; } = false;

        private Dictionary<string, object?> _variables = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Gets or sets a collection of read-only variables available during execution.
        /// Keys are case-insensitive.
        /// </summary>
        public Dictionary<string, object?> Variables
        {
            get => _variables;
            set => _variables = value != null
                ? new Dictionary<string, object?>(value, StringComparer.OrdinalIgnoreCase)
                : new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Gets or sets the collection expansion configuration for 1:N row transformations.
        /// When null, the parser operates in standard 1:1 single-record mode.
        /// </summary>
        public CollectionExpansionConfig? CollectionExpansion { get; set; }

        private Dictionary<string, Dictionary<string, string>> _lookupDictionaries =
            new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Gets or sets named in-memory lookup dictionaries used by <see cref="Columns.LookupColumn"/>.
        /// Keys are case-insensitive dictionary identifiers, and all inner dictionaries enforce case-insensitive key lookups.
        /// </summary>
        public Dictionary<string, Dictionary<string, string>> LookupDictionaries
        {
            get => _lookupDictionaries;
            set => _lookupDictionaries = NormalizeLookupDictionaries(value);
        }

        [System.Runtime.Serialization.OnDeserialized]
        private void OnDeserialized(System.Runtime.Serialization.StreamingContext context)
        {
            _lookupDictionaries = NormalizeLookupDictionaries(_lookupDictionaries);
        }

        /// <summary>
        /// Normalizes lookup dictionaries ensuring both outer dictionary and all inner dictionaries
        /// enforce <see cref="StringComparer.OrdinalIgnoreCase"/>.
        /// </summary>
        public static Dictionary<string, Dictionary<string, string>> NormalizeLookupDictionaries(
            Dictionary<string, Dictionary<string, string>>? source)
        {
            if (source == null)
            {
                return new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
            }

            var normalized = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
            foreach (var kvp in source)
            {
                if (kvp.Key == null) continue;
                normalized[kvp.Key] = kvp.Value != null
                    ? new Dictionary<string, string>(kvp.Value, StringComparer.OrdinalIgnoreCase)
                    : new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            }
            return normalized;
        }

        /// <summary>
        /// Creates an independent deep snapshot of this configuration.
        /// </summary>
        public ParserConfiguration Snapshot() => Clone();

        /// <summary>
        /// Creates an independent deep copy of this configuration.
        /// </summary>
        public ParserConfiguration Clone()
        {
            var copy = new ParserConfiguration
            {
                SchemaVersion = this.SchemaVersion,
                Name = this.Name,
                GlobalSeparator = this.GlobalSeparator,
                AutoSortByOrder = this.AutoSortByOrder,
                PreserveSeparatorForDisabledColumns = this.PreserveSeparatorForDisabledColumns,
                CollectionExpansion = this.CollectionExpansion?.Clone(),
                Variables = this.Variables != null
                    ? new Dictionary<string, object?>(this.Variables, StringComparer.OrdinalIgnoreCase)
                    : new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase),
                LookupDictionaries = NormalizeLookupDictionaries(this.LookupDictionaries)
            };

            if (this.Columns != null)
            {
                foreach (var col in this.Columns)
                {
                    copy.Columns.Add(col?.Clone()!);
                }
            }

            return copy;
        }
    }
}
