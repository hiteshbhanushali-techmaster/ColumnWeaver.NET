using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ColumnWeaver.NET;
using ColumnWeaver.NET.Application.Exceptions;
using ColumnWeaver.NET.Core.Columns;
using ColumnWeaver.NET.Core.Enums;
using ColumnWeaver.NET.Core.ParserConfiguration;
using ColumnWeaver.Testing;
using ColumnWeaver.Testing.Fluent;
using ColumnWeaver.Testing.Inspection;
using ColumnWeaver.Testing.Xunit;
using Xunit;

namespace ColumnWeaver.NET.Tests
{
    public class Phase53TestingAssertionsTests
    {
        // ══════════════════════════════════════════════════════════════════════
        // Category 1: Single-Pass Lazy Enumeration Safety & Disposal
        // ══════════════════════════════════════════════════════════════════════

        private class SingleUseEnumerable<T> : IEnumerable<T>
        {
            private readonly IEnumerable<T> _source;
            private int _enumerationCount;
            public bool WasDisposed { get; private set; }

            public SingleUseEnumerable(IEnumerable<T> source)
            {
                _source = source;
            }

            public IEnumerator<T> GetEnumerator()
            {
                if (_enumerationCount > 0)
                {
                    throw new InvalidOperationException("SingleUseEnumerable was enumerated more than once!");
                }
                _enumerationCount++;
                return new DisposingEnumerator(this, _source.GetEnumerator());
            }

            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

            private class DisposingEnumerator : IEnumerator<T>
            {
                private readonly SingleUseEnumerable<T> _parent;
                private readonly IEnumerator<T> _inner;

                public DisposingEnumerator(SingleUseEnumerable<T> parent, IEnumerator<T> inner)
                {
                    _parent = parent;
                    _inner = inner;
                }

                public T Current => _inner.Current;
                object? IEnumerator.Current => _inner.Current;

                public bool MoveNext() => _inner.MoveNext();
                public void Reset() => _inner.Reset();

                public void Dispose()
                {
                    _parent.WasDisposed = true;
                    _inner.Dispose();
                }
            }
        }

        [Fact]
        public void RecordsEqual_SinglePass_EnumeratesExactlyOnceAndDisposesBoth()
        {
            var expectedList = new List<string> { "Row1", "Row2", "Row3" };
            var actualList = new List<string> { "Row1", "Row2", "Row3" };

            var expSingle = new SingleUseEnumerable<string>(expectedList);
            var actSingle = new SingleUseEnumerable<string>(actualList);

            ColumnWeaverAssert.RecordsEqual(expSingle, actSingle);

            Assert.True(expSingle.WasDisposed, "Expected enumerator was not disposed.");
            Assert.True(actSingle.WasDisposed, "Actual enumerator was not disposed.");
        }

        [Fact]
        public void RecordsEqual_UnequalLengths_ActualTooShort_ThrowsAndDisposesBoth()
        {
            var expectedList = new List<string> { "Row1", "Row2", "Row3" };
            var actualList = new List<string> { "Row1", "Row2" };

            var expSingle = new SingleUseEnumerable<string>(expectedList);
            var actSingle = new SingleUseEnumerable<string>(actualList);

            var ex = Assert.Throws<ColumnWeaverAssertionException>(() =>
                ColumnWeaverAssert.RecordsEqual(expSingle, actSingle));

            Assert.Contains("actual sequence ended at record 2", ex.Message);
            Assert.Contains("Row3", ex.Message);
            Assert.True(expSingle.WasDisposed);
            Assert.True(actSingle.WasDisposed);
        }

        [Fact]
        public void RecordsEqual_UnequalLengths_ActualTooLong_ThrowsAndDisposesBoth()
        {
            var expectedList = new List<string> { "Row1", "Row2" };
            var actualList = new List<string> { "Row1", "Row2", "Row3" };

            var expSingle = new SingleUseEnumerable<string>(expectedList);
            var actSingle = new SingleUseEnumerable<string>(actualList);

            var ex = Assert.Throws<ColumnWeaverAssertionException>(() =>
                ColumnWeaverAssert.RecordsEqual(expSingle, actSingle));

            Assert.Contains("expected sequence ended at record 2", ex.Message);
            Assert.Contains("Row3", ex.Message);
            Assert.True(expSingle.WasDisposed);
            Assert.True(actSingle.WasDisposed);
        }

