using System;
using ColumnWeaver.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

namespace ColumnWeaver.Extensions.AspNetCore
{
    /// <summary>
    /// Extension methods for registering ColumnWeaver ASP.NET Core integration services and MVC formatters.
    /// </summary>
    public static class ColumnWeaverAspNetCoreServiceCollectionExtensions
    {
        /// <summary>
        /// Registers ColumnWeaver dependency injection services and adds the ColumnWeaver output formatter to MVC options.
        /// </summary>
        /// <param name="services">The service collection.</param>
        /// <param name="configureDi">Configuration action for schemas, builder rules, and DI factory registrations.</param>
        /// <param name="configureFormatting">Optional configuration action for output formatting options.</param>
        /// <returns>The same <see cref="IServiceCollection"/> for fluent chaining.</returns>
        public static IServiceCollection AddColumnWeaverAspNetCore(
            this IServiceCollection services,
            Action<ColumnWeaverOptionsBuilder> configureDi,
            Action<ColumnWeaverFormattingOptions>? configureFormatting = null)
        {
            if (services == null) throw new ArgumentNullException(nameof(services));
            if (configureDi == null) throw new ArgumentNullException(nameof(configureDi));

            services.AddColumnWeaver(configureDi);

            var formattingOptions = new ColumnWeaverFormattingOptions();
            configureFormatting?.Invoke(formattingOptions);
            services.AddSingleton(formattingOptions);

            services.Configure<MvcOptions>(mvcOptions =>
            {
                mvcOptions.AddColumnWeaverFormatters(formattingOptions);
            });

            return services;
        }
    }
}
