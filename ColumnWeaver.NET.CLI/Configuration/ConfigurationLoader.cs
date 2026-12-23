using System;
using System.IO;
using System.Text;
using ColumnWeaver.NET.Application.Migration;
using ColumnWeaver.NET.Core.ParserConfiguration;
using ColumnWeaver.NET.Infrastructure.Serialization;

namespace ColumnWeaver.NET.CLI.Configuration
{
    /// <summary>
    /// Loads, deserializes, and auto-migrates configuration files (JSON or XML) for the CLI.
    /// </summary>
    public static class ConfigurationLoader
    {
        public static ParserConfiguration Load(string configPath)
        {
            if (string.IsNullOrWhiteSpace(configPath))
            {
                throw new ArgumentException("Configuration file path cannot be empty.", nameof(configPath));
            }

            if (!File.Exists(configPath))
            {
                throw new FileNotFoundException($"Configuration file not found: '{configPath}'.", configPath);
            }

            string content = File.ReadAllText(configPath, Encoding.UTF8);
            if (string.IsNullOrWhiteSpace(content))
            {
                throw new InvalidOperationException($"Configuration file '{configPath}' is empty.");
            }

            bool isXml = configPath.EndsWith(".xml", StringComparison.OrdinalIgnoreCase) ||
                         content.TrimStart().StartsWith("<", StringComparison.Ordinal);

            IConfigurationSerializer serializer = isXml
                ? (IConfigurationSerializer)new XmlConfigurationSerializer()
                : (IConfigurationSerializer)new JsonConfigurationSerializer();

            ParserConfiguration parsed;
            try
            {
                parsed = serializer.Deserialize(content);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException(
                    $"Failed to deserialize configuration from '{configPath}': {ex.Message}", ex);
            }

            var migrationManager = new ConfigurationMigrationManager(registerDefaults: true);
            return migrationManager.MigrateToLatest(parsed);
        }
    }
}
