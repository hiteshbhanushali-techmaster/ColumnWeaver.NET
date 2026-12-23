using System.IO;
using ColumnWeaver.NET.CLI.Parsing;

namespace ColumnWeaver.NET.CLI.Commands
{
    public sealed class VersionCommand : ICommand
    {
        public int Execute(CommandLineOptions options, TextReader inReader, TextWriter outWriter, TextWriter errWriter)
        {
            var assembly = typeof(VersionCommand).Assembly;
            var version = assembly.GetName().Version?.ToString(3) ?? "3.1.0";
            var tfm =
#if NET8_0
                ".NET 8.0";
#elif NET48
                ".NET Framework 4.8";
#else
                "Unknown runtime";
#endif

            outWriter.WriteLine($"ColumnWeaver.NET CLI v{version} ({tfm})");
            outWriter.WriteLine("Configurable object-to-record batch processing engine.");
            outWriter.WriteLine("Copyright (c) 2026 ColumnWeaver. Licensed under AGPL-3.0-or-later.");
            return ExitCodes.Success;
        }
    }
}
