using System.IO;
using ColumnWeaver.NET.CLI.Parsing;

namespace ColumnWeaver.NET.CLI.Commands
{
    public sealed class HelpCommand : ICommand
    {
        public int Execute(CommandLineOptions options, TextReader inReader, TextWriter outWriter, TextWriter errWriter)
        {
            outWriter.WriteLine("ColumnWeaver.NET CLI — Batch Object-to-Record Transformation Tool");
            outWriter.WriteLine();
            outWriter.WriteLine("USAGE:");
            outWriter.WriteLine("  columnweaver <command> [options]");
            outWriter.WriteLine();
            outWriter.WriteLine("COMMANDS:");
            outWriter.WriteLine("  transform    Transform JSON input (array, JSONL, or single object) into structured records.");
            outWriter.WriteLine("  validate     Validate a parser configuration schema (JSON or XML) for correctness.");
            outWriter.WriteLine("  version      Display application version, runtime framework, and licensing info.");
            outWriter.WriteLine("  help         Display this help message.");
            outWriter.WriteLine();
            outWriter.WriteLine("TRANSFORM OPTIONS:");
            outWriter.WriteLine("  -c, --config <path>    Path to schema configuration file (JSON or XML). [Required]");
            outWriter.WriteLine("  -i, --input <path>     Path to input JSON file, or '-' for stdin. [Default: -]");
            outWriter.WriteLine("  -o, --output <path>    Path to output destination file, or '-' for stdout. [Default: -]");
            outWriter.WriteLine("  --allow-warnings       Proceed with transformation even if schema validation emits warnings.");
            outWriter.WriteLine("  --report-stats         Output processing metrics and throughput telemetry to stderr.");
            outWriter.WriteLine();
            outWriter.WriteLine("VALIDATE OPTIONS:");
            outWriter.WriteLine("  -c, --config <path>    Path to schema configuration file (JSON or XML). [Required]");
            outWriter.WriteLine("  -s, --strict           Fail validation if any warnings are emitted.");
            outWriter.WriteLine("  --json                 Emit validation results and diagnostics as structured JSON to stdout.");
            outWriter.WriteLine();
            outWriter.WriteLine("EXIT CODES:");
            outWriter.WriteLine("  0    Success — all records transformed or schema valid.");
            outWriter.WriteLine("  1    Configuration Error — invalid configuration, schema validation failure, or unversioned schema.");
            outWriter.WriteLine("  2    File / I/O Error — input or configuration file not found, permission denied, or disk error.");
            outWriter.WriteLine("  3    Transformation Error — malformed JSON data, evaluation exception, or collection expansion defect.");
            outWriter.WriteLine("  4    Command Line Error — missing required parameters, unrecognized command, or invalid option syntax.");
            outWriter.WriteLine();
            outWriter.WriteLine("EXAMPLES:");
            outWriter.WriteLine("  # Transform from file to file with performance metrics:");
            outWriter.WriteLine("  columnweaver transform -c schema.json -i data.json -o records.csv --report-stats");
            outWriter.WriteLine();
            outWriter.WriteLine("  # Stream from stdin to stdout via Unix pipes:");
            outWriter.WriteLine("  cat trades.jsonl | columnweaver transform -c schema.json > trades.txt");
            outWriter.WriteLine();
            outWriter.WriteLine("  # Validate configuration with strict warning checking:");
            outWriter.WriteLine("  columnweaver validate -c schema.json --strict");
            outWriter.WriteLine();
            outWriter.WriteLine("  # Validate configuration and emit JSON diagnostics for CI/CD:");
            outWriter.WriteLine("  columnweaver validate -c schema.json --json");

            return ExitCodes.Success;
        }
    }
}
