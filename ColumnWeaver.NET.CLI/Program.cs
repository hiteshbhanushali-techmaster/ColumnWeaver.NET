using System;

namespace ColumnWeaver.NET.CLI
{
    public static class Program
    {
        public static int Main(string[] args)
        {
            return CliApp.Run(args, Console.In, Console.Out, Console.Error);
        }
    }
}
