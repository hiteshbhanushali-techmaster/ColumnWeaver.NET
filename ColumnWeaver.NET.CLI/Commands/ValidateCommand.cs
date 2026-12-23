using System;
using System.IO;
using System.Linq;
using ColumnWeaver.NET.Application.Migration;
using ColumnWeaver.NET.CLI.Configuration;
using ColumnWeaver.NET.CLI.Parsing;
using ColumnWeaver.NET.Core.ParserConfiguration;
using ColumnWeaver.NET.Infrastructure.PropertyResolution;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace ColumnWeaver.NET.CLI.Commands
{
    public sealed class ValidateCommand : ICommand
    {
        public int Execute(CommandLineOptions options, TextReader inReader, TextWriter outWriter, TextWriter errWriter)
        {
            if (string.IsNullOrWhiteSpace(options.ConfigPath))
            {
                errWriter.WriteLine("Command-line error: Missing required option '--config <path>' for validate command.");
                return ExitCodes.CommandLineError;
            }

            ParserConfiguration config;
            try
            {
                config = ConfigurationLoader.Load(options.ConfigPath!);
            }
            catch (FileNotFoundException ex)
            {
                errWriter.WriteLine($"File error: {ex.Message}");
                return ExitCodes.FileIoError;
            }
            catch (DirectoryNotFoundException ex)
            {
                errWriter.WriteLine($"Directory error: {ex.Message}");
                return ExitCodes.FileIoError;
            }
            catch (IOException ex)
            {
                errWriter.WriteLine($"I/O error reading configuration: {ex.Message}");
                return ExitCodes.FileIoError;
            }
            catch (ConfigurationMigrationException ex)
            {
                errWriter.WriteLine($"Configuration migration error: {ex.Message}");
                return ExitCodes.ConfigurationError;
            }
            catch (Exception ex)
            {
                errWriter.WriteLine($"Configuration error: {ex.Message}");
                return ExitCodes.ConfigurationError;
            }

            var parserOptions = new ParserOptions
            {
                PropertyResolver = new JObjectPropertyResolver()
            };

            var client = ColumnWeaverClient.Create(config, parserOptions);
            var validationResult = client.Validate();

            bool isSuccess = options.Strict
                ? (validationResult.Errors.Count == 0 && validationResult.Warnings.Count == 0)
                : validationResult.IsValid;

            if (options.JsonOutput)
            {
                var payload = new
                {
                    isValid = isSuccess,
                    schemaVersion = config.SchemaVersion,
                    configurationName = config.Name,
                    errorCount = validationResult.Errors.Count,
                    warningCount = validationResult.Warnings.Count,
                    infoCount = validationResult.Infos.Count,
                    diagnostics = validationResult.Errors
                        .Concat(validationResult.Warnings)
                        .Concat(validationResult.Infos)
                        .Select(d => new
                        {
                            severity = d.Severity,
                            columnName = d.ColumnName,
                            code = d.Code,
                            message = d.Message
                        })
                };

                outWriter.WriteLine(JsonConvert.SerializeObject(payload, Formatting.Indented));
            }
            else
            {
                if (isSuccess)
                {
                    outWriter.WriteLine(
                        $"Configuration '{config.Name}' is valid. (0 errors, {validationResult.Warnings.Count} warnings, {validationResult.Infos.Count} infos)");

                    if (validationResult.Warnings.Count > 0)
                    {
                        foreach (var warn in validationResult.Warnings)
                        {
                            errWriter.WriteLine($"  [WARNING] {warn.ColumnName}: {warn.Message} ({warn.Code})");
                        }
                    }
                }
                else
                {
                    errWriter.WriteLine(
                        $"Configuration '{config.Name}' has validation issues ({validationResult.Errors.Count} error(s), {validationResult.Warnings.Count} warning(s)):");

                    foreach (var err in validationResult.Errors)
                    {
                        errWriter.WriteLine($"  [ERROR] {err.ColumnName}: {err.Message} ({err.Code})");
                    }

                    foreach (var warn in validationResult.Warnings)
                    {
                        errWriter.WriteLine($"  [WARNING] {warn.ColumnName}: {warn.Message} ({warn.Code})");
                    }
                }
            }

            return isSuccess ? ExitCodes.Success : ExitCodes.ConfigurationError;
        }
    }
}
