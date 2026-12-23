using System;
using System.IO;
using ColumnWeaver.NET.CLI.Commands;
using ColumnWeaver.NET.CLI.Parsing;

namespace ColumnWeaver.NET.CLI
{
    /// <summary>
    /// Testable orchestrator and command dispatcher for ColumnWeaver CLI.
    /// </summary>
    public static class CliApp
    {
        public static int Run(string[] args, TextReader inReader, TextWriter outWriter, TextWriter errWriter)
        {
            if (inReader == null) throw new ArgumentNullException(nameof(inReader));
            if (outWriter == null) throw new ArgumentNullException(nameof(outWriter));
            if (errWriter == null) throw new ArgumentNullException(nameof(errWriter));

            try
            {
                var options = CommandLineParser.Parse(args);

                if (options.IsHelpRequested || options.Command == CommandType.Help)
                {
                    return new HelpCommand().Execute(options, inReader, outWriter, errWriter);
                }

                if (options.IsVersionRequested || options.Command == CommandType.Version)
                {
                    return new VersionCommand().Execute(options, inReader, outWriter, errWriter);
                }

                return options.Command switch
                {
                    CommandType.Transform => new TransformCommand().Execute(options, inReader, outWriter, errWriter),
                    CommandType.Validate => new ValidateCommand().Execute(options, inReader, outWriter, errWriter),
                    _ => HandleUnknown(errWriter)
                };
            }
            catch (CommandLineException ex)
            {
                errWriter.WriteLine($"Command-line error: {ex.Message}");
                errWriter.WriteLine("Run 'columnweaver help' for complete usage instructions.");
                return ExitCodes.CommandLineError;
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
                errWriter.WriteLine($"I/O error: {ex.Message}");
                return ExitCodes.FileIoError;
            }
            catch (Exception ex)
            {
                errWriter.WriteLine($"Fatal error: {ex.Message}");
                return ExitCodes.TransformationError;
            }
        }

        private static int HandleUnknown(TextWriter errWriter)
        {
            errWriter.WriteLine("Command-line error: No command specified or command unrecognized.");
            errWriter.WriteLine("Available commands: transform, validate, version, help.");
            return ExitCodes.CommandLineError;
        }
    }
}
