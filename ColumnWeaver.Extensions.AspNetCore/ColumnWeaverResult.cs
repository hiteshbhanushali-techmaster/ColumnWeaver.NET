using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ColumnWeaver.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

namespace ColumnWeaver.Extensions.AspNetCore
{
    /// <summary>
    /// An action result that formats data records using a ColumnWeaver.NET configuration.
    /// Integrates seamlessly with ASP.NET Core content negotiation and streaming pipelines.
    /// </summary>
    public class ColumnWeaverResult : ObjectResult
    {
        /// <summary>
        /// Key used to store and retrieve the requested schema name in <see cref="Microsoft.AspNetCore.Http.HttpContext.Items"/>.
        /// </summary>
        public const string HttpContextItemSchemaKey = "__ColumnWeaverSchema";

        /// <summary>
        /// Key used to indicate that the executed result originated from an explicit <see cref="ColumnWeaverResult"/>.
        /// </summary>
        public const string HttpContextItemExplicitResultKey = "__ColumnWeaverExplicitResult";

        /// <summary>
        /// Gets or sets the explicit ColumnWeaver configuration name to use for formatting.
        /// When null, the schema is resolved from route data, query parameters, or default configuration.
        /// </summary>
        public string? ConfigurationName { get; set; }

        public ColumnWeaverResult(object? value, string? configurationName = null)
            : base(value)
        {
            ConfigurationName = configurationName;

            // Register supported media types on ObjectResult for content negotiation
            ContentTypes.Add(ColumnWeaverMediaTypes.TextCsv);
            ContentTypes.Add(ColumnWeaverMediaTypes.TextTabSeparated);
            ContentTypes.Add(ColumnWeaverMediaTypes.ApplicationFixedWidth);
            ContentTypes.Add(ColumnWeaverMediaTypes.ApplicationColumnWeaverFixed);
            ContentTypes.Add(ColumnWeaverMediaTypes.TextFixedWidth);
            ContentTypes.Add(ColumnWeaverMediaTypes.TextPlain);
            ContentTypes.Add(ColumnWeaverMediaTypes.TextColumnWeaver);
        }

        /// <inheritdoc />
        public override async Task ExecuteResultAsync(ActionContext context)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));

            context.HttpContext.Items[HttpContextItemExplicitResultKey] = true;
            if (!string.IsNullOrWhiteSpace(ConfigurationName))
            {
                context.HttpContext.Items[HttpContextItemSchemaKey] = ConfigurationName;
            }

            // Ensure ColumnWeaverOutputFormatter is available in this result's formatters collection
            if (!Formatters.Any(f => f is ColumnWeaverOutputFormatter))
            {
                var services = context.HttpContext.RequestServices;
                var options = services.GetService<ColumnWeaverFormattingOptions>();
                var factory = services.GetService<IColumnWeaverFactory>();
                Formatters.Add(new ColumnWeaverOutputFormatter(options, factory));
            }

            await base.ExecuteResultAsync(context).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Generic strongly-typed action result for ColumnWeaver-formatted streaming responses.
    /// </summary>
    /// <typeparam name="T">The record type.</typeparam>
    public sealed class ColumnWeaverResult<T> : ColumnWeaverResult
    {
        public ColumnWeaverResult(IEnumerable<T>? data, string? configurationName = null)
            : base(data, configurationName)
        {
        }

        public ColumnWeaverResult(IAsyncEnumerable<T>? data, string? configurationName = null)
            : base(data, configurationName)
        {
        }

        public ColumnWeaverResult(T? singleItem, string? configurationName = null)
            : base(singleItem, configurationName)
        {
        }
    }
}
