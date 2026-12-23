namespace ColumnWeaver.NET.CLI
{
    /// <summary>
    /// Standard process exit codes for ColumnWeaver.NET CLI.
    /// </summary>
    public static class ExitCodes
    {
        /// <summary>
        /// Command executed successfully and all operations completed without error.
        /// </summary>
        public const int Success = 0;

        /// <summary>
        /// Configuration error (file deserialization failed, schema validation failed, or unsupported version).
        /// </summary>
        public const int ConfigurationError = 1;

        /// <summary>
        /// File or I/O error (input or configuration file not found, permission denied, or disk error).
        /// </summary>
        public const int FileIoError = 2;

        /// <summary>
        /// Transformation error (corrupted JSON input, unhandled evaluation exception, or collection expansion failure).
        /// </summary>
        public const int TransformationError = 3;

        /// <summary>
        /// Command-line argument error (missing required parameters, unrecognized command, or invalid option syntax).
        /// </summary>
        public const int CommandLineError = 4;
    }
}
