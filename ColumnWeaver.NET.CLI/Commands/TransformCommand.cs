using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using ColumnWeaver.NET.Application.Migration;
using ColumnWeaver.NET.CLI.Configuration;
using ColumnWeaver.NET.CLI.Parsing;
using ColumnWeaver.NET.CLI.Streaming;
using ColumnWeaver.NET.Core.ParserConfiguration;
using ColumnWeaver.NET.Infrastructure.PropertyResolution;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace ColumnWeaver.NET.CLI.Commands
{
    public sealed class TransformCommand : ICommand
    {
        public int Execute(CommandLineOptions options, TextReader inReader, TextWriter outWriter, TextWriter errWriter)
        {
            if (string.IsNullOrWhiteSpace(options.ConfigPath))
            {
                errWriter.WriteLine("Command-line error: Missing required option '--config <path>' for transform command.");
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
                PropertyResolver = new JObjectPropertyResolver(),
                AllowWarnings = options.AllowWarnings
            };

            var client = ColumnWeaverClient.Create(config, parserOptions);

            var validationResult = client.Validate();
            if (!validationResult.IsValidForExecution(options.AllowWarnings))
            {
                errWriter.WriteLine($"Configuration error: Schema '{config.Name}' is not valid for execution.");
                foreach (var err in validationResult.Errors)
                {
                    errWriter.WriteLine($"  [ERROR] {err.ColumnName}: {err.Message} ({err.Code})");
                }

                if (!options.AllowWarnings && validationResult.Warnings.Count > 0)
                {
                    foreach (var warn in validationResult.Warnings)
                    {
                        errWriter.WriteLine($"  [WARNING] {warn.ColumnName}: {warn.Message} ({warn.Code})");
                    }
                }

                return ExitCodes.ConfigurationError;
            }

            TextReader? activeInputReader = null;
            bool ownsInputReader = false;

            try
            {
                if (string.IsNullOrWhiteSpace(options.InputPath) || options.InputPath == "-")
                {
                    activeInputReader = inReader;
                    ownsInputReader = false;
                }
                else
                {
                    if (!File.Exists(options.InputPath))
                    {
                        errWriter.WriteLine($"File error: Input file not found: '{options.InputPath}'.");
                        return ExitCodes.FileIoError;
                    }

                    var fileStream = new FileStream(
                        options.InputPath,
                        FileMode.Open,
                        FileAccess.Read,
                        FileShare.Read,
                        bufferSize: 65536);

                    activeInputReader = new StreamReader(fileStream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, bufferSize: 65536);
                    ownsInputReader = true;
                }

                RecordWriter? recordWriter = null;
                try
                {
                    recordWriter = RecordWriter.Create(options.OutputPath, outWriter);

                    var records = JsonStreamReader.ReadRecords(activeInputReader);

                    IEnumerable<string> outputRows;
                    if (config.CollectionExpansion != null)
                    {
                        outputRows = client.ParseFlattenedMany(records);
                    }
                    else
                    {
                        outputRows = client.ParseMany(records);
                    }

                    long recordCount = 0;
                    var stopwatch = Stopwatch.StartNew();

                    foreach (var row in outputRows)
                    {
                        recordWriter.WriteRecord(row);
                        recordCount++;
                    }

                    recordWriter.Flush();
                    stopwatch.Stop();

                    if (options.ReportStats)
                    {
                        double elapsedSeconds = stopwatch.Elapsed.TotalSeconds;
                        double throughput = elapsedSeconds > 0 ? (recordCount / elapsedSeconds) : recordCount;
                        errWriter.WriteLine("[ColumnWeaver CLI] Transformation completed successfully.");
                        errWriter.WriteLine($"[ColumnWeaver CLI] Records transformed : {recordCount:N0}");
                        errWriter.WriteLine($"[ColumnWeaver CLI] Elapsed time        : {stopwatch.ElapsedMilliseconds} ms");
                        errWriter.WriteLine($"[ColumnWeaver CLI] Throughput          : {throughput:N0} records/sec");
                    }

                    return ExitCodes.Success;
                }
                catch (JsonException ex)
                {
                    errWriter.WriteLine($"Transformation error: Malformed JSON input: {ex.Message}");
                    return ExitCodes.TransformationError;
                }
                catch (IOException ex)
                {
                    errWriter.WriteLine($"I/O error during transformation: {ex.Message}");
                    return ExitCodes.FileIoError;
                }
                catch (Exception ex)
                {
                    errWriter.WriteLine($"Transformation error: {ex.Message}");
                    return ExitCodes.TransformationError;
                }
                finally
                {
                    recordWriter?.Dispose();
                }
            }
            finally
            {
                if (ownsInputReader)
                {
                    activeInputReader?.Dispose();
                }
            }
        }
    }
}
