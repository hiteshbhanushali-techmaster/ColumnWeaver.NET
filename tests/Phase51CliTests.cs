using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using ColumnWeaver.NET.CLI;
using ColumnWeaver.NET.Core.Columns;
using ColumnWeaver.NET.Core.ParserConfiguration;
using ColumnWeaver.NET.Infrastructure.Serialization;
using Newtonsoft.Json.Linq;
using Xunit;

namespace ColumnWeaver.NET.Tests
{
    public class Phase51CliTests : IDisposable
    {
        private readonly List<string> _tempFiles = new List<string>();

        public void Dispose()
        {
            foreach (var file in _tempFiles)
            {
                try
                {
                    if (File.Exists(file))
                        File.Delete(file);
                }
                catch { }
            }
        }

        private string CreateTempFile(string content, string extension = ".json")
        {
            var path = Path.Combine(Path.GetTempPath(), $"cw_test_{Guid.NewGuid():N}{extension}");
            File.WriteAllText(path, content, Encoding.UTF8);
            _tempFiles.Add(path);
            return path;
        }

        private string CreateSimpleConfigJson(string separator = "|")
        {
            var config = new ParserConfiguration
            {
                Name = "CliSimpleSchema",
                GlobalSeparator = separator,
                SchemaVersion = 2,
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "Id", PropertyPath = "id", Order = 0 },
                    new PropertyColumn { Name = "Name", PropertyPath = "name", Order = 1 }
                }
            };

