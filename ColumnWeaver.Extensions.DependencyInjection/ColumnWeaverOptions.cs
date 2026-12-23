using System;
using System.Collections.Generic;

namespace ColumnWeaver.Extensions.DependencyInjection
{
    /// <summary>
    /// Configuration options for ColumnWeaver dependency injection services.
    /// </summary>
    public sealed class ColumnWeaverOptions
    {
        /// <summary>
        /// Gets or sets the default configuration name to use when no explicit configuration name is requested.
        /// </summary>
        public string? DefaultConfigurationName { get; set; }

        /// <summary>
        /// Gets the dictionary of registered named configurations.
        /// </summary>
        public Dictionary<string, ColumnWeaverRegistration> Registrations { get; } =
            new Dictionary<string, ColumnWeaverRegistration>(StringComparer.OrdinalIgnoreCase);
    }
}