        [Fact]
        public void RecordsEqual_EnumerationException_PropagatesOriginalExceptionWithoutWrapping()
        {
            IEnumerable<string> ThrowingSequence()
            {
                yield return "Row1";
                throw new InvalidDataException("Pipeline streaming aborted unexpectedly.");
            }

            var expected = new List<string> { "Row1", "Row2" };
            var expSingle = new SingleUseEnumerable<string>(expected);

            var ex = Assert.Throws<InvalidDataException>(() =>
                ColumnWeaverAssert.RecordsEqual(expSingle, ThrowingSequence()));

            Assert.Equal("Pipeline streaming aborted unexpectedly.", ex.Message);
            Assert.True(expSingle.WasDisposed);
        }

        [Fact]
        public void RecordCountEquals_SinglePass_CorrectAndMismatch()
        {
            var items = new SingleUseEnumerable<string>(new[] { "A", "B", "C" });
            ColumnWeaverAssert.RecordCountEquals(3, items);
            Assert.True(items.WasDisposed);

            var items2 = new SingleUseEnumerable<string>(new[] { "A", "B" });
            var ex = Assert.Throws<ColumnWeaverAssertionException>(() =>
                ColumnWeaverAssert.RecordCountEquals(5, items2));
            Assert.Contains("Expected 5 record(s), but found 2.", ex.Message);
        }

        // ══════════════════════════════════════════════════════════════════════
        // Category 2: Output Assertions, Line Endings, Whitespace & Diff Snippet
        // ══════════════════════════════════════════════════════════════════════

        [Fact]
        public void OutputEquals_ExactMatching_Succeeds()
        {
            ColumnWeaverAssert.OutputEquals("101|Widget Alpha|150.00", "101|Widget Alpha|150.00");
        }

        [Fact]
        public void OutputEquals_LineEndings_NormalizePermitsCrlfVsLf()
        {
            string crlf = "Row1\r\nRow2\r\nRow3";
            string lf = "Row1\nRow2\nRow3";

            // Default options normalize line endings
            ColumnWeaverAssert.OutputEquals(crlf, lf);
            ColumnWeaverAssert.OutputEquals(crlf, lf, ComparisonOptions.Relaxed);
        }

        [Fact]
        public void OutputEquals_LineEndings_StrictFailsOnCrlfVsLf()
        {
            string crlf = "Row1\r\nRow2";
            string lf = "Row1\nRow2";

            var ex = Assert.Throws<ColumnWeaverAssertionException>(() =>
                ColumnWeaverAssert.OutputEquals(crlf, lf, ComparisonOptions.Exact));

            Assert.Contains("Line ending mismatch detected", ex.Message);
            Assert.Contains("CRLF", ex.Message);
            Assert.Contains("LF", ex.Message);
        }

        [Fact]
        public void OutputEquals_Whitespace_IgnoreTrailingWorks()
        {
            string expected = "Row1   \nRow2  ";
            string actual = "Row1\nRow2";

            var opts = new ComparisonOptions { Whitespace = WhitespaceComparison.IgnoreTrailing };
            ColumnWeaverAssert.OutputEquals(expected, actual, opts);

            // Strict whitespace fails
            Assert.Throws<ColumnWeaverAssertionException>(() =>
                ColumnWeaverAssert.OutputEquals(expected, actual, ComparisonOptions.Exact));
        }

        [Fact]
        public void OutputEquals_DiffSnippet_FormatsCharacterPointerAndDetails()
        {
            string expected = "101|Widget Alpha|150.00|ACTIVE";
            string actual = "101|Widget Alpha|150.00|INACTIVE";

            var ex = Assert.Throws<ColumnWeaverAssertionException>(() =>
                ColumnWeaverAssert.OutputEquals(expected, actual));

            Assert.Contains("Output mismatch at character index 24", ex.Message);
            Assert.Contains("Expected: \"101|Widget Alpha|150.00|ACTIVE\"", ex.Message);
            Assert.Contains("Actual:   \"101|Widget Alpha|150.00|INACTIVE\"", ex.Message);
            Assert.Contains("^", ex.Message);
            Assert.Contains("Expected character: 'A' (ASCII 65, 0x41)", ex.Message);
            Assert.Contains("Actual character:   'I' (ASCII 73, 0x49)", ex.Message);
            Assert.Equal(expected, ex.Expected);
            Assert.Equal(actual, ex.Actual);
        }

