using System;
using System.IO;
using ColumnWeaver.NET;
using ColumnWeaver.NET.Application.Migration;
using ColumnWeaver.NET.Core.ParserConfiguration;
using ColumnWeaver.NET.Infrastructure.Serialization;

namespace ColumnWeaver.Extensions.DependencyInjection
{
    /// <summary>
    /// Fluent builder for registering and configuring ColumnWeaver parser schemas in dependency injection.
    /// </summary>
    public sealed class ColumnWeaverOptionsBuilder
    {
        private readonly ColumnWeaverOptions _options;

        public ColumnWeaverOptionsBuilder(ColumnWeaverOptions options)
        {
            _options = options ?? throw new ArgumentNullException(nameof(options));
        }

        public ColumnWeaverOptionsBuilder SetDefaultConfiguration(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Configuration name cannot be null or empty.", nameof(name));

            _options.DefaultConfigurationName = name;
            return this;
        }

        public ColumnWeaverOptionsBuilder AddConfiguration(
            string name,
            ParserConfiguration configuration,
            Type? precompileFor = null,
            ParserOptions? options = null)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Configuration name cannot be null or empty.", nameof(name));
            if (configuration == null)
                throw new ArgumentNullException(nameof(configuration));

            var migration = new ConfigurationMigrationManager(registerDefaults: true);
            var migrated = migration.MigrateToLatest(configuration);
            var snapshot = migrated.Snapshot();

            _options.Registrations[name] = new ColumnWeaverRegistration(
                name,
                sp => snapshot.Snapshot(),
                precompileFor,
                options);

            if (string.IsNullOrEmpty(_options.DefaultConfigurationName))
            {
                _options.DefaultConfigurationName = name;
            }

            return this;
        }

        public ColumnWeaverOptionsBuilder AddConfiguration(
            string name,
            Action<ParserConfigurationBuilder> configure,
            Type? precompileFor = null,
            ParserOptions? options = null)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Configuration name cannot be null or empty.", nameof(name));
            if (configure == null)
                throw new ArgumentNullException(nameof(configure));

            var builder = ParserConfigurationBuilder.Create();
            configure(builder);
            var config = builder.Build();

            return AddConfiguration(name, config, precompileFor, options);
        }

        public ColumnWeaverOptionsBuilder AddConfigurationFromJson(
            string name,
            string json,
            Type? precompileFor = null,
            ParserOptions? options = null)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Configuration name cannot be null or empty.", nameof(name));
            if (string.IsNullOrWhiteSpace(json))
                throw new ArgumentException("JSON content cannot be null or empty.", nameof(json));

            var serializer = new JsonConfigurationSerializer();
            var parsed = serializer.Deserialize(json);
            return AddConfiguration(name, parsed, precompileFor, options);
        }

        public ColumnWeaverOptionsBuilder AddConfigurationFromJsonFile(
            string name,
            string filePath,
            Type? precompileFor = null,
            ParserOptions? options = null)
        {
            if (string.IsNullOrWhiteSpace(filePath))
                throw new ArgumentException("File path cannot be null or empty.", nameof(filePath));

            if (!File.Exists(filePath))
                throw new FileNotFoundException($"Configuration file not found: '{filePath}'.", filePath);

            var serializer = new JsonConfigurationSerializer();
            var parsed = serializer.DeserializeFromFile(filePath);
            return AddConfiguration(name, parsed, precompileFor, options);
        }

        public ColumnWeaverOptionsBuilder AddConfigurationFromXml(
            string name,
            string xml,
            Type? precompileFor = null,
            ParserOptions? options = null)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Configuration name cannot be null or empty.", nameof(name));
            if (string.IsNullOrWhiteSpace(xml))
                throw new ArgumentException("XML content cannot be null or empty.", nameof(xml));

            var serializer = new XmlConfigurationSerializer();
            var parsed = serializer.Deserialize(xml);
            return AddConfiguration(name, parsed, precompileFor, options);
        }

        public ColumnWeaverOptionsBuilder AddConfigurationFromXmlFile(
            string name,
            string filePath,
            Type? precompileFor = null,
            ParserOptions? options = null)
        {
            if (string.IsNullOrWhiteSpace(filePath))
                throw new ArgumentException("File path cannot be null or empty.", nameof(filePath));

            if (!File.Exists(filePath))
                throw new FileNotFoundException($"Configuration file not found: '{filePath}'.", filePath);

            var serializer = new XmlConfigurationSerializer();
            var parsed = serializer.DeserializeFromFile(filePath);
            return AddConfiguration(name, parsed, precompileFor, options);
        }
    }
}
