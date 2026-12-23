namespace ColumnWeaver.NET.Core.ParserConfiguration
{
    /// <summary>
    /// Defines the behavior when a flattened collection is null or contains zero elements.
    /// </summary>
    public enum EmptyCollectionBehavior
    {
        /// <summary>
        /// Emits a single output row containing parent values, with child fields emitted as null/empty.
        /// </summary>
        EmitRowWithNulls = 0,

        /// <summary>
        /// Emits zero rows for this parent input object.
        /// </summary>
        Skip = 1,

        /// <summary>
        /// Throws an <see cref="System.InvalidOperationException"/> if the collection is null or empty.
        /// </summary>
        ThrowException = 2
    }
}
