using System;

namespace ColumnWeaver.NET.Application.Migration
{
    /// <summary>
    /// Exception thrown when configuration schema migration fails.
    /// </summary>
    public sealed class ConfigurationMigrationException : Exception
    {
        /// <summary>
        /// Gets the schema version being migrated from.
        /// </summary>
        public int FailedSourceVersion { get; }

        /// <summary>
        /// Gets the schema version being migrated to.
        /// </summary>
        public int FailedTargetVersion { get; }

        /// <summary>
        /// Initializes a new instance of the <see cref="ConfigurationMigrationException"/> class.
        /// </summary>
        /// <param name="message">The error message.</param>
        /// <param name="sourceVersion">The source schema version.</param>
        /// <param name="targetVersion">The target schema version.</param>
        /// <param name="innerException">Optional inner exception.</param>
        public ConfigurationMigrationException(string message, int sourceVersion, int targetVersion, Exception? innerException = null)
            : base(message, innerException)
        {
            FailedSourceVersion = sourceVersion;
            FailedTargetVersion = targetVersion;
        }
    }
}
