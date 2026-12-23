using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using ColumnWeaver.Extensions.DependencyInjection;
using ColumnWeaver.NET;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Formatters;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Net.Http.Headers;

namespace ColumnWeaver.Extensions.AspNetCore
{
    /// <summary>
    /// ASP.NET Core <see cref="TextOutputFormatter"/> that serializes objects, collections, and
    /// <see cref="IAsyncEnumerable{T}"/> streams into formatted delimited or fixed-width text
    /// using ColumnWeaver.NET transformation configurations.
    /// </summary>
    public class ColumnWeaverOutputFormatter : TextOutputFormatter
    {
        private readonly ColumnWeaverFormattingOptions _options;
        private readonly IColumnWeaverFactory? _factory;

        private static readonly ConcurrentDictionary<Type, Func<object, ColumnWeaverClient, TextWriter, CancellationToken, Task>> _asyncStreamers =
            new ConcurrentDictionary<Type, Func<object, ColumnWeaverClient, TextWriter, CancellationToken, Task>>();

        /// <summary>
        /// Initializes a new instance of <see cref="ColumnWeaverOutputFormatter"/>.
        /// </summary>
        /// <param name="options">Optional formatting and schema resolution options.</param>
        /// <param name="factory">Optional pre-resolved ColumnWeaver factory; if null, resolved from request services.</param>
        public ColumnWeaverOutputFormatter(
            ColumnWeaverFormattingOptions? options = null,
            IColumnWeaverFactory? factory = null)
        {
            _options = options ?? new ColumnWeaverFormattingOptions();
            _factory = factory;

            SupportedMediaTypes.Add(MediaTypeHeaderValue.Parse(ColumnWeaverMediaTypes.TextCsv));
            SupportedMediaTypes.Add(MediaTypeHeaderValue.Parse(ColumnWeaverMediaTypes.TextTabSeparated));
            SupportedMediaTypes.Add(MediaTypeHeaderValue.Parse(ColumnWeaverMediaTypes.TextPlain));
            SupportedMediaTypes.Add(MediaTypeHeaderValue.Parse(ColumnWeaverMediaTypes.ApplicationFixedWidth));
            SupportedMediaTypes.Add(MediaTypeHeaderValue.Parse(ColumnWeaverMediaTypes.ApplicationColumnWeaverFixed));
            SupportedMediaTypes.Add(MediaTypeHeaderValue.Parse(ColumnWeaverMediaTypes.TextFixedWidth));
            SupportedMediaTypes.Add(MediaTypeHeaderValue.Parse(ColumnWeaverMediaTypes.TextColumnWeaver));

            SupportedEncodings.Add(_options.DefaultEncoding);
            if (!SupportedEncodings.Any(e => e.CodePage == Encoding.UTF8.CodePage))
            {
                SupportedEncodings.Add(new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            }
            if (!SupportedEncodings.Any(e => e.CodePage == Encoding.Unicode.CodePage))
            {
                SupportedEncodings.Add(Encoding.Unicode);
            }
        }

        /// <inheritdoc />
        protected override bool CanWriteType(Type? type)
        {
            if (type == null)
            {
                return true;
            }

            if (typeof(ColumnWeaverResult).IsAssignableFrom(type))
            {
                return true;
            }

            // Exclude primitive scalar types that are clearly not tabular records
            if (type == typeof(string) || type.IsPrimitive || type == typeof(decimal) ||
                type == typeof(DateTime) || type == typeof(DateTimeOffset) ||
                type == typeof(TimeSpan) || type == typeof(Guid))
            {
                return false;
            }

            return true;
        }

        /// <inheritdoc />
        public override bool CanWriteResult(OutputFormatterCanWriteContext context)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));

            // 1. Explicit ColumnWeaverResult always matches
            if (context.Object is ColumnWeaverResult ||
                (context.ObjectType != null && typeof(ColumnWeaverResult).IsAssignableFrom(context.ObjectType)) ||
                (context.HttpContext?.Items.ContainsKey(ColumnWeaverResult.HttpContextItemExplicitResultKey) == true))
            {
                return CanWriteType(context.ObjectType);
            }

