using System;

namespace ColumnWeaver.NET.Application.Migration
{
    /// <summary>
    /// Exception thrown when a configuration specifies a schema version newer than supported by this engine version.
    /// </summary>
    public sealed class UnsupportedSchemaVersionException : Exception
    {
        /// <summary>
        /// Gets the unsupported schema version attempted.
        /// </summary>
        public int AttemptedVersion { get; }

        /// <summary>
        /// Gets the maximum schema version supported by this engine version.
        /// </summary>
        public int MaximumSupportedVersion { get; }

        /// <summary>
        /// Initializes a new instance of the <see cref="UnsupportedSchemaVersionException"/> class.
        /// </summary>
        /// <param name="attemptedVersion">The unsupported schema version attempted.</param>
        /// <param name="maximumSupportedVersion">The maximum supported schema version.</param>
        public UnsupportedSchemaVersionException(int attemptedVersion, int maximumSupportedVersion)
            : base($"Configuration schema version {attemptedVersion} is not supported by this engine version (maximum supported version is {maximumSupportedVersion}). Please upgrade ColumnWeaver.NET.")
        {
            AttemptedVersion = attemptedVersion;
            MaximumSupportedVersion = maximumSupportedVersion;
        }
    }
}
