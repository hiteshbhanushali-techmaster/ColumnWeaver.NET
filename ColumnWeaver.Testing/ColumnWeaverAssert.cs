using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using ColumnWeaver.NET;
using ColumnWeaver.NET.Application.Exceptions;
using ColumnWeaver.NET.Application.Validation;
using ColumnWeaver.NET.Core.ParserConfiguration;
using ColumnWeaver.Testing.Inspection;

namespace ColumnWeaver.Testing
{
    /// <summary>
    /// Provides static assertion methods for testing ColumnWeaver output formatting,
    /// record collections, schema inspection, collection flattening, and validation diagnostics.
    /// </summary>
    public static class ColumnWeaverAssert
    {
        // ══════════════════════════════════════════════════════════════════════
        // 1. Output & Record Assertions
        // ══════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Asserts that the actual string equals the expected string using the specified comparison options.
        /// </summary>
        /// <exception cref="ColumnWeaverAssertionException">Thrown if strings differ.</exception>
        public static void OutputEquals(
            string expected,
            string actual,
            ComparisonOptions? options = null,
            string? message = null)
        {
            if (expected == null && actual == null) return;

            var opts = options ?? new ComparisonOptions();
            if (expected == null || actual == null)
            {
                throw new ColumnWeaverAssertionException(
                    FormatMessage(message, $"Expected {(expected == null ? "null" : $"\"{expected}\"")}, but received {(actual == null ? "null" : $"\"{actual}\"")}."),
                    expected, actual);
            }

            if (opts.LineEndings == LineEndingComparison.Strict &&
                HasLineEndingMismatch(expected, actual, out var expEnding, out var actEnding, out var mismatchIdx))
            {
                throw new ColumnWeaverAssertionException(
                    FormatMessage(message,
                        $"Line ending mismatch detected at character index {mismatchIdx}.\n" +
                        $"Expected line ending: [{expEnding}], but actual was: [{actEnding}].\n" +
                        "Use LineEndingComparison.Normalize in ComparisonOptions if cross-platform line ending differences are permitted."),
                    expected, actual);
            }

            string compExpected = NormalizeForComparison(expected, opts);
            string compActual = NormalizeForComparison(actual, opts);

            if (!string.Equals(compExpected, compActual, opts.TextComparison))
            {
                string diff = BuildDiffSnippet(expected, actual, compExpected, compActual, opts, message);
                throw new ColumnWeaverAssertionException(diff, expected, actual);
            }
        }

        /// <summary>
        /// Asserts that the sequence of records has the expected count in a single-pass enumeration.
        /// </summary>
        public static void RecordCountEquals(
            int expectedCount,
            IEnumerable<string> records,
            string? message = null)
        {
            if (records == null) throw new ArgumentNullException(nameof(records));

            int actualCount;
            if (records is ICollection<string> col)
            {
                actualCount = col.Count;
            }
            else if (records is IReadOnlyCollection<string> roCol)
            {
                actualCount = roCol.Count;
            }
            else
            {
                actualCount = 0;
                foreach (var _ in records)
                {
                    actualCount++;
                }
            }

            if (actualCount != expectedCount)
            {
                throw new ColumnWeaverAssertionException(
                    FormatMessage(message, $"Expected {expectedCount} record(s), but found {actualCount}."));
            }
        }

        /// <summary>
        /// Asserts that expected and actual record sequences contain equal elements in order.
        /// Evaluates in a strict paired single-pass manner without materializing the sequences or calling Count().
        /// </summary>
        public static void RecordsEqual(
            IEnumerable<string> expectedRecords,
            IEnumerable<string> actualRecords,
            ComparisonOptions? options = null)
        {
            if (expectedRecords == null) throw new ArgumentNullException(nameof(expectedRecords));
            if (actualRecords == null) throw new ArgumentNullException(nameof(actualRecords));

            var opts = options ?? ComparisonOptions.Exact;

            using (var expEnum = expectedRecords.GetEnumerator())
            using (var actEnum = actualRecords.GetEnumerator())
            {
                int recordIndex = 0;
                while (true)
                {
                    bool expMoved = expEnum.MoveNext();
                    bool actMoved = actEnum.MoveNext();

                    if (!expMoved && !actMoved)
                    {
                        break;
                    }

                    if (!expMoved && actMoved)
                    {
                        throw new ColumnWeaverAssertionException(
                            $"Record count mismatch: expected sequence ended at record {recordIndex}, " +
                            $"but actual sequence contains additional record(s): \"{actEnum.Current}\".");
                    }

                    if (expMoved && !actMoved)
                    {
                        throw new ColumnWeaverAssertionException(
                            $"Record count mismatch: actual sequence ended at record {recordIndex}, " +
                            $"but expected sequence contains additional record(s): \"{expEnum.Current}\".");
                    }

                    string exp = expEnum.Current;
                    string act = actEnum.Current;

                    string compExp = NormalizeForComparison(exp, opts);
                    string compAct = NormalizeForComparison(act, opts);

                    if (!string.Equals(compExp, compAct, opts.TextComparison))
                    {
                        string diff = BuildDiffSnippet(exp, act, compExp, compAct, opts, $"Mismatch at record [{recordIndex}]:");
                        throw new ColumnWeaverAssertionException(diff, exp, act);
                    }

                    recordIndex++;
                }
            }
        }

