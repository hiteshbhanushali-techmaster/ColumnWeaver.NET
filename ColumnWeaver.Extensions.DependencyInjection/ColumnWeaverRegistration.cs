using System;
using ColumnWeaver.NET;
using ColumnWeaver.NET.Core.ParserConfiguration;

namespace ColumnWeaver.Extensions.DependencyInjection
{
    /// <summary>
    /// Represents a named parser configuration registration in the DI container.
    /// </summary>
    public sealed class ColumnWeaverRegistration
    {
        public string Name { get; }
        public Func<IServiceProvider, ParserConfiguration> ConfigurationFactory { get; }
        public Type? PrecompiledSourceType { get; set; }
        public ParserOptions? Options { get; set; }
        public bool IsFrozen { get; set; } = true;

        public ColumnWeaverRegistration(
            string name,
            Func<IServiceProvider, ParserConfiguration> configurationFactory,
            Type? precompiledSourceType = null,
            ParserOptions? options = null)
        {
            Name = name ?? throw new ArgumentNullException(nameof(name));
            ConfigurationFactory = configurationFactory ?? throw new ArgumentNullException(nameof(configurationFactory));
            PrecompiledSourceType = precompiledSourceType;
            Options = options;
        }
    }
}
