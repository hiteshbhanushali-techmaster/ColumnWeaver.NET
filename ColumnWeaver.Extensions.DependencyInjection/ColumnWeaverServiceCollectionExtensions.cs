using System;
using ColumnWeaver.Extensions.DependencyInjection;

namespace Microsoft.Extensions.DependencyInjection
{
    /// <summary>
    /// Service collection extension methods for registering ColumnWeaver.NET services.
    /// </summary>
    public static class ColumnWeaverServiceCollectionExtensions
    {
        /// <summary>
        /// Registers ColumnWeaver services, options, and client factory into the service collection.
        /// </summary>
        /// <param name="services">The service collection to add services to.</param>
        /// <param name="configure">The builder action used to register named schemas and options.</param>
        /// <returns>The original service collection for chaining.</returns>
        public static IServiceCollection AddColumnWeaver(
            this IServiceCollection services,
            Action<ColumnWeaverOptionsBuilder> configure)
        {
            if (services == null) throw new ArgumentNullException(nameof(services));
            if (configure == null) throw new ArgumentNullException(nameof(configure));

            var options = new ColumnWeaverOptions();
            var builder = new ColumnWeaverOptionsBuilder(options);
            configure(builder);

            services.AddSingleton(options);
            services.AddSingleton<IColumnWeaverFactory, ColumnWeaverFactory>();

            return services;
        }
    }
}
