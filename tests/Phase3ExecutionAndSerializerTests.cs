using System;
using System.Collections.Generic;
using System.Linq;
using ColumnWeaver.NET;
using ColumnWeaver.NET.Application.Engine;
using ColumnWeaver.NET.Application.Validation;
using ColumnWeaver.NET.Core.Columns;
using ColumnWeaver.NET.Core.Enums;
using ColumnWeaver.NET.Core.ParserConfiguration;
using ColumnWeaver.NET.Infrastructure.ExpressionEngine;
using ColumnWeaver.NET.Infrastructure.PropertyResolution;
using ColumnWeaver.NET.Infrastructure.Serialization;
using Xunit;

namespace ColumnWeaver.NET.Tests
{
    public enum OrderStatus
    {
        Pending = 0,
        Active = 1,
        PartiallyFilled = 2,
        Completed = 3
    }

    public class TestOrder
    {
        public string OrderId { get; set; } = "ORD-001";
        public decimal Discount { get; set; } = 5.0m;
        public List<TestLineItem>? LineItems { get; set; } = new List<TestLineItem>();

        private int _trackingAccessCount;
        public int TrackingAccessCount => _trackingAccessCount;

        public string TrackingCustomer
        {
            get
            {
                _trackingAccessCount++;
                return "AcmeCorp";
            }
        }
    }

    public class TestLineItem
    {
        public string Sku { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public int Quantity { get; set; }
        public OrderStatus Status { get; set; }
        public string Currency { get; set; } = "USD";
    }

    public class Phase3ExecutionAndSerializerTests
    {
        private readonly CompiledParserEngine _engine;
        private readonly ReflectionPropertyResolver _resolver;
        private readonly NCalcExpressionEngine _expressionEngine;

        public Phase3ExecutionAndSerializerTests()
        {
            _resolver = new ReflectionPropertyResolver();
            _expressionEngine = new NCalcExpressionEngine(_resolver);
            _engine = new CompiledParserEngine(_resolver, _expressionEngine);
        }

        #region Serializer Tests (JSON & XML Round-Trip for All 7 Column Types)