        // ══════════════════════════════════════════════════════════════════════
        // Category 3: Schema-Aware Record Inspection (Fixed-Width & Delimited)
        // ══════════════════════════════════════════════════════════════════════

        [Fact]
        public void InspectRecord_FixedWidth_SlicesAccurately()
        {
            var config = new ParserConfiguration
            {
                Name = "WireRecord",
                GlobalSeparator = "",
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "TxnId", PropertyPath = "TxnId", Order = 1, Formatting = { PaddedWidth = 10, PaddingAlignment = PaddingAlignment.Right } },
                    new PropertyColumn { Name = "Amount", PropertyPath = "Amount", Order = 2, Formatting = { PaddedWidth = 12, PaddingAlignment = PaddingAlignment.Left, PaddingChar = '0' } }
                }
            };

            var client = ColumnWeaverClient.Create(config);
            string row = client.Parse(new { TxnId = "TXN-1", Amount = "500.00" });

            var inspection = ColumnWeaverAssert.InspectRecord(config, row);

            Assert.Equal(22, row.Length);
            inspection.AssertColumnEquals("TxnId", "TXN-1     ");
            inspection.AssertColumnEquals("Amount", "000000500.00");
            Assert.Equal(0, inspection["TxnId"].StartIndex);
            Assert.Equal(10, inspection["TxnId"].Length);
            Assert.Equal(10, inspection["Amount"].StartIndex);
            Assert.Equal(12, inspection["Amount"].Length);
        }

        [Fact]
        public void InspectRecord_FixedWidth_TooShort_ThrowsDescriptiveDiagnostic()
        {
            var config = new ParserConfiguration
            {
                Name = "WireRecord",
                GlobalSeparator = "",
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "ColA", Order = 1, Formatting = { PaddedWidth = 10 } },
                    new PropertyColumn { Name = "ColB", Order = 2, Formatting = { PaddedWidth = 10 } }
                }
            };

            string tooShort = "1234567890123"; // 13 chars instead of 20

            var ex = Assert.Throws<ColumnWeaverAssertionException>(() =>
                ColumnWeaverAssert.InspectRecord(config, tooShort));

            Assert.Contains("Record length (13) is shorter than expected fixed-width schema 'WireRecord' (expected 20 characters)", ex.Message);
            Assert.Contains("Column 'ColB' at offset 10 (width 10) overflows record", ex.Message);
        }

        [Fact]
        public void InspectRecord_Delimited_WithSeparatorOverride_ParsesCorrectly()
        {
            var config = new ParserConfiguration
            {
                Name = "MixedDelim",
                GlobalSeparator = "|",
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "A", Order = 1, SeparatorOverride = ";" },
                    new PropertyColumn { Name = "B", Order = 2 },
                    new PropertyColumn { Name = "C", Order = 3 }
                }
            };

            string row = "ValA;ValB|ValC";
            var insp = ColumnWeaverAssert.InspectRecord(config, row);

            insp.AssertColumnEquals("A", "ValA");
            insp.AssertColumnEquals("B", "ValB");
            insp.AssertColumnEquals("C", "ValC");
        }

        [Fact]
        public void InspectRecord_Delimited_AmbiguousExtraDelimiters_ThrowsError()
        {
            var config = new ParserConfiguration
            {
                Name = "CsvFeed",
                GlobalSeparator = ",",
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "Id", Order = 1 },
                    new PropertyColumn { Name = "Name", Order = 2 }
                }
            };

            // Two columns expected, but name contains unescaped comma: "101,Smith, Jr."
            string ambiguousRow = "101,Smith, Jr.";

            var ex = Assert.Throws<ColumnWeaverAssertionException>(() =>
                ColumnWeaverAssert.InspectRecord(config, ambiguousRow));

            Assert.Contains("Cannot inspect record columns for schema 'CsvFeed'", ex.Message);
            Assert.Contains("Expected 2 columns, but found extra separator token", ex.Message);
        }

        // ══════════════════════════════════════════════════════════════════════
        // Category 4: Distinct Column Disabled, Absent, and Empty Semantics
        // ══════════════════════════════════════════════════════════════════════

        [Fact]
        public void ColumnSemantics_DisabledWithPreserveFalse_IsAbsentFromOutput()
        {
            var config = new ParserConfiguration
            {
                Name = "TestSchema",
                GlobalSeparator = "|",
                PreserveSeparatorForDisabledColumns = false,
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "A", Order = 1, PropertyPath = "A" },
                    new PropertyColumn { Name = "B", Order = 2, PropertyPath = "B", IsEnabled = false },
                    new PropertyColumn { Name = "C", Order = 3, PropertyPath = "C" }
                }
            };

            var client = ColumnWeaverClient.Create(config);
            string output = client.Parse(new { A = "Alpha", B = "Beta", C = "Gamma" });
            Assert.Equal("Alpha|Gamma", output);

            var insp = ColumnWeaverAssert.InspectRecord(config, output);

            // B is disabled in schema and absent from output
            insp.AssertColumnDisabled("B");
            insp.AssertColumnAbsent("B");

            // AssertColumnEmpty on B must throw because B has no output slot!
            Assert.Throws<ColumnWeaverAssertionException>(() => insp.AssertColumnEmpty("B"));
        }

        [Fact]
        public void ColumnSemantics_DisabledWithPreserveTrue_IsPresentAndEmptyInOutput()
        {
            var config = new ParserConfiguration
            {
                Name = "TestSchema",
                GlobalSeparator = "|",
                PreserveSeparatorForDisabledColumns = true,
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "A", Order = 1, PropertyPath = "A" },
                    new PropertyColumn { Name = "B", Order = 2, PropertyPath = "B", IsEnabled = false },
                    new PropertyColumn { Name = "C", Order = 3, PropertyPath = "C" }
                }
            };

            var client = ColumnWeaverClient.Create(config);
            string output = client.Parse(new { A = "Alpha", B = "Beta", C = "Gamma" });
            Assert.Equal("Alpha||Gamma", output);

            var insp = ColumnWeaverAssert.InspectRecord(config, output);

            // B is disabled in schema, but present and empty in output
            insp.AssertColumnDisabled("B");
            insp.AssertColumnEmpty("B");

            // AssertColumnAbsent on B must throw because an empty slot exists!
            Assert.Throws<ColumnWeaverAssertionException>(() => insp.AssertColumnAbsent("B"));
        }

        [Fact]
        public void ColumnSemantics_EnabledEmptyColumn_AssertColumnEmptySucceeds()
        {
            var config = new ParserConfiguration
            {
                GlobalSeparator = "|",
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "A", Order = 1, PropertyPath = "A" },
                    new PropertyColumn { Name = "B", Order = 2, PropertyPath = "B" } // Evaluates to empty
                }
            };

            var client = ColumnWeaverClient.Create(config);
            string output = client.Parse(new { A = "Alpha", B = "" });
            Assert.Equal("Alpha|", output);

            var insp = ColumnWeaverAssert.InspectRecord(config, output);

            insp.AssertColumnEquals("A", "Alpha");
            insp.AssertColumnEmpty("B");
            Assert.True(insp["B"].IsEmpty);
            Assert.True(insp["B"].MatchesNullStrategy);
        }

        [Fact]
        public void ColumnSemantics_NullHandlingStrategies()
        {
            var colEmpty = new PropertyColumn { Name = "C1", NullHandling = { Strategy = NullHandlingStrategy.EmptyString } };
            var colNull = new PropertyColumn { Name = "C2", NullHandling = { Strategy = NullHandlingStrategy.LiteralNull } };
            var colDef = new PropertyColumn { Name = "C3", NullHandling = { Strategy = NullHandlingStrategy.UseDefault, DefaultValue = "N/A" } };

            var inspEmpty = new ColumnInspection("C1", "C1", 1, "", 0, 0, colEmpty);
            var inspNull = new ColumnInspection("C2", "C2", 2, "NULL", 0, 4, colNull);
            var inspDef = new ColumnInspection("C3", "C3", 3, "N/A", 0, 3, colDef);

            Assert.True(inspEmpty.MatchesNullStrategy);
            Assert.True(inspNull.MatchesNullStrategy);
            Assert.True(inspDef.MatchesNullStrategy);
        }

        // ══════════════════════════════════════════════════════════════════════
        // Category 5: Collection Expansion Assertions & Parent Invariance
        // ══════════════════════════════════════════════════════════════════════

        [Fact]
        public void CollectionExpansion_FlattenedRecordCountAndInvariance()
        {
            var config = new ParserConfiguration
            {
                GlobalSeparator = ",",
                CollectionExpansion = new CollectionExpansionConfig
                {
                    CollectionPath = "Items",
                    ItemAlias = "LineItem"
                },
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "OrderId", PropertyPath = "Id" },
                    new PropertyColumn { Name = "Sku", PropertyPath = "LineItem.Sku" },
                    new PropertyColumn { Name = "Qty", PropertyPath = "LineItem.Qty" }
                }
            };

            var client = ColumnWeaverClient.Create(config);
            var order = new
            {
                Id = "ORD-99",
                Items = new[]
                {
                    new { Sku = "SKU-1", Qty = 2 },
                    new { Sku = "SKU-2", Qty = 5 },
                    new { Sku = "SKU-3", Qty = 1 }
                }
            };

            // Static assertions
            ColumnWeaverAssert.FlattenedRecordCountEquals(3, client, order);
            ColumnWeaverAssert.ColumnInvariant(client, order, "OrderId", "ORD-99");

            // Fluent assertions
            client.AssertFlattened(order)
                  .HasCount(3)
                  .ColumnInvariant("OrderId", "ORD-99")
                  .InspectRow(0, r => r.AssertColumnEquals("Sku", "SKU-1").AssertColumnEquals("Qty", "2"))
                  .InspectRow(1, r => r.AssertColumnEquals("Sku", "SKU-2").AssertColumnEquals("Qty", "5"))
                  .InspectRow(2, r => r.AssertColumnEquals("Sku", "SKU-3").AssertColumnEquals("Qty", "1"));
        }

        [Fact]
        public void CollectionExpansion_EmptyCollection_EmitsZeroRowsOrSingleRow()
        {
            var configSkip = new ParserConfiguration
            {
                GlobalSeparator = "|",
                CollectionExpansion = new CollectionExpansionConfig
                {
                    CollectionPath = "Items",
                    EmptyBehavior = EmptyCollectionBehavior.Skip
                },
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "Id", PropertyPath = "Id" },
                    new PropertyColumn { Name = "Sku", PropertyPath = "Item.Sku" }
                }
            };

            var clientSkip = ColumnWeaverClient.Create(configSkip);
            var emptyOrder = new { Id = "ORD-0", Items = Array.Empty<object>() };

            clientSkip.AssertFlattened(emptyOrder).EmitsZeroRows();

            var configNulls = new ParserConfiguration
            {
                GlobalSeparator = "|",
                CollectionExpansion = new CollectionExpansionConfig
                {
                    CollectionPath = "Items",
                    EmptyBehavior = EmptyCollectionBehavior.EmitRowWithNulls
                },
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "Id", PropertyPath = "Id" },
                    new PropertyColumn { Name = "Sku", PropertyPath = "Item.Sku" }
                }
            };

            var clientNulls = ColumnWeaverClient.Create(configNulls);
            clientNulls.AssertFlattened(emptyOrder)
                       .EmitsSingleRow()
                       .InspectRow(0, r => r.AssertColumnEquals("Id", "ORD-0").AssertColumnEmpty("Sku"));
        }

        // ══════════════════════════════════════════════════════════════════════
        // Category 6: Validation Diagnostics & Fluent Validation
        // ══════════════════════════════════════════════════════════════════════

        [Fact]
        public void Validation_ValidConfiguration_Passes()
        {
            var config = new ParserConfiguration
            {
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "ColA", PropertyPath = "PropA" }
                }
            };

            ColumnWeaverAssert.IsValid(config);
            config.AssertValidation().IsValid();
        }

        [Fact]
        public void Validation_InvalidConfiguration_AssertErrorsAndWarnings()
        {
            var config = new ParserConfiguration
            {
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "Col", PropertyPath = "" } // Missing required PropertyPath
                }
            };

            config.AssertValidation()
                  .IsNotValid()
                  .HasError("MISSING_FIELD");

            var res = ColumnWeaver.NET.Application.Validation.ConfigurationValidator.Validate(config);
            ColumnWeaverAssert.HasError(res, "MISSING_FIELD");
        }

        // ══════════════════════════════════════════════════════════════════════
        // Category 7: Structured Exception Assertions (Original Instance Returned)
        // ══════════════════════════════════════════════════════════════════════

        [Fact]
        public void ThrowsCircularDependency_ReturnsOriginalExceptionWithCyclePath()
        {
            var config = new ParserConfiguration
            {
                Columns = new List<ColumnDefinition>
                {
                    new FormulaColumn { Name = "A", Expression = "${B} + 1" },
                    new FormulaColumn { Name = "B", Expression = "${A} + 1" }
                }
            };

            var ex = ColumnWeaverAssert.ThrowsCircularDependency(
                () => new ColumnWeaver.NET.Application.Pipeline.DependencyResolver().Sort(config.Columns.ToList()),
                "A", "B", "A");

            Assert.NotNull(ex);
            Assert.Equal(3, ex.CyclePath.Count);
            Assert.Equal("A", ex.CyclePath[0]);
            Assert.Equal("B", ex.CyclePath[1]);
            Assert.Equal("A", ex.CyclePath[2]);
        }

        [Fact]
        public void ThrowsValidationException_ReturnsOriginalExceptionWithErrors()
        {
            var config = new ParserConfiguration
            {
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "Col", PropertyPath = "" } // Missing required PropertyPath
                }
            };

            var ex = ColumnWeaverAssert.ThrowsValidationException(
                () => ColumnWeaverClient.CreatePrecompiled(config, typeof(object)),
                expectedCode: "MISSING_FIELD");

            Assert.NotNull(ex);
            Assert.NotEmpty(ex.Errors);
            Assert.Equal("MISSING_FIELD", ex.Errors[0].Code);
        }

        private class ItemWithNull
        {
            public string? Value { get; set; }
        }

        [Fact]
        public void ThrowsColumnEvaluation_ReturnsOriginalExceptionWithColumnName()
        {
            var config = new ParserConfiguration
            {
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn
                    {
                        Name = "FailingCol",
                        PropertyPath = "Value",
                        NullHandling = { Strategy = NullHandlingStrategy.ThrowException }
                    }
                }
            };

            var client = ColumnWeaverClient.Create(config);

            var ex = ColumnWeaverAssert.ThrowsColumnEvaluation(
                () => client.Parse(new ItemWithNull { Value = null }),
                expectedColumnName: "FailingCol");

            Assert.NotNull(ex);
            Assert.Equal("FailingCol", ex.ColumnName);
        }

        [Fact]
        public void ThrowsGeneric_ReturnsOriginalInstance()
        {
            var ex = ColumnWeaverAssert.Throws<InvalidOperationException>(() =>
            {
                throw new InvalidOperationException("Test message");
            });

            Assert.Equal("Test message", ex.Message);
        }

        // ══════════════════════════════════════════════════════════════════════
        // Category 8: Explicit xUnit Adapter Assertions
        // ══════════════════════════════════════════════════════════════════════

        [Fact]
        public void XunitAssert_OutputEquals_ThrowsXunitEqualExceptionOnMismatch()
        {
            var ex = Assert.Throws<global::Xunit.Sdk.EqualException>(() =>
                ColumnWeaverXunitAssert.OutputEquals("ExpectedVal", "ActualVal"));

            Assert.Contains("ExpectedVal", ex.Message);
            Assert.Contains("ActualVal", ex.Message);
        }

        [Fact]
        public void XunitAssert_RecordCountEquals_ThrowsXunitExceptionOnMismatch()
        {
            var ex = Assert.Throws<global::Xunit.Sdk.XunitException>(() =>
                ColumnWeaverXunitAssert.RecordCountEquals(5, new[] { "1", "2" }));

            Assert.Contains("Expected 5 record(s), but found 2.", ex.Message);
        }

        [Fact]
        public void XunitAssert_RecordsEqual_ThrowsXunitExceptionOnMismatch()
        {
            var ex = Assert.Throws<global::Xunit.Sdk.XunitException>(() =>
                ColumnWeaverXunitAssert.RecordsEqual(new[] { "A", "B" }, new[] { "A", "Z" }));

            Assert.Contains("Mismatch at record [1]", ex.Message);
        }

        // ══════════════════════════════════════════════════════════════════════
        // Category 9: Fluent Client Assertion Extensions
        // ══════════════════════════════════════════════════════════════════════

        [Fact]
        public void FluentAssertOutput_ValidatesAndInspects()
        {
            var config = new ParserConfiguration
            {
                GlobalSeparator = "|",
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "Id", PropertyPath = "Id" },
                    new PropertyColumn { Name = "Name", PropertyPath = "Name" }
                }
            };

            var client = ColumnWeaverClient.Create(config);
            var item = new { Id = 42, Name = "Widget" };

            client.AssertOutput(item, "42|Widget")
                  .AssertColumnEquals("Id", "42")
                  .AssertColumnEquals("Name", "Widget");
        }
    }
}
