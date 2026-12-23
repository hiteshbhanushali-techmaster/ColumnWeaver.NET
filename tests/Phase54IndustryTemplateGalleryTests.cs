using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ColumnWeaver.NET;
using ColumnWeaver.NET.Core.Columns;
using ColumnWeaver.NET.Core.Enums;
using ColumnWeaver.NET.Core.Models;
using ColumnWeaver.NET.Core.ParserConfiguration;
using ColumnWeaver.NET.Infrastructure.Serialization;
using ColumnWeaver.NET.Templates;
using ColumnWeaver.Testing;
using ColumnWeaver.Testing.Xunit;
using Xunit;

namespace ColumnWeaver.NET.Tests
{
    public class Phase54IndustryTemplateGalleryTests
    {
        private readonly JsonConfigurationSerializer _serializer = new JsonConfigurationSerializer();

        // ══════════════════════════════════════════════════════════════════════
        // 1. Gallery Catalog & Metadata Integrity
        // ══════════════════════════════════════════════════════════════════════

        [Fact]
        public void Gallery_ContainsExactly13CuratedTemplates_WithUniqueIds()
        {
            var templates = IndustryTemplateGallery.GetAllTemplates();

            Assert.NotNull(templates);
            Assert.Equal(13, templates.Count);

            var idSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var template in templates)
            {
                Assert.False(string.IsNullOrWhiteSpace(template.Id), "Template Id must not be null or whitespace.");
                Assert.False(string.IsNullOrWhiteSpace(template.Name), "Template Name must not be null or whitespace.");
                Assert.False(string.IsNullOrWhiteSpace(template.OutputFormat), "Template OutputFormat must not be null or whitespace.");
                Assert.False(string.IsNullOrWhiteSpace(template.Description), "Template Description must not be null or whitespace.");
                Assert.NotNull(template.Configuration);
                Assert.NotNull(template.SampleInput);
                Assert.NotNull(template.ExpectedOutput);

                bool added = idSet.Add(template.Id);
                Assert.True(added, $"Duplicate template ID found: '{template.Id}'.");
            }
        }

        [Theory]
        [InlineData(TemplateCategory.FinancialMarkets, 4)]
        [InlineData(TemplateCategory.Banking, 2)]
        [InlineData(TemplateCategory.Payments, 1)]
        [InlineData(TemplateCategory.FinancialMessaging, 2)]
        [InlineData(TemplateCategory.Enterprise, 3)]
        [InlineData(TemplateCategory.DataExchange, 1)]
        public void GetByCategory_ReturnsExpectedCount(TemplateCategory category, int expectedCount)
        {
            var templates = IndustryTemplateGallery.GetByCategory(category);

            Assert.NotNull(templates);
            Assert.Equal(expectedCount, templates.Count);
            Assert.All(templates, t => Assert.Equal(category, t.Category));
        }

        [Fact]
        public void GetTemplate_ReturnsMatchingTemplate()
        {
            var tradeTemplate = IndustryTemplateGallery.GetTemplate("fm-trade-record");
            Assert.NotNull(tradeTemplate);
            Assert.Equal("fm-trade-record", tradeTemplate.Id);
            Assert.Equal(TemplateCategory.FinancialMarkets, tradeTemplate.Category);
        }

        [Fact]
        public void GetTemplate_ThrowsKeyNotFound_ForInvalidId()
        {
            Assert.Throws<KeyNotFoundException>(() => IndustryTemplateGallery.GetTemplate("non-existent-id"));
        }

        [Fact]
        public void StandardsInspiredTemplates_HaveComplianceDisclaimers()
        {
            string[] standardsInspiredIds = {
                "nacha-ach-entry-detail",
                "fix-order-single",
                "swift-mt940-statement-line",
                "edi-segment-x12-850-po"
            };

            foreach (var id in standardsInspiredIds)
            {
                var template = IndustryTemplateGallery.GetTemplate(id);
                Assert.False(string.IsNullOrWhiteSpace(template.ComplianceDisclaimer),
                    $"Standards-inspired template '{id}' must specify a clear compliance disclaimer.");
            }
        }