        [Fact]
        public void Json_RoundTrip_AllSevenColumnTypes_PreservesPropertiesAndComparer()
        {
            var config = new ParserConfiguration
            {
                Name = "AllSevenJson",
                GlobalSeparator = ",",
                CollectionExpansion = new CollectionExpansionConfig
                {
                    CollectionPath = "Order.LineItems",
                    ItemAlias = "Item",
                    EmptyBehavior = EmptyCollectionBehavior.EmitRowWithNulls,
                    MaxRecordsPerSource = 50000
                },
                LookupDictionaries = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase)
                {
                    ["IsoCurrencies"] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["USD"] = "840",
                        ["EUR"] = "978"
                    }
                },
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "Id", PropertyPath = "OrderId" },
                    new FixedTextColumn { Name = "Literal", Text = "CONST" },
                    new FormulaColumn { Name = "Calc", Expression = "10 * 2" },
                    new ConditionalColumn { Name = "Cond", ConditionExpression = "true", TrueValue = "YES", FalseValue = "NO" },
                    new CustomFunctionColumn { Name = "Func", FunctionName = "CustomF", Parameters = new List<string> { "param1" } },
                    new EnumColumn
                    {
                        Name = "Status",
                        PropertyPath = "${Item}.Status",
                        Format = EnumFormat.CustomMap,
                        FallbackValue = "UNKNOWN",
                        ValueMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                        {
                            ["PartiallyFilled"] = "PF"
                        }
                    },
                    new LookupColumn
                    {
                        Name = "CurNum",
                        SourcePath = "${Item}.Currency",
                        LookupDictionaryName = "IsoCurrencies",
                        MissingKeyBehavior = MissingKeyBehavior.UseFallback,
                        MissingKeyFallback = "000"
                    }
                }
            };

            var serializer = new JsonConfigurationSerializer();
            var json = serializer.Serialize(config);
            var deserialized = serializer.Deserialize(json);

            Assert.NotNull(deserialized);
            Assert.Equal(2, deserialized.SchemaVersion);
            Assert.Equal("AllSevenJson", deserialized.Name);
            Assert.Equal(7, deserialized.Columns.Count);

            Assert.IsType<PropertyColumn>(deserialized.Columns[0]);
            Assert.IsType<FixedTextColumn>(deserialized.Columns[1]);
            Assert.IsType<FormulaColumn>(deserialized.Columns[2]);
            Assert.IsType<ConditionalColumn>(deserialized.Columns[3]);
            Assert.IsType<CustomFunctionColumn>(deserialized.Columns[4]);

            var enumCol = Assert.IsType<EnumColumn>(deserialized.Columns[5]);
            Assert.Equal("${Item}.Status", enumCol.PropertyPath);
            Assert.Equal(EnumFormat.CustomMap, enumCol.Format);
            Assert.Equal("UNKNOWN", enumCol.FallbackValue);
            Assert.NotNull(enumCol.ValueMap);
            Assert.True(enumCol.ValueMap.ContainsKey("partiallyfilled"), "ValueMap must be case-insensitive.");

            var lookupCol = Assert.IsType<LookupColumn>(deserialized.Columns[6]);
            Assert.Equal("${Item}.Currency", lookupCol.SourcePath);
            Assert.Equal("IsoCurrencies", lookupCol.LookupDictionaryName);
            Assert.Equal(MissingKeyBehavior.UseFallback, lookupCol.MissingKeyBehavior);
            Assert.Equal("000", lookupCol.MissingKeyFallback);

            Assert.NotNull(deserialized.CollectionExpansion);
            Assert.Equal("Order.LineItems", deserialized.CollectionExpansion.CollectionPath);
            Assert.Equal("Item", deserialized.CollectionExpansion.ItemAlias);
            Assert.Equal(50000, deserialized.CollectionExpansion.MaxRecordsPerSource);

            Assert.NotNull(deserialized.LookupDictionaries);
            Assert.True(deserialized.LookupDictionaries.ContainsKey("isocurrencies"));
            Assert.True(deserialized.LookupDictionaries["IsoCurrencies"].ContainsKey("usd"));
        }

        [Fact]
        public void Xml_RoundTrip_AllSevenColumnTypes_PreservesProperties()
        {
            var config = new ParserConfiguration
            {
                Name = "AllSevenXml",
                GlobalSeparator = "|",
                CollectionExpansion = new CollectionExpansionConfig
                {
                    CollectionPath = "LineItems",
                    ItemAlias = "Row",
                    EmptyBehavior = EmptyCollectionBehavior.Skip,
                    MaxRecordsPerSource = 2000
                },
                LookupDictionaries = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase)
                {
                    ["Codes"] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["ABC"] = "123"
                    }
                },
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "C1", PropertyPath = "OrderId" },
                    new FixedTextColumn { Name = "C2", Text = "T" },
                    new FormulaColumn { Name = "C3", Expression = "5 + 5" },
                    new ConditionalColumn { Name = "C4", ConditionExpression = "true", TrueValue = "T", FalseValue = "F" },
                    new CustomFunctionColumn { Name = "C5", FunctionName = "Fn", Parameters = new List<string> { "a" } },
                    new EnumColumn { Name = "C6", PropertyPath = "Status", Format = EnumFormat.NumericValue },
                    new LookupColumn { Name = "C7", SourcePath = "Currency", LookupDictionaryName = "Codes" }
                }
            };

            var serializer = new XmlConfigurationSerializer();
            var xml = serializer.Serialize(config);
            var deserialized = serializer.Deserialize(xml);

            Assert.NotNull(deserialized);
            Assert.Equal(2, deserialized.SchemaVersion);
            Assert.Equal(7, deserialized.Columns.Count);
            Assert.IsType<EnumColumn>(deserialized.Columns[5]);
            Assert.IsType<LookupColumn>(deserialized.Columns[6]);
            Assert.NotNull(deserialized.CollectionExpansion);
            Assert.Equal("LineItems", deserialized.CollectionExpansion.CollectionPath);
            Assert.Equal("Row", deserialized.CollectionExpansion.ItemAlias);
            Assert.Equal(EmptyCollectionBehavior.Skip, deserialized.CollectionExpansion.EmptyBehavior);
        }

        #endregion

        #region Validation Integration Tests (All 12 Error Codes)

        [Fact]
        public void Validate_CollectionExpansion_EmptyCollectionPath_ReturnsError()
        {
            var config = new ParserConfiguration
            {
                CollectionExpansion = new CollectionExpansionConfig { CollectionPath = "" }
            };
            var result = ConfigurationValidator.Validate(config);
            Assert.Contains(result.Errors, e => e.Code == "EMPTY_COLLECTION_PATH");
        }

        [Fact]
        public void Validate_CollectionExpansion_InvalidItemAlias_ReturnsError()
        {
            var config = new ParserConfiguration
            {
                CollectionExpansion = new CollectionExpansionConfig { CollectionPath = "Items", ItemAlias = "" }
            };
            var result = ConfigurationValidator.Validate(config);
            Assert.Contains(result.Errors, e => e.Code == "INVALID_ITEM_ALIAS");
        }

        [Fact]
        public void Validate_CollectionExpansion_InvalidMaxRecords_ReturnsError()
        {
            var config = new ParserConfiguration
            {
                CollectionExpansion = new CollectionExpansionConfig { CollectionPath = "Items", MaxRecordsPerSource = 0 }
            };
            var result = ConfigurationValidator.Validate(config);
            Assert.Contains(result.Errors, e => e.Code == "INVALID_MAX_RECORDS");
        }

        [Fact]
        public void Validate_CollectionExpansion_InvalidEmptyBehavior_ReturnsError()
        {
            var config = new ParserConfiguration
            {
                CollectionExpansion = new CollectionExpansionConfig
                {
                    CollectionPath = "Items",
                    EmptyBehavior = (EmptyCollectionBehavior)999
                }
            };
            var result = ConfigurationValidator.Validate(config);
            Assert.Contains(result.Errors, e => e.Code == "INVALID_EMPTY_BEHAVIOR");
        }

        [Fact]
        public void Validate_EnumColumn_EmptyPropertyPath_ReturnsError()
        {
            var config = new ParserConfiguration
            {
                Columns = new List<ColumnDefinition>
                {
                    new EnumColumn { Name = "E1", PropertyPath = "" }
                }
            };
            var result = ConfigurationValidator.Validate(config);
            Assert.Contains(result.Errors, e => e.Code == "EMPTY_PROPERTY_PATH");
        }

        [Fact]
        public void Validate_EnumColumn_InvalidEnumFormat_ReturnsError()
        {
            var config = new ParserConfiguration
            {
                Columns = new List<ColumnDefinition>
                {
                    new EnumColumn { Name = "E1", PropertyPath = "Status", Format = (EnumFormat)99 }
                }
            };
            var result = ConfigurationValidator.Validate(config);
            Assert.Contains(result.Errors, e => e.Code == "INVALID_ENUM_FORMAT");
        }

        [Fact]
        public void Validate_EnumColumn_EmptyEnumValueMap_WhenCustomMap_ReturnsError()
        {
            var config = new ParserConfiguration
            {
                Columns = new List<ColumnDefinition>
                {
                    new EnumColumn { Name = "E1", PropertyPath = "Status", Format = EnumFormat.CustomMap, ValueMap = new Dictionary<string, string>() }
                }
            };
            var result = ConfigurationValidator.Validate(config);
            Assert.Contains(result.Errors, e => e.Code == "EMPTY_ENUM_VALUE_MAP");
        }

        [Fact]
        public void Validate_LookupColumn_EmptySourcePath_ReturnsError()
        {
            var config = new ParserConfiguration
            {
                Columns = new List<ColumnDefinition>
                {
                    new LookupColumn { Name = "L1", SourcePath = "", LookupDictionaryName = "Dict" }
                }
            };
            var result = ConfigurationValidator.Validate(config);
            Assert.Contains(result.Errors, e => e.Code == "EMPTY_SOURCE_PATH");
        }

        [Fact]
        public void Validate_LookupColumn_EmptyLookupDictName_ReturnsError()
        {
            var config = new ParserConfiguration
            {
                Columns = new List<ColumnDefinition>
                {
                    new LookupColumn { Name = "L1", SourcePath = "Code", LookupDictionaryName = "" }
                }
            };
            var result = ConfigurationValidator.Validate(config);
            Assert.Contains(result.Errors, e => e.Code == "EMPTY_LOOKUP_DICT_NAME");
        }

        [Fact]
        public void Validate_LookupColumn_LookupDictNotFound_ReturnsWarning()
        {
            var config = new ParserConfiguration
            {
                Columns = new List<ColumnDefinition>
                {
                    new LookupColumn { Name = "L1", SourcePath = "Code", LookupDictionaryName = "UnregisteredDict" }
                }
            };
            var result = ConfigurationValidator.Validate(config);
            Assert.True(result.IsValid);
            Assert.Contains(result.Warnings, w => w.Code == "LOOKUP_DICT_NOT_FOUND");
            Assert.DoesNotContain(result.Errors, e => e.Code == "LOOKUP_DICT_NOT_FOUND");
        }

        [Fact]
        public void Validate_LookupColumn_InvalidMissingKeyBehavior_ReturnsError()
        {
            var config = new ParserConfiguration
            {
                LookupDictionaries = new Dictionary<string, Dictionary<string, string>>
                {
                    ["D"] = new Dictionary<string, string>()
                },
                Columns = new List<ColumnDefinition>
                {
                    new LookupColumn { Name = "L1", SourcePath = "Code", LookupDictionaryName = "D", MissingKeyBehavior = (MissingKeyBehavior)99 }
                }
            };
            var result = ConfigurationValidator.Validate(config);
            Assert.Contains(result.Errors, e => e.Code == "INVALID_MISSING_KEY_BEHAVIOR");
        }

        [Fact]
        public void Validate_LookupDictionaries_EmptyNameOrNullDictionary_ReturnsError()
        {
            var config = new ParserConfiguration();
            config.LookupDictionaries[""] = new Dictionary<string, string>();
            config.LookupDictionaries["ValidName"] = null!;

            var result = ConfigurationValidator.Validate(config);
            Assert.Contains(result.Errors, e => e.Code == "EMPTY_LOOKUP_DICT_NAME");
            Assert.Contains(result.Errors, e => e.Code == "NULL_LOOKUP_DICTIONARY");
        }

        #endregion

        #region EnumColumn Tests (COL-01, COL-02, COL-03, Fallback)

        [Fact]
        public void COL_01_EnumColumn_NameFormat_EmitsEnumName()
        {
            var config = new ParserConfiguration
            {
                Columns = new List<ColumnDefinition>
                {
                    new EnumColumn { Name = "Status", PropertyPath = "Status", Format = EnumFormat.Name }
                }
            };

            var item = new TestLineItem { Status = OrderStatus.PartiallyFilled };
            var result = _engine.Parse(config, item);
            Assert.Equal("PartiallyFilled", result);
        }

        [Fact]
        public void COL_02_EnumColumn_NumericValueFormat_EmitsNumericString()
        {
            var config = new ParserConfiguration
            {
                Columns = new List<ColumnDefinition>
                {
                    new EnumColumn { Name = "Status", PropertyPath = "Status", Format = EnumFormat.NumericValue }
                }
            };

            var item = new TestLineItem { Status = OrderStatus.PartiallyFilled };
            var result = _engine.Parse(config, item);
            Assert.Equal("2", result);
        }

        [Fact]
        public void COL_03_EnumColumn_CustomMapFormat_EmitsMappedValue()
        {
            var config = new ParserConfiguration
            {
                Columns = new List<ColumnDefinition>
                {
                    new EnumColumn
                    {
                        Name = "Status",
                        PropertyPath = "Status",
                        Format = EnumFormat.CustomMap,
                        ValueMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                        {
                            ["PartiallyFilled"] = "PF",
                            ["Active"] = "ACT"
                        }
                    }
                }
            };

            var item = new TestLineItem { Status = OrderStatus.PartiallyFilled };
            var result = _engine.Parse(config, item);
            Assert.Equal("PF", result);
        }

        [Fact]
        public void EnumColumn_CustomMap_MissingKey_EmitsFallback()
        {
            var config = new ParserConfiguration
            {
                Columns = new List<ColumnDefinition>
                {
                    new EnumColumn
                    {
                        Name = "Status",
                        PropertyPath = "Status",
                        Format = EnumFormat.CustomMap,
                        FallbackValue = "UNMAPPED",
                        ValueMap = new Dictionary<string, string> { ["Active"] = "ACT" }
                    }
                }
            };

            var item = new TestLineItem { Status = OrderStatus.Completed };
            var result = _engine.Parse(config, item);
            Assert.Equal("UNMAPPED", result);
        }

        #endregion

        #region LookupColumn Tests (COL-04 to COL-08)

        [Fact]
        public void COL_04_LookupColumn_ValidKey_EmitsMappedValue()
        {
            var config = new ParserConfiguration
            {
                LookupDictionaries = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase)
                {
                    ["IsoCurrencies"] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["USD"] = "840",
                        ["EUR"] = "978"
                    }
                },
                Columns = new List<ColumnDefinition>
                {
                    new LookupColumn
                    {
                        Name = "CurNum",
                        SourcePath = "Currency",
                        LookupDictionaryName = "IsoCurrencies"
                    }
                }
            };

            var item = new TestLineItem { Currency = "USD" };
            var result = _engine.Parse(config, item);
            Assert.Equal("840", result);
        }

        [Fact]
        public void COL_05_LookupColumn_MissingKey_UseFallback_EmitsFallback()
        {
            var config = new ParserConfiguration
            {
                LookupDictionaries = new Dictionary<string, Dictionary<string, string>>
                {
                    ["IsoCurrencies"] = new Dictionary<string, string> { ["USD"] = "840" }
                },
                Columns = new List<ColumnDefinition>
                {
                    new LookupColumn
                    {
                        Name = "CurNum",
                        SourcePath = "Currency",
                        LookupDictionaryName = "IsoCurrencies",
                        MissingKeyBehavior = MissingKeyBehavior.UseFallback,
                        MissingKeyFallback = "000"
                    }
                }
            };

            var item = new TestLineItem { Currency = "JPY" };
            var result = _engine.Parse(config, item);
            Assert.Equal("000", result);
        }

        [Fact]
        public void COL_06_LookupColumn_MissingKey_ThrowException_ThrowsKeyNotFoundException()
        {
            var config = new ParserConfiguration
            {
                LookupDictionaries = new Dictionary<string, Dictionary<string, string>>
                {
                    ["IsoCurrencies"] = new Dictionary<string, string> { ["USD"] = "840" }
                },
                Columns = new List<ColumnDefinition>
                {
                    new LookupColumn
                    {
                        Name = "CurNum",
                        SourcePath = "Currency",
                        LookupDictionaryName = "IsoCurrencies",
                        MissingKeyBehavior = MissingKeyBehavior.ThrowException
                    }
                }
            };

            var item = new TestLineItem { Currency = "JPY" };
            Assert.Throws<KeyNotFoundException>(() => _engine.Parse(config, item));
        }

        [Fact]
        public void COL_07_LookupColumn_EarlierTokenReference_ResolvesFromPreviousColumn()
        {
            var config = new ParserConfiguration
            {
                GlobalSeparator = ",",
                LookupDictionaries = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase)
                {
                    ["Currencies"] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["USD"] = "UnitedStatesDollar"
                    }
                },
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "RawCur", PropertyPath = "Currency" },
                    new LookupColumn
                    {
                        Name = "CurName",
                        SourcePath = "${RawCur}",
                        LookupDictionaryName = "Currencies"
                    }
                }
            };

            var item = new TestLineItem { Currency = "USD" };
            var result = _engine.Parse(config, item);
            Assert.Equal("USD,UnitedStatesDollar", result);
        }

        [Fact]
        public void COL_08_LookupColumn_UnregisteredDictionary_ThrowsOrFallsBack()
        {
            var configThrow = new ParserConfiguration
            {
                Columns = new List<ColumnDefinition>
                {
                    new LookupColumn
                    {
                        Name = "CurName",
                        SourcePath = "Currency",
                        LookupDictionaryName = "GhostDict",
                        MissingKeyBehavior = MissingKeyBehavior.ThrowException
                    }
                }
            };

            var item = new TestLineItem { Currency = "USD" };
            var evaluator = new Application.Evaluators.LookupColumnEvaluator(_resolver);
            var contextThrow = new Application.Engine.ColumnEvaluationContext(item, configThrow);
            Assert.Throws<KeyNotFoundException>(() => evaluator.Evaluate(configThrow.Columns[0], contextThrow));

            var configFallback = new ParserConfiguration
            {
                Columns = new List<ColumnDefinition>
                {
                    new LookupColumn
                    {
                        Name = "CurName",
                        SourcePath = "Currency",
                        LookupDictionaryName = "GhostDict",
                        MissingKeyBehavior = MissingKeyBehavior.UseFallback,
                        MissingKeyFallback = "FALLBACK"
                    }
                }
            };

            var contextFallback = new Application.Engine.ColumnEvaluationContext(item, configFallback);
            var result = evaluator.Evaluate(configFallback.Columns[0], contextFallback);
            Assert.Equal("FALLBACK", result);
        }

        [Fact]
        public void COL_09_LookupColumn_1to1_MissingKey_EmitEmpty_ReturnsEmptyString()
        {
            var config = new ParserConfiguration
            {
                LookupDictionaries = new Dictionary<string, Dictionary<string, string>>
                {
                    ["IsoCurrencies"] = new Dictionary<string, string> { ["USD"] = "840" }
                },
                Columns = new List<ColumnDefinition>
                {
                    new LookupColumn
                    {
                        Name = "CurNum",
                        SourcePath = "Currency",
                        LookupDictionaryName = "IsoCurrencies",
                        MissingKeyBehavior = MissingKeyBehavior.EmitEmpty,
                        MissingKeyFallback = "FALLBACK"
                    }
                }
            };

            var item = new TestLineItem { Currency = "JPY" };
            var result = _engine.Parse(config, item);
            Assert.Equal(string.Empty, result);
        }

        [Fact]
        public void COL_10_LookupColumn_1to1_MissingDictionary_EmitEmpty_ReturnsEmptyString()
        {
            var config = new ParserConfiguration
            {
                Columns = new List<ColumnDefinition>
                {
                    new LookupColumn
                    {
                        Name = "CurNum",
                        SourcePath = "Currency",
                        LookupDictionaryName = "MissingDict",
                        MissingKeyBehavior = MissingKeyBehavior.EmitEmpty,
                        MissingKeyFallback = "FALLBACK"
                    }
                }
            };

            var item = new TestLineItem { Currency = "USD" };
            var result = _engine.Parse(config, item);
            Assert.Equal(string.Empty, result);

            var evaluator = new Application.Evaluators.LookupColumnEvaluator(_resolver);
            var context = new Application.Engine.ColumnEvaluationContext(item, config);
            var evalResult = evaluator.Evaluate(config.Columns[0], context);
            Assert.Equal(string.Empty, evalResult);

            var fastResult = Application.Execution.SpecializedPipelineBuilder.ResolveLookup(
                "USD", null, "MissingDict", MissingKeyBehavior.EmitEmpty, "FALLBACK");
            Assert.Equal(string.Empty, fastResult);
        }

        [Fact]
        public void COL_11_LookupColumn_1to1_NullKey_EmitEmpty_ReturnsEmptyString()
        {
            var config = new ParserConfiguration
            {
                LookupDictionaries = new Dictionary<string, Dictionary<string, string>>
                {
                    ["IsoCurrencies"] = new Dictionary<string, string> { ["USD"] = "840" }
                },
                Columns = new List<ColumnDefinition>
                {
                    new LookupColumn
                    {
                        Name = "CurNum",
                        SourcePath = "Currency",
                        LookupDictionaryName = "IsoCurrencies",
                        MissingKeyBehavior = MissingKeyBehavior.EmitEmpty,
                        MissingKeyFallback = "FALLBACK"
                    }
                }
            };

            var item = new TestLineItem { Currency = null! };
            var result = _engine.Parse(config, item);
            Assert.Equal(string.Empty, result);
        }

        [Fact]
        public void COL_12_LookupColumn_1to1_MissingDictionary_UseFallback_ReturnsFallback()
        {
            var config = new ParserConfiguration
            {
                Columns = new List<ColumnDefinition>
                {
                    new LookupColumn
                    {
                        Name = "CurNum",
                        SourcePath = "Currency",
                        LookupDictionaryName = "MissingDict",
                        MissingKeyBehavior = MissingKeyBehavior.UseFallback,
                        MissingKeyFallback = "FALLBACK"
                    }
                }
            };

            var item = new TestLineItem { Currency = "USD" };
            var result = _engine.Parse(config, item);
            Assert.Equal("FALLBACK", result);
        }

        [Fact]
        public void COL_13_LookupColumn_1to1_MissingDictionary_ReturnKey_ReturnsOriginalKey()
        {
            var config = new ParserConfiguration
            {
                Columns = new List<ColumnDefinition>
                {
                    new LookupColumn
                    {
                        Name = "CurNum",
                        SourcePath = "Currency",
                        LookupDictionaryName = "MissingDict",
                        MissingKeyBehavior = MissingKeyBehavior.ReturnKey,
                        MissingKeyFallback = "FALLBACK"
                    }
                }
            };

            var item = new TestLineItem { Currency = "USD" };
            var result = _engine.Parse(config, item);
            Assert.Equal("USD", result);
        }

        [Fact]
        public void COL_14_LookupColumn_1to1_MissingDictionary_ThrowException_ThrowsKeyNotFoundException()
        {
            var config = new ParserConfiguration
            {
                Columns = new List<ColumnDefinition>
                {
                    new LookupColumn
                    {
                        Name = "CurNum",
                        SourcePath = "Currency",
                        LookupDictionaryName = "MissingDict",
                        MissingKeyBehavior = MissingKeyBehavior.ThrowException,
                        MissingKeyFallback = "FALLBACK"
                    }
                }
            };

            var item = new TestLineItem { Currency = "USD" };
            Assert.Throws<KeyNotFoundException>(() => _engine.Parse(config, item));
        }

        #endregion

        #region Collection Flattening Tests (FLAT-01 to FLAT-10)

        [Fact]
        public void FLAT_01_ParentWithFiveLineItems_EmitsFiveRowsWithRepeatedParentFields()
        {
            var config = new ParserConfiguration
            {
                GlobalSeparator = ",",
                CollectionExpansion = new CollectionExpansionConfig
                {
                    CollectionPath = "Order.LineItems",
                    ItemAlias = "Item"
                },
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "OrderId", PropertyPath = "OrderId" },
                    new PropertyColumn { Name = "Sku", PropertyPath = "${Item}.Sku" },
                    new PropertyColumn { Name = "Price", PropertyPath = "${Item}.Price" }
                }
            };

            var order = new TestOrder
            {
                OrderId = "ORD-999",
                LineItems = new List<TestLineItem>
                {
                    new TestLineItem { Sku = "SKU-1", Price = 10.0m },
                    new TestLineItem { Sku = "SKU-2", Price = 20.0m },
                    new TestLineItem { Sku = "SKU-3", Price = 30.0m },
                    new TestLineItem { Sku = "SKU-4", Price = 40.0m },
                    new TestLineItem { Sku = "SKU-5", Price = 50.0m },
                }
            };

            var rows = _engine.ParseFlattened(config, order).ToList();
            Assert.Equal(5, rows.Count);
            Assert.Equal("ORD-999,SKU-1,10.0", rows[0]);
            Assert.Equal("ORD-999,SKU-2,20.0", rows[1]);
            Assert.Equal("ORD-999,SKU-3,30.0", rows[2]);
            Assert.Equal("ORD-999,SKU-4,40.0", rows[3]);
            Assert.Equal("ORD-999,SKU-5,50.0", rows[4]);
        }

        [Fact]
        public void FLAT_02_EmptyCollection_EmitRowWithNulls_EmitsOneRowWithParentFieldsPopulated()
        {
            var config = new ParserConfiguration
            {
                GlobalSeparator = ",",
                CollectionExpansion = new CollectionExpansionConfig
                {
                    CollectionPath = "LineItems",
                    EmptyBehavior = EmptyCollectionBehavior.EmitRowWithNulls
                },
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "OrderId", PropertyPath = "OrderId" },
                    new PropertyColumn { Name = "Sku", PropertyPath = "${Item}.Sku" }
                }
            };

            var order = new TestOrder { OrderId = "ORD-EMPTY", LineItems = new List<TestLineItem>() };
            var rows = _engine.ParseFlattened(config, order).ToList();

            Assert.Single(rows);
            Assert.Equal("ORD-EMPTY,", rows[0]);
        }

        [Fact]
        public void FLAT_03_EmptyCollection_Skip_EmitsZeroRows()
        {
            var config = new ParserConfiguration
            {
                GlobalSeparator = ",",
                CollectionExpansion = new CollectionExpansionConfig
                {
                    CollectionPath = "LineItems",
                    EmptyBehavior = EmptyCollectionBehavior.Skip
                },
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "OrderId", PropertyPath = "OrderId" },
                    new PropertyColumn { Name = "Sku", PropertyPath = "${Item}.Sku" }
                }
            };

            var order = new TestOrder { OrderId = "ORD-SKIP", LineItems = new List<TestLineItem>() };
            var rows = _engine.ParseFlattened(config, order).ToList();

            Assert.Empty(rows);
        }

        [Fact]
        public void FLAT_04_NullCollection_ThrowException_ThrowsInvalidOperationException()
        {
            var config = new ParserConfiguration
            {
                CollectionExpansion = new CollectionExpansionConfig
                {
                    CollectionPath = "LineItems",
                    EmptyBehavior = EmptyCollectionBehavior.ThrowException
                },
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "OrderId", PropertyPath = "OrderId" }
                }
            };

            var order = new TestOrder { OrderId = "ORD-NULL", LineItems = null };
            var ex = Assert.Throws<InvalidOperationException>(() => _engine.ParseFlattened(config, order).ToList());
            Assert.Contains("LineItems", ex.Message);
        }

        [Fact]
        public void FLAT_05_FormulaReferencingBothParentAndChildField_EvaluatesCorrectly()
        {
            var config = new ParserConfiguration
            {
                GlobalSeparator = ",",
                CollectionExpansion = new CollectionExpansionConfig
                {
                    CollectionPath = "LineItems",
                    ItemAlias = "Item"
                },
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "Sku", PropertyPath = "${Item}.Sku" },
                    new FormulaColumn
                    {
                        Name = "NetPrice",
                        Expression = "(${Item}.Price - Order.Discount)"
                    }
                }
            };

            var order = new TestOrder
            {
                Discount = 5.0m,
                LineItems = new List<TestLineItem>
                {
                    new TestLineItem { Sku = "SKU-A", Price = 25.0m },
                    new TestLineItem { Sku = "SKU-B", Price = 50.0m }
                }
            };

            var rows = _engine.ParseFlattened(config, order).ToList();
            Assert.Equal(2, rows.Count);
            Assert.Equal("SKU-A,20.0", rows[0]);
            Assert.Equal("SKU-B,45.0", rows[1]);
        }

        [Fact]
        public void FLAT_06_StreamManyParentsAndChildren_StreamsLazily()
        {
            var config = new ParserConfiguration
            {
                GlobalSeparator = ",",
                CollectionExpansion = new CollectionExpansionConfig
                {
                    CollectionPath = "LineItems"
                },
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "OrderId", PropertyPath = "OrderId" },
                    new PropertyColumn { Name = "Sku", PropertyPath = "${Item}.Sku" }
                }
            };

            IEnumerable<TestOrder> GenerateOrders(int count)
            {
                for (int i = 0; i < count; i++)
                {
                    yield return new TestOrder
                    {
                        OrderId = $"ORD-{i}",
                        LineItems = new List<TestLineItem>
                        {
                            new TestLineItem { Sku = $"SKU-{i}-1" },
                            new TestLineItem { Sku = $"SKU-{i}-2" }
                        }
                    };
                }
            }

            int rowCount = 0;
            foreach (var row in _engine.ParseFlattenedMany(config, GenerateOrders(500)))
            {
                rowCount++;
                if (rowCount == 10) break; // verifies lazy streaming without enumerating all 500
            }

            Assert.Equal(10, rowCount);
        }

        [Fact]
        public void FLAT_07_MaxRecordsPerSource_BoundaryEnforcement_ThrowsDoSGuardException()
        {
            var config = new ParserConfiguration
            {
                CollectionExpansion = new CollectionExpansionConfig
                {
                    CollectionPath = "LineItems",
                    MaxRecordsPerSource = 10
                },
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "Sku", PropertyPath = "${Item}.Sku" }
                }
            };

            var order = new TestOrder
            {
                LineItems = Enumerable.Range(1, 11).Select(i => new TestLineItem { Sku = $"SKU-{i}" }).ToList()
            };

            var ex = Assert.Throws<InvalidOperationException>(() => _engine.ParseFlattened(config, order).ToList());
            Assert.Contains("maximum permitted records (10)", ex.Message);
        }

        [Fact]
        public void FLAT_08_SafetyGuard_ParseOn1NConfig_ThrowsInvalidOperationException()
        {
            var config = new ParserConfiguration
            {
                Name = "Export1N",
                CollectionExpansion = new CollectionExpansionConfig
                {
                    CollectionPath = "LineItems"
                },
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "Id", PropertyPath = "OrderId" }
                }
            };

            var order = new TestOrder();

            var ex1 = Assert.Throws<InvalidOperationException>(() => _engine.Parse(config, order));
            Assert.Contains("has collection expansion configured (1:N cardinality)", ex1.Message);

            var ex2 = Assert.Throws<InvalidOperationException>(() => _engine.ParseMany(config, new[] { order }).ToList());
            Assert.Contains("has collection expansion configured (1:N cardinality)", ex2.Message);
        }

        [Fact]
        public void FLAT_09_SafetyGuard_ParseFlattenedOn11Config_ThrowsInvalidOperationException()
        {
            var config = new ParserConfiguration
            {
                Name = "Export11",
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "Id", PropertyPath = "OrderId" }
                }
            };

            var order = new TestOrder();

            var ex = Assert.Throws<InvalidOperationException>(() => _engine.ParseFlattened(config, order).ToList());
            Assert.Contains("does not have collection expansion configured", ex.Message);

            var exMany = Assert.Throws<InvalidOperationException>(() => _engine.ParseFlattenedMany(config, new[] { order }).ToList());
            Assert.Contains("does not have collection expansion configured", exMany.Message);
        }

        [Fact]
        public void FLAT_10_ParentPropertySingleEvaluationCaching_GetterInvokedExactlyOnce()
        {
            var config = new ParserConfiguration
            {
                GlobalSeparator = ",",
                CollectionExpansion = new CollectionExpansionConfig
                {
                    CollectionPath = "LineItems"
                },
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "Customer", PropertyPath = "TrackingCustomer" },
                    new PropertyColumn { Name = "Sku", PropertyPath = "${Item}.Sku" }
                }
            };

            var order = new TestOrder
            {
                LineItems = Enumerable.Range(1, 10).Select(i => new TestLineItem { Sku = $"SKU-{i}" }).ToList()
            };

            var rows = _engine.ParseFlattened(config, order).ToList();

            Assert.Equal(10, rows.Count);
            // Verify all 10 rows received the parent value
            foreach (var row in rows)
            {
                Assert.StartsWith("AcmeCorp,", row);
            }

            // CRITICAL: Parent property getter MUST be invoked exactly once per parent object!
            Assert.Equal(1, order.TrackingAccessCount);
        }

        [Fact]
        public void FLAT_11_LookupColumn_Flattened_MissingKey_EmitEmpty_ReturnsEmptyString()
        {
            var config = new ParserConfiguration
            {
                GlobalSeparator = ",",
                CollectionExpansion = new CollectionExpansionConfig
                {
                    CollectionPath = "LineItems"
                },
                LookupDictionaries = new Dictionary<string, Dictionary<string, string>>
                {
                    ["IsoCurrencies"] = new Dictionary<string, string> { ["USD"] = "840" }
                },
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "Sku", PropertyPath = "${Item}.Sku" },
                    new LookupColumn
                    {
                        Name = "CurNum",
                        SourcePath = "${Item}.Currency",
                        LookupDictionaryName = "IsoCurrencies",
                        MissingKeyBehavior = MissingKeyBehavior.EmitEmpty,
                        MissingKeyFallback = "FALLBACK"
                    }
                }
            };

            var order = new TestOrder
            {
                LineItems = new List<TestLineItem>
                {
                    new TestLineItem { Sku = "SKU-1", Currency = "JPY" }
                }
            };

            var rows = _engine.ParseFlattened(config, order).ToList();
            Assert.Single(rows);
            Assert.Equal("SKU-1,", rows[0]);
        }

        [Fact]
        public void FLAT_12_LookupColumn_Flattened_MissingDictionary_EmitEmpty_ReturnsEmptyString()
        {
            var config = new ParserConfiguration
            {
                GlobalSeparator = ",",
                CollectionExpansion = new CollectionExpansionConfig
                {
                    CollectionPath = "LineItems"
                },
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "Sku", PropertyPath = "${Item}.Sku" },
                    new LookupColumn
                    {
                        Name = "CurNum",
                        SourcePath = "${Item}.Currency",
                        LookupDictionaryName = "NonExistentDict",
                        MissingKeyBehavior = MissingKeyBehavior.EmitEmpty,
                        MissingKeyFallback = "FALLBACK"
                    }
                }
            };

            var order = new TestOrder
            {
                LineItems = new List<TestLineItem>
                {
                    new TestLineItem { Sku = "SKU-1", Currency = "USD" }
                }
            };

            var rows = _engine.ParseFlattened(config, order).ToList();
            Assert.Single(rows);
            Assert.Equal("SKU-1,", rows[0]);
        }

        [Fact]
        public void FLAT_13_LookupColumn_Flattened_NullKey_EmitEmpty_ReturnsEmptyString()
        {
            var config = new ParserConfiguration
            {
                GlobalSeparator = ",",
                CollectionExpansion = new CollectionExpansionConfig
                {
                    CollectionPath = "LineItems"
                },
                LookupDictionaries = new Dictionary<string, Dictionary<string, string>>
                {
                    ["IsoCurrencies"] = new Dictionary<string, string> { ["USD"] = "840" }
                },
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "Sku", PropertyPath = "${Item}.Sku" },
                    new LookupColumn
                    {
                        Name = "CurNum",
                        SourcePath = "${Item}.Currency",
                        LookupDictionaryName = "IsoCurrencies",
                        MissingKeyBehavior = MissingKeyBehavior.EmitEmpty,
                        MissingKeyFallback = "FALLBACK"
                    }
                }
            };

            var order = new TestOrder
            {
                LineItems = new List<TestLineItem>
                {
                    new TestLineItem { Sku = "SKU-1", Currency = null! }
                }
            };

            var rows = _engine.ParseFlattened(config, order).ToList();
            Assert.Single(rows);
            Assert.Equal("SKU-1,", rows[0]);
        }

        [Fact]
        public void FLAT_14_LookupColumn_Flattened_MissingDictionary_UseFallback_ReturnsFallback()
        {
            var config = new ParserConfiguration
            {
                GlobalSeparator = ",",
                CollectionExpansion = new CollectionExpansionConfig
                {
                    CollectionPath = "LineItems"
                },
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "Sku", PropertyPath = "${Item}.Sku" },
                    new LookupColumn
                    {
                        Name = "CurNum",
                        SourcePath = "${Item}.Currency",
                        LookupDictionaryName = "NonExistentDict",
                        MissingKeyBehavior = MissingKeyBehavior.UseFallback,
                        MissingKeyFallback = "FALLBACK"
                    }
                }
            };

            var order = new TestOrder
            {
                LineItems = new List<TestLineItem>
                {
                    new TestLineItem { Sku = "SKU-1", Currency = "USD" }
                }
            };

            var rows = _engine.ParseFlattened(config, order).ToList();
            Assert.Single(rows);
            Assert.Equal("SKU-1,FALLBACK", rows[0]);
        }

        [Fact]
        public void FLAT_15_LookupColumn_Flattened_MissingDictionary_ReturnKey_ReturnsOriginalKey()
        {
            var config = new ParserConfiguration
            {
                GlobalSeparator = ",",
                CollectionExpansion = new CollectionExpansionConfig
                {
                    CollectionPath = "LineItems"
                },
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "Sku", PropertyPath = "${Item}.Sku" },
                    new LookupColumn
                    {
                        Name = "CurNum",
                        SourcePath = "${Item}.Currency",
                        LookupDictionaryName = "NonExistentDict",
                        MissingKeyBehavior = MissingKeyBehavior.ReturnKey,
                        MissingKeyFallback = "FALLBACK"
                    }
                }
            };

            var order = new TestOrder
            {
                LineItems = new List<TestLineItem>
                {
                    new TestLineItem { Sku = "SKU-1", Currency = "USD" }
                }
            };

            var rows = _engine.ParseFlattened(config, order).ToList();
            Assert.Single(rows);
            Assert.Equal("SKU-1,USD", rows[0]);
        }

        [Fact]
        public void FLAT_16_LookupColumn_Flattened_MissingDictionary_ThrowException_ThrowsKeyNotFoundException()
        {
            var config = new ParserConfiguration
            {
                GlobalSeparator = ",",
                CollectionExpansion = new CollectionExpansionConfig
                {
                    CollectionPath = "LineItems"
                },
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "Sku", PropertyPath = "${Item}.Sku" },
                    new LookupColumn
                    {
                        Name = "CurNum",
                        SourcePath = "${Item}.Currency",
                        LookupDictionaryName = "NonExistentDict",
                        MissingKeyBehavior = MissingKeyBehavior.ThrowException,
                        MissingKeyFallback = "FALLBACK"
                    }
                }
            };

            var order = new TestOrder
            {
                LineItems = new List<TestLineItem>
                {
                    new TestLineItem { Sku = "SKU-1", Currency = "USD" }
                }
            };

            Assert.Throws<KeyNotFoundException>(() => _engine.ParseFlattened(config, order).ToList());
        }

        #endregion

        #region Cache Mutation Invalidation Tests

        [Fact]
        public void Cache_LookupDictionaries_InPlaceMutation_InvalidatesPlanAndEmitsNewValue()
        {
            var config = new ParserConfiguration
            {
                LookupDictionaries = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase)
                {
                    ["Dict"] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["Key"] = "OldVal"
                    }
                },
                Columns = new List<ColumnDefinition>
                {
                    new LookupColumn
                    {
                        Name = "Col",
                        SourcePath = "Currency",
                        LookupDictionaryName = "Dict"
                    }
                }
            };

            var item = new TestLineItem { Currency = "Key" };

            // 1. Initial parse produces OldVal
            var result1 = _engine.Parse(config, item);
            Assert.Equal("OldVal", result1);

            // 2. Mutate the existing nested dictionary in place
            config.LookupDictionaries["Dict"]["Key"] = "NewVal";

            // 3. Parse again using the same engine and configuration
            var result2 = _engine.Parse(config, item);
            Assert.Equal("NewVal", result2);
        }

        [Fact]
        public void Cache_EnumValueMap_InPlaceMutation_InvalidatesPlanAndEmitsNewValue()
        {
            var enumCol = new EnumColumn
            {
                Name = "Status",
                PropertyPath = "Status",
                Format = EnumFormat.CustomMap,
                ValueMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                    ["PartiallyFilled"] = "PF"
                }
            };

            var config = new ParserConfiguration
            {
                Columns = new List<ColumnDefinition> { enumCol }
            };

            var item = new TestLineItem { Status = OrderStatus.PartiallyFilled };

            // 1. Initial parse produces PF
            var result1 = _engine.Parse(config, item);
            Assert.Equal("PF", result1);

            // 2. Mutate ValueMap in place
            enumCol.ValueMap["PartiallyFilled"] = "PARTIAL";

            // 3. Parse again using the same engine and configuration
            var result2 = _engine.Parse(config, item);
            Assert.Equal("PARTIAL", result2);
        }

        #endregion
    }
}
