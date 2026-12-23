using System;
using System.Collections.Generic;
using System.Linq;
using ColumnWeaver.NET.Core.Columns;
using ColumnWeaver.NET.Core.ParserConfiguration;

namespace ColumnWeaver.Testing.Inspection
{
    /// <summary>
    /// Represents the schema-driven decomposition of a single formatted record into individual columns.
    /// </summary>
    public sealed class RecordInspection
    {
        private readonly Dictionary<string, ColumnInspection> _columnsByName;

        /// <summary>
        /// Gets the raw output record string that was inspected.
        /// </summary>
        public string RawRecord { get; }

        /// <summary>
        /// Gets the configuration that produced or governs this record.
        /// </summary>
        public ParserConfiguration Configuration { get; }

        /// <summary>
        /// Gets the ordered list of active column values present in the record.
        /// </summary>
        public IReadOnlyList<ColumnInspection> Columns { get; }

        /// <summary>
        /// Gets the column inspection corresponding to the specified column name or alias.
        /// </summary>
        /// <exception cref="KeyNotFoundException">Thrown if no output position exists for the specified column.</exception>
        public ColumnInspection this[string columnName] => Column(columnName);

        /// <summary>
        /// Gets the column inspection at the specified ordinal index in the record.
        /// </summary>
        public ColumnInspection this[int index] => Columns[index];

        /// <summary>
        /// Initializes a new instance of <see cref="RecordInspection"/>.
        /// </summary>
        internal RecordInspection(
            string rawRecord,
            ParserConfiguration configuration,
            IReadOnlyList<ColumnInspection> columns)
        {
            RawRecord = rawRecord ?? string.Empty;
            Configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
            Columns = columns ?? Array.Empty<ColumnInspection>();

            _columnsByName = new Dictionary<string, ColumnInspection>(StringComparer.OrdinalIgnoreCase);
            foreach (var col in Columns)
            {
                if (!string.IsNullOrEmpty(col.Name) && !_columnsByName.ContainsKey(col.Name))
                {
                    _columnsByName[col.Name] = col;
                }
                if (!string.IsNullOrEmpty(col.DisplayName) && !_columnsByName.ContainsKey(col.DisplayName))
                {
                    _columnsByName[col.DisplayName] = col;
                }
            }
        }

        /// <summary>
        /// Gets the inspected column by name or alias.
        /// </summary>
        /// <exception cref="ColumnWeaverAssertionException">Thrown if the column is absent from the record.</exception>
        public ColumnInspection Column(string columnName)
        {
            if (columnName == null) throw new ArgumentNullException(nameof(columnName));

            if (_columnsByName.TryGetValue(columnName, out var col))
            {
                return col;
            }

            throw new ColumnWeaverAssertionException(
                $"Column '{columnName}' is absent from output record \"{RawRecord}\". " +
                $"Present columns are: [{string.Join(", ", Columns.Select(c => c.DisplayName))}].");
        }

        /// <summary>
        /// Returns a value indicating whether an output position exists for the specified column in the record.
        /// </summary>
        public bool HasColumn(string columnName)
        {
            if (string.IsNullOrEmpty(columnName)) return false;
            return _columnsByName.ContainsKey(columnName);
        }

        /// <summary>
        /// Asserts that the specified column is present in the record and its value equals <paramref name="expectedValue"/>.
        /// </summary>
        public RecordInspection AssertColumnEquals(string columnName, string expectedValue)
        {
            if (columnName == null) throw new ArgumentNullException(nameof(columnName));

            if (!_columnsByName.TryGetValue(columnName, out var col))
            {
                throw new ColumnWeaverAssertionException(
                    $"Expected column '{columnName}' to be present with value \"{expectedValue}\", " +
                    $"but the column is absent from the output record \"{RawRecord}\".",
                    expectedValue, null);
            }

            if (!string.Equals(col.Value, expectedValue, StringComparison.Ordinal))
            {
                throw new ColumnWeaverAssertionException(
                    $"Expected column '{columnName}' to equal \"{expectedValue}\", but found \"{col.Value}\" in record \"{RawRecord}\".",
                    expectedValue, col.Value);
            }

            return this;
        }

