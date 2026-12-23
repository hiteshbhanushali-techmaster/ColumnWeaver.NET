namespace ColumnWeaver.NET.Core.Columns
{
    /// <summary>
    /// A column that substitutes a source property or column value using an in-memory dictionary.
    /// </summary>
    public sealed class LookupColumn : ColumnDefinition
    {
        /// <summary>
        /// Gets or sets the dot-separated source path or column token (${ColumnName}) to look up.
        /// </summary>
        public string SourcePath { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the identifier of the lookup table defined in
        /// <see cref="ParserConfiguration.ParserConfiguration.LookupDictionaries"/>.
        /// </summary>
        public string LookupDictionaryName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the fallback string emitted when the lookup key is not found.
        /// </summary>
        public string? MissingKeyFallback { get; set; }

        /// <summary>
        /// Gets or sets the behavior when a key is not found in the lookup table.
        /// Default is <see cref="MissingKeyBehavior.UseFallback"/>.
        /// </summary>
        public MissingKeyBehavior MissingKeyBehavior { get; set; } = MissingKeyBehavior.UseFallback;

        /// <inheritdoc />
        public override ColumnDefinition Clone()
        {
            var copy = new LookupColumn
            {
                SourcePath = this.SourcePath,
                LookupDictionaryName = this.LookupDictionaryName,
                MissingKeyFallback = this.MissingKeyFallback,
                MissingKeyBehavior = this.MissingKeyBehavior
            };
            CopyBasePropertiesTo(copy);
            return copy;
        }
    }
}
