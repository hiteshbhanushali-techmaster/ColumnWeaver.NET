using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using ColumnWeaver.NET;
using ColumnWeaver.NET.Application.Functions;
using ColumnWeaver.NET.Application.Migration;
using ColumnWeaver.NET.Core.Columns;
using ColumnWeaver.NET.Core.ParserConfiguration;
using ColumnWeaver.NET.Infrastructure;
using ColumnWeaver.NET.Infrastructure.Serialization;
using Xunit;

namespace ColumnWeaver.NET.Tests
{
    public class Phase2MigrationAndFunctionTests
    {
        #region Standard Functions — FormatDate

        [Fact]
        public void FormatDate_WithDateTime_FormatsCorrectly()
        {
            var dt = new DateTime(2026, 11, 3, 14, 30, 0, DateTimeKind.Utc);
            var result = StandardFunctionLibrary.FormatDate(dt, "yyyy-MM-dd HH:mm:ss");
            Assert.Equal("2026-11-03 14:30:00", result);
        }

        [Fact]
        public void FormatDate_WithDateTimeOffset_PreservesOffset()
        {
            var dto = new DateTimeOffset(2026, 11, 3, 14, 30, 0, TimeSpan.FromHours(5.5));
            var result = StandardFunctionLibrary.FormatDate(dto, "yyyy-MM-ddzzz");
            Assert.Equal("2026-11-03+05:30", result);
        }

        [Fact]
        public void FormatDate_WithStringInput_ParsesAndFormatsInvariantly()
        {
            var result = StandardFunctionLibrary.FormatDate("2026-11-03T14:30:00Z", "yyyy/MM/dd");
            Assert.Equal("2026/11/03", result);
        }

        [Fact]
        public void FormatDate_WithNullOrEmpty_ReturnsEmptyString()
        {
            Assert.Equal(string.Empty, StandardFunctionLibrary.FormatDate(null, "yyyy-MM-dd"));
            Assert.Equal(string.Empty, StandardFunctionLibrary.FormatDate(DBNull.Value, "yyyy-MM-dd"));
            Assert.Equal(string.Empty, StandardFunctionLibrary.FormatDate("", "yyyy-MM-dd"));
            Assert.Equal(string.Empty, StandardFunctionLibrary.FormatDate("   ", "yyyy-MM-dd"));
        }

        #endregion

        #region Standard Functions — DateAdd