        // ══════════════════════════════════════════════════════════════════════
        // 2. Configuration Validation (Product Validation APIs)
        // ══════════════════════════════════════════════════════════════════════

        [Fact]
        public void All13Templates_ValidateSuccessfully_WithColumnWeaverAssert()
        {
            var templates = IndustryTemplateGallery.GetAllTemplates();

            foreach (var template in templates)
            {
                // Validate schema against sample input type using ColumnWeaverAssert.IsValid
                ColumnWeaverAssert.IsValid(template.Configuration, template.SampleInput.GetType());
            }
        }

        // ══════════════════════════════════════════════════════════════════════
        // 3. Execution & Expected Output Verification
        // ══════════════════════════════════════════════════════════════════════

        [Fact]
        public void All13Templates_ExecuteAndMatchExpectedOutput()
        {
            var templates = IndustryTemplateGallery.GetAllTemplates();

            foreach (var template in templates)
            {
                var client = ColumnWeaverClient.Create(template.Configuration);

                if (template.Configuration.CollectionExpansion != null)
                {
                    var expectedRows = (List<string>)template.ExpectedOutput;
                    ColumnWeaverAssert.FlattenedRecordsEqual(expectedRows, client, template.SampleInput);
                }
                else
                {
                    string actual = client.Parse(template.SampleInput);
                    string expected = (string)template.ExpectedOutput;

                    ColumnWeaverAssert.OutputEquals(expected, actual, null, $"Template '{template.Id}' failed output comparison.");
                }
            }
        }

        // ══════════════════════════════════════════════════════════════════════
        // 4. JSON Serialization Round-Trip Verification
        // ══════════════════════════════════════════════════════════════════════

        [Fact]
        public void All13Templates_JsonRoundTrip_PreservesConfigurationAndExecution()
        {
            var templates = IndustryTemplateGallery.GetAllTemplates();

            foreach (var template in templates)
            {
                string json = _serializer.Serialize(template.Configuration);
                Assert.False(string.IsNullOrWhiteSpace(json));

                var deserialized = _serializer.Deserialize(json);
                Assert.NotNull(deserialized);
                Assert.Equal(template.Configuration.Name, deserialized.Name);
                Assert.Equal(template.Configuration.GlobalSeparator, deserialized.GlobalSeparator);
                Assert.Equal(template.Configuration.Columns.Count, deserialized.Columns.Count);

                // Deserialized config should validate cleanly
                ColumnWeaverAssert.IsValid(deserialized, template.SampleInput.GetType());

                // Deserialized config execution should match expected output
                var client = ColumnWeaverClient.Create(deserialized);
                if (deserialized.CollectionExpansion != null)
                {
                    var expectedRows = (List<string>)template.ExpectedOutput;
                    ColumnWeaverAssert.FlattenedRecordsEqual(expectedRows, client, template.SampleInput);
                }
                else
                {
                    string actual = client.Parse(template.SampleInput);
                    string expected = (string)template.ExpectedOutput;
                    ColumnWeaverAssert.OutputEquals(expected, actual);
                }
            }
        }

        // ══════════════════════════════════════════════════════════════════════
        // 5. Fixed-Width Character Offset Verification
        // ══════════════════════════════════════════════════════════════════════