            // 2. Action / endpoint metadata specifies [ColumnWeaverSchema]
            var endpoint = context.HttpContext?.GetEndpoint();
            if (endpoint?.Metadata.GetMetadata<ColumnWeaverSchemaAttribute>() != null)
            {
                return CanWriteType(context.ObjectType);
            }

            // 3. Query string explicitly specifies schema
            if (context.HttpContext?.Request != null &&
                !string.IsNullOrEmpty(_options.SchemaQueryParameterName) &&
                context.HttpContext.Request.Query.ContainsKey(_options.SchemaQueryParameterName))
            {
                return CanWriteType(context.ObjectType);
            }

            // 4. Explicit ContentType requested matches one of our media types (not */* or text/*)
            if (context.ContentType.HasValue)
            {
                var raw = context.ContentType.Value;
                if (!raw.Equals("*/*", StringComparison.OrdinalIgnoreCase) &&
                    !raw.Equals("text/*", StringComparison.OrdinalIgnoreCase) &&
                    IsSupportedMediaType(raw))
                {
                    return CanWriteType(context.ObjectType);
                }
            }

            // 5. Explicit Accept header matches one of our media types (not */* or text/*)
            var acceptHeaders = context.HttpContext?.Request.Headers.Accept;
            if (acceptHeaders.HasValue && acceptHeaders.Value.Count > 0)
            {
                foreach (var header in acceptHeaders.Value)
                {
                    if (!string.IsNullOrEmpty(header))
                    {
                        if (MediaTypeHeaderValue.TryParse(header, out var parsedAccept) && parsedAccept.MediaType.HasValue)
                        {
                            var mediaType = parsedAccept.MediaType.Value;
                            if (!mediaType.Equals("*/*", StringComparison.OrdinalIgnoreCase) &&
                                !mediaType.Equals("text/*", StringComparison.OrdinalIgnoreCase) &&
                                IsSupportedMediaType(mediaType))
                            {
                                return CanWriteType(context.ObjectType);
                            }
                        }
                    }
                }
            }

