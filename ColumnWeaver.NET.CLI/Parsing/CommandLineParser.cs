using System;

namespace ColumnWeaver.NET.CLI.Parsing
{
    /// <summary>
    /// Lightweight, zero-dependency command-line argument parser for ColumnWeaver CLI.
    /// </summary>
    public static class CommandLineParser
    {
        public static CommandLineOptions Parse(string[] args)
        {
            var options = new CommandLineOptions();

            if (args == null || args.Length == 0)
            {
                throw new CommandLineException(
                    "No command specified. Available commands: transform, validate, version, help.\n" +
                    "Run 'columnweaver help' for complete usage instructions.");
            }

            var first = args[0].Trim();

            if (first.Equals("help", StringComparison.OrdinalIgnoreCase) ||
                first.Equals("--help", StringComparison.OrdinalIgnoreCase) ||
                first.Equals("-h", StringComparison.OrdinalIgnoreCase) ||
                first.Equals("/?", StringComparison.OrdinalIgnoreCase))
            {
                options.Command = CommandType.Help;
                options.IsHelpRequested = true;
                return options;
            }

            if (first.Equals("version", StringComparison.OrdinalIgnoreCase) ||
                first.Equals("--version", StringComparison.OrdinalIgnoreCase) ||
                first.Equals("-v", StringComparison.OrdinalIgnoreCase))
            {
                options.Command = CommandType.Version;
                options.IsVersionRequested = true;
                return options;
            }

            if (first.Equals("transform", StringComparison.OrdinalIgnoreCase))
            {
                options.Command = CommandType.Transform;
            }
            else if (first.Equals("validate", StringComparison.OrdinalIgnoreCase))
            {
                options.Command = CommandType.Validate;
            }
            else
            {
                throw new CommandLineException(
                    $"Unknown command or option '{first}'. Available commands: transform, validate, version, help.");
            }

            for (int i = 1; i < args.Length; i++)
            {
                var token = args[i].Trim();
                if (string.IsNullOrEmpty(token))
                    continue;

                string key = token;
                string? value = null;
                int eqIdx = token.IndexOf('=');
                if (eqIdx > 0)
                {
                    key = token.Substring(0, eqIdx);
                    value = token.Substring(eqIdx + 1);
                }

                if (key.Equals("--help", StringComparison.OrdinalIgnoreCase) ||
                    key.Equals("-h", StringComparison.OrdinalIgnoreCase) ||
                    key.Equals("/?", StringComparison.OrdinalIgnoreCase))
                {
                    options.IsHelpRequested = true;
                    continue;
                }

                if (key.Equals("--version", StringComparison.OrdinalIgnoreCase) ||
                    key.Equals("-v", StringComparison.OrdinalIgnoreCase))
                {
                    options.IsVersionRequested = true;
                    continue;
                }

                if (options.Command == CommandType.Transform)
                {
                    if (key.Equals("--config", StringComparison.OrdinalIgnoreCase) ||
                        key.Equals("-c", StringComparison.OrdinalIgnoreCase))
                    {
                        options.ConfigPath = ResolveOptionValue(args, ref i, key, value);
                    }
                    else if (key.Equals("--input", StringComparison.OrdinalIgnoreCase) ||
                             key.Equals("-i", StringComparison.OrdinalIgnoreCase))
                    {
                        options.InputPath = ResolveOptionValue(args, ref i, key, value);
                    }
                    else if (key.Equals("--output", StringComparison.OrdinalIgnoreCase) ||
                             key.Equals("-o", StringComparison.OrdinalIgnoreCase))
                    {
                        options.OutputPath = ResolveOptionValue(args, ref i, key, value);
                    }
                    else if (key.Equals("--allow-warnings", StringComparison.OrdinalIgnoreCase))
                    {
                        options.AllowWarnings = true;
                    }
                    else if (key.Equals("--report-stats", StringComparison.OrdinalIgnoreCase))
                    {
                        options.ReportStats = true;
                    }
                    else
                    {
                        throw new CommandLineException($"Unrecognized option '{token}' for 'transform' command.");
                    }
                }
                else if (options.Command == CommandType.Validate)
                {
                    if (key.Equals("--config", StringComparison.OrdinalIgnoreCase) ||
                        key.Equals("-c", StringComparison.OrdinalIgnoreCase))
                    {
                        options.ConfigPath = ResolveOptionValue(args, ref i, key, value);
                    }
                    else if (key.Equals("--strict", StringComparison.OrdinalIgnoreCase) ||
                             key.Equals("-s", StringComparison.OrdinalIgnoreCase))
                    {
                        options.Strict = true;
                    }
                    else if (key.Equals("--json", StringComparison.OrdinalIgnoreCase))
                    {
                        options.JsonOutput = true;
                    }
                    else
                    {
                        throw new CommandLineException($"Unrecognized option '{token}' for 'validate' command.");
                    }
                }
            }

            if (options.IsHelpRequested || options.IsVersionRequested)
            {
                return options;
            }

            if (options.Command == CommandType.Transform && string.IsNullOrWhiteSpace(options.ConfigPath))
            {
                throw new CommandLineException("Missing required option '--config <path>' for 'transform' command.");
            }

            if (options.Command == CommandType.Validate && string.IsNullOrWhiteSpace(options.ConfigPath))
            {
                throw new CommandLineException("Missing required option '--config <path>' for 'validate' command.");
            }

            return options;
        }

        private static string ResolveOptionValue(string[] args, ref int index, string key, string? embeddedValue)
        {
            if (embeddedValue != null)
            {
                return embeddedValue;
            }

            if (index + 1 >= args.Length)
            {
                throw new CommandLineException($"Option '{key}' requires a value.");
            }

            index++;
            return args[index];
        }
    }
}