        // ══════════════════════════════════════════════════════════════════════
        // 2. Schema-Aware Column Inspection
        // ══════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Decomposes a record string into columns using the specified configuration.
        /// </summary>
        public static RecordInspection InspectRecord(
            ParserConfiguration configuration,
            string record)
        {
            return RecordInspection.Inspect(configuration, record);
        }

        /// <summary>
        /// Decomposes a record string into columns using the client's configuration.
        /// </summary>
        public static RecordInspection InspectRecord(
            ColumnWeaverClient client,
            string record)
        {
            if (client == null) throw new ArgumentNullException(nameof(client));
            return RecordInspection.Inspect(client.Configuration, record);
        }

        /// <summary>
        /// Asserts that the specified column is present in the record and equals the expected value.
        /// </summary>
        public static void ColumnEquals(
            string expectedValue,
            string record,
            ParserConfiguration configuration,
            string columnName,
            ComparisonOptions? options = null)
        {
            var inspection = InspectRecord(configuration, record);
            inspection.AssertColumnEquals(columnName, expectedValue);
        }

        /// <summary>
        /// Asserts that the specified column is present in the record and its value is empty.
        /// </summary>
        public static void ColumnEmpty(
            string record,
            ParserConfiguration configuration,
            string columnName)
        {
            var inspection = InspectRecord(configuration, record);
            inspection.AssertColumnEmpty(columnName);
        }

        /// <summary>
        /// Asserts that no output slot exists for the specified column in the record.
        /// </summary>
        public static void ColumnAbsent(
            string record,
            ParserConfiguration configuration,
            string columnName)
        {
            var inspection = InspectRecord(configuration, record);
            inspection.AssertColumnAbsent(columnName);
        }

        /// <summary>
        /// Asserts that the schema marks the column as disabled (<see cref="ColumnWeaver.NET.Core.Columns.ColumnDefinition.IsEnabled"/> == false),
        /// and verifies that its output position matches PreserveSeparatorForDisabledColumns.
        /// </summary>
        public static void ColumnDisabled(
            string record,
            ParserConfiguration configuration,
            string columnName)
        {
            var inspection = InspectRecord(configuration, record);
            inspection.AssertColumnDisabled(columnName);
        }

        // ══════════════════════════════════════════════════════════════════════
        // 3. Collection Expansion Assertions
        // ══════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Asserts that expanding the collection on the source object produces the expected record count.
        /// </summary>
        public static void FlattenedRecordCountEquals(
            int expectedCount,
            ColumnWeaverClient client,
            object? source)
        {
            if (client == null) throw new ArgumentNullException(nameof(client));
            var rows = client.ParseFlattened(source);
            RecordCountEquals(expectedCount, rows);
        }

        /// <summary>
        /// Asserts that expanding the collection produces rows matching the expected sequence.
        /// </summary>
        public static void FlattenedRecordsEqual(
            IEnumerable<string> expectedRecords,
            ColumnWeaverClient client,
            object? source,
            ComparisonOptions? options = null)
        {
            if (client == null) throw new ArgumentNullException(nameof(client));
            var rows = client.ParseFlattened(source);
            RecordsEqual(expectedRecords, rows, options);
        }

        /// <summary>
        /// Asserts that all rows produced by collection expansion share an invariant value for the specified column.
        /// </summary>
        public static void ColumnInvariant(
            ColumnWeaverClient client,
            object? source,
            string columnName,
            string expectedValue)
        {
            if (client == null) throw new ArgumentNullException(nameof(client));
            var rows = client.ParseFlattened(source);

            int count = 0;
            foreach (var row in rows)
            {
                count++;
                var insp = InspectRecord(client.Configuration, row);
                insp.AssertColumnEquals(columnName, expectedValue);
            }

            if (count == 0)
            {
                throw new ColumnWeaverAssertionException(
                    $"ColumnInvariant assertion failed: ParseFlattened produced zero rows for source object.");
            }
        }

