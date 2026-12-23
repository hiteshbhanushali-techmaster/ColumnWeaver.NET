using System;
using System.Collections.Generic;
using System.Linq;
using ColumnWeaver.NET;
using ColumnWeaver.NET.Application.Validation;
using ColumnWeaver.NET.Core.ParserConfiguration;
using ColumnWeaver.Testing.Inspection;

namespace ColumnWeaver.Testing.Fluent
{
    /// <summary>
    /// Provides fluent extension methods for asserting ColumnWeaver clients, configurations, and validation results.
    /// </summary>
    public static class ColumnWeaverFluentExtensions
    {
        /// <summary>
        /// Parses the source object, asserts that the generated output equals the expected string,
        /// and returns a <see cref="RecordInspection"/> for optional column-level assertions.
        /// </summary>
        public static RecordInspection AssertOutput(
            this ColumnWeaverClient client,
            object source,
            string expected,
            ComparisonOptions? options = null)
        {
            if (client == null) throw new ArgumentNullException(nameof(client));

            var actual = client.Parse(source);
            ColumnWeaverAssert.OutputEquals(expected, actual, options);
            return ColumnWeaverAssert.InspectRecord(client, actual);
        }

        /// <summary>
        /// Executes collection flattening on the source object and returns a <see cref="FlattenedResultAssertion"/>
        /// for asserting row counts, child values, and parent invariance.
        /// </summary>
        public static FlattenedResultAssertion AssertFlattened(
            this ColumnWeaverClient client,
            object? source)
        {
            if (client == null) throw new ArgumentNullException(nameof(client));

            var rows = client.ParseFlattened(source).ToList();
            return new FlattenedResultAssertion(client, rows);
        }

        /// <summary>
        /// Validates the parser configuration and returns a <see cref="ValidationResultAssertion"/>
        /// for asserting diagnostic validity, errors, and warnings.
        /// </summary>
        public static ValidationResultAssertion AssertValidation(
            this ParserConfiguration configuration,
            Type? defaultSourceType = null)
        {
            if (configuration == null) throw new ArgumentNullException(nameof(configuration));

            var result = ColumnWeaver.NET.Application.Validation.ConfigurationValidator.Validate(configuration, defaultSourceType);
            return new ValidationResultAssertion(result);
        }

        /// <summary>
        /// Wraps an existing <see cref="ValidationResult"/> in a <see cref="ValidationResultAssertion"/>.
        /// </summary>
        public static ValidationResultAssertion AssertValidation(
            this ValidationResult result)
        {
            if (result == null) throw new ArgumentNullException(nameof(result));
            return new ValidationResultAssertion(result);
        }
    }

    /// <summary>
    /// Provides fluent assertion methods over the materialised rows of a collection expansion operation.
    /// </summary>
    public sealed class FlattenedResultAssertion
    {
        /// <summary>
        /// Gets the materialised list of generated rows.
        /// </summary>
        public IReadOnlyList<string> Rows { get; }

        /// <summary>
        /// Gets the client instance that produced the rows.
        /// </summary>
        public ColumnWeaverClient Client { get; }

        /// <summary>
        /// Initializes a new instance of <see cref="FlattenedResultAssertion"/>.
        /// </summary>
        public FlattenedResultAssertion(ColumnWeaverClient client, IReadOnlyList<string> rows)
        {
            Client = client ?? throw new ArgumentNullException(nameof(client));
            Rows = rows ?? Array.Empty<string>();
        }

        /// <summary>
        /// Asserts that the number of generated rows equals <paramref name="expectedCount"/>.
        /// </summary>
        public FlattenedResultAssertion HasCount(int expectedCount)
        {
            if (Rows.Count != expectedCount)
            {
                throw new ColumnWeaverAssertionException(
                    $"Expected collection expansion to produce {expectedCount} row(s), but found {Rows.Count}.");
            }
            return this;
        }

        /// <summary>
        /// Asserts that collection expansion produced zero rows.
        /// </summary>
        public FlattenedResultAssertion EmitsZeroRows()
        {
            return HasCount(0);
        }

        /// <summary>
        /// Asserts that collection expansion produced exactly one row.
        /// </summary>
        public FlattenedResultAssertion EmitsSingleRow()
        {
            return HasCount(1);
        }

        /// <summary>
        /// Asserts that the generated rows match the expected records sequence.
        /// </summary>
        public FlattenedResultAssertion RecordsEqual(
            IEnumerable<string> expectedRecords,
            ComparisonOptions? options = null)
        {
            ColumnWeaverAssert.RecordsEqual(expectedRecords, Rows, options);
            return this;
        }

        /// <summary>
        /// Asserts that every generated row contains the invariant value for the specified column.
        /// </summary>
        public FlattenedResultAssertion ColumnInvariant(string columnName, string expectedValue)
        {
            if (columnName == null) throw new ArgumentNullException(nameof(columnName));

            if (Rows.Count == 0)
            {
                throw new ColumnWeaverAssertionException(
                    $"ColumnInvariant assertion failed: collection expansion produced zero rows.");
            }

            for (int i = 0; i < Rows.Count; i++)
            {
                var insp = RecordInspection.Inspect(Client.Configuration, Rows[i]);
                insp.AssertColumnEquals(columnName, expectedValue);
            }

            return this;
        }

        /// <summary>
        /// Inspects the row at the specified zero-based index using a schema-aware assertion callback.
        /// </summary>
        public FlattenedResultAssertion InspectRow(int rowIndex, Action<RecordInspection> rowAssert)
        {
            if (rowAssert == null) throw new ArgumentNullException(nameof(rowAssert));

            if (rowIndex < 0 || rowIndex >= Rows.Count)
            {
                throw new ColumnWeaverAssertionException(
                    $"Cannot inspect row [{rowIndex}]: total rows generated is {Rows.Count}.");
            }

            var insp = RecordInspection.Inspect(Client.Configuration, Rows[rowIndex]);
            rowAssert(insp);
            return this;
        }
    }

    /// <summary>
    /// Provides fluent assertion methods over a <see cref="ValidationResult"/>.
    /// </summary>
    public sealed class ValidationResultAssertion
    {
        /// <summary>
        /// Gets the underlying validation result.
        /// </summary>
        public ValidationResult Result { get; }

        /// <summary>
        /// Initializes a new instance of <see cref="ValidationResultAssertion"/>.
        /// </summary>
        public ValidationResultAssertion(ValidationResult result)
        {
            Result = result ?? throw new ArgumentNullException(nameof(result));
        }

        /// <summary>
        /// Asserts that validation succeeded with zero errors.
        /// </summary>
        public ValidationResultAssertion IsValid()
        {
            ColumnWeaverAssert.IsValid(Result);
            return this;
        }

        /// <summary>
        /// Asserts that validation failed with one or more errors.
        /// </summary>
        public ValidationResultAssertion IsNotValid()
        {
            ColumnWeaverAssert.IsNotValid(Result);
            return this;
        }

        /// <summary>
        /// Asserts that an error with the specified diagnostic code is present.
        /// </summary>
        public ValidationResultAssertion HasError(string expectedCode, string? columnName = null)
        {
            ColumnWeaverAssert.HasError(Result, expectedCode, columnName);
            return this;
        }

        /// <summary>
        /// Asserts that a warning with the specified diagnostic code is present.
        /// </summary>
        public ValidationResultAssertion HasWarning(string expectedCode, string? columnName = null)
        {
            ColumnWeaverAssert.HasWarning(Result, expectedCode, columnName);
            return this;
        }
    }
}
