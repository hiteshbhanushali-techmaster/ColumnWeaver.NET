namespace ColumnWeaver.Extensions.AspNetCore
{
    /// <summary>
    /// Standard MIME media types supported by ColumnWeaver.NET ASP.NET Core integration.
    /// </summary>
    public static class ColumnWeaverMediaTypes
    {
        public const string TextCsv = "text/csv";
        public const string TextTabSeparated = "text/tab-separated-values";
        public const string TextPlain = "text/plain";
        public const string ApplicationFixedWidth = "application/x-fixedwidth";
        public const string ApplicationColumnWeaverFixed = "application/vnd.columnweaver.fixed";
        public const string TextFixedWidth = "text/fixedwidth";
        public const string TextColumnWeaver = "text/x-columnweaver";
    }
}
