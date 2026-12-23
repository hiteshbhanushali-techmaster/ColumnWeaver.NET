using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using ColumnWeaver.NET.Core.Interfaces;

namespace ColumnWeaver.NET.Infrastructure.PropertyResolution
{
    /// <summary>
    /// A high-performance <see cref="IPropertyResolver"/> that navigates
    /// <see cref="JToken"/> and <see cref="JObject"/> graphs using Newtonsoft.Json's
    /// <see cref="JToken.SelectToken(string)"/> with dot-path notation.
    /// </summary>
    /// <remarks>
    /// <b>Supported path syntax:</b>
    /// <list type="table">
    ///   <item><term><c>Name</c></term><description>Top-level property</description></item>
    ///   <item><term><c>Customer.Address.City</c></term><description>Nested path (SelectToken dot notation)</description></item>
    ///   <item><term><c>Orders[0].Amount</c></term><description>Array indexer (JSONPath subset)</description></item>
    /// </list>
    ///
    /// <b>Type coercion:</b>
    /// <list type="bullet">
    ///   <item>Primitives (long, double, bool, string, DateTime) are coerced to native CLR types for arithmetic, formatting, and post-processing.</item>
    ///   <item><see cref="JArray"/> and <see cref="JObject"/> instances are preserved as objects for collection expansion (1:N flattening) and nested navigation.</item>
    ///   <item>Explicit JSON nulls and missing properties evaluate to <c>null</c> without throwing exceptions.</item>
    /// </list>
    ///
    /// <b>Thread safety:</b>
    /// This resolver is stateless and safe for concurrent execution across multiple threads,
    /// provided the underlying <see cref="JToken"/> / <see cref="JObject"/> graphs are not concurrently mutated during parsing.
    /// </remarks>
    public sealed class JObjectPropertyResolver : IPropertyResolver
    {
        // -----------------------------------------------------------------
        //  IPropertyResolver
        // -----------------------------------------------------------------

        /// <inheritdoc />
        public object? Resolve(object source, string propertyPath)
        {
            if (source is not JToken jToken)
                return null;

            if (string.IsNullOrWhiteSpace(propertyPath))
                return null;

            try
            {
                var token = jToken.SelectToken(propertyPath);
                if (token == null)
                    return null;

                return CoerceToken(token);
            }
            catch (JsonException)
            {
                return null;
            }
        }

        /// <inheritdoc />
        public bool CanResolve(Type sourceType, string propertyPath)
            => typeof(JToken).IsAssignableFrom(sourceType);

        /// <inheritdoc />
        /// <remarks>
        /// <see cref="JToken"/> is dynamically typed — there is no static type
        /// information for individual properties. Always returns <c>typeof(object)</c>
        /// so that <c>ExecutionPlanCompiler</c> falls back to the safe default.
        /// </remarks>
        public Type? ResolveType(Type sourceType, string propertyPath)
            => typeof(JToken).IsAssignableFrom(sourceType) ? typeof(object) : null;

        // -----------------------------------------------------------------
        //  Private helpers
        // -----------------------------------------------------------------

        /// <summary>
        /// Coerces a <see cref="JToken"/> to a native CLR type so that NCalc
        /// arithmetic and boolean expressions evaluate correctly against the value,
        /// while preserving container tokens (<see cref="JArray"/>, <see cref="JObject"/>)
        /// for collection expansion and nested navigation.
        /// </summary>
        private static object? CoerceToken(JToken? token)
        {
            if (token == null || token.Type == JTokenType.Null)
                return null;

            if (token is JValue jVal)
                return jVal.Value;

            return token;
        }
    }
}
