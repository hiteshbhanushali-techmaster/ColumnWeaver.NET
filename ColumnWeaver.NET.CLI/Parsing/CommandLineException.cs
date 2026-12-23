using System;

namespace ColumnWeaver.NET.CLI.Parsing
{
    public sealed class CommandLineException : Exception
    {
        public CommandLineException(string message) : base(message) { }
    }
}
