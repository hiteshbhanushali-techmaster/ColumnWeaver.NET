using System;
using System.Collections.Generic;
using ColumnWeaver.NET.Core.Columns;
using ColumnWeaver.NET.Core.ParserConfiguration;
using Xunit;

namespace ColumnWeaver.NET.Tests
{
    public class Phase1CoreDomainTests
    {
        #region ParserConfiguration & Versioning Tests

        [Fact]
        public void ParserConfiguration_DefaultValues_AreCorrect()
        {
            var config = new ParserConfiguration();

            Assert.Equal(2, config.SchemaVersion);
            Assert.Null(config.CollectionExpansion);
            Assert.NotNull(config.LookupDictionaries);
            Assert.Empty(config.LookupDictionaries);
        }

        [Fact]
        public void ParserConfiguration_Clone_CopiesSchemaVersion()
        {
            var config = new ParserConfiguration
            {
                SchemaVersion = 2
            };

            var clone = config.Clone();

            Assert.Equal(2, clone.SchemaVersion);
        }

        [Fact]
        public void ParserConfiguration_Clone_DeepClonesCollectionExpansion()
        {
            var config = new ParserConfiguration
            {
                CollectionExpansion = new CollectionExpansionConfig
                {
                    CollectionPath = "Order.LineItems",
                    ItemAlias = "Line",
                    EmptyBehavior = EmptyCollectionBehavior.Skip,
                    MaxRecordsPerSource = 500
                }
            };

            var clone = config.Clone();

            Assert.NotNull(clone.CollectionExpansion);
            Assert.Equal("Order.LineItems", clone.CollectionExpansion!.CollectionPath);
            Assert.Equal("Line", clone.CollectionExpansion.ItemAlias);
            Assert.Equal(EmptyCollectionBehavior.Skip, clone.CollectionExpansion.EmptyBehavior);
            Assert.Equal(500, clone.CollectionExpansion.MaxRecordsPerSource);

            // Mutating clone must not affect original
            clone.CollectionExpansion.CollectionPath = "Order.Taxes";
            clone.CollectionExpansion.ItemAlias = "Tax";
            clone.CollectionExpansion.EmptyBehavior = EmptyCollectionBehavior.ThrowException;
            clone.CollectionExpansion.MaxRecordsPerSource = 1000;

            Assert.Equal("Order.LineItems", config.CollectionExpansion.CollectionPath);
            Assert.Equal("Line", config.CollectionExpansion.ItemAlias);
            Assert.Equal(EmptyCollectionBehavior.Skip, config.CollectionExpansion.EmptyBehavior);
            Assert.Equal(500, config.CollectionExpansion.MaxRecordsPerSource);
        }

        [Fact]
        public void ParserConfiguration_Clone_WhenCollectionExpansionNull_RemainsNull()
        {
            var config = new ParserConfiguration { CollectionExpansion = null };
            var clone = config.Clone();
            Assert.Null(clone.CollectionExpansion);
        }

        [Fact]
        public void ParserConfiguration_Clone_DeepClonesLookupDictionaries_OuterIndependence()
        {
            var config = new ParserConfiguration();
            config.LookupDictionaries["IsoCurrencies"] = new Dictionary<string, string>
            {
                ["USD"] = "840"
            };

            var clone = config.Clone();

            // Adding a new dictionary to clone must not mutate original
            clone.LookupDictionaries["CountryCodes"] = new Dictionary<string, string>
            {
                ["US"] = "USA"
            };

            Assert.Single(config.LookupDictionaries);
            Assert.DoesNotContain("CountryCodes", config.LookupDictionaries.Keys);
            Assert.Equal(2, clone.LookupDictionaries.Count);
        }

        [Fact]
        public void ParserConfiguration_Clone_DeepClonesLookupDictionaries_InnerIndependence()
        {
            var config = new ParserConfiguration();
            config.LookupDictionaries["IsoCurrencies"] = new Dictionary<string, string>
            {
                ["USD"] = "840",
                ["EUR"] = "978"
            };

            var clone = config.Clone();

            // Modifying an existing key in clone's inner dictionary
            clone.LookupDictionaries["IsoCurrencies"]["USD"] = "999";
            // Adding a new key to clone's inner dictionary
            clone.LookupDictionaries["IsoCurrencies"]["GBP"] = "826";

            // Original inner dictionary must remain completely unchanged
            Assert.Equal("840", config.LookupDictionaries["IsoCurrencies"]["USD"]);
            Assert.False(config.LookupDictionaries["IsoCurrencies"].ContainsKey("GBP"));
            Assert.Equal(2, config.LookupDictionaries["IsoCurrencies"].Count);

            // Clone reflects updates
            Assert.Equal("999", clone.LookupDictionaries["IsoCurrencies"]["USD"]);
            Assert.Equal("826", clone.LookupDictionaries["IsoCurrencies"]["GBP"]);
            Assert.Equal(3, clone.LookupDictionaries["IsoCurrencies"].Count);
        }

