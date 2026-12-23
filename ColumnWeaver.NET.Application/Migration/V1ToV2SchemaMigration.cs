using System;
using System.Collections.Generic;
using ColumnWeaver.NET.Core.ParserConfiguration;

namespace ColumnWeaver.NET.Application.Migration
{
    /// <summary>
    /// Migrates a legacy Schema Version 1 configuration to Schema Version 2 (ColumnWeaver.NET V3.0).
    /// Initializes additive defaults for collection expansion and lookup dictionaries.
    /// </summary>
    public sealed class V1ToV2SchemaMigration : IConfigurationMigration
    {
        /// <inheritdoc />
        public int SourceVersion => 1;

        /// <inheritdoc />
        public int TargetVersion => 2;

        /// <inheritdoc />
        public void Migrate(ParserConfiguration configuration)
        {
            if (configuration == null) throw new ArgumentNullException(nameof(configuration));

            if (configuration.SchemaVersion != SourceVersion)
            {
                throw new ConfigurationMigrationException(
                    $"Cannot apply V1 to V2 migration to configuration with SchemaVersion {configuration.SchemaVersion}.",
                    configuration.SchemaVersion,
                    TargetVersion);
            }

            // Advance schema version to 2
            configuration.SchemaVersion = TargetVersion;

            // Ensure additive defaults are properly initialized and normalized with case-insensitive comparers
            configuration.LookupDictionaries = ParserConfiguration.NormalizeLookupDictionaries(configuration.LookupDictionaries);

            // CollectionExpansion remains null for standard 1:1 legacy configurations
        }
    }
}