        [Theory]
        [InlineData("Years", 2, "2028-11-03")]
        [InlineData("year", -1, "2025-11-03")]
        [InlineData("Months", 3, "2027-02-03")]
        [InlineData("month", -2, "2026-09-03")]
        [InlineData("Days", 5, "2026-11-08")]
        [InlineData("day", -3, "2026-10-31")]
        [InlineData("Hours", 10, "2026-11-03 10:00:00")]
        [InlineData("Minutes", 45, "2026-11-03 00:45:00")]
        [InlineData("Seconds", 30, "2026-11-03 00:00:30")]
        public void DateAdd_WithSupportedUnits_CalculatesAccurately(string unit, int count, string expectedPrefix)
        {
            var dt = new DateTime(2026, 11, 3, 0, 0, 0, DateTimeKind.Utc);
            var result = (DateTime)StandardFunctionLibrary.DateAdd(dt, unit, count)!;

            if (unit.Equals("Hours", StringComparison.OrdinalIgnoreCase) ||
                unit.Equals("Minutes", StringComparison.OrdinalIgnoreCase) ||
                unit.Equals("Seconds", StringComparison.OrdinalIgnoreCase))
            {
                Assert.Equal(expectedPrefix, result.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
            }
            else
            {
                Assert.Equal(expectedPrefix, result.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
            }
        }

        [Fact]
        public void DateAdd_WithDateTimeOffset_PreservesOffset()
        {
            var dto = new DateTimeOffset(2026, 11, 3, 12, 0, 0, TimeSpan.FromHours(-5));
            var result = (DateTimeOffset)StandardFunctionLibrary.DateAdd(dto, "days", 2)!;

            Assert.Equal(5, result.Day);
            Assert.Equal(TimeSpan.FromHours(-5), result.Offset);
        }

        [Fact]
        public void DateAdd_WithInvalidInterval_ThrowsArgumentException()
        {
            var dt = new DateTime(2026, 11, 3);
            var ex = Assert.Throws<ArgumentException>(() => StandardFunctionLibrary.DateAdd(dt, "Fortnights", 1));
            Assert.Contains("Invalid interval unit", ex.Message);
        }

        [Fact]
        public void DateAdd_WithNullDate_ReturnsNull()
        {
            Assert.Null(StandardFunctionLibrary.DateAdd(null, "Days", 5));
            Assert.Null(StandardFunctionLibrary.DateAdd(DBNull.Value, "Days", 5));
        }

        #endregion

        #region Standard Functions — DateDiff

        [Fact]
        public void DateDiff_WithDays_CalculatesDifference()
        {
            var start = new DateTime(2026, 11, 1);
            var end = new DateTime(2026, 11, 8);

            long diff = StandardFunctionLibrary.DateDiff("Days", start, end);
            Assert.Equal(7, diff);
        }

        [Fact]
        public void DateDiff_WithMonthsAndYears_CalculatesDifference()
        {
            var start = new DateTime(2024, 5, 1);
            var end = new DateTime(2026, 11, 1);

            Assert.Equal(2, StandardFunctionLibrary.DateDiff("Years", start, end));
            Assert.Equal(30, StandardFunctionLibrary.DateDiff("Months", start, end));
        }

        [Fact]
        public void DateDiff_CaseInsensitiveUnits_WorkIdentically()
        {
            var start = new DateTime(2026, 11, 1, 10, 0, 0);
            var end = new DateTime(2026, 11, 1, 14, 30, 0);

            Assert.Equal(4, StandardFunctionLibrary.DateDiff("hours", start, end));
            Assert.Equal(270, StandardFunctionLibrary.DateDiff("MINUTES", start, end));
            Assert.Equal(16200, StandardFunctionLibrary.DateDiff("Seconds", start, end));
        }

        [Fact]
        public void DateDiff_EndDateBeforeStartDate_ReturnsNegative()
        {
            var start = new DateTime(2026, 11, 8);
            var end = new DateTime(2026, 11, 1);

            Assert.Equal(-7, StandardFunctionLibrary.DateDiff("Days", start, end));
        }

        [Fact]
        public void DateDiff_WithNullInputs_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => StandardFunctionLibrary.DateDiff("Days", null, DateTime.Now));
            Assert.Throws<ArgumentNullException>(() => StandardFunctionLibrary.DateDiff("Days", DateTime.Now, null));
        }

        [Fact]
        public void DateDiff_WithInvalidUnit_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(() => StandardFunctionLibrary.DateDiff("Weeks", DateTime.Now, DateTime.Now));
        }

        [Fact]
        public void DateDiff_IdenticalUtcInstants_DifferentOffsets_ReturnsZeroForAllUnits()
        {
            // Both represent 2026-11-01 23:30:00 UTC
            var dto1 = new DateTimeOffset(2026, 11, 2, 5, 0, 0, TimeSpan.FromHours(5.5));
            var dto2 = new DateTimeOffset(2026, 11, 1, 23, 30, 0, TimeSpan.Zero);

            Assert.Equal(0, StandardFunctionLibrary.DateDiff("Days", dto1, dto2));
            Assert.Equal(0, StandardFunctionLibrary.DateDiff("Hours", dto1, dto2));
            Assert.Equal(0, StandardFunctionLibrary.DateDiff("Minutes", dto1, dto2));
            Assert.Equal(0, StandardFunctionLibrary.DateDiff("Seconds", dto1, dto2));
        }

        [Fact]
        public void DateDiff_TwoMinuteIntervalCrossingUtcMidnight_ReturnsZeroDaysAndTwoMinutes()
        {
            var start = new DateTimeOffset(2026, 11, 1, 23, 59, 0, TimeSpan.Zero);
            var end = new DateTimeOffset(2026, 11, 2, 0, 1, 0, TimeSpan.Zero);

            // Elapsed day requires complete 24-hour period
            Assert.Equal(0, StandardFunctionLibrary.DateDiff("Days", start, end));
            Assert.Equal(0, StandardFunctionLibrary.DateDiff("Hours", start, end));
            Assert.Equal(2, StandardFunctionLibrary.DateDiff("Minutes", start, end));
            Assert.Equal(120, StandardFunctionLibrary.DateDiff("Seconds", start, end));
        }