        [Fact]
        public void ParserConfiguration_LookupDictionaries_IsCaseInsensitive()
        {
            var config = new ParserConfiguration();
            config.LookupDictionaries["isocurrencies"] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["usd"] = "840"
            };

            // Outer case-insensitivity
            Assert.True(config.LookupDictionaries.ContainsKey("ISOCURRENCIES"));
            Assert.True(config.LookupDictionaries.ContainsKey("IsoCurrencies"));

            // Inner case-insensitivity
            var dict = config.LookupDictionaries["ISOCURRENCIES"];
            Assert.Equal("840", dict["USD"]);
            Assert.Equal("840", dict["usd"]);

            // Preserved after clone
            var clone = config.Clone();
            Assert.True(clone.LookupDictionaries.ContainsKey("IsoCurrencies"));
            Assert.Equal("840", clone.LookupDictionaries["IsoCurrencies"]["USD"]);
            Assert.Equal("840", clone.LookupDictionaries["IsoCurrencies"]["usd"]);
        }

        [Fact]
        public void ParserConfiguration_Snapshot_ProducesIdenticalDeepClone()
        {
            var config = new ParserConfiguration
            {
                SchemaVersion = 2,
                Name = "SnapshotTest",
                CollectionExpansion = new CollectionExpansionConfig { CollectionPath = "Items" }
            };
            config.LookupDictionaries["Test"] = new Dictionary<string, string> { ["A"] = "1" };

            var snapshot = config.Snapshot();

            Assert.Equal(config.SchemaVersion, snapshot.SchemaVersion);
            Assert.Equal(config.Name, snapshot.Name);
            Assert.Equal(config.CollectionExpansion.CollectionPath, snapshot.CollectionExpansion!.CollectionPath);
            Assert.Equal("1", snapshot.LookupDictionaries["Test"]["A"]);

            // Modifying snapshot does not mutate original
            snapshot.SchemaVersion = 3;
            snapshot.LookupDictionaries["Test"]["A"] = "2";
            Assert.Equal(2, config.SchemaVersion);
            Assert.Equal("1", config.LookupDictionaries["Test"]["A"]);
        }

        #endregion

        #region CollectionExpansionConfig Tests

        [Fact]
        public void CollectionExpansionConfig_DefaultValues_AreCorrect()
        {
            var config = new CollectionExpansionConfig();

            Assert.Equal(string.Empty, config.CollectionPath);
            Assert.Equal("Item", config.ItemAlias);
            Assert.Equal(EmptyCollectionBehavior.EmitRowWithNulls, config.EmptyBehavior);
            Assert.Equal(100000, config.MaxRecordsPerSource);
        }

        [Fact]
        public void CollectionExpansionConfig_Clone_ProducesExactIndependentCopy()
        {
            var original = new CollectionExpansionConfig
            {
                CollectionPath = "Order.Lines",
                ItemAlias = "Line",
                EmptyBehavior = EmptyCollectionBehavior.Skip,
                MaxRecordsPerSource = 50000
            };

            var clone = original.Clone();

            Assert.Equal(original.CollectionPath, clone.CollectionPath);
            Assert.Equal(original.ItemAlias, clone.ItemAlias);
            Assert.Equal(original.EmptyBehavior, clone.EmptyBehavior);
            Assert.Equal(original.MaxRecordsPerSource, clone.MaxRecordsPerSource);

            // Independence check
            clone.CollectionPath = "New.Path";
            Assert.Equal("Order.Lines", original.CollectionPath);
        }

        [Fact]
        public void EmptyCollectionBehavior_EnumValues_MatchContract()
        {
            Assert.Equal(0, (int)EmptyCollectionBehavior.EmitRowWithNulls);
            Assert.Equal(1, (int)EmptyCollectionBehavior.Skip);
            Assert.Equal(2, (int)EmptyCollectionBehavior.ThrowException);
        }

        #endregion

        #region EnumColumn & EnumFormat Tests

        [Fact]
        public void EnumColumn_DefaultValues_AreCorrect()
        {
            var column = new EnumColumn();

            Assert.Equal(string.Empty, column.PropertyPath);
            Assert.Equal(EnumFormat.Name, column.Format);
            Assert.Null(column.FallbackValue);
            Assert.NotNull(column.ValueMap);
            Assert.Empty(column.ValueMap);
        }

