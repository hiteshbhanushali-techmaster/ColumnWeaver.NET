using System;
using System.Globalization;
using ColumnWeaver.NET.Application.Exceptions;
using ColumnWeaver.NET.Core.Columns;
using ColumnWeaver.NET.Core.Interfaces;

namespace ColumnWeaver.NET.Application.Evaluators
{
    /// <summary>
    /// Evaluates an <see cref="EnumColumn"/> by extracting the CLR enumeration property
    /// from the source object and rendering it as a name, numeric value, or custom mapped string.
    /// </summary>
    public sealed class EnumColumnEvaluator : IColumnEvaluator
    {
        private readonly IPropertyResolver _resolver;

        /// <summary>
        /// Initializes the evaluator with the property resolver to navigate property paths.
        /// </summary>
        /// <param name="resolver">The property resolver. Must not be null.</param>
        public EnumColumnEvaluator(IPropertyResolver resolver)
        {
            _resolver = resolver ?? throw new ArgumentNullException(nameof(resolver));
        }

        /// <inheritdoc />
        public bool CanEvaluate(ColumnDefinition column) => column is EnumColumn;

        /// <inheritdoc />
        public string Evaluate(ColumnDefinition column, IExecutionContext context)
        {
            if (column is not EnumColumn enumCol)
                throw new ArgumentException(
                    $"Expected {nameof(EnumColumn)}, received '{column?.GetType().Name}'.",
                    nameof(column));

            if (context.Source == null)
                return null!;

            if (string.IsNullOrWhiteSpace(enumCol.PropertyPath))
                throw new ColumnEvaluationException(
                    column.Id, column.Name,
                    "PropertyPath cannot be null or empty.");

            try
            {
                var resolved = _resolver.Resolve(context.Source, enumCol.PropertyPath);
                if (resolved == null)
                    return null!;

                switch (enumCol.Format)
                {
                    case EnumFormat.NumericValue:
                    {
                        var underlyingType = resolved is Enum
                            ? Enum.GetUnderlyingType(resolved.GetType())
                            : (Nullable.GetUnderlyingType(resolved.GetType()) ?? resolved.GetType());

                        object numericVal;
                        try
                        {
                            numericVal = Convert.ChangeType(resolved, underlyingType, CultureInfo.InvariantCulture);
                        }
                        catch
                        {
                            return enumCol.FallbackValue ?? Convert.ToString(resolved, CultureInfo.InvariantCulture) ?? string.Empty;
                        }

                        var formatString = column.Formatting.FormatString;
                        if (!string.IsNullOrEmpty(formatString) && numericVal is IFormattable formattable)
                            return formattable.ToString(formatString, CultureInfo.InvariantCulture);

                        return Convert.ToString(numericVal, CultureInfo.InvariantCulture) ?? (enumCol.FallbackValue ?? string.Empty);
                    }

                    case EnumFormat.CustomMap:
                    {
                        var name = resolved.ToString() ?? string.Empty;
                        if (enumCol.ValueMap != null && enumCol.ValueMap.TryGetValue(name, out var mapped))
                            return mapped;

                        return enumCol.FallbackValue ?? string.Empty;
                    }

                    case EnumFormat.Name:
                    default:
                    {
                        if (resolved is Enum enumVal)
                        {
                            if (Enum.IsDefined(enumVal.GetType(), enumVal))
                                return enumVal.ToString();

                            return enumCol.FallbackValue ?? enumVal.ToString();
                        }

                        return resolved.ToString() ?? (enumCol.FallbackValue ?? string.Empty);
                    }
                }
            }
            catch (Exception ex) when (ex is not ColumnEvaluationException)
            {
                throw new ColumnEvaluationException(
                    column.Id, column.Name,
                    $"Failed to resolve enum property path '{enumCol.PropertyPath}': {ex.Message}",
                    ex);
            }
        }
    }
}
