using System;
using System.Collections.Generic;
using System.Text;

namespace ColumnWeaver.Extensions.AspNetCore
{
    /// <summary>
    /// Configuration options for the ColumnWeaver ASP.NET Core output formatter.
    /// </summary>
    public sealed class ColumnWeaverFormattingOptions
    {
        /// <summary>
        /// Gets or sets the default schema configuration name to use if neither the action result
        /// nor the HTTP request specifies an explicit configuration name.
        /// </summary>
        public string? DefaultConfigurationName { get; set; }

        /// <summary>
        /// Gets or sets the query parameter name used to specify a configuration schema name.
        /// Defaults to "schema" (e.g. ?schema=ClientA or ?format=ClientA).
        /// </summary>
        public string SchemaQueryParameterName { get; set; } = "schema";

        /// <summary>
        /// Gets or sets the buffer size in bytes used when streaming formatted records to the HTTP response body.
        /// Defaults to 64 KB (65,536 bytes).
        /// </summary>
        public int BufferSize { get; set; } = 65536;

        /// <summary>
        /// Gets or sets the default encoding to use when none is explicitly negotiated.
        /// Defaults to UTF-8 without BOM.
        /// </summary>
        public Encoding DefaultEncoding { get; set; } = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);

        /// <summary>
        /// Gets a dictionary mapping specific media types to specific configuration names.
        /// For example, "text/csv" => "CsvSchema", "application/x-fixedwidth" => "FixedWidthSchema".
        /// </summary>
        public Dictionary<string, string> MediaTypeToSchemaMap { get; } =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    }
}