        [Fact]
        public void EnumColumn_Clone_DeepClonesPropertiesAndValueMap()
        {
            var original = new EnumColumn
            {
                Name = "StatusCol",
                Order = 3,
                IsEnabled = true,
                PropertyPath = "Order.Status",
                Format = EnumFormat.CustomMap,
                FallbackValue = "UNKNOWN",
                ValueMap = new Dictionary<string, string>
                {
                    ["Pending"] = "P",
                    ["Filled"] = "F"
                }
            };

            var clone = (EnumColumn)original.Clone();

            Assert.Equal(original.Id, clone.Id);
            Assert.Equal(original.Name, clone.Name);
            Assert.Equal(original.Order, clone.Order);
            Assert.Equal(original.IsEnabled, clone.IsEnabled);
            Assert.Equal(original.PropertyPath, clone.PropertyPath);
            Assert.Equal(original.Format, clone.Format);
            Assert.Equal(original.FallbackValue, clone.FallbackValue);
            Assert.Equal(2, clone.ValueMap.Count);
            Assert.Equal("P", clone.ValueMap["Pending"]);

            // Mutating clone ValueMap does not affect original
            clone.ValueMap["Pending"] = "PEND";
            clone.ValueMap["Cancelled"] = "C";

            Assert.Equal("P", original.ValueMap["Pending"]);
            Assert.False(original.ValueMap.ContainsKey("Cancelled"));
            Assert.Equal(2, original.ValueMap.Count);

            // Case-insensitivity preserved in clone
            Assert.Equal("PEND", clone.ValueMap["pending"]);
        }

        [Fact]
        public void EnumFormat_EnumValues_MatchContract()
        {
            Assert.Equal(0, (int)EnumFormat.Name);
            Assert.Equal(1, (int)EnumFormat.NumericValue);
            Assert.Equal(2, (int)EnumFormat.CustomMap);
        }

        #endregion

        #region LookupColumn & MissingKeyBehavior Tests

        [Fact]
        public void LookupColumn_DefaultValues_AreCorrect()
        {
            var column = new LookupColumn();

            Assert.Equal(string.Empty, column.SourcePath);
            Assert.Equal(string.Empty, column.LookupDictionaryName);
            Assert.Null(column.MissingKeyFallback);
            Assert.Equal(MissingKeyBehavior.UseFallback, column.MissingKeyBehavior);
        }

        [Fact]
        public void LookupColumn_Clone_DeepClonesProperties()
        {
            var original = new LookupColumn
            {
                Name = "CurrencyLookup",
                Order = 5,
                IsEnabled = true,
                SourcePath = "Trade.Currency",
                LookupDictionaryName = "IsoCurrencies",
                MissingKeyFallback = "000",
                MissingKeyBehavior = MissingKeyBehavior.UseFallback
            };

            var clone = (LookupColumn)original.Clone();

            Assert.Equal(original.Id, clone.Id);
            Assert.Equal(original.Name, clone.Name);
            Assert.Equal(original.Order, clone.Order);
            Assert.Equal(original.IsEnabled, clone.IsEnabled);
            Assert.Equal(original.SourcePath, clone.SourcePath);
            Assert.Equal(original.LookupDictionaryName, clone.LookupDictionaryName);
            Assert.Equal(original.MissingKeyFallback, clone.MissingKeyFallback);
            Assert.Equal(original.MissingKeyBehavior, clone.MissingKeyBehavior);

            // Independence check
            clone.SourcePath = "Trade.Country";
            clone.LookupDictionaryName = "IsoCountries";
            clone.MissingKeyBehavior = MissingKeyBehavior.ThrowException;

            Assert.Equal("Trade.Currency", original.SourcePath);
            Assert.Equal("IsoCurrencies", original.LookupDictionaryName);
            Assert.Equal(MissingKeyBehavior.UseFallback, original.MissingKeyBehavior);
        }

        [Fact]
        public void MissingKeyBehavior_EnumValues_MatchContract()
        {
            Assert.Equal(0, (int)MissingKeyBehavior.UseFallback);
            Assert.Equal(1, (int)MissingKeyBehavior.EmitEmpty);
            Assert.Equal(2, (int)MissingKeyBehavior.ThrowException);
        }

        #endregion

        #region Polymorphic Column Collection Deep Cloning Tests

        [Fact]
        public void ParserConfiguration_Clone_WithAllColumns_DeepClonesCorrectly()
        {
            var config = new ParserConfiguration();
            config.Columns.Add(new PropertyColumn { Name = "Prop", PropertyPath = "Id" });
            config.Columns.Add(new EnumColumn
            {
                Name = "EnumCol",
                PropertyPath = "Status",
                Format = EnumFormat.CustomMap,
                ValueMap = new Dictionary<string, string> { ["A"] = "1" }
            });
            config.Columns.Add(new LookupColumn
            {
                Name = "LookupCol",
                SourcePath = "Code",
                LookupDictionaryName = "Codes"
            });

            var clone = config.Clone();

            Assert.Equal(3, clone.Columns.Count);
            Assert.IsType<PropertyColumn>(clone.Columns[0]);
            Assert.IsType<EnumColumn>(clone.Columns[1]);
            Assert.IsType<LookupColumn>(clone.Columns[2]);

            // Mutating cloned column does not mutate original column
            var clonedEnum = (EnumColumn)clone.Columns[1];
            clonedEnum.ValueMap["A"] = "99";
            clonedEnum.PropertyPath = "NewStatus";

            var origEnum = (EnumColumn)config.Columns[1];
            Assert.Equal("1", origEnum.ValueMap["A"]);
            Assert.Equal("Status", origEnum.PropertyPath);
        }

        #endregion
    }
}