        [Fact]
        public void FixedWidthTemplates_MatchExactConfiguredWidths()
        {
            // 1. fm-position-record (70 chars)
            var posTemplate = IndustryTemplateGallery.GetTemplate("fm-position-record");
            var posClient = ColumnWeaverClient.Create(posTemplate.Configuration);
            string posOutput = posClient.Parse(posTemplate.SampleInput);
            Assert.Equal(70, posOutput.Length);
            ColumnWeaverAssert.OutputEquals((string)posTemplate.ExpectedOutput, posOutput);

            // 2. bank-account-transaction (64 chars)
            var bankTemplate = IndustryTemplateGallery.GetTemplate("bank-account-transaction");
            var bankClient = ColumnWeaverClient.Create(bankTemplate.Configuration);
            string bankOutput = bankClient.Parse(bankTemplate.SampleInput);
            Assert.Equal(64, bankOutput.Length);
            ColumnWeaverAssert.OutputEquals((string)bankTemplate.ExpectedOutput, bankOutput);

            // 3. nacha-ach-entry-detail (94 chars)
            var nachaTemplate = IndustryTemplateGallery.GetTemplate("nacha-ach-entry-detail");
            var nachaClient = ColumnWeaverClient.Create(nachaTemplate.Configuration);
            string nachaOutput = nachaClient.Parse(nachaTemplate.SampleInput);
            Assert.Equal(94, nachaOutput.Length);
            ColumnWeaverAssert.OutputEquals((string)nachaTemplate.ExpectedOutput, nachaOutput);

            // 4. enterprise-payroll-fixedwidth (60 chars)
            var payrollTemplate = IndustryTemplateGallery.GetTemplate("enterprise-payroll-fixedwidth");
            var payrollClient = ColumnWeaverClient.Create(payrollTemplate.Configuration);
            string payrollOutput = payrollClient.Parse(payrollTemplate.SampleInput);
            Assert.Equal(60, payrollOutput.Length);
            ColumnWeaverAssert.OutputEquals((string)payrollTemplate.ExpectedOutput, payrollOutput);
        }

        // ══════════════════════════════════════════════════════════════════════
        // 6. Banking Collection Expansion & Invariance Verification
        // ══════════════════════════════════════════════════════════════════════

        [Fact]
        public void BankStatement_CollectionExpansion_VerifiesParentInvariance()
        {
            var template = IndustryTemplateGallery.GetTemplate("bank-statement-flattened");
            var client = ColumnWeaverClient.Create(template.Configuration);

            ColumnWeaverAssert.ColumnInvariant(client, template.SampleInput, "AccountNumber", "ACCT-770019");
            ColumnWeaverAssert.ColumnInvariant(client, template.SampleInput, "HolderName", "Apex Capital LLC");

            var rows = client.ParseFlattened(template.SampleInput).ToList();
            ColumnWeaverAssert.RecordCountEquals(2, rows);
            ColumnWeaverAssert.FlattenedRecordsEqual((List<string>)template.ExpectedOutput, client, template.SampleInput);
        }

        // ══════════════════════════════════════════════════════════════════════
        // 7. Checked-In Disk JSON Parity Verification
        // ══════════════════════════════════════════════════════════════════════

        [Fact]
        public void CheckedInJsonFiles_InventoryCount_MatchesCurated13()
        {
            string repoRoot = GetRepoRootDir();
            string templatesDir = Path.Combine(repoRoot, "templates");
            Assert.True(Directory.Exists(templatesDir), $"Directory not found: {templatesDir}");

            var jsonFiles = Directory.GetFiles(templatesDir, "*.json", SearchOption.AllDirectories);
            Assert.Equal(13, jsonFiles.Length);
        }

