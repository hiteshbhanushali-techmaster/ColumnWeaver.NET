using System;
using System.Collections.Generic;

namespace ColumnWeaver.Testing.Xunit
{
    /// <summary>
    /// Provides xUnit-specific assertion methods that map ColumnWeaver assertion failures
    /// to <see cref="global::Xunit.Sdk.EqualException"/> and <see cref="global::Xunit.Sdk.XunitException"/>.
    /// </summary>
    public static class ColumnWeaverXunitAssert
    {
        /// <summary>
        /// Asserts that the actual string equals the expected string, throwing an xUnit exception on failure.
        /// </summary>
        public static void OutputEquals(
            string expected,
            string actual,
            ComparisonOptions? options = null,
            string? message = null)
        {
            try
            {
                ColumnWeaverAssert.OutputEquals(expected, actual, options, message);
            }
            catch (ColumnWeaverAssertionException ex)
            {
                if (ex.Expected != null && ex.Actual != null)
                {
                    throw global::Xunit.Sdk.EqualException.ForMismatchedValues(ex.Expected, ex.Actual, ex.Message);
                }
                throw new global::Xunit.Sdk.XunitException(ex.Message);
            }
        }

        /// <summary>
        /// Asserts that the sequence of records contains the expected count, throwing an xUnit exception on failure.
        /// </summary>
        public static void RecordCountEquals(
            int expectedCount,
            IEnumerable<string> records,
            string? message = null)
        {
            try
            {
                ColumnWeaverAssert.RecordCountEquals(expectedCount, records, message);
            }
            catch (ColumnWeaverAssertionException ex)
            {
                throw new global::Xunit.Sdk.XunitException(ex.Message);
            }
        }

        /// <summary>
        /// Asserts that expected and actual record sequences contain equal elements, throwing an xUnit exception on failure.
        /// </summary>
        public static void RecordsEqual(
            IEnumerable<string> expectedRecords,
            IEnumerable<string> actualRecords,
            ComparisonOptions? options = null)
        {
            try
            {
                ColumnWeaverAssert.RecordsEqual(expectedRecords, actualRecords, options);
            }
            catch (ColumnWeaverAssertionException ex)
            {
                throw new global::Xunit.Sdk.XunitException(ex.Message);
            }
        }
    }
}