        [Fact]
        public void DateDiff_Exactly24Hours_ReturnsOneDay()
        {
            var start = new DateTimeOffset(2026, 11, 1, 10, 0, 0, TimeSpan.Zero);
            var end = new DateTimeOffset(2026, 11, 2, 10, 0, 0, TimeSpan.Zero);

            Assert.Equal(1, StandardFunctionLibrary.DateDiff("Days", start, end));
            Assert.Equal(24, StandardFunctionLibrary.DateDiff("Hours", start, end));
        }

        [Fact]
        public void DateDiff_LessThan24Hours_TruncatesTowardZero()
        {
            var start = new DateTimeOffset(2026, 11, 1, 10, 0, 0, TimeSpan.Zero);
            var end = new DateTimeOffset(2026, 11, 2, 9, 59, 0, TimeSpan.Zero); // 23h 59m

            Assert.Equal(0, StandardFunctionLibrary.DateDiff("Days", start, end));
            Assert.Equal(23, StandardFunctionLibrary.DateDiff("Hours", start, end));
            Assert.Equal(1439, StandardFunctionLibrary.DateDiff("Minutes", start, end));
        }

        [Fact]
        public void DateDiff_NegativeIntervals_TruncatesTowardZeroWithNegativeSign()
        {
            var start = new DateTimeOffset(2026, 11, 2, 10, 0, 0, TimeSpan.Zero);
            var end = new DateTimeOffset(2026, 11, 1, 10, 0, 0, TimeSpan.Zero); // -24h

            Assert.Equal(-1, StandardFunctionLibrary.DateDiff("Days", start, end));
            Assert.Equal(-24, StandardFunctionLibrary.DateDiff("Hours", start, end));

            var endPartial = new DateTimeOffset(2026, 11, 1, 10, 1, 0, TimeSpan.Zero); // -23h 59m
            Assert.Equal(0, StandardFunctionLibrary.DateDiff("Days", start, endPartial));
            Assert.Equal(-23, StandardFunctionLibrary.DateDiff("Hours", start, endPartial));
        }

        [Fact]
        public void DateDiff_MixedDateTimeAndDateTimeOffset_CalculatesDeterministically()
        {
            var dtUtc = new DateTime(2026, 11, 1, 12, 0, 0, DateTimeKind.Utc);
            var dto = new DateTimeOffset(2026, 11, 2, 18, 0, 0, TimeSpan.FromHours(6)); // UTC: 12:00:00

            // Exact 24 hours between UTC instants
            Assert.Equal(1, StandardFunctionLibrary.DateDiff("Days", dtUtc, dto));
            Assert.Equal(24, StandardFunctionLibrary.DateDiff("Hours", dtUtc, dto));
        }

        [Fact]
        public void DateDiff_DateTimeUnspecified_TreatedAsInvariantUtcInstant()
        {
            var dtUnspecified1 = new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Unspecified);
            var dtUnspecified2 = new DateTime(2026, 11, 2, 12, 0, 0, DateTimeKind.Unspecified);