        /// <summary>
        /// Asserts that the specified column has an output slot in the record and its value is empty.
        /// </summary>
        public RecordInspection AssertColumnEmpty(string columnName)
        {
            if (columnName == null) throw new ArgumentNullException(nameof(columnName));

            if (!_columnsByName.TryGetValue(columnName, out var col))
            {
                throw new ColumnWeaverAssertionException(
                    $"Expected column '{columnName}' to be present and empty, but it is absent from the output record \"{RawRecord}\".");
            }

            if (!col.IsEmpty)
            {
                throw new ColumnWeaverAssertionException(
                    $"Expected column '{columnName}' to be empty, but found \"{col.Value}\" in record \"{RawRecord}\".",
                    string.Empty, col.Value);
            }

            return this;
        }

        /// <summary>
        /// Asserts that no output slot exists for the specified column in the record.
        /// </summary>
        public RecordInspection AssertColumnAbsent(string columnName)
        {
            if (columnName == null) throw new ArgumentNullException(nameof(columnName));

            if (_columnsByName.TryGetValue(columnName, out var col))
            {
                throw new ColumnWeaverAssertionException(
                    $"Expected column '{columnName}' to be absent from the output record, but an output slot was found with value \"{col.Value}\".",
                    null, col.Value);
            }

            return this;
        }