        [Theory]
        [InlineData("fm-trade-record")]
        [InlineData("fm-order-report")]
        [InlineData("fm-position-record")]
        [InlineData("fm-market-data-snapshot")]
        [InlineData("bank-statement-flattened")]
        [InlineData("bank-account-transaction")]
        [InlineData("nacha-ach-entry-detail")]
        [InlineData("fix-order-single")]
        [InlineData("swift-mt940-statement-line")]
        [InlineData("enterprise-customer-csv")]
        [InlineData("enterprise-product-tsv")]
        [InlineData("enterprise-payroll-fixedwidth")]
        [InlineData("edi-segment-x12-850-po")]
        public void CheckedInJsonFile_MatchesGalleryParity(string templateId)
        {
            var template = IndustryTemplateGallery.GetTemplate(templateId);
            string repoRoot = GetRepoRootDir();
            string relPath = GetTemplateRelativePath(template);
            string filePath = Path.Combine(repoRoot, relPath);

            Assert.True(File.Exists(filePath), $"Checked-in JSON template file missing at '{filePath}'.");

            // 1. Read checked-in JSON directly from disk without writing or regenerating
            string jsonContent = File.ReadAllText(filePath);
            Assert.False(string.IsNullOrWhiteSpace(jsonContent), $"Checked-in file '{relPath}' is empty.");

            // 2. Deserialize using production JSON configuration serializer
            var diskConfig = _serializer.Deserialize(jsonContent);
            Assert.NotNull(diskConfig);

            // 3. Validate using native ColumnWeaver validation API
            ColumnWeaverAssert.IsValid(diskConfig, template.SampleInput.GetType());

            // 4. Execute using sample input and verify expected output
            var client = ColumnWeaverClient.Create(diskConfig);
            if (diskConfig.CollectionExpansion != null)
            {
                var expectedRows = (List<string>)template.ExpectedOutput;
                ColumnWeaverAssert.FlattenedRecordsEqual(expectedRows, client, template.SampleInput);
            }
            else
            {
                string actual = client.Parse(template.SampleInput);
                string expected = (string)template.ExpectedOutput;
                ColumnWeaverAssert.OutputEquals(expected, actual, null, $"Checked-in JSON '{relPath}' output differed from expected gallery output.");
            }

            // 5. Verify semantic configuration parity between in-code gallery entry and checked-in JSON
            AssertConfigurationSemanticParity(template.Configuration, diskConfig);
        }

        private static string GetRepoRootDir()
        {
            string rootDir = AppDomain.CurrentDomain.BaseDirectory;
            while (!string.IsNullOrEmpty(rootDir) && !File.Exists(Path.Combine(rootDir, "ColumnWeaver.NET.sln")))
            {
                var parent = Directory.GetParent(rootDir);
                if (parent == null) break;
                rootDir = parent.FullName;
            }

            Assert.True(File.Exists(Path.Combine(rootDir, "ColumnWeaver.NET.sln")), "Failed to locate repository root directory.");
            return rootDir;
        }

        private static string GetTemplateRelativePath(IndustryTemplate template)
        {
            string categoryDir = template.Category switch
            {
                TemplateCategory.FinancialMarkets => "financial-markets",
                TemplateCategory.Banking => "banking",
                TemplateCategory.Payments => "payments",
                TemplateCategory.FinancialMessaging => "financial-messaging",
                TemplateCategory.Enterprise => "enterprise",
                TemplateCategory.DataExchange => "data-exchange",
                _ => throw new ArgumentOutOfRangeException(nameof(template.Category))
            };

            return Path.Combine("templates", categoryDir, $"{template.Id}.json");
        }