            Assert.Equal(1, StandardFunctionLibrary.DateDiff("Days", dtUnspecified1, dtUnspecified2));
            Assert.Equal(36, StandardFunctionLibrary.DateDiff("Hours", dtUnspecified1, dtUnspecified2));
        }

        #endregion

        #region Standard Functions — Round, Ceiling, Floor

        [Fact]
        public void Round_MidpointRoundingAwayFromZero_CommercialRounding()
        {
            Assert.Equal(3m, StandardFunctionLibrary.Round(2.5m, 0));
            Assert.Equal(4m, StandardFunctionLibrary.Round(3.5m, 0));
            Assert.Equal(-3m, StandardFunctionLibrary.Round(-2.5m, 0));
            Assert.Equal(123.46m, StandardFunctionLibrary.Round(123.455m, 2));
            Assert.Equal(123.45m, StandardFunctionLibrary.Round(123.454m, 2));
        }

        [Fact]
        public void Round_WithStringOrObjectInput_ParsesInvariantly()
        {
            Assert.Equal(12.36m, StandardFunctionLibrary.Round("12.355", 2));
            Assert.Equal(0m, StandardFunctionLibrary.Round((object?)null, 2));
            Assert.Equal(0m, StandardFunctionLibrary.Round(DBNull.Value, 2));
        }

        [Fact]
        public void Ceiling_And_Floor_CalculatesCorrectly()
        {
            Assert.Equal(46m, StandardFunctionLibrary.Ceiling(45.1m));
            Assert.Equal(-45m, StandardFunctionLibrary.Ceiling(-45.9m));

            Assert.Equal(45m, StandardFunctionLibrary.Floor(45.9m));
            Assert.Equal(-46m, StandardFunctionLibrary.Floor(-45.1m));

            Assert.Equal(10m, StandardFunctionLibrary.Ceiling("9.2"));
            Assert.Equal(9m, StandardFunctionLibrary.Floor("9.8"));
        }

        #endregion

        #region Standard Functions — Coalesce

        [Fact]
        public void Coalesce_SkipsNullAndEmpty_PreservesWhitespace()
        {
            Assert.Equal("Valid", StandardFunctionLibrary.Coalesce(null, "", DBNull.Value, "Valid", "Fallback"));
            Assert.Equal("   ", StandardFunctionLibrary.Coalesce(null, "", "   ", "Fallback"));
            Assert.Equal(string.Empty, StandardFunctionLibrary.Coalesce(null, "", DBNull.Value));
            Assert.Equal(string.Empty, StandardFunctionLibrary.Coalesce());
        }

        #endregion

        #region Standard Functions — Substring

        [Fact]
        public void Substring_StandardAndBoundaryClamping_NeverThrows()
        {
            // Standard
            Assert.Equal("Col", StandardFunctionLibrary.Substring("ColumnWeaver", 0, 3));
            Assert.Equal("Weaver", StandardFunctionLibrary.Substring("ColumnWeaver", 6, 6));

            // Negative startIndex clamped to 0
            Assert.Equal("Col", StandardFunctionLibrary.Substring("ColumnWeaver", -5, 3));

            // Excessive length clamped to end
            Assert.Equal("Weaver", StandardFunctionLibrary.Substring("ColumnWeaver", 6, 999));

            // Start index at or beyond end
            Assert.Equal(string.Empty, StandardFunctionLibrary.Substring("ColumnWeaver", 50, 5));

            // Negative or zero length
            Assert.Equal(string.Empty, StandardFunctionLibrary.Substring("ColumnWeaver", 2, 0));
            Assert.Equal(string.Empty, StandardFunctionLibrary.Substring("ColumnWeaver", 2, -10));

            // Null or empty string
            Assert.Equal(string.Empty, StandardFunctionLibrary.Substring(null, 0, 5));
            Assert.Equal(string.Empty, StandardFunctionLibrary.Substring("", 0, 5));
        }

        #endregion

        #region Culture Independence Tests

        [Fact]
        public void StandardFunctions_AdhereToInvariantCulture_UnderEuropeanCulture()
        {
            var originalCulture = Thread.CurrentThread.CurrentCulture;
            try
            {
                // German culture uses ',' for decimal separator and '.' for thousand grouping
                Thread.CurrentThread.CurrentCulture = new CultureInfo("de-DE");

                decimal rounded = StandardFunctionLibrary.Round("123.456", 2);
                Assert.Equal(123.46m, rounded);

                string formattedDate = StandardFunctionLibrary.FormatDate(new DateTime(2026, 11, 3), "yyyy-MM-dd");
                Assert.Equal("2026-11-03", formattedDate);
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = originalCulture;
            }
        }

        #endregion

        #region Function Registry & Custom Override Tests

        [Fact]
        public void DefaultFunctionRegistry_HasAllV3FunctionsRegistered()
        {
            var registry = new DefaultFunctionRegistry();
            Assert.True(registry.IsRegistered("FormatDate"));
            Assert.True(registry.IsRegistered("formatdate")); // case-insensitive
            Assert.True(registry.IsRegistered("DateAdd"));
            Assert.True(registry.IsRegistered("DateDiff"));
            Assert.True(registry.IsRegistered("Round"));
            Assert.True(registry.IsRegistered("Ceiling"));
            Assert.True(registry.IsRegistered("Floor"));
            Assert.True(registry.IsRegistered("Coalesce"));
            Assert.True(registry.IsRegistered("Substring"));
        }

        [Fact]
        public void DefaultFunctionRegistry_CustomOverride_OverridesBuiltInFunction()
        {
            var registry = new DefaultFunctionRegistry();

            // Override built-in Round function
            registry.Register("Round", (source, args) => "OVERRIDDEN_ROUND", typeof(string));

            var result = registry.Invoke("round", null, new[] { "123.45" });
            Assert.Equal("OVERRIDDEN_ROUND", result);
        }

        #endregion

        #region Configuration Migration Tests

        [Fact]
        public void MigrationManager_V1Configuration_MigratesToV2()
        {
            var manager = new ConfigurationMigrationManager();
            var v1Config = new ParserConfiguration { Name = "LegacyExport" };
            // Ensure SchemaVersion is 1
            v1Config.SchemaVersion = 1;

            var migrated = manager.MigrateToLatest(v1Config);

            Assert.Equal(2, migrated.SchemaVersion);
            Assert.NotNull(migrated.LookupDictionaries);
            Assert.Null(migrated.CollectionExpansion);
        }

        [Fact]
        public void MigrationManager_V2Configuration_NoOpBypass()
        {
            var manager = new ConfigurationMigrationManager();
            var v2Config = new ParserConfiguration { Name = "ModernExport", SchemaVersion = 2 };

            var result = manager.MigrateToLatest(v2Config);

            Assert.Equal(2, result.SchemaVersion);
        }

        [Fact]
        public void MigrationManager_FutureVersion_ThrowsUnsupportedSchemaVersionException()
        {
            var manager = new ConfigurationMigrationManager();
            var futureConfig = new ParserConfiguration { Name = "FutureExport", SchemaVersion = 99 };

            var ex = Assert.Throws<UnsupportedSchemaVersionException>(() => manager.MigrateToLatest(futureConfig));
            Assert.Equal(99, ex.AttemptedVersion);
            Assert.Equal(ConfigurationMigrationManager.CurrentSchemaVersion, ex.MaximumSupportedVersion);
            Assert.Contains("not supported by this engine version", ex.Message);
        }

        [Fact]
        public void MigrationManager_OperatesOnSnapshot_CallerOriginalRemainsUnmutated()
        {
            var manager = new ConfigurationMigrationManager();
            var original = new ParserConfiguration { Name = "Original", SchemaVersion = 1 };

            var migrated = manager.MigrateToLatest(original);

            // Migrated instance has version 2
            Assert.Equal(2, migrated.SchemaVersion);
            // Original instance MUST remain at version 1
            Assert.Equal(1, original.SchemaVersion);
        }

        [Fact]
        public void RegisterMigration_TargetVersionLessThanOrEqualToSourceVersion_ThrowsArgumentException()
        {
            var manager = new ConfigurationMigrationManager();
            var noopMigration = new FakeMigration(2, 2);
            var backwardMigration = new FakeMigration(2, 1);

            Assert.Throws<ArgumentException>(() => manager.RegisterMigration(noopMigration));
            Assert.Throws<ArgumentException>(() => manager.RegisterMigration(backwardMigration));
        }

        [Fact]
        public void RegisterMigration_NonSequentialStep_ThrowsArgumentException()
        {
            var manager = new ConfigurationMigrationManager();
            var jumpMigration = new FakeMigration(2, 4); // Skips version 3

            Assert.Throws<ArgumentException>(() => manager.RegisterMigration(jumpMigration));
        }

        [Fact]
        public void RegisterMigration_DuplicateSourceRegistration_ThrowsArgumentException()
        {
            var manager = new ConfigurationMigrationManager();
            var duplicate = new FakeMigration(1, 2);

            var ex = Assert.Throws<ArgumentException>(() => manager.RegisterMigration(duplicate));
            Assert.Contains("already been registered", ex.Message);
        }

        [Fact]
        public void MigrateToLatest_MissingIntermediateMigrationStep_ThrowsConfigurationMigrationException()
        {
            var emptyManager = new ConfigurationMigrationManager(registerDefaults: false);
            var config = new ParserConfiguration { SchemaVersion = 1 };

            var ex = Assert.Throws<ConfigurationMigrationException>(() => emptyManager.MigrateToLatest(config));
            Assert.Equal(1, ex.FailedSourceVersion);
            Assert.Contains("No migration registered", ex.Message);
        }

        [Fact]
        public void MigrateToLatest_ValidSequentialMigration_AdvancesCorrectly()
        {
            var manager = new ConfigurationMigrationManager(registerDefaults: false);
            manager.RegisterMigration(new FakeMigration(1, 2));

            var config = new ParserConfiguration { SchemaVersion = 1 };
            var migrated = manager.MigrateToLatest(config);

            Assert.Equal(2, migrated.SchemaVersion);
        }

        [Fact]
        public void MigrateToLatest_MigrationThrowsException_OriginalConfigurationRemainsUnmutated()
        {
            var manager = new ConfigurationMigrationManager(registerDefaults: false);
            manager.RegisterMigration(new ThrowingMigration(1, 2));

            var original = new ParserConfiguration { Name = "OriginalConfig", SchemaVersion = 1 };
            original.LookupDictionaries["Test"] = new Dictionary<string, string> { ["K"] = "V" };

            Assert.Throws<ConfigurationMigrationException>(() => manager.MigrateToLatest(original));

            // Caller's instance is completely untouched
            Assert.Equal(1, original.SchemaVersion);
            Assert.Equal("OriginalConfig", original.Name);
            Assert.True(original.LookupDictionaries.ContainsKey("Test"));
        }

        #endregion

        #region Configuration Creation Semantics & SchemaVersion Tests

        [Fact]
        public void ParserConfiguration_DirectCreation_DefaultsToSchemaVersion2()
        {
            var config = new ParserConfiguration();
            Assert.Equal(2, config.SchemaVersion);
        }

        [Fact]
        public void ParserConfiguration_BuilderCreation_DefaultsToSchemaVersion2()
        {
            var config = ParserConfigurationBuilder.Create()
                .WithName("Test")
                .AddProperty("Col1", "Prop1")
                .Build();

            Assert.Equal(2, config.SchemaVersion);
        }

        [Fact]
        public void ParserConfiguration_ExplicitV1_RemainsV1_EvenWithV2FeaturesPopulated()
        {
            var config = new ParserConfiguration
            {
                SchemaVersion = 1,
                CollectionExpansion = new CollectionExpansionConfig { CollectionPath = "Items" }
            };
            config.LookupDictionaries["Currencies"] = new Dictionary<string, string> { ["USD"] = "840" };
            config.Columns.Add(new EnumColumn { Name = "Status", PropertyPath = "OrderStatus" });

            // Explicit V1 must strictly remain V1!
            Assert.Equal(1, config.SchemaVersion);
        }

        [Fact]
        public void ParserConfiguration_ExplicitV2_RemainsV2()
        {
            var config = new ParserConfiguration { SchemaVersion = 2 };
            Assert.Equal(2, config.SchemaVersion);
        }

        #endregion

        #region Serialization & Comparer Preservation Tests (JSON and XML)

        [Fact]
        public void JsonConfigurationSerializer_LegacyJsonWithoutSchemaVersion_DeserializesToV1_AndMigratesToV2()
        {
            var serializer = new JsonConfigurationSerializer();
            var manager = new ConfigurationMigrationManager();

            // Legacy JSON strictly omits "SchemaVersion"
            string legacyJson = @"{
  ""Name"": ""LegacyOrderExport"",
  ""GlobalSeparator"": "","",
  ""Columns"": [
    {
      ""columnType"": ""Property"",
      ""Name"": ""OrderId"",
      ""PropertyPath"": ""Id""
    }
  ]
}";

            var deserialized = serializer.Deserialize(legacyJson);

            // Legacy configuration deserializes as SchemaVersion 1
            Assert.Equal(1, deserialized.SchemaVersion);

            // Migration manager upgrades to SchemaVersion 2
            var migrated = manager.MigrateToLatest(deserialized);
            Assert.Equal(2, migrated.SchemaVersion);
        }

        [Fact]
        public void XmlConfigurationSerializer_LegacyXmlWithoutSchemaVersion_DeserializesToV1_AndMigratesToV2()
        {
            var serializer = new XmlConfigurationSerializer();
            var manager = new ConfigurationMigrationManager();

            string legacyXml = @"<ParserConfiguration xmlns:i=""http://www.w3.org/2001/XMLSchema-instance"" xmlns=""http://schemas.datacontract.org/2004/07/ColumnWeaver.NET.Core.ParserConfiguration"">
  <Name>LegacyXmlConfig</Name>
  <GlobalSeparator>|</GlobalSeparator>
  <Columns xmlns:d2p1=""http://schemas.datacontract.org/2004/07/ColumnWeaver.NET.Core.Columns"">
    <d2p1:ColumnDefinition i:type=""d2p1:PropertyColumn"">
      <d2p1:Name>Col1</d2p1:Name>
      <d2p1:PropertyPath>Prop1</d2p1:PropertyPath>
    </d2p1:ColumnDefinition>
  </Columns>
</ParserConfiguration>";

            var deserialized = serializer.Deserialize(legacyXml);
            Assert.Equal(1, deserialized.SchemaVersion);

            var migrated = manager.MigrateToLatest(deserialized);
            Assert.Equal(2, migrated.SchemaVersion);
        }

        [Fact]
        public void JsonConfigurationSerializer_ExplicitV1AndV2_PreservesSchemaVersion()
        {
            var serializer = new JsonConfigurationSerializer();

            var v1 = serializer.Deserialize(@"{ ""SchemaVersion"": 1, ""Name"": ""V1"" }");
            Assert.Equal(1, v1.SchemaVersion);

            var v2 = serializer.Deserialize(@"{ ""SchemaVersion"": 2, ""Name"": ""V2"" }");
            Assert.Equal(2, v2.SchemaVersion);
        }

        [Fact]
        public void XmlConfigurationSerializer_ExplicitV1AndV2_PreservesSchemaVersion()
        {
            var serializer = new XmlConfigurationSerializer();

            string xmlV1 = @"<ParserConfiguration xmlns:i=""http://www.w3.org/2001/XMLSchema-instance"" xmlns=""http://schemas.datacontract.org/2004/07/ColumnWeaver.NET.Core.ParserConfiguration"">
  <SchemaVersion>1</SchemaVersion>
  <Name>V1</Name>
</ParserConfiguration>";
            var v1 = serializer.Deserialize(xmlV1);
            Assert.Equal(1, v1.SchemaVersion);

            string xmlV2 = @"<ParserConfiguration xmlns:i=""http://www.w3.org/2001/XMLSchema-instance"" xmlns=""http://schemas.datacontract.org/2004/07/ColumnWeaver.NET.Core.ParserConfiguration"">
  <SchemaVersion>2</SchemaVersion>
  <Name>V2</Name>
</ParserConfiguration>";
            var v2 = serializer.Deserialize(xmlV2);
            Assert.Equal(2, v2.SchemaVersion);
        }

        [Fact]
        public void LookupDictionaries_CaseInsensitiveComparers_PreservedAcrossJsonRoundTrip()
        {
            var serializer = new JsonConfigurationSerializer();
            var config = new ParserConfiguration { Name = "JsonCaseTest" };
            config.LookupDictionaries["Currencies"] = new Dictionary<string, string> { ["USD"] = "840", ["EUR"] = "978" };

            string json = serializer.Serialize(config);
            var deserialized = serializer.Deserialize(json);

            // Outer dictionary case-insensitivity
            Assert.True(deserialized.LookupDictionaries.ContainsKey("currencies"));
            Assert.True(deserialized.LookupDictionaries.ContainsKey("CURRENCIES"));

            // Inner dictionary case-insensitivity
            var inner = deserialized.LookupDictionaries["currencies"];
            Assert.True(inner.ContainsKey("usd"));
            Assert.True(inner.ContainsKey("USD"));
            Assert.True(inner.ContainsKey("Usd"));
            Assert.Equal("840", inner["usd"]);
        }

        [Fact]
        public void LookupDictionaries_CaseInsensitiveComparers_PreservedAcrossXmlRoundTrip()
        {
            var serializer = new XmlConfigurationSerializer();
            var config = new ParserConfiguration { Name = "XmlCaseTest" };
            config.LookupDictionaries["Currencies"] = new Dictionary<string, string> { ["USD"] = "840", ["EUR"] = "978" };

            string xml = serializer.Serialize(config);
            var deserialized = serializer.Deserialize(xml);

            // Outer dictionary case-insensitivity
            Assert.True(deserialized.LookupDictionaries.ContainsKey("currencies"));
            Assert.True(deserialized.LookupDictionaries.ContainsKey("CURRENCIES"));

            // Inner dictionary case-insensitivity
            var inner = deserialized.LookupDictionaries["currencies"];
            Assert.True(inner.ContainsKey("usd"));
            Assert.True(inner.ContainsKey("USD"));
            Assert.True(inner.ContainsKey("Usd"));
            Assert.Equal("840", inner["usd"]);
        }

        [Fact]
        public void LookupDictionaries_CaseInsensitiveComparers_PreservedAcrossCloningAndPropertyAssignment()
        {
            var config = new ParserConfiguration();
            // Direct assignment with default (case-sensitive) dictionary
            var rawOuter = new Dictionary<string, Dictionary<string, string>>
            {
                ["Rates"] = new Dictionary<string, string> { ["TAX"] = "0.20" }
            };
            config.LookupDictionaries = rawOuter;

            // Setter must have normalized both
            Assert.True(config.LookupDictionaries.ContainsKey("rates"));
            Assert.True(config.LookupDictionaries["rates"].ContainsKey("tax"));

            // Clone must preserve case-insensitivity and mutation independence
            var clone = config.Clone();
            Assert.True(clone.LookupDictionaries.ContainsKey("rates"));
            Assert.True(clone.LookupDictionaries["rates"].ContainsKey("tax"));

            clone.LookupDictionaries["rates"]["tax"] = "0.25";
            Assert.Equal("0.20", config.LookupDictionaries["rates"]["tax"]); // clone mutation does not touch original
        }

        [Fact]
        public void LookupDictionaries_CaseInsensitiveComparers_PreservedAcrossMigration()
        {
            var manager = new ConfigurationMigrationManager();
            var v1 = new ParserConfiguration { SchemaVersion = 1 };
            v1.LookupDictionaries["Units"] = new Dictionary<string, string> { ["KG"] = "Kilogram" };

            var migrated = manager.MigrateToLatest(v1);

            Assert.Equal(2, migrated.SchemaVersion);
            Assert.True(migrated.LookupDictionaries.ContainsKey("units"));
            Assert.True(migrated.LookupDictionaries["units"].ContainsKey("kg"));
            Assert.Equal("Kilogram", migrated.LookupDictionaries["units"]["kg"]);
        }

        #endregion

        #region Defensive Cloning & Malformed Lookup Dictionaries Tests

        [Fact]
        public void ParserConfiguration_Clone_SafelyHandlesNullInnerDictionary()
        {
            var config = new ParserConfiguration();
            // Intentionally inject a null inner dictionary
            config.LookupDictionaries["MalformedDict"] = null!;

            // Cloning must NOT throw NullReferenceException
            var clone = config.Clone();

            Assert.NotNull(clone.LookupDictionaries);
            Assert.True(clone.LookupDictionaries.ContainsKey("MalformedDict"));
            Assert.NotNull(clone.LookupDictionaries["MalformedDict"]);
            Assert.Empty(clone.LookupDictionaries["MalformedDict"]);
        }

        [Fact]
        public void ParserConfiguration_Clone_SafelyHandlesNullOuterDictionaryAssignment()
        {
            var config = new ParserConfiguration();
            config.LookupDictionaries = null!;

            var clone = config.Clone();

            Assert.NotNull(clone.LookupDictionaries);
            Assert.Empty(clone.LookupDictionaries);
        }

        #endregion
    }

    internal class FakeMigration : IConfigurationMigration
    {
        public int SourceVersion { get; }
        public int TargetVersion { get; }

        public FakeMigration(int source, int target)
        {
            SourceVersion = source;
            TargetVersion = target;
        }

        public void Migrate(ParserConfiguration configuration)
        {
            configuration.SchemaVersion = TargetVersion;
        }
    }

    internal class ThrowingMigration : IConfigurationMigration
    {
        public int SourceVersion { get; }
        public int TargetVersion { get; }

        public ThrowingMigration(int source, int target)
        {
            SourceVersion = source;
            TargetVersion = target;
        }

        public void Migrate(ParserConfiguration configuration)
        {
            throw new InvalidOperationException("Simulated migration failure");
        }
    }
}
