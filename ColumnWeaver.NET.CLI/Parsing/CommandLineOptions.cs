namespace ColumnWeaver.NET.CLI.Parsing
{
    public enum CommandType
    {
        None,
        Transform,
        Validate,
        Version,
        Help
    }

    public sealed class CommandLineOptions
    {
        public CommandType Command { get; set; } = CommandType.None;
        public string? ConfigPath { get; set; }
        public string? InputPath { get; set; }
        public string? OutputPath { get; set; }
        public bool AllowWarnings { get; set; }
        public bool Strict { get; set; }
        public bool JsonOutput { get; set; }
        public bool ReportStats { get; set; }
        public bool IsHelpRequested { get; set; }
        public bool IsVersionRequested { get; set; }
    }
}