        private static void AssertConfigurationSemanticParity(ParserConfiguration codeConfig, ParserConfiguration diskConfig)
        {
            Assert.Equal(codeConfig.Name, diskConfig.Name);
            Assert.Equal(codeConfig.GlobalSeparator, diskConfig.GlobalSeparator);
            Assert.Equal(codeConfig.AutoSortByOrder, diskConfig.AutoSortByOrder);
            Assert.Equal(codeConfig.PreserveSeparatorForDisabledColumns, diskConfig.PreserveSeparatorForDisabledColumns);

            if (codeConfig.CollectionExpansion == null)
            {
                Assert.Null(diskConfig.CollectionExpansion);
            }
            else
            {
                Assert.NotNull(diskConfig.CollectionExpansion);
                Assert.Equal(codeConfig.CollectionExpansion.CollectionPath, diskConfig.CollectionExpansion.CollectionPath);
                Assert.Equal(codeConfig.CollectionExpansion.ItemAlias, diskConfig.CollectionExpansion.ItemAlias);
                Assert.Equal(codeConfig.CollectionExpansion.EmptyBehavior, diskConfig.CollectionExpansion.EmptyBehavior);
            }

            Assert.Equal(codeConfig.Columns.Count, diskConfig.Columns.Count);

            for (int i = 0; i < codeConfig.Columns.Count; i++)
            {
                var codeCol = codeConfig.Columns[i];
                var diskCol = diskConfig.Columns[i];

                Assert.Equal(codeCol.GetType(), diskCol.GetType());
                Assert.Equal(codeCol.Name, diskCol.Name);
                Assert.Equal(codeCol.Order, diskCol.Order);
                Assert.Equal(codeCol.IsEnabled, diskCol.IsEnabled);
                Assert.Equal(codeCol.SeparatorOverride, diskCol.SeparatorOverride);

                // Specific column types
                if (codeCol is PropertyColumn codeProp && diskCol is PropertyColumn diskProp)
                {
                    Assert.Equal(codeProp.PropertyPath, diskProp.PropertyPath);
                }
                else if (codeCol is FixedTextColumn codeFixed && diskCol is FixedTextColumn diskFixed)
                {
                    Assert.Equal(codeFixed.Text, diskFixed.Text);
                }
                else if (codeCol is FormulaColumn codeFormula && diskCol is FormulaColumn diskFormula)
                {
                    Assert.Equal(codeFormula.Expression, diskFormula.Expression);
                }
                else if (codeCol is ConditionalColumn codeCond && diskCol is ConditionalColumn diskCond)
                {
                    Assert.Equal(codeCond.ConditionExpression, diskCond.ConditionExpression);
                    Assert.Equal(codeCond.TrueValue, diskCond.TrueValue);
                    Assert.Equal(codeCond.FalseValue, diskCond.FalseValue);
                }
                else if (codeCol is EnumColumn codeEnum && diskCol is EnumColumn diskEnum)
                {
                    Assert.Equal(codeEnum.PropertyPath, diskEnum.PropertyPath);
                    Assert.Equal(codeEnum.Format, diskEnum.Format);
                }
                else if (codeCol is LookupColumn codeLookup && diskCol is LookupColumn diskLookup)
                {
                    Assert.Equal(codeLookup.SourcePath, diskLookup.SourcePath);
                    Assert.Equal(codeLookup.LookupDictionaryName, diskLookup.LookupDictionaryName);
                }

                // Formatting parity
                if (codeCol.Formatting != null || diskCol.Formatting != null)
                {
                    var codeFmt = codeCol.Formatting ?? new FormattingOptions();
                    var diskFmt = diskCol.Formatting ?? new FormattingOptions();

                    Assert.Equal(codeFmt.PaddedWidth, diskFmt.PaddedWidth);
                    Assert.Equal(codeFmt.PaddingAlignment, diskFmt.PaddingAlignment);
                    Assert.Equal(codeFmt.PaddingChar, diskFmt.PaddingChar);
                    Assert.Equal(codeFmt.FormatString, diskFmt.FormatString);
                    Assert.Equal(codeFmt.CasingTransform, diskFmt.CasingTransform);
                    Assert.Equal(codeFmt.TrimBehavior, diskFmt.TrimBehavior);
                    Assert.Equal(codeFmt.Prefix, diskFmt.Prefix);
                    Assert.Equal(codeFmt.Suffix, diskFmt.Suffix);
                    Assert.Equal(codeFmt.MaxLength, diskFmt.MaxLength);
                }

                // Null handling parity
                if (codeCol.NullHandling != null || diskCol.NullHandling != null)
                {
                    var codeNull = codeCol.NullHandling ?? new NullHandlingConfig();
                    var diskNull = diskCol.NullHandling ?? new NullHandlingConfig();

                    Assert.Equal(codeNull.Strategy, diskNull.Strategy);
                    Assert.Equal(codeNull.DefaultValue, diskNull.DefaultValue);
                }

                // Replacement rules parity
                Assert.Equal(codeCol.ReplacementRules.Count, diskCol.ReplacementRules.Count);
                for (int r = 0; r < codeCol.ReplacementRules.Count; r++)
                {
                    var codeRule = codeCol.ReplacementRules[r];
                    var diskRule = diskCol.ReplacementRules[r];
                    Assert.Equal(codeRule.SourceValue, diskRule.SourceValue);
                    Assert.Equal(codeRule.TargetValue, diskRule.TargetValue);
                    Assert.Equal(codeRule.IsCaseSensitive, diskRule.IsCaseSensitive);
                    Assert.Equal(codeRule.UseRegex, diskRule.UseRegex);
                }
            }
        }
    }
}
