using System;
using System.Collections.Generic;
using ColumnWeaver.NET.Application.Engine;
using ColumnWeaver.NET.Application.Exceptions;
using ColumnWeaver.NET.Core.Columns;
using ColumnWeaver.NET.Core.Interfaces;

namespace ColumnWeaver.NET.Application.Evaluators
{
    /// <summary>
    /// Evaluates a <see cref="LookupColumn"/> by retrieving a key from a source property
    /// or earlier column reference token and resolving the value in a named in-memory lookup table.
    /// </summary>
    public sealed class LookupColumnEvaluator : IColumnEvaluator
    {
        private readonly IPropertyResolver _resolver;

        /// <summary>
        /// Initializes the evaluator with the property resolver to navigate property paths.
        /// </summary>
        /// <param name="resolver">The property resolver. Must not be null.</param>
        public LookupColumnEvaluator(IPropertyResolver resolver)
        {
            _resolver = resolver ?? throw new ArgumentNullException(nameof(resolver));
        }

        /// <inheritdoc />
        public bool CanEvaluate(ColumnDefinition column) => column is LookupColumn;

        /// <inheritdoc />
        public string Evaluate(ColumnDefinition column, IExecutionContext context)
        {
            if (column is not LookupColumn lookupCol)
                throw new ArgumentException(
                    $"Expected {nameof(LookupColumn)}, received '{column?.GetType().Name}'.",
                    nameof(column));

            if (string.IsNullOrWhiteSpace(lookupCol.SourcePath))
                throw new ColumnEvaluationException(
                    column.Id, column.Name,
                    "SourcePath cannot be null or empty.");

            if (string.IsNullOrWhiteSpace(lookupCol.LookupDictionaryName))
                throw new ColumnEvaluationException(
                    column.Id, column.Name,
                    "LookupDictionaryName cannot be null or empty.");

            try
            {
                string? key = null;
                var sourcePath = lookupCol.SourcePath.Trim();

                if (sourcePath.StartsWith("${") && sourcePath.EndsWith("}"))
                {
                    var colName = sourcePath.Substring(2, sourcePath.Length - 3).Trim();
                    if (context is ColumnEvaluationContext colCtx)
                    {
                        if (colCtx.TryGetResultByName(colName, out var colVal))
                        {
                            key = colVal;
                        }
                        else if (colCtx.TryGetVariable(colName, out var vVal))
                        {
                            key = vVal?.ToString();
                        }
                    }
                    else if (context.TryGetVariable(colName, out var vVal))
                    {
                        key = vVal?.ToString();
                    }
                }
                else
                {
                    if (context.Source == null)
                        return null!;

                    var resolved = _resolver.Resolve(context.Source, lookupCol.SourcePath);
                    key = resolved?.ToString();
                }

                IDictionary<string, Dictionary<string, string>>? dicts = null;
                if (context is ColumnEvaluationContext colContext)
                {
                    dicts = colContext.Configuration.LookupDictionaries;
                }

                Dictionary<string, string>? table = null;
                if (dicts != null && dicts.TryGetValue(lookupCol.LookupDictionaryName, out var foundTable))
                {
                    table = foundTable;
                }

                if (table == null)
                {
                    return HandleMissing(lookupCol, key, isDictionaryMissing: true);
                }

                if (key != null && table.TryGetValue(key, out var mappedValue))
                {
                    return mappedValue;
                }

                return HandleMissing(lookupCol, key, isDictionaryMissing: false);
            }
            catch (KeyNotFoundException)
            {
                throw;
            }
            catch (Exception ex) when (ex is not ColumnEvaluationException)
            {
                throw new ColumnEvaluationException(
                    column.Id, column.Name,
                    $"Failed to evaluate lookup column '{lookupCol.Name}': {ex.Message}",
                    ex);
            }
        }

        private static string HandleMissing(LookupColumn lookupCol, string? key, bool isDictionaryMissing)
        {
            switch (lookupCol.MissingKeyBehavior)
            {
                case MissingKeyBehavior.ThrowException:
                    if (isDictionaryMissing)
                        throw new KeyNotFoundException($"Lookup dictionary '{lookupCol.LookupDictionaryName}' was not found.");
                    throw new KeyNotFoundException($"Key '{key}' was not found in lookup dictionary '{lookupCol.LookupDictionaryName}'.");

                case MissingKeyBehavior.EmitEmpty:
                    return string.Empty;

                case MissingKeyBehavior.ReturnKey:
                    return key ?? string.Empty;

                case MissingKeyBehavior.UseFallback:
                default:
                    return lookupCol.MissingKeyFallback ?? string.Empty;
            }
        }
    }
}
