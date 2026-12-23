using System;

namespace ColumnWeaver.Testing
{
    /// <summary>
    /// Encapsulates comparison and diffing options for ColumnWeaver output assertions.
    /// </summary>
    public sealed class ComparisonOptions
    {
        /// <summary>
        /// Controls how line endings (\r\n vs \n) are evaluated. Default is <see cref="LineEndingComparison.Normalize"/>.
        /// </summary>
        public LineEndingComparison LineEndings { get; set; } = LineEndingComparison.Normalize;

        /// <summary>
        /// Controls whitespace evaluation. Default is <see cref="WhitespaceComparison.Strict"/>.
        /// </summary>
        public WhitespaceComparison Whitespace { get; set; } = WhitespaceComparison.Strict;

        /// <summary>
        /// Controls string case-sensitivity and culture rules. Default is <see cref="StringComparison.Ordinal"/>.
        /// </summary>
        public StringComparison TextComparison { get; set; } = StringComparison.Ordinal;

        /// <summary>
        /// Maximum number of characters displayed in a diff mismatch snippet. Default is 300.
        /// </summary>
        public int MaxDiffSnippetLength { get; set; } = 300;

        /// <summary>
        /// Maximum number of mismatch records displayed before truncation in batch comparisons. Default is 5.
        /// </summary>
        public int MaxMismatchRecordsToDisplay { get; set; } = 5;

        /// <summary>
        /// Gets a preset requiring strict line endings, strict whitespace, and ordinal comparison.
        /// </summary>
        public static ComparisonOptions Exact => new ComparisonOptions
        {
            LineEndings = LineEndingComparison.Strict,
            Whitespace = WhitespaceComparison.Strict,
            TextComparison = StringComparison.Ordinal
        };

        /// <summary>
        /// Gets a preset normalizing line endings, ignoring trailing whitespace, and using case-insensitive ordinal comparison.
        /// </summary>
        public static ComparisonOptions Relaxed => new ComparisonOptions
        {
            LineEndings = LineEndingComparison.Normalize,
            Whitespace = WhitespaceComparison.IgnoreTrailing,
            TextComparison = StringComparison.OrdinalIgnoreCase
        };

        /// <summary>
        /// Creates a shallow clone of this options instance.
        /// </summary>
        public ComparisonOptions Clone() => (ComparisonOptions)MemberwiseClone();
    }

    /// <summary>
    /// Specifies how line endings are treated during record and output assertions.
    /// </summary>
    public enum LineEndingComparison
    {
        /// <summary>
        /// Strict comparison. \r\n and \n are considered different characters.
        /// </summary>
        Strict = 0,

        /// <summary>
        /// Normalizes CRLF (\r\n) and CR (\r) to LF (\n) before comparing.
        /// </summary>
        Normalize = 1
    }

    /// <summary>
    /// Specifies how whitespace is treated during output comparisons.
    /// </summary>
    public enum WhitespaceComparison
    {
        /// <summary>
        /// Exact whitespace comparison.
        /// </summary>
        Strict = 0,

        /// <summary>
        /// Trims trailing whitespace from each record or line before comparing.
        /// </summary>
        IgnoreTrailing = 1
    }
}
