namespace ColumnWeaver.NET.Core.Columns
{
    /// <summary>
    /// Specifies the output format for an <see cref="EnumColumn"/>.
    /// </summary>
    public enum EnumFormat
    {
        /// <summary>
        /// Emits the identifier name of the enum value (e.g. "Active").
        /// </summary>
        Name = 0,

        /// <summary>
        /// Emits the underlying numeric value of the enum (e.g. "1").
        /// </summary>
        NumericValue = 1,

        /// <summary>
        /// Looks up the member name in <see cref="EnumColumn.ValueMap"/> and emits the mapped text.
        /// </summary>
        CustomMap = 2
    }
}
