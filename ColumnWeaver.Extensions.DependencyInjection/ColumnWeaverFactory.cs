using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using ColumnWeaver.NET;

namespace ColumnWeaver.Extensions.DependencyInjection
{
    /// <summary>
    /// Thread-safe factory providing cached, precompiled <see cref="ColumnWeaverClient"/> instances.
    /// </summary>
    public sealed class ColumnWeaverFactory : IColumnWeaverFactory
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ColumnWeaverOptions _options;
        private readonly ConcurrentDictionary<string, ColumnWeaverClient> _clientCache =
            new ConcurrentDictionary<string, ColumnWeaverClient>(StringComparer.OrdinalIgnoreCase);

        public ColumnWeaverFactory(IServiceProvider serviceProvider, ColumnWeaverOptions options)
        {
            _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
            _options = options ?? throw new ArgumentNullException(nameof(options));
        }

        public ColumnWeaverClient GetClient(string? configurationName = null)
        {
            var resolvedName = ResolveName(configurationName);
            return _clientCache.GetOrAdd(resolvedName, name => CreateClient(name, null));
        }

        public ColumnWeaverClient GetClient<TSource>(string? configurationName = null)
        {
            return GetClient(configurationName, typeof(TSource));
        }

        public ColumnWeaverClient GetClient(string? configurationName, Type? sourceType)
        {
            var resolvedName = ResolveName(configurationName);

            if (sourceType == null)
            {
                return GetClient(resolvedName);
            }

            var cacheKey = $"{resolvedName}::{sourceType.FullName}";
            return _clientCache.GetOrAdd(cacheKey, _ => CreateClient(resolvedName, sourceType));
        }

        private string ResolveName(string? configurationName)
        {
            var resolved = !string.IsNullOrWhiteSpace(configurationName)
                ? configurationName
                : _options.DefaultConfigurationName;

            if (string.IsNullOrWhiteSpace(resolved))
            {
                throw new ArgumentException("Configuration name cannot be null or empty, and no default configuration was configured.", nameof(configurationName));
            }

            return resolved!;
        }

        private ColumnWeaverClient CreateClient(string configurationName, Type? explicitSourceType)
        {
            if (!_options.Registrations.TryGetValue(configurationName, out var registration))
            {
                var available = string.Join(", ", _options.Registrations.Keys.Select(k => $"'{k}'"));
                throw new KeyNotFoundException(
                    $"No ColumnWeaver configuration named '{configurationName}' was registered in the dependency injection container. " +
                    $"Available configurations: [{(string.IsNullOrEmpty(available) ? "none" : available)}].");
            }

            var config = registration.ConfigurationFactory(_serviceProvider).Snapshot();
            var targetSourceType = explicitSourceType ?? registration.PrecompiledSourceType;

            var parserOptions = registration.Options != null ? registration.Options.Clone() : new ParserOptions();
            if (registration.IsFrozen)
            {
                parserOptions.IsFrozen = true;
            }

            if (targetSourceType != null)
            {
                return ColumnWeaverClient.CreatePrecompiled(config, targetSourceType, parserOptions);
            }

            return ColumnWeaverClient.Create(config, parserOptions);
        }
    }
}
