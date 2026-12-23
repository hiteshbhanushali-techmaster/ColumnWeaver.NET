using System;

namespace ColumnWeaver.Extensions.AspNetCore
{
    /// <summary>
    /// Specifies the ColumnWeaver configuration schema to use for formatting action responses.
    /// </summary>
    [AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = false, Inherited = true)]
    public sealed class ColumnWeaverSchemaAttribute : Attribute
    {
        public string SchemaName { get; }

        public ColumnWeaverSchemaAttribute(string schemaName)
        {
            if (string.IsNullOrWhiteSpace(schemaName))
                throw new ArgumentException("Schema name cannot be null or empty.", nameof(schemaName));

            SchemaName = schemaName;
        }
    }
}
