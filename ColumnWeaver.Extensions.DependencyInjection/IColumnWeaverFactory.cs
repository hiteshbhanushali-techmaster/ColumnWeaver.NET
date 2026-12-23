using System;
using ColumnWeaver.NET;

namespace ColumnWeaver.Extensions.DependencyInjection
{
    /// <summary>
    /// Factory for resolving named, cached <see cref="ColumnWeaverClient"/> instances in dependency injection scenarios.
    /// </summary>
    public interface IColumnWeaverFactory
    {
        /// <summary>
        /// Retrieves a configured, thread-safe <see cref="ColumnWeaverClient"/> instance by its configuration name.
        /// When <paramref name="configurationName"/> is omitted or null, the default configuration is resolved.
        /// </summary>
        /// <param name="configurationName">The unique name of the registered configuration, or null for default.</param>
        /// <returns>A precompiled or configured <see cref="ColumnWeaverClient"/>.</returns>
        ColumnWeaverClient GetClient(string? configurationName = null);

        /// <summary>
        /// Retrieves a configured <see cref="ColumnWeaverClient"/> precompiled for the source object type <typeparamref name="TSource"/>.
        /// When <paramref name="configurationName"/> is omitted or null, the default configuration is resolved.
        /// </summary>
        /// <typeparam name="TSource">The CLR type of the objects to be parsed.</typeparam>
        /// <param name="configurationName">The unique name of the registered configuration, or null for default.</param>
        /// <returns>A precompiled <see cref="ColumnWeaverClient"/>.</returns>
        ColumnWeaverClient GetClient<TSource>(string? configurationName = null);

        /// <summary>
        /// Retrieves a configured <see cref="ColumnWeaverClient"/> precompiled for the specified source type.
        /// When <paramref name="configurationName"/> is omitted or null, the default configuration is resolved.
        /// </summary>
        /// <param name="configurationName">The unique name of the registered configuration, or null for default.</param>
        /// <param name="sourceType">The CLR type of the objects to be parsed, or null for dynamic binding.</param>
        /// <returns>A precompiled <see cref="ColumnWeaverClient"/>.</returns>
        ColumnWeaverClient GetClient(string? configurationName, Type? sourceType);
    }
}