        /// <summary>
        /// Asserts that the schema marks the column as disabled (<see cref="ColumnDefinition.IsEnabled"/> == false),
        /// and verifies that its output position is absent (if PreserveSeparatorForDisabledColumns is false)
        /// or present and empty (if PreserveSeparatorForDisabledColumns is true).
        /// </summary>
        public RecordInspection AssertColumnDisabled(string columnName)
        {
            if (columnName == null) throw new ArgumentNullException(nameof(columnName));

            var def = Configuration.Columns?.FirstOrDefault(c =>
                string.Equals(c.Name, columnName, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(c.DisplayName, columnName, StringComparison.OrdinalIgnoreCase));

            if (def == null)
            {
                throw new ColumnWeaverAssertionException(
                    $"Column '{columnName}' is not defined in configuration '{Configuration.Name}'.");
            }

            if (def.IsEnabled)
            {
                throw new ColumnWeaverAssertionException(
                    $"Expected column '{columnName}' to be disabled in schema '{Configuration.Name}', but IsEnabled was true.");
            }

            if (Configuration.PreserveSeparatorForDisabledColumns)
            {
                if (!_columnsByName.TryGetValue(columnName, out var col))
                {
                    throw new ColumnWeaverAssertionException(
                        $"Column '{columnName}' is disabled with PreserveSeparatorForDisabledColumns=true, " +
                        $"but no preserved empty slot was found in record \"{RawRecord}\".");
                }

                if (!col.IsEmpty)
                {
                    throw new ColumnWeaverAssertionException(
                        $"Column '{columnName}' is disabled with PreserveSeparatorForDisabledColumns=true, " +
                        $"expected empty preserved slot but found \"{col.Value}\".");
                }
            }
            else
            {
                if (_columnsByName.TryGetValue(columnName, out var col))
                {
                    throw new ColumnWeaverAssertionException(
                        $"Column '{columnName}' is disabled with PreserveSeparatorForDisabledColumns=false, " +
                        $"expected column to be absent, but an output slot was found with value \"{col.Value}\".");
                }
            }

            return this;
        }

        /// <summary>
        /// Decomposes a record string into columns using the specified configuration schema.
        /// </summary>
        public static RecordInspection Inspect(ParserConfiguration config, string record)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            if (record == null) throw new ArgumentNullException(nameof(record));

            // 1. Gather all defined columns and sort if configured
            var allCols = new List<ColumnDefinition>();
            if (config.Columns != null)
            {
                foreach (var c in config.Columns)
                {
                    if (c != null) allCols.Add(c);
                }
            }

            if (config.AutoSortByOrder)
            {
                allCols = allCols.OrderBy(c => c.Order).ToList();
            }

            // 2. Determine assembly order based on PreserveSeparatorForDisabledColumns
            var assemblyCols = config.PreserveSeparatorForDisabledColumns
                ? allCols
                : allCols.Where(c => c.IsEnabled).ToList();

            if (assemblyCols.Count == 0)
            {
                return new RecordInspection(record, config, Array.Empty<ColumnInspection>());
            }

            // 3. Detect if pure fixed-width format (GlobalSeparator is empty and all columns have no SeparatorOverride and PaddedWidth > 0)
            bool isFixedWidth = string.IsNullOrEmpty(config.GlobalSeparator) &&
                                assemblyCols.All(c => string.IsNullOrEmpty(c.SeparatorOverride) && (c.Formatting?.PaddedWidth ?? 0) > 0);

            var resultCols = new List<ColumnInspection>(assemblyCols.Count);

            if (isFixedWidth)
            {
                int currentOffset = 0;
                for (int i = 0; i < assemblyCols.Count; i++)
                {
                    var col = assemblyCols[i];
                    int width = col.Formatting?.PaddedWidth ?? 0;

                    if (currentOffset + width > record.Length)
                    {
                        int expectedTotal = assemblyCols.Sum(c => c.Formatting?.PaddedWidth ?? 0);
                        throw new ColumnWeaverAssertionException(
                            $"Record length ({record.Length}) is shorter than expected fixed-width schema '{config.Name}' " +
                            $"(expected {expectedTotal} characters). Column '{col.DisplayName}' at offset {currentOffset} (width {width}) overflows record \"{record}\".");
                    }

                    string slice = record.Substring(currentOffset, width);
                    resultCols.Add(new ColumnInspection(col.Name, col.DisplayName, col.Order, slice, currentOffset, width, col));
                    currentOffset += width;
                }

                if (currentOffset != record.Length)
                {
                    int expectedTotal = assemblyCols.Sum(c => c.Formatting?.PaddedWidth ?? 0);
                    throw new ColumnWeaverAssertionException(
                        $"Record length ({record.Length}) does not match expected fixed-width schema length ({expectedTotal}). " +
                        $"Trailing {record.Length - currentOffset} unexpected character(s): \"{record.Substring(currentOffset)}\".");
                }

                return new RecordInspection(record, config, resultCols);
            }

            // 4. Delimited format parsing
            int scanIndex = 0;
            int lastIndex = assemblyCols.Count - 1;

            for (int i = 0; i < assemblyCols.Count; i++)
            {
                var col = assemblyCols[i];
                if (i < lastIndex)
                {
                    var sep = col.SeparatorOverride ?? config.GlobalSeparator ?? string.Empty;
                    if (string.IsNullOrEmpty(sep))
                    {
                        // No separator between this and next column
                        int width = col.Formatting?.PaddedWidth ?? 0;
                        if (width > 0 && scanIndex + width <= record.Length)
                        {
                            string slice = record.Substring(scanIndex, width);
                            resultCols.Add(new ColumnInspection(col.Name, col.DisplayName, col.Order, slice, scanIndex, width, col));
                            scanIndex += width;
                        }
                        else
                        {
                            throw new ColumnWeaverAssertionException(
                                $"Cannot determine boundary for column '{col.DisplayName}' in schema '{config.Name}': " +
                                "no separator defined and PaddedWidth <= 0.");
                        }
                    }
                    else
                    {
                        int sepPos = record.IndexOf(sep, scanIndex, StringComparison.Ordinal);
                        if (sepPos < 0)
                        {
                            throw new ColumnWeaverAssertionException(
                                $"Cannot inspect record columns for schema '{config.Name}'. " +
                                $"Expected separator \"{sep}\" after column '{col.DisplayName}' (column {i + 1} of {assemblyCols.Count}), " +
                                $"but separator was not found in record \"{record}\".");
                        }

                        int colLen = sepPos - scanIndex;
                        string slice = record.Substring(scanIndex, colLen);
                        resultCols.Add(new ColumnInspection(col.Name, col.DisplayName, col.Order, slice, scanIndex, colLen, col));
                        scanIndex = sepPos + sep.Length;
                    }
                }
                else
                {
                    // Last column takes the remainder
                    int colLen = record.Length - scanIndex;
                    string slice = record.Substring(scanIndex, colLen);

                    // Ambiguous token guard: verify the last column does not contain an unescaped GlobalSeparator
                    var globalSep = config.GlobalSeparator;
                    if (!string.IsNullOrEmpty(globalSep) && slice.Contains(globalSep))
                    {
                        throw new ColumnWeaverAssertionException(
                            $"Cannot inspect record columns for schema '{config.Name}'. " +
                            $"Expected {assemblyCols.Count} columns, but found extra separator token \"{globalSep}\" inside trailing slice \"{slice}\". " +
                            "A column value appears to contain an unescaped separator character.");
                    }

                    resultCols.Add(new ColumnInspection(col.Name, col.DisplayName, col.Order, slice, scanIndex, colLen, col));
                }
            }

            return new RecordInspection(record, config, resultCols);
        }
    }
}
