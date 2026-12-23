using System.IO;
using ColumnWeaver.NET.CLI.Parsing;

namespace ColumnWeaver.NET.CLI.Commands
{
    /// <summary>
    /// Contract for CLI command execution.
    /// </summary>
    public interface ICommand
    {
        int Execute(CommandLineOptions options, TextReader inReader, TextWriter outWriter, TextWriter errWriter);
    }
}
