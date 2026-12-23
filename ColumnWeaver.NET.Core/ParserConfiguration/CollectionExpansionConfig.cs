namespace ColumnWeaver.NET.Core.ParserConfiguration
{
    /// <summary>
    /// Configures 1:N collection flattening for a single parent input object.
    /// </summary>
    public sealed class CollectionExpansionConfig
    {
        /// <summary>
        /// Gets or sets the dot-separated path to the primary driving collection on the input object
        /// (e.g. "Order.LineItems").
        /// </summary>
        public string CollectionPath { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the alias token used in column expressions and property paths to reference
        /// the current collection element. Default is "Item".
        /// Example: "${Item}.UnitPrice".
        /// </summary>
        public string ItemAlias { get; set; } = "Item";

        /// <summary>
        /// Gets or sets the behavior when the driving collection is null or contains zero elements.
        /// Default is <see cref="EmptyCollectionBehavior.EmitRowWithNulls"/>.
        /// </summary>
        public EmptyCollectionBehavior EmptyBehavior { get; set; } = EmptyCollectionBehavior.EmitRowWithNulls;

        /// <summary>
        /// Gets or sets the maximum number of child records permitted per input object
        /// as a denial-of-service guard. Default is 100,000.
        /// </summary>
        public int MaxRecordsPerSource { get; set; } = 100000;

        /// <summary>
        /// Creates an independent deep copy of this collection expansion configuration.
        /// </summary>
        public CollectionExpansionConfig Clone()
        {
            return new CollectionExpansionConfig
            {
                CollectionPath = this.CollectionPath,
                ItemAlias = this.ItemAlias,
                EmptyBehavior = this.EmptyBehavior,
                MaxRecordsPerSource = this.MaxRecordsPerSource
            };
        }
    }
}