            return false;
        }

        /// <inheritdoc />
        public override async Task WriteResponseBodyAsync(OutputFormatterWriteContext context, Encoding selectedEncoding)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (selectedEncoding == null) throw new ArgumentNullException(nameof(selectedEncoding));

            object? payload = context.Object;
            string? explicitSchema = null;

            if (payload is ColumnWeaverResult cwr)
            {
                explicitSchema = cwr.ConfigurationName;
                payload = cwr.Value;
            }

            if (payload == null)
            {
                return;
            }

            var schemaName = ResolveSchemaName(context, explicitSchema);

            var factory = _factory ?? context.HttpContext.RequestServices.GetService<IColumnWeaverFactory>();
            if (factory == null)
            {
                throw new InvalidOperationException(
                    "IColumnWeaverFactory is not registered in the service provider. " +
                    "Ensure services.AddColumnWeaver(...) is configured in application startup.");
            }

            var itemType = GetItemType(payload.GetType());
            var client = itemType != null
                ? factory.GetClient(schemaName, itemType)
                : factory.GetClient(schemaName);

            var response = context.HttpContext.Response;
            if (string.IsNullOrEmpty(response.ContentType))
            {
                string bareMediaType;
                if (context.ContentType.HasValue &&
                    MediaTypeHeaderValue.TryParse(context.ContentType.Value, out var parsedContextType) &&
                    parsedContextType.MediaType.HasValue &&
                    !parsedContextType.MediaType.Value.Equals("*/*", StringComparison.OrdinalIgnoreCase))
                {
                    bareMediaType = parsedContextType.MediaType.Value;
                }
                else
                {
                    bareMediaType = ResolveMediaTypeFromAccept(context) ?? ResolveDefaultMediaType(client);
                }

                response.ContentType = $"{bareMediaType}; charset={selectedEncoding.WebName}";
            }

            var cancellationToken = context.HttpContext.RequestAborted;
            cancellationToken.ThrowIfCancellationRequested();

            StreamWriter? writer = null;
            bool streamCompleted = false;
            try
            {
                writer = new StreamWriter(
                    response.Body,
                    selectedEncoding,
                    bufferSize: _options.BufferSize,
                    leaveOpen: true);

                var asyncInterface = payload.GetType().GetInterfaces()
                    .FirstOrDefault(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IAsyncEnumerable<>));

                if (asyncInterface != null)
                {
                    var genericItemType = asyncInterface.GetGenericArguments()[0];
                    var streamer = _asyncStreamers.GetOrAdd(genericItemType, CreateAsyncStreamer);
                    await streamer(payload, client, writer, cancellationToken).ConfigureAwait(false);
                }
                else if (payload is IEnumerable enumerable && !(payload is string))
                {
                    if (client.HasCollectionExpansion)
                    {
                        foreach (var item in enumerable)
                        {
                            cancellationToken.ThrowIfCancellationRequested();
                            foreach (var row in client.ParseFlattened(item))
                            {
                                cancellationToken.ThrowIfCancellationRequested();
                                await writer.WriteLineAsync(row).ConfigureAwait(false);
                            }
                        }
                    }
                    else
                    {
                        foreach (var row in client.ParseMany(enumerable.Cast<object>()))
                        {
                            cancellationToken.ThrowIfCancellationRequested();
                            await writer.WriteLineAsync(row).ConfigureAwait(false);
                        }
                    }
                }
                else
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    if (client.HasCollectionExpansion)
                    {
                        foreach (var row in client.ParseFlattened(payload))
                        {
                            cancellationToken.ThrowIfCancellationRequested();
                            await writer.WriteLineAsync(row).ConfigureAwait(false);
                        }
                    }
                    else
                    {
                        var row = client.Parse(payload);
                        await writer.WriteLineAsync(row).ConfigureAwait(false);
                    }
                }

                await writer.FlushAsync().ConfigureAwait(false);
                streamCompleted = true;
            }
            finally
            {
                if (writer != null)
                {
                    if (streamCompleted)
                    {
                        // Streaming completed without error: let any disposal failure propagate
                        await writer.DisposeAsync().ConfigureAwait(false);
                    }
                    else
                    {
                        // An exception already occurred in the try block (e.g. cancellation or I/O failure):
                        // suppress secondary disposal exception to preserve the primary exception.
                        try
                        {
                            await writer.DisposeAsync().ConfigureAwait(false);
                        }
                        catch
                        {
                            // Intentionally suppressed to preserve primary exception
                        }
                    }
                }
            }
        }

        private string? ResolveSchemaName(OutputFormatterWriteContext context, string? explicitSchema)
        {
            if (!string.IsNullOrWhiteSpace(explicitSchema))
            {
                return explicitSchema;
            }

            if (context.HttpContext?.Items.TryGetValue(ColumnWeaverResult.HttpContextItemSchemaKey, out var itemSchema) == true &&
                itemSchema is string s && !string.IsNullOrWhiteSpace(s))
            {
                return s;
            }

            var endpoint = context.HttpContext?.GetEndpoint();
            var schemaAttr = endpoint?.Metadata.GetMetadata<ColumnWeaverSchemaAttribute>();
            if (schemaAttr != null)
            {
                return schemaAttr.SchemaName;
            }

            if (context.HttpContext?.Request != null &&
                !string.IsNullOrEmpty(_options.SchemaQueryParameterName) &&
                context.HttpContext.Request.Query.TryGetValue(_options.SchemaQueryParameterName, out var queryVal))
            {
                var queryStr = queryVal.ToString();
                if (!string.IsNullOrWhiteSpace(queryStr))
                {
                    return queryStr;
                }
            }

            if (context.ContentType.HasValue)
            {
                string bare;
                if (MediaTypeHeaderValue.TryParse(context.ContentType.Value, out var parsed) && parsed.MediaType.HasValue)
                {
                    bare = parsed.MediaType.Value;
                }
                else
                {
                    bare = context.ContentType.Value.Split(';')[0].Trim();
                }

                if (_options.MediaTypeToSchemaMap.TryGetValue(bare, out var mappedSchema))
                {
                    return mappedSchema;
                }
            }

            return _options.DefaultConfigurationName;
        }

        private bool IsSupportedMediaType(string? mediaType)
        {
            if (string.IsNullOrWhiteSpace(mediaType)) return false;

            string bareMediaType = mediaType;
            if (MediaTypeHeaderValue.TryParse(mediaType, out var parsed) && parsed.MediaType.HasValue)
            {
                bareMediaType = parsed.MediaType.Value;
            }
            else
            {
                var semicolon = mediaType.IndexOf(';');
                if (semicolon >= 0)
                {
                    bareMediaType = mediaType.Substring(0, semicolon).Trim();
                }
            }

            for (int i = 0; i < SupportedMediaTypes.Count; i++)
            {
                var supported = SupportedMediaTypes[i];
                if (supported != null)
                {
                    var bareSupported = supported;
                    if (MediaTypeHeaderValue.TryParse(supported, out var parsedSupported) && parsedSupported.MediaType.HasValue)
                    {
                        bareSupported = parsedSupported.MediaType.Value;
                    }
                    if (string.Equals(bareSupported, bareMediaType, StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        private static string ResolveDefaultMediaType(ColumnWeaverClient client)
        {
            var config = client.Configuration;
            if (config == null) return ColumnWeaverMediaTypes.TextCsv;

            if (string.Equals(config.GlobalSeparator, "\t", StringComparison.Ordinal))
            {
                return ColumnWeaverMediaTypes.TextTabSeparated;
            }
            if (string.Equals(config.GlobalSeparator, ",", StringComparison.Ordinal))
            {
                return ColumnWeaverMediaTypes.TextCsv;
            }
            if (string.IsNullOrEmpty(config.GlobalSeparator))
            {
                return ColumnWeaverMediaTypes.ApplicationFixedWidth;
            }

            return ColumnWeaverMediaTypes.TextPlain;
        }

        private string? ResolveMediaTypeFromAccept(OutputFormatterWriteContext context)
        {
            var acceptHeaders = context.HttpContext?.Request.Headers.Accept;
            if (!acceptHeaders.HasValue || acceptHeaders.Value.Count == 0) return null;

            foreach (var header in acceptHeaders.Value)
            {
                if (!string.IsNullOrEmpty(header) &&
                    MediaTypeHeaderValue.TryParse(header, out var parsed) &&
                    parsed.MediaType.HasValue)
                {
                    var val = parsed.MediaType.Value;
                    if (!val.Equals("*/*", StringComparison.OrdinalIgnoreCase) &&
                        !val.Equals("text/*", StringComparison.OrdinalIgnoreCase) &&
                        IsSupportedMediaType(val))
                    {
                        return val;
                    }
                }
            }

            return null;
        }

        private static Type? GetItemType(Type type)
        {
            if (type == typeof(string)) return null;

            var enumerableInterface = type.GetInterfaces()
                .FirstOrDefault(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IEnumerable<>));
            if (enumerableInterface != null)
            {
                return enumerableInterface.GetGenericArguments()[0];
            }

            var asyncInterface = type.GetInterfaces()
                .FirstOrDefault(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IAsyncEnumerable<>));
            if (asyncInterface != null)
            {
                return asyncInterface.GetGenericArguments()[0];
            }

            return type;
        }

        private static Func<object, ColumnWeaverClient, TextWriter, CancellationToken, Task> CreateAsyncStreamer(Type itemType)
        {
            var method = typeof(ColumnWeaverOutputFormatter)
                .GetMethod(nameof(StreamAsyncEnumerableCore), BindingFlags.NonPublic | BindingFlags.Static)!
                .MakeGenericMethod(itemType);

            return (obj, client, writer, ct) => (Task)method.Invoke(null, new object[] { obj, client, writer, ct })!;
        }

        private static async Task StreamAsyncEnumerableCore<T>(
            object asyncEnumerableObj,
            ColumnWeaverClient client,
            TextWriter writer,
            CancellationToken cancellationToken)
        {
            var asyncEnumerable = (IAsyncEnumerable<T>)asyncEnumerableObj;
            await foreach (var item in asyncEnumerable.WithCancellation(cancellationToken).ConfigureAwait(false))
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (client.HasCollectionExpansion)
                {
                    foreach (var row in client.ParseFlattened(item))
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        await writer.WriteLineAsync(row).ConfigureAwait(false);
                    }
                }
                else
                {
                    var row = client.Parse(item!);
                    await writer.WriteLineAsync(row).ConfigureAwait(false);
                }
            }
        }
    }
}
