using System;
using Microsoft.AspNetCore.Mvc;

namespace ColumnWeaver.Extensions.AspNetCore
{
    /// <summary>
    /// Extension methods for configuring ColumnWeaver formatters on <see cref="MvcOptions"/>.
    /// </summary>
    public static class ColumnWeaverMvcOptionsExtensions
    {
        /// <summary>
        /// Adds the <see cref="ColumnWeaverOutputFormatter"/> to the MVC output formatters collection.
        /// </summary>
        /// <param name="options">The MVC options instance.</param>
        /// <param name="configure">Optional configuration callback for formatting and schema options.</param>
        /// <returns>The same <see cref="MvcOptions"/> for fluent chaining.</returns>
        public static MvcOptions AddColumnWeaverFormatters(
            this MvcOptions options,
            Action<ColumnWeaverFormattingOptions>? configure = null)
        {
            if (options == null) throw new ArgumentNullException(nameof(options));

            var formattingOptions = new ColumnWeaverFormattingOptions();
            configure?.Invoke(formattingOptions);

            options.OutputFormatters.Insert(0, new ColumnWeaverOutputFormatter(formattingOptions));
            return options;
        }

        /// <summary>
        /// Adds the <see cref="ColumnWeaverOutputFormatter"/> to the MVC output formatters collection with specific options.
        /// </summary>
        /// <param name="options">The MVC options instance.</param>
        /// <param name="formattingOptions">The formatting options instance.</param>
        /// <returns>The same <see cref="MvcOptions"/> for fluent chaining.</returns>
        public static MvcOptions AddColumnWeaverFormatters(
            this MvcOptions options,
            ColumnWeaverFormattingOptions formattingOptions)
        {
            if (options == null) throw new ArgumentNullException(nameof(options));
            if (formattingOptions == null) throw new ArgumentNullException(nameof(formattingOptions));

            options.OutputFormatters.Insert(0, new ColumnWeaverOutputFormatter(formattingOptions));
            return options;
        }
    }
}
