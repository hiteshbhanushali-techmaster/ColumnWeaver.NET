using ColumnWeaver.NET.Core.ParserConfiguration;

namespace ColumnWeaver.NET.Application.Migration
{
    /// <summary>
    /// Defines a single version migration step for a <see cref="ParserConfiguration"/>.
    /// </summary>
    public interface IConfigurationMigration
    {
        /// <summary>
        /// Gets the schema version this migration transforms from.
        /// </summary>
        int SourceVersion { get; }

        /// <summary>
        /// Gets the schema version this migration transforms to (must equal SourceVersion + 1).
        /// </summary>
        int TargetVersion { get; }

        /// <summary>
        /// Migrates the given configuration snapshot in-place to the target version.
        /// </summary>
        /// <param name="configuration">The configuration snapshot to migrate.</param>
        void Migrate(ParserConfiguration configuration);
    }
}