        // ══════════════════════════════════════════════════════════════════════
        // 4. Validation & Diagnostic Assertions
        // ══════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Asserts that the validation result succeeded with zero errors.
        /// </summary>
        public static void IsValid(ValidationResult result, string? message = null)
        {
            if (result == null) throw new ArgumentNullException(nameof(result));

            if (!result.IsValid)
            {
                var sb = new StringBuilder();
                sb.AppendLine(FormatMessage(message, $"Expected configuration to be valid, but found {result.Errors.Count} error(s):"));
                for (int i = 0; i < result.Errors.Count; i++)
                {
                    sb.AppendLine($"  [{i + 1}] {result.Errors[i]}");
                }
                throw new ColumnWeaverAssertionException(sb.ToString().TrimEnd());
            }
        }

        /// <summary>
        /// Asserts that validating the parser configuration succeeds with zero errors.
        /// </summary>
        public static void IsValid(ParserConfiguration configuration, Type? defaultSourceType = null)
        {
            if (configuration == null) throw new ArgumentNullException(nameof(configuration));
            var res = ColumnWeaver.NET.Application.Validation.ConfigurationValidator.Validate(configuration, defaultSourceType);
            IsValid(res);
        }

        /// <summary>
        /// Asserts that the validation result failed with one or more errors.
        /// </summary>
        public static void IsNotValid(ValidationResult result, string? message = null)
        {
            if (result == null) throw new ArgumentNullException(nameof(result));

            if (result.IsValid)
            {
                throw new ColumnWeaverAssertionException(
                    FormatMessage(message, "Expected configuration validation to fail, but IsValid was true with zero errors."));
            }
        }

        /// <summary>
        /// Asserts that the validation result contains an error with the specified diagnostic code.
        /// </summary>
        public static void HasError(ValidationResult result, string expectedCode, string? columnName = null)
        {
            if (result == null) throw new ArgumentNullException(nameof(result));
            if (expectedCode == null) throw new ArgumentNullException(nameof(expectedCode));

            var match = result.Errors.FirstOrDefault(e =>
                string.Equals(e.Code, expectedCode, StringComparison.OrdinalIgnoreCase) &&
                (columnName == null || string.Equals(e.ColumnName, columnName, StringComparison.OrdinalIgnoreCase)));

            if (match == null)
            {
                string available = result.Errors.Count > 0
                    ? string.Join(", ", result.Errors.Select(e => $"[{e.Code}] in '{e.ColumnName}'"))
                    : "(no errors)";

                throw new ColumnWeaverAssertionException(
                    $"Expected validation error with code '{expectedCode}'" +
                    (columnName != null ? $" on column '{columnName}'" : string.Empty) +
                    $", but found: {available}.");
            }
        }

        /// <summary>
        /// Asserts that the validation result contains a warning with the specified diagnostic code.
        /// </summary>
        public static void HasWarning(ValidationResult result, string expectedCode, string? columnName = null)
        {
            if (result == null) throw new ArgumentNullException(nameof(result));
            if (expectedCode == null) throw new ArgumentNullException(nameof(expectedCode));

            var match = result.Warnings.FirstOrDefault(e =>
                string.Equals(e.Code, expectedCode, StringComparison.OrdinalIgnoreCase) &&
                (columnName == null || string.Equals(e.ColumnName, columnName, StringComparison.OrdinalIgnoreCase)));

            if (match == null)
            {
                string available = result.Warnings.Count > 0
                    ? string.Join(", ", result.Warnings.Select(e => $"[{e.Code}] in '{e.ColumnName}'"))
                    : "(no warnings)";

                throw new ColumnWeaverAssertionException(
                    $"Expected validation warning with code '{expectedCode}'" +
                    (columnName != null ? $" on column '{columnName}'" : string.Empty) +
                    $", but found: {available}.");
            }
        }

