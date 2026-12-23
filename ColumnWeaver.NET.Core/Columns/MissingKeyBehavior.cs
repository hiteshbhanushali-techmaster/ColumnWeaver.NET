namespace ColumnWeaver.NET.Core.Columns
{
    /// <summary>
    /// Specifies the behavior when a lookup key is missing from a lookup table.
    /// </summary>
    public enum MissingKeyBehavior
    {
        /// <summary>
        /// Emits the string configured in <see cref="LookupColumn.MissingKeyFallback"/>.
        /// </summary>
        UseFallback = 0,

        /// <summary>
        /// Emits an empty string.
        /// </summary>
        EmitEmpty = 1,

        /// <summary>
        /// Throws a <see cref="System.Collections.Generic.KeyNotFoundException"/> indicating the missing key and dictionary name.
        /// </summary>
        ThrowException = 2,

        /// <summary>
        /// Emits the original source key.
        /// </summary>
        ReturnKey = 3
    }
}