            return new JsonConfigurationSerializer().Serialize(config);
        }

        private string CreateCollectionExpansionConfigJson()
        {
            var config = new ParserConfiguration
            {
                Name = "CliOrderFlattenSchema",
                GlobalSeparator = "|",
                SchemaVersion = 2,
                CollectionExpansion = new CollectionExpansionConfig
                {
                    CollectionPath = "items",
                    ItemAlias = "item",
                    EmptyBehavior = EmptyCollectionBehavior.Skip
                },
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "OrderId", PropertyPath = "orderId", Order = 0 },
                    new PropertyColumn { Name = "Sku", PropertyPath = "item.sku", Order = 1 },
                    new PropertyColumn { Name = "Qty", PropertyPath = "item.qty", Order = 2 }
                }
            };

            return new JsonConfigurationSerializer().Serialize(config);
        }

        #region 1. Help, Version & Command-Line Argument Tests

        [Theory]
        [InlineData("help")]
        [InlineData("--help")]
        [InlineData("-h")]
        public void Help_Command_OutputsHelpText_AndReturnsSuccess(string helpArg)
        {
            using var inReader = new StringReader(string.Empty);
            using var outWriter = new StringWriter();
            using var errWriter = new StringWriter();

            int exitCode = CliApp.Run(new[] { helpArg }, inReader, outWriter, errWriter);

            Assert.Equal(ExitCodes.Success, exitCode);
            var output = outWriter.ToString();
            Assert.Contains("ColumnWeaver.NET CLI", output);
            Assert.Contains("USAGE:", output);
            Assert.Contains("COMMANDS:", output);
            Assert.Contains("TRANSFORM OPTIONS:", output);
            Assert.Contains("VALIDATE OPTIONS:", output);
            Assert.Contains("EXIT CODES:", output);
            Assert.Contains("EXAMPLES:", output);
            Assert.Empty(errWriter.ToString());
        }

        [Theory]
        [InlineData("version")]
        [InlineData("--version")]
        [InlineData("-v")]
        public void Version_Command_OutputsVersionInfo_AndReturnsSuccess(string versionArg)
        {
            using var inReader = new StringReader(string.Empty);
            using var outWriter = new StringWriter();
            using var errWriter = new StringWriter();

            int exitCode = CliApp.Run(new[] { versionArg }, inReader, outWriter, errWriter);

            Assert.Equal(ExitCodes.Success, exitCode);
            var output = outWriter.ToString();
            Assert.Contains("ColumnWeaver.NET CLI v", output);
            Assert.Contains("Licensed under AGPL-3.0-or-later", output);
            Assert.Empty(errWriter.ToString());
        }

        [Fact]
        public void NoArguments_ReturnsCommandLineError_WithUsageGuidance()
        {
            using var inReader = new StringReader(string.Empty);
            using var outWriter = new StringWriter();
            using var errWriter = new StringWriter();

            int exitCode = CliApp.Run(new string[0], inReader, outWriter, errWriter);

            Assert.Equal(ExitCodes.CommandLineError, exitCode);
            var error = errWriter.ToString();
            Assert.Contains("No command specified", error);
            Assert.Contains("columnweaver help", error);
            Assert.Empty(outWriter.ToString());
        }

        [Fact]
        public void UnknownCommand_ReturnsCommandLineError()
        {
            using var inReader = new StringReader(string.Empty);
            using var outWriter = new StringWriter();
            using var errWriter = new StringWriter();

            int exitCode = CliApp.Run(new[] { "nonexistent_command" }, inReader, outWriter, errWriter);

            Assert.Equal(ExitCodes.CommandLineError, exitCode);
            var error = errWriter.ToString();
            Assert.Contains("Unknown command or option 'nonexistent_command'", error);
            Assert.Empty(outWriter.ToString());
        }

        [Fact]
        public void Transform_MissingConfigOption_ReturnsCommandLineError()
        {
            using var inReader = new StringReader(string.Empty);
            using var outWriter = new StringWriter();
            using var errWriter = new StringWriter();

            int exitCode = CliApp.Run(new[] { "transform" }, inReader, outWriter, errWriter);

            Assert.Equal(ExitCodes.CommandLineError, exitCode);
            var error = errWriter.ToString();
            Assert.Contains("Missing required option '--config <path>'", error);
            Assert.Empty(outWriter.ToString());
        }

        [Fact]
        public void Transform_MissingOptionValue_ReturnsCommandLineError()
        {
            using var inReader = new StringReader(string.Empty);
            using var outWriter = new StringWriter();
            using var errWriter = new StringWriter();

            int exitCode = CliApp.Run(new[] { "transform", "--config" }, inReader, outWriter, errWriter);

            Assert.Equal(ExitCodes.CommandLineError, exitCode);
            var error = errWriter.ToString();
            Assert.Contains("Option '--config' requires a value", error);
        }

        [Fact]
        public void Transform_UnrecognizedOption_ReturnsCommandLineError()
        {
            using var inReader = new StringReader(string.Empty);
            using var outWriter = new StringWriter();
            using var errWriter = new StringWriter();

            int exitCode = CliApp.Run(new[] { "transform", "-c", "dummy.json", "--unknown-flag" }, inReader, outWriter, errWriter);

            Assert.Equal(ExitCodes.CommandLineError, exitCode);
            var error = errWriter.ToString();
            Assert.Contains("Unrecognized option '--unknown-flag'", error);
        }

        #endregion

        #region 2. File & I/O Error Tests

        [Fact]
        public void Transform_MissingConfigFile_ReturnsFileIoError()
        {
            using var inReader = new StringReader("[]");
            using var outWriter = new StringWriter();
            using var errWriter = new StringWriter();

            int exitCode = CliApp.Run(new[] { "transform", "-c", "this_file_does_not_exist_xyz123.json" }, inReader, outWriter, errWriter);

            Assert.Equal(ExitCodes.FileIoError, exitCode);
            var error = errWriter.ToString();
            Assert.Contains("File error:", error);
            Assert.Empty(outWriter.ToString());
        }

        [Fact]
        public void Transform_MissingInputFile_ReturnsFileIoError()
        {
            var configPath = CreateTempFile(CreateSimpleConfigJson());
            using var inReader = new StringReader(string.Empty);
            using var outWriter = new StringWriter();
            using var errWriter = new StringWriter();

            int exitCode = CliApp.Run(new[] { "transform", "-c", configPath, "-i", "missing_input_file_987.json" }, inReader, outWriter, errWriter);

            Assert.Equal(ExitCodes.FileIoError, exitCode);
            var error = errWriter.ToString();
            Assert.Contains("Input file not found", error);
            Assert.Empty(outWriter.ToString());
        }

        #endregion

        #region 3. Configuration & Validation Tests

        [Fact]
        public void Transform_InvalidConfigJsonSyntax_ReturnsConfigurationError()
        {
            var badConfigPath = CreateTempFile("{ not valid json content [[{{");
            using var inReader = new StringReader("[]");
            using var outWriter = new StringWriter();
            using var errWriter = new StringWriter();

            int exitCode = CliApp.Run(new[] { "transform", "-c", badConfigPath }, inReader, outWriter, errWriter);

            Assert.Equal(ExitCodes.ConfigurationError, exitCode);
            var error = errWriter.ToString();
            Assert.Contains("Configuration error:", error);
            Assert.Empty(outWriter.ToString());
        }

        [Fact]
        public void Transform_InvalidConfigValidation_DuplicateColumns_ReturnsConfigurationError()
        {
            var badConfig = new ParserConfiguration
            {
                Name = "DuplicateColumnSchema",
                SchemaVersion = 2,
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "DupCol", PropertyPath = "a", Order = 0 },
                    new PropertyColumn { Name = "DupCol", PropertyPath = "b", Order = 1 }
                }
            };
            var configPath = CreateTempFile(new JsonConfigurationSerializer().Serialize(badConfig));

            using var inReader = new StringReader("[]");
            using var outWriter = new StringWriter();
            using var errWriter = new StringWriter();

            int exitCode = CliApp.Run(new[] { "transform", "-c", configPath }, inReader, outWriter, errWriter);

            Assert.Equal(ExitCodes.ConfigurationError, exitCode);
            var error = errWriter.ToString();
            Assert.Contains("is not valid for execution", error);
            Assert.Contains("[ERROR]", error);
            Assert.Empty(outWriter.ToString());
        }

        [Fact]
        public void Validate_ValidConfig_ReturnsSuccess()
        {
            var configPath = CreateTempFile(CreateSimpleConfigJson());
            using var inReader = new StringReader(string.Empty);
            using var outWriter = new StringWriter();
            using var errWriter = new StringWriter();

            int exitCode = CliApp.Run(new[] { "validate", "-c", configPath }, inReader, outWriter, errWriter);

            Assert.Equal(ExitCodes.Success, exitCode);
            var output = outWriter.ToString();
            Assert.Contains("is valid", output);
            Assert.Empty(errWriter.ToString());
        }

        [Fact]
        public void Validate_InvalidConfig_ReturnsConfigurationError()
        {
            var badConfig = new ParserConfiguration
            {
                Name = "InvalidSchema",
                SchemaVersion = 2,
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "SameName", PropertyPath = "x", Order = 0 },
                    new PropertyColumn { Name = "SameName", PropertyPath = "y", Order = 1 }
                }
            };
            var configPath = CreateTempFile(new JsonConfigurationSerializer().Serialize(badConfig));

            using var inReader = new StringReader(string.Empty);
            using var outWriter = new StringWriter();
            using var errWriter = new StringWriter();

            int exitCode = CliApp.Run(new[] { "validate", "-c", configPath }, inReader, outWriter, errWriter);

            Assert.Equal(ExitCodes.ConfigurationError, exitCode);
            var error = errWriter.ToString();
            Assert.Contains("has validation issues", error);
            Assert.Contains("[ERROR]", error);
        }

        [Fact]
        public void Validate_JsonFlag_EmitsStructuredJsonValidationResult()
        {
            var configPath = CreateTempFile(CreateSimpleConfigJson());
            using var inReader = new StringReader(string.Empty);
            using var outWriter = new StringWriter();
            using var errWriter = new StringWriter();

            int exitCode = CliApp.Run(new[] { "validate", "-c", configPath, "--json" }, inReader, outWriter, errWriter);

            Assert.Equal(ExitCodes.Success, exitCode);
            var output = outWriter.ToString();
            var jObj = JObject.Parse(output);
            Assert.True(jObj.Value<bool>("isValid"));
            Assert.Equal("CliSimpleSchema", jObj.Value<string>("configurationName"));
            Assert.Equal(0, jObj.Value<int>("errorCount"));
            Assert.Empty(errWriter.ToString());
        }

        #endregion

        #region 4. Input Formats: JSON Array, JSON Lines (NDJSON), Single Object

        [Fact]
        public void Transform_JsonArrayInput_TransformsAllRecords()
        {
            var configPath = CreateTempFile(CreateSimpleConfigJson());
            var jsonInput = "[ {\"id\": 1, \"name\": \"Alpha\"}, {\"id\": 2, \"name\": \"Beta\"}, {\"id\": 3, \"name\": \"Gamma\"} ]";

            using var inReader = new StringReader(jsonInput);
            using var outWriter = new StringWriter();
            using var errWriter = new StringWriter();

            int exitCode = CliApp.Run(new[] { "transform", "-c", configPath, "-i", "-", "-o", "-" }, inReader, outWriter, errWriter);

            Assert.Equal(ExitCodes.Success, exitCode);
            var lines = outWriter.ToString().Trim().Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
            Assert.Equal(3, lines.Length);
            Assert.Equal("1|Alpha", lines[0]);
            Assert.Equal("2|Beta", lines[1]);
            Assert.Equal("3|Gamma", lines[2]);
            Assert.Empty(errWriter.ToString());
        }

        [Fact]
        public void Transform_JsonLinesInput_TransformsAllRecords()
        {
            var configPath = CreateTempFile(CreateSimpleConfigJson());
            var jsonLines = "{\"id\": 10, \"name\": \"Ten\"}\n{\"id\": 20, \"name\": \"Twenty\"}\n{\"id\": 30, \"name\": \"Thirty\"}\n";

            using var inReader = new StringReader(jsonLines);
            using var outWriter = new StringWriter();
            using var errWriter = new StringWriter();

            int exitCode = CliApp.Run(new[] { "transform", "-c", configPath }, inReader, outWriter, errWriter);

            Assert.Equal(ExitCodes.Success, exitCode);
            var lines = outWriter.ToString().Trim().Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
            Assert.Equal(3, lines.Length);
            Assert.Equal("10|Ten", lines[0]);
            Assert.Equal("20|Twenty", lines[1]);
            Assert.Equal("30|Thirty", lines[2]);
            Assert.Empty(errWriter.ToString());
        }

        [Fact]
        public void Transform_SingleJsonObjectInput_TransformsSingleRecord()
        {
            var configPath = CreateTempFile(CreateSimpleConfigJson());
            var singleJson = "{\"id\": 99, \"name\": \"SinglePoco\"}";

            using var inReader = new StringReader(singleJson);
            using var outWriter = new StringWriter();
            using var errWriter = new StringWriter();

            int exitCode = CliApp.Run(new[] { "transform", "-c", configPath }, inReader, outWriter, errWriter);

            Assert.Equal(ExitCodes.Success, exitCode);
            var output = outWriter.ToString().Trim();
            Assert.Equal("99|SinglePoco", output);
            Assert.Empty(errWriter.ToString());
        }

        [Fact]
        public void Transform_EmptyInput_ProducesEmptyOutput_AndReturnsSuccess()
        {
            var configPath = CreateTempFile(CreateSimpleConfigJson());

            using var inReader = new StringReader(string.Empty);
            using var outWriter = new StringWriter();
            using var errWriter = new StringWriter();

            int exitCode = CliApp.Run(new[] { "transform", "-c", configPath }, inReader, outWriter, errWriter);

            Assert.Equal(ExitCodes.Success, exitCode);
            Assert.Empty(outWriter.ToString());
            Assert.Empty(errWriter.ToString());
        }

        #endregion

        #region 5. Piping, Stdin/Stdout & Telemetry

        [Fact]
        public void Transform_Piping_StdoutHasDataOnly_StderrHasTelemetryWhenRequested()
        {
            var configPath = CreateTempFile(CreateSimpleConfigJson());
            var input = "[ {\"id\": 100, \"name\": \"DataPiped\"} ]";

            using var inReader = new StringReader(input);
            using var outWriter = new StringWriter();
            using var errWriter = new StringWriter();

            int exitCode = CliApp.Run(new[] { "transform", "-c", configPath, "--report-stats" }, inReader, outWriter, errWriter);

            Assert.Equal(ExitCodes.Success, exitCode);
            Assert.Equal("100|DataPiped", outWriter.ToString().Trim());

            var stderr = errWriter.ToString();
            Assert.Contains("[ColumnWeaver CLI] Transformation completed successfully.", stderr);
            Assert.Contains("Records transformed : 1", stderr);
            Assert.Contains("Throughput", stderr);
        }

        [Fact]
        public void Transform_FileToFile_TransformsSuccessfully()
        {
            var configPath = CreateTempFile(CreateSimpleConfigJson());
            var inputPath = CreateTempFile("[ {\"id\": 501, \"name\": \"FileIn\"} ]");
            var outputPath = Path.Combine(Path.GetTempPath(), $"cw_out_{Guid.NewGuid():N}.txt");
            _tempFiles.Add(outputPath);

            using var inReader = new StringReader(string.Empty);
            using var outWriter = new StringWriter();
            using var errWriter = new StringWriter();

            int exitCode = CliApp.Run(new[] { "transform", "-c", configPath, "-i", inputPath, "-o", outputPath }, inReader, outWriter, errWriter);

            Assert.Equal(ExitCodes.Success, exitCode);
            Assert.True(File.Exists(outputPath));
            var fileContent = File.ReadAllText(outputPath).Trim();
            Assert.Equal("501|FileIn", fileContent);
        }

        #endregion

        #region 6. Transformation Errors & Collection Expansion

        [Fact]
        public void Transform_MalformedJsonInput_ReturnsTransformationError()
        {
            var configPath = CreateTempFile(CreateSimpleConfigJson());
            var malformedJson = "[ {\"id\": 1, \"name\": \"IncompleteTruncated";

            using var inReader = new StringReader(malformedJson);
            using var outWriter = new StringWriter();
            using var errWriter = new StringWriter();

            int exitCode = CliApp.Run(new[] { "transform", "-c", configPath }, inReader, outWriter, errWriter);

            Assert.Equal(ExitCodes.TransformationError, exitCode);
            var error = errWriter.ToString();
            Assert.Contains("Malformed JSON input", error);
        }

        [Fact]
        public void Transform_CollectionExpansion_ExpandsChildRowsCorrectly()
        {
            var configPath = CreateTempFile(CreateCollectionExpansionConfigJson());
            var orderJson = @"{
                ""orderId"": ""ORD-88"",
                ""items"": [
                    { ""sku"": ""SKU-A"", ""qty"": 3 },
                    { ""sku"": ""SKU-B"", ""qty"": 12 },
                    { ""sku"": ""SKU-C"", ""qty"": 1 }
                ]
            }";

            using var inReader = new StringReader(orderJson);
            using var outWriter = new StringWriter();
            using var errWriter = new StringWriter();

            int exitCode = CliApp.Run(new[] { "transform", "-c", configPath }, inReader, outWriter, errWriter);

            Assert.Equal(ExitCodes.Success, exitCode);
            var lines = outWriter.ToString().Trim().Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
            Assert.Equal(3, lines.Length);
            Assert.Equal("ORD-88|SKU-A|3", lines[0]);
            Assert.Equal("ORD-88|SKU-B|12", lines[1]);
            Assert.Equal("ORD-88|SKU-C|1", lines[2]);
        }

        [Fact]
        public void Transform_XmlConfiguration_LoadsAndTransformsCorrectly()
        {
            var config = new ParserConfiguration
            {
                Name = "XmlLoadedSchema",
                GlobalSeparator = "~",
                SchemaVersion = 2,
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "XId", PropertyPath = "id", Order = 0 },
                    new PropertyColumn { Name = "XVal", PropertyPath = "val", Order = 1 }
                }
            };

            var xmlContent = new XmlConfigurationSerializer().Serialize(config);
            var xmlPath = CreateTempFile(xmlContent, extension: ".xml");

            var input = "[ {\"id\": 777, \"val\": \"Lucky\"} ]";
            using var inReader = new StringReader(input);
            using var outWriter = new StringWriter();
            using var errWriter = new StringWriter();

            int exitCode = CliApp.Run(new[] { "transform", "-c", xmlPath }, inReader, outWriter, errWriter);

            Assert.Equal(ExitCodes.Success, exitCode);
            Assert.Equal("777~Lucky", outWriter.ToString().Trim());
        }

        #endregion

        #region 7. Large Input Streaming Test

        [Fact]
        public void Transform_LargeInputStreaming_5000Records_ProcessesCleanlyWithStats()
        {
            var configPath = CreateTempFile(CreateSimpleConfigJson());

            const int recordCount = 5000;
            var sb = new StringBuilder(recordCount * 45);
            for (int i = 1; i <= recordCount; i++)
            {
                sb.Append("{\"id\": ").Append(i).Append(", \"name\": \"Item_").Append(i).Append("\"}\n");
            }

            using var inReader = new StringReader(sb.ToString());
            using var outWriter = new StringWriter();
            using var errWriter = new StringWriter();

            int exitCode = CliApp.Run(new[] { "transform", "-c", configPath, "--report-stats" }, inReader, outWriter, errWriter);

            Assert.Equal(ExitCodes.Success, exitCode);

            var lines = outWriter.ToString().Trim().Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
            Assert.Equal(recordCount, lines.Length);
            Assert.Equal("1|Item_1", lines[0]);
            Assert.Equal("5000|Item_5000", lines[recordCount - 1]);

            var stderr = errWriter.ToString();
            Assert.Contains("Records transformed : 5,000", stderr);
            Assert.Contains("Throughput", stderr);
        }

        #endregion

        #region 8. Warnings, Evaluation Failures, Subdirectories & Flag Combinations

        private string CreateWarningConfigJson()
        {
            var config = new ParserConfiguration
            {
                Name = "CliWarningSchema",
                GlobalSeparator = "|",
                SchemaVersion = 2,
                Columns = new List<ColumnDefinition>
                {
                    new PropertyColumn { Name = "Id", PropertyPath = "id", Order = 0 },
                    new ConditionalColumn
                    {
                        Name = "Status",
                        ConditionExpression = "${id} > 10",
                        TrueValue = "=${id} * 2",
                        FalseValue = "LITERAL_STRING",
                        Order = 1
                    }
                }
            };

            return new JsonConfigurationSerializer().Serialize(config);
        }

        [Fact]
        public void Validate_StrictFlag_WithWarningConfig_FailsValidation()
        {
            var configPath = CreateTempFile(CreateWarningConfigJson());

            // 1. Without --strict: returns Success (0) because warnings are non-blocking by default.
            using (var inReader = new StringReader(string.Empty))
            using (var outWriter = new StringWriter())
            using (var errWriter = new StringWriter())
            {
                int exitCode = CliApp.Run(new[] { "validate", "-c", configPath }, inReader, outWriter, errWriter);
                Assert.Equal(ExitCodes.Success, exitCode);
                Assert.Contains("BRANCH_TYPE_MISMATCH", errWriter.ToString());
            }

            // 2. With --strict: returns ConfigurationError (1) because warnings are treated as errors.
            using (var inReader = new StringReader(string.Empty))
            using (var outWriter = new StringWriter())
            using (var errWriter = new StringWriter())
            {
                int exitCode = CliApp.Run(new[] { "validate", "-c", configPath, "--strict" }, inReader, outWriter, errWriter);
                Assert.Equal(ExitCodes.ConfigurationError, exitCode);
                Assert.Contains("BRANCH_TYPE_MISMATCH", errWriter.ToString());
            }
        }

        [Fact]
        public void Transform_WarningConfig_FailsWithoutAllowWarnings_PassesWithAllowWarnings()
        {
            var configPath = CreateTempFile(CreateWarningConfigJson());
            var input = "[ {\"id\": 20} ]";

            // 1. Without --allow-warnings: returns ConfigurationError (1).
            using (var inReader = new StringReader(input))
            using (var outWriter = new StringWriter())
            using (var errWriter = new StringWriter())
            {
                int exitCode = CliApp.Run(new[] { "transform", "-c", configPath }, inReader, outWriter, errWriter);
                Assert.Equal(ExitCodes.ConfigurationError, exitCode);
                Assert.Contains("is not valid for execution", errWriter.ToString());
            }

            // 2. With --allow-warnings: returns Success (0).
            using (var inReader = new StringReader(input))
            using (var outWriter = new StringWriter())
            using (var errWriter = new StringWriter())
            {
                int exitCode = CliApp.Run(new[] { "transform", "-c", configPath, "--allow-warnings" }, inReader, outWriter, errWriter);
                Assert.Equal(ExitCodes.Success, exitCode);
                Assert.Equal("20|40", outWriter.ToString().Trim());
            }
        }

        [Fact]
        public void Transform_TransformationEvaluationFailure_ThrowsAndReturnsExitCode3()
        {
            var config = new ParserConfiguration
            {
                Name = "ThrowingLookupSchema",
                GlobalSeparator = "|",
                SchemaVersion = 2,
                LookupDictionaries = new Dictionary<string, Dictionary<string, string>>
                {
                    ["Codes"] = new Dictionary<string, string> { ["A"] = "Alpha" }
                },
                Columns = new List<ColumnDefinition>
                {
                    new LookupColumn
                    {
                        Name = "CodeLookup",
                        SourcePath = "code",
                        LookupDictionaryName = "Codes",
                        MissingKeyBehavior = MissingKeyBehavior.ThrowException,
                        Order = 0
                    }
                }
            };
            var configPath = CreateTempFile(new JsonConfigurationSerializer().Serialize(config));

            // Record has "code": "MISSING_KEY", which causes LookupColumn to throw KeyNotFoundException
            var input = "[ {\"code\": \"MISSING_KEY\"} ]";

            using var inReader = new StringReader(input);
            using var outWriter = new StringWriter();
            using var errWriter = new StringWriter();

            int exitCode = CliApp.Run(new[] { "transform", "-c", configPath }, inReader, outWriter, errWriter);

            Assert.Equal(ExitCodes.TransformationError, exitCode);
            var error = errWriter.ToString();
            Assert.Contains("Transformation error:", error);
        }

        [Fact]
        public void Transform_MissingOutputDirectory_CreatesDirectoryAutomatically()
        {
            var configPath = CreateTempFile(CreateSimpleConfigJson());
            var input = "[ {\"id\": 1, \"name\": \"DeepDir\"} ]";

            var nestedDir = Path.Combine(Path.GetTempPath(), $"cw_dir_{Guid.NewGuid():N}");
            var outputPath = Path.Combine(nestedDir, "subfolder", "out.txt");
            _tempFiles.Add(outputPath);

            using var inReader = new StringReader(input);
            using var outWriter = new StringWriter();
            using var errWriter = new StringWriter();

            int exitCode = CliApp.Run(new[] { "transform", "-c", configPath, "-o", outputPath }, inReader, outWriter, errWriter);

            Assert.Equal(ExitCodes.Success, exitCode);
            Assert.True(File.Exists(outputPath));
            Assert.Equal("1|DeepDir", File.ReadAllText(outputPath).Trim());

            try
            {
                if (Directory.Exists(nestedDir))
                    Directory.Delete(nestedDir, recursive: true);
            }
            catch { }
        }

        [Fact]
        public void Transform_KeyEqualsValueSyntax_ParsesCorrectly()
        {
            var configPath = CreateTempFile(CreateSimpleConfigJson());
            var inputPath = CreateTempFile("[ {\"id\": 42, \"name\": \"EqualsSyntax\"} ]");
            var outputPath = Path.Combine(Path.GetTempPath(), $"cw_eq_{Guid.NewGuid():N}.txt");
            _tempFiles.Add(outputPath);

            using var inReader = new StringReader(string.Empty);
            using var outWriter = new StringWriter();
            using var errWriter = new StringWriter();

            int exitCode = CliApp.Run(new[] { "transform", $"--config={configPath}", $"--input={inputPath}", $"--output={outputPath}" }, inReader, outWriter, errWriter);

            Assert.Equal(ExitCodes.Success, exitCode);
            Assert.True(File.Exists(outputPath));
            Assert.Equal("42|EqualsSyntax", File.ReadAllText(outputPath).Trim());
        }

        [Fact]
        public void Transform_HelpFlagInsideCommand_DisplaysHelpAndReturnsSuccess()
        {
            using var inReader = new StringReader(string.Empty);
            using var outWriter = new StringWriter();
            using var errWriter = new StringWriter();

            int exitCode = CliApp.Run(new[] { "transform", "--help" }, inReader, outWriter, errWriter);

            Assert.Equal(ExitCodes.Success, exitCode);
            Assert.Contains("TRANSFORM OPTIONS:", outWriter.ToString());
        }

        [Fact]
        public void Transform_VersionFlagInsideCommand_DisplaysVersionAndReturnsSuccess()
        {
            using var inReader = new StringReader(string.Empty);
            using var outWriter = new StringWriter();
            using var errWriter = new StringWriter();

            int exitCode = CliApp.Run(new[] { "validate", "--version" }, inReader, outWriter, errWriter);

            Assert.Equal(ExitCodes.Success, exitCode);
            Assert.Contains("ColumnWeaver.NET CLI v", outWriter.ToString());
        }

        #endregion

        #region 9. Schema Version Compatibility, Real OS Process & Large File Disk Streaming

        [Fact]
        public void Transform_UnversionedLegacyConfiguration_DefaultsToV1_AndMigratesToV2_SuccessfullyTransforms()
        {
            // Legacy V1 JSON configuration without SchemaVersion property
            var legacyJson = @"{
                ""Name"": ""LegacyV1Schema"",
                ""GlobalSeparator"": ""|"",
                ""Columns"": [
                    { ""columnType"": ""Property"", ""Name"": ""Id"", ""PropertyPath"": ""id"", ""Order"": 0 },
                    { ""columnType"": ""Property"", ""Name"": ""Name"", ""PropertyPath"": ""name"", ""Order"": 1 }
                ]
            }";
            var configPath = CreateTempFile(legacyJson);
            var input = "[ {\"id\": 1, \"name\": \"Legacy\"} ]";

            using var inReader = new StringReader(input);
            using var outWriter = new StringWriter();
            using var errWriter = new StringWriter();

            int exitCode = CliApp.Run(new[] { "transform", "-c", configPath }, inReader, outWriter, errWriter);

            Assert.Equal(ExitCodes.Success, exitCode);
            Assert.Equal("1|Legacy", outWriter.ToString().Trim());
        }

        [Fact]
        public void Transform_FutureUnsupportedSchemaVersion_ReturnsConfigurationError()
        {
            var futureJson = @"{
                ""Name"": ""FutureSchema"",
                ""SchemaVersion"": 99,
                ""GlobalSeparator"": ""|"",
                ""Columns"": [
                    { ""columnType"": ""Property"", ""Name"": ""Id"", ""PropertyPath"": ""id"", ""Order"": 0 }
                ]
            }";
            var configPath = CreateTempFile(futureJson);

            using var inReader = new StringReader("[]");
            using var outWriter = new StringWriter();
            using var errWriter = new StringWriter();

            int exitCode = CliApp.Run(new[] { "transform", "-c", configPath }, inReader, outWriter, errWriter);

            Assert.Equal(ExitCodes.ConfigurationError, exitCode);
            Assert.Contains("not supported", errWriter.ToString());
        }

        [Fact]
        public void Validate_UnversionedLegacyConfiguration_DefaultsToV1_AndMigratesToV2_ReturnsSuccess()
        {
            var legacyJson = @"{
                ""Name"": ""LegacyV1Schema"",
                ""GlobalSeparator"": ""|"",
                ""Columns"": [
                    { ""columnType"": ""Property"", ""Name"": ""Id"", ""PropertyPath"": ""id"", ""Order"": 0 }
                ]
            }";
            var configPath = CreateTempFile(legacyJson);

            using var inReader = new StringReader(string.Empty);
            using var outWriter = new StringWriter();
            using var errWriter = new StringWriter();

            int exitCode = CliApp.Run(new[] { "validate", "-c", configPath, "--json" }, inReader, outWriter, errWriter);

            Assert.Equal(ExitCodes.Success, exitCode);
            var jObj = JObject.Parse(outWriter.ToString());
            Assert.True(jObj.Value<bool>("isValid"));
            Assert.Equal(2, jObj.Value<int>("schemaVersion")); // Migrated to V2
        }

        [Fact]
        public void Validate_FutureUnsupportedSchemaVersion_ReturnsConfigurationError()
        {
            var futureJson = @"{
                ""Name"": ""FutureSchema"",
                ""SchemaVersion"": 99,
                ""GlobalSeparator"": ""|"",
                ""Columns"": [
                    { ""columnType"": ""Property"", ""Name"": ""Id"", ""PropertyPath"": ""id"", ""Order"": 0 }
                ]
            }";
            var configPath = CreateTempFile(futureJson);

            using var inReader = new StringReader(string.Empty);
            using var outWriter = new StringWriter();
            using var errWriter = new StringWriter();

            int exitCode = CliApp.Run(new[] { "validate", "-c", configPath }, inReader, outWriter, errWriter);

            Assert.Equal(ExitCodes.ConfigurationError, exitCode);
            Assert.Contains("not supported", errWriter.ToString());
        }

        [Fact]
        public void Transform_RealOsProcess_PipesStdinToStdout_AndSeparatesStderr()
        {
            var configPath = CreateTempFile(CreateSimpleConfigJson());
            var baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string exePath = Path.Combine(baseDir, "ColumnWeaver.NET.CLI.exe");

            var startInfo = new System.Diagnostics.ProcessStartInfo();
            if (File.Exists(exePath))
            {
                startInfo.FileName = exePath;
                startInfo.Arguments = $"transform -c \"{configPath}\" --report-stats";
            }
            else
            {
                var dllPath = Path.Combine(baseDir, "ColumnWeaver.NET.CLI.dll");
                startInfo.FileName = "dotnet";
                startInfo.Arguments = $"\"{dllPath}\" transform -c \"{configPath}\" --report-stats";
            }

            startInfo.RedirectStandardInput = true;
            startInfo.RedirectStandardOutput = true;
            startInfo.RedirectStandardError = true;
            startInfo.UseShellExecute = false;
            startInfo.CreateNoWindow = true;

            using var proc = System.Diagnostics.Process.Start(startInfo);
            Assert.NotNull(proc);

            proc!.StandardInput.WriteLine("[ {\"id\": 10, \"name\": \"RealProcess\"} ]");
            proc.StandardInput.Close();

            string stdout = proc.StandardOutput.ReadToEnd();
            string stderr = proc.StandardError.ReadToEnd();
            bool exited = proc.WaitForExit(10000);
            Assert.True(exited, "Process did not exit within timeout");

            Assert.Equal(0, proc.ExitCode);
            Assert.Equal("10|RealProcess", stdout.Trim());
            Assert.Contains("[ColumnWeaver CLI] Transformation completed successfully.", stderr);
        }

        [Fact]
        public void Transform_LargeJsonArrayFile_StreamsFromDisk_WithoutMaterializingEntireFile()
        {
            var configPath = CreateTempFile(CreateSimpleConfigJson());
            var inputPath = Path.Combine(Path.GetTempPath(), $"cw_array_{Guid.NewGuid():N}.json");
            var outputPath = Path.Combine(Path.GetTempPath(), $"cw_array_out_{Guid.NewGuid():N}.txt");
            _tempFiles.Add(inputPath);
            _tempFiles.Add(outputPath);

            const int recordCount = 20000;
            using (var writer = new StreamWriter(new FileStream(inputPath, FileMode.Create, FileAccess.Write, FileShare.None, 65536), Encoding.UTF8))
            {
                writer.WriteLine("[");
                for (int i = 1; i <= recordCount; i++)
                {
                    writer.Write("{\"id\":");
                    writer.Write(i);
                    writer.Write(",\"name\":\"Item_");
                    writer.Write(i);
                    writer.Write("\"}");
                    if (i < recordCount) writer.WriteLine(",");
                    else writer.WriteLine();
                }
                writer.WriteLine("]");
            }

            using var inReader = new StringReader(string.Empty);
            using var outWriter = new StringWriter();
            using var errWriter = new StringWriter();

            int exitCode = CliApp.Run(new[] { "transform", "-c", configPath, "-i", inputPath, "-o", outputPath, "--report-stats" }, inReader, outWriter, errWriter);

            Assert.Equal(ExitCodes.Success, exitCode);
            Assert.True(File.Exists(outputPath));

            int lineCount = 0;
            string? firstLine = null;
            string? lastLine = null;
            using (var reader = new StreamReader(outputPath, Encoding.UTF8))
            {
                string? line;
                while ((line = reader.ReadLine()) != null)
                {
                    if (firstLine == null) firstLine = line;
                    lastLine = line;
                    lineCount++;
                }
            }

            Assert.Equal(recordCount, lineCount);
            Assert.Equal("1|Item_1", firstLine);
            Assert.Equal("20000|Item_20000", lastLine);

            var stderr = errWriter.ToString();
            Assert.Contains("Records transformed : 20,000", stderr);
        }

        [Fact]
        public void Transform_LargeJsonLinesFile_StreamsFromDisk_WithoutMaterializingEntireFile()
        {
            var configPath = CreateTempFile(CreateSimpleConfigJson());
            var inputPath = Path.Combine(Path.GetTempPath(), $"cw_lines_{Guid.NewGuid():N}.jsonl");
            var outputPath = Path.Combine(Path.GetTempPath(), $"cw_lines_out_{Guid.NewGuid():N}.txt");
            _tempFiles.Add(inputPath);
            _tempFiles.Add(outputPath);

            const int recordCount = 20000;
            using (var writer = new StreamWriter(new FileStream(inputPath, FileMode.Create, FileAccess.Write, FileShare.None, 65536), Encoding.UTF8))
            {
                for (int i = 1; i <= recordCount; i++)
                {
                    writer.Write("{\"id\":");
                    writer.Write(i);
                    writer.Write(",\"name\":\"Line_");
                    writer.Write(i);
                    writer.WriteLine("\"}");
                }
            }

            using var inReader = new StringReader(string.Empty);
            using var outWriter = new StringWriter();
            using var errWriter = new StringWriter();

            int exitCode = CliApp.Run(new[] { "transform", "-c", configPath, "-i", inputPath, "-o", outputPath, "--report-stats" }, inReader, outWriter, errWriter);

            Assert.Equal(ExitCodes.Success, exitCode);
            Assert.True(File.Exists(outputPath));

            int lineCount = 0;
            string? firstLine = null;
            string? lastLine = null;
            using (var reader = new StreamReader(outputPath, Encoding.UTF8))
            {
                string? line;
                while ((line = reader.ReadLine()) != null)
                {
                    if (firstLine == null) firstLine = line;
                    lastLine = line;
                    lineCount++;
                }
            }

            Assert.Equal(recordCount, lineCount);
            Assert.Equal("1|Line_1", firstLine);
            Assert.Equal("20000|Line_20000", lastLine);

            var stderr = errWriter.ToString();
            Assert.Contains("Records transformed : 20,000", stderr);
        }

        #endregion
    }
}