        // ══════════════════════════════════════════════════════════════════════
        // 5. Structured Exception Assertions (Returns Original Exception)
        // ══════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Asserts that <paramref name="action"/> throws an <see cref="AggregateValidationException"/>,
        /// optionally asserting that a specific error code is present, and returns the original exception instance.
        /// </summary>
        public static AggregateValidationException ThrowsValidationException(
            Action action,
            string? expectedCode = null)
        {
            if (action == null) throw new ArgumentNullException(nameof(action));

            try
            {
                action();
            }
            catch (AggregateValidationException ex)
            {
                if (!string.IsNullOrEmpty(expectedCode))
                {
                    bool hasCode = ex.Errors.Any(e => string.Equals(e.Code, expectedCode, StringComparison.OrdinalIgnoreCase));
                    if (!hasCode)
                    {
                        string found = string.Join(", ", ex.Errors.Select(e => e.Code));
                        throw new ColumnWeaverAssertionException(
                            $"Expected AggregateValidationException containing code '{expectedCode}', but found [{found}].");
                    }
                }
                return ex;
            }
            catch (Exception ex)
            {
                throw new ColumnWeaverAssertionException(
                    $"Expected AggregateValidationException, but caught {ex.GetType().Name}: {ex.Message}", ex);
            }

            throw new ColumnWeaverAssertionException("Expected AggregateValidationException, but no exception was thrown.");
        }

        /// <summary>
        /// Asserts that <paramref name="action"/> throws a <see cref="CircularDependencyException"/>,
        /// optionally asserting the exact cycle path, and returns the original exception instance.
        /// </summary>
        public static CircularDependencyException ThrowsCircularDependency(
            Action action,
            params string[] expectedCyclePath)
        {
            if (action == null) throw new ArgumentNullException(nameof(action));

            try
            {
                action();
            }
            catch (CircularDependencyException ex)
            {
                if (expectedCyclePath != null && expectedCyclePath.Length > 0)
                {
                    if (!ex.CyclePath.SequenceEqual(expectedCyclePath, StringComparer.OrdinalIgnoreCase))
                    {
                        throw new ColumnWeaverAssertionException(
                            $"Expected circular cycle path [{string.Join(" -> ", expectedCyclePath)}], " +
                            $"but found [{string.Join(" -> ", ex.CyclePath)}].");
                    }
                }
                return ex;
            }
            catch (Exception ex)
            {
                throw new ColumnWeaverAssertionException(
                    $"Expected CircularDependencyException, but caught {ex.GetType().Name}: {ex.Message}", ex);
            }

            throw new ColumnWeaverAssertionException("Expected CircularDependencyException, but no exception was thrown.");
        }

        /// <summary>
        /// Asserts that <paramref name="action"/> throws a <see cref="ColumnEvaluationException"/>,
        /// optionally asserting the failing column name, and returns the original exception instance.
        /// </summary>
        public static ColumnEvaluationException ThrowsColumnEvaluation(
            Action action,
            string? expectedColumnName = null)
        {
            if (action == null) throw new ArgumentNullException(nameof(action));

            try
            {
                action();
            }
            catch (ColumnEvaluationException ex)
            {
                if (!string.IsNullOrEmpty(expectedColumnName))
                {
                    if (!string.Equals(ex.ColumnName, expectedColumnName, StringComparison.OrdinalIgnoreCase))
                    {
                        throw new ColumnWeaverAssertionException(
                            $"Expected ColumnEvaluationException for column '{expectedColumnName}', but caught exception for column '{ex.ColumnName}'.");
                    }
                }
                return ex;
            }
            catch (Exception ex)
            {
                throw new ColumnWeaverAssertionException(
                    $"Expected ColumnEvaluationException, but caught {ex.GetType().Name}: {ex.Message}", ex);
            }

            throw new ColumnWeaverAssertionException("Expected ColumnEvaluationException, but no exception was thrown.");
        }

        /// <summary>
        /// Asserts that <paramref name="action"/> throws an exception of type <typeparamref name="TException"/>,
        /// and returns the original exception instance.
        /// </summary>
        public static TException Throws<TException>(Action action) where TException : Exception
        {
            if (action == null) throw new ArgumentNullException(nameof(action));

            try
            {
                action();
            }
            catch (TException ex)
            {
                return ex;
            }
            catch (Exception ex)
            {
                throw new ColumnWeaverAssertionException(
                    $"Expected exception of type {typeof(TException).Name}, but caught {ex.GetType().Name}: {ex.Message}", ex);
            }

            throw new ColumnWeaverAssertionException($"Expected exception of type {typeof(TException).Name}, but no exception was thrown.");
        }

        // ══════════════════════════════════════════════════════════════════════
        // Internal Diff & String Normalization Helpers
        // ══════════════════════════════════════════════════════════════════════

        private static string FormatMessage(string? userMessage, string detail)
        {
            return string.IsNullOrEmpty(userMessage) ? detail : $"{userMessage}\n{detail}";
        }

