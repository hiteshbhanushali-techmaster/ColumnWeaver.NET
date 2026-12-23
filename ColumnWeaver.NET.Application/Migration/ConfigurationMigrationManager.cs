using System;
using System.Collections.Generic;
using ColumnWeaver.NET.Core.ParserConfiguration;

namespace ColumnWeaver.NET.Application.Migration
{
    /// <summary>
    /// Manages the sequential migration of <see cref="ParserConfiguration"/> snapshots
    /// to the latest schema version supported by the engine.
    /// </summary>
    public sealed class ConfigurationMigrationManager
    {
        /// <summary>
        /// Gets the current schema version of the ColumnWeaver.NET engine (Version 2 for V3.0).
        /// </summary>
        public const int CurrentSchemaVersion = 2;

        private readonly Dictionary<int, IConfigurationMigration> _migrations = new Dictionary<int, IConfigurationMigration>();

        /// <summary>
        /// Initializes a new instance of the <see cref="ConfigurationMigrationManager"/> class
        /// and optionally registers standard migrations (e.g. V1 to V2).
        /// </summary>
        /// <param name="registerDefaults">True to register built-in migrations; false for an empty registry.</param>
        public ConfigurationMigrationManager(bool registerDefaults = true)
        {
            if (registerDefaults)
            {
                RegisterMigration(new V1ToV2SchemaMigration());
            }
        }

        /// <summary>
        /// Registers a migration step.
        /// </summary>
        /// <param name="migration">The migration implementation.</param>
        /// <exception cref="ArgumentNullException">Thrown when migration is null.</exception>
        /// <exception cref="ArgumentException">
        /// Thrown when migration has invalid versions (TargetVersion &lt;= SourceVersion or TargetVersion != SourceVersion + 1)
        /// or when a migration for the specified SourceVersion has already been registered.
        /// </exception>
        public void RegisterMigration(IConfigurationMigration migration)
        {
            if (migration == null) throw new ArgumentNullException(nameof(migration));

            if (migration.TargetVersion <= migration.SourceVersion)
            {
                throw new ArgumentException(
                    $"Migration TargetVersion ({migration.TargetVersion}) must be greater than SourceVersion ({migration.SourceVersion}).",
                    nameof(migration));
            }

            if (migration.TargetVersion != migration.SourceVersion + 1)
            {
                throw new ArgumentException(
                    $"Migration must advance schema version by exactly one step (SourceVersion: {migration.SourceVersion}, TargetVersion: {migration.TargetVersion}).",
                    nameof(migration));
            }

            if (_migrations.ContainsKey(migration.SourceVersion))
            {
                throw new ArgumentException(
                    $"A migration for source version {migration.SourceVersion} has already been registered.",
                    nameof(migration));
            }

            _migrations[migration.SourceVersion] = migration;
        }

        /// <summary>
        /// Migrates a configuration to <see cref="CurrentSchemaVersion"/> if its version is older.
        /// Always returns an independent cloned snapshot and never mutates the original source instance.
        /// </summary>
        /// <param name="source">The source configuration to migrate.</param>
        /// <returns>A migrated, independent configuration snapshot with SchemaVersion equal to <see cref="CurrentSchemaVersion"/>.</returns>
        /// <exception cref="ArgumentNullException">Thrown when source is null.</exception>
        /// <exception cref="UnsupportedSchemaVersionException">
        /// Thrown when source specifies a SchemaVersion newer than <see cref="CurrentSchemaVersion"/>.
        /// </exception>
        /// <exception cref="ConfigurationMigrationException">Thrown when a migration step fails.</exception>
        public ParserConfiguration MigrateToLatest(ParserConfiguration source)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));

            if (source.SchemaVersion > CurrentSchemaVersion)
            {
                throw new UnsupportedSchemaVersionException(source.SchemaVersion, CurrentSchemaVersion);
            }

            // Always operate on a deep snapshot to guarantee caller immutability
            var current = source.Snapshot();

            if (current.SchemaVersion == CurrentSchemaVersion)
            {
                return current;
            }

            while (current.SchemaVersion < CurrentSchemaVersion)
            {
                int currentVersion = current.SchemaVersion;
                if (!_migrations.TryGetValue(currentVersion, out var migration))
                {
                    throw new ConfigurationMigrationException(
                        $"No migration registered to transform from schema version {currentVersion} to {currentVersion + 1}.",
                        currentVersion,
                        CurrentSchemaVersion);
                }

                try
                {
                    migration.Migrate(current);
                }
                catch (ConfigurationMigrationException)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    throw new ConfigurationMigrationException(
                        $"Error executing migration from version {migration.SourceVersion} to {migration.TargetVersion}: {ex.Message}",
                        migration.SourceVersion,
                        migration.TargetVersion,
                        ex);
                }

                if (current.SchemaVersion != migration.TargetVersion)
                {
                    throw new ConfigurationMigrationException(
                        $"Migration handler for version {migration.SourceVersion} failed to advance schema version to {migration.TargetVersion}. Actual: {current.SchemaVersion}.",
                        migration.SourceVersion,
                        migration.TargetVersion);
                }
            }

            return current;
        }
    }
}