        private static string NormalizeForComparison(string input, ComparisonOptions options)
        {
            if (string.IsNullOrEmpty(input)) return string.Empty;

            string text = input;
            if (options.LineEndings == LineEndingComparison.Normalize)
            {
                text = text.Replace("\r\n", "\n").Replace("\r", "\n");
            }

            if (options.Whitespace == WhitespaceComparison.IgnoreTrailing)
            {
                var lines = text.Split('\n');
                for (int i = 0; i < lines.Length; i++)
                {
                    lines[i] = lines[i].TrimEnd();
                }
                text = string.Join("\n", lines);
            }

            return text;
        }

        private static bool HasLineEndingMismatch(
            string a,
            string b,
            out string aEnding,
            out string bEnding,
            out int mismatchIndex)
        {
            aEnding = string.Empty;
            bEnding = string.Empty;
            mismatchIndex = -1;

            int len = Math.Min(a.Length, b.Length);
            for (int i = 0; i < len; i++)
            {
                char ca = a[i];
                char cb = b[i];

                if (ca != cb)
                {
                    if (ca == '\r' || ca == '\n' || cb == '\r' || cb == '\n')
                    {
                        mismatchIndex = i;
                        aEnding = ca == '\r' && i + 1 < a.Length && a[i + 1] == '\n' ? "CRLF (\\r\\n)" : (ca == '\r' ? "CR (\\r)" : (ca == '\n' ? "LF (\\n)" : $"'{ca}'"));
                        bEnding = cb == '\r' && i + 1 < b.Length && b[i + 1] == '\n' ? "CRLF (\\r\\n)" : (cb == '\r' ? "CR (\\r)" : (cb == '\n' ? "LF (\\n)" : $"'{cb}'"));
                        return true;
                    }
                    return false;
                }
            }

            return false;
        }

        private static string BuildDiffSnippet(
            string origExpected,
            string origActual,
            string compExpected,
            string compActual,
            ComparisonOptions options,
            string? header)
        {
            int mismatchIdx = 0;
            int minLen = Math.Min(compExpected.Length, compActual.Length);

            while (mismatchIdx < minLen && compExpected[mismatchIdx] == compActual[mismatchIdx])
            {
                mismatchIdx++;
            }

            // Calculate line and column
            int line = 1;
            int col = 1;
            for (int i = 0; i < mismatchIdx; i++)
            {
                if (compExpected[i] == '\n')
                {
                    line++;
                    col = 1;
                }
                else
                {
                    col++;
                }
            }

            var sb = new StringBuilder();
            if (!string.IsNullOrEmpty(header))
            {
                sb.AppendLine(header);
            }

            sb.AppendLine($"ColumnWeaver assertion failed: Output mismatch at character index {mismatchIdx} (Line {line}, Col {col}).");

            int maxSnippet = options.MaxDiffSnippetLength;
            int halfSnippet = maxSnippet / 2;
            int start = Math.Max(0, mismatchIdx - halfSnippet);

            string expSnippet = compExpected.Substring(start, Math.Min(maxSnippet, compExpected.Length - start));
            string actSnippet = compActual.Substring(start, Math.Min(maxSnippet, compActual.Length - start));

            string expPrefix = start > 0 ? "..." : "\"";
            string actPrefix = start > 0 ? "..." : "\"";
            string expSuffix = start + expSnippet.Length < compExpected.Length ? "..." : "\"";
            string actSuffix = start + actSnippet.Length < compActual.Length ? "..." : "\"";

            sb.AppendLine();
            sb.AppendLine($"Expected: {expPrefix}{expSnippet}{expSuffix}");
            sb.AppendLine($"Actual:   {actPrefix}{actSnippet}{actSuffix}");

            // Pointer line
            int pointerPos = (mismatchIdx - start) + expPrefix.Length;
            sb.AppendLine(new string(' ', Math.Max(0, pointerPos)) + "^");

            char expChar = mismatchIdx < compExpected.Length ? compExpected[mismatchIdx] : '\0';
            char actChar = mismatchIdx < compActual.Length ? compActual[mismatchIdx] : '\0';

            sb.AppendLine();
            sb.AppendLine("Difference details:");
            sb.AppendLine($"  Expected character: {(mismatchIdx < compExpected.Length ? $"'{expChar}' (ASCII {(int)expChar}, 0x{(int)expChar:X2})" : "<End of string>")}");
            sb.AppendLine($"  Actual character:   {(mismatchIdx < compActual.Length ? $"'{actChar}' (ASCII {(int)actChar}, 0x{(int)actChar:X2})" : "<End of string>")}");

            return sb.ToString().TrimEnd();
        }
    }
}
