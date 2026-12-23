using System;

namespace ColumnWeaver.Testing
{
    /// <summary>
    /// Thrown when a ColumnWeaver test assertion fails.
    /// </summary>
    public class ColumnWeaverAssertionException : Exception
    {
        /// <summary>
        /// Gets the expected string or value, if applicable.
        /// </summary>
        public string? Expected { get; }

        /// <summary>
        /// Gets the actual string or value produced, if applicable.
        /// </summary>
        public string? Actual { get; }

        /// <summary>
        /// Initializes a new instance of <see cref="ColumnWeaverAssertionException"/> with a failure message.
        /// </summary>
        public ColumnWeaverAssertionException(string message)
            : base(message)
        {
        }

        /// <summary>
        /// Initializes a new instance of <see cref="ColumnWeaverAssertionException"/> with expected and actual details.
        /// </summary>
        public ColumnWeaverAssertionException(string message, string? expected, string? actual)
            : base(message)
        {
            Expected = expected;
            Actual = actual;
        }

        /// <summary>
        /// Initializes a new instance of <see cref="ColumnWeaverAssertionException"/> with an inner exception.
        /// </summary>
        public ColumnWeaverAssertionException(string message, Exception? innerException)
            : base(message, innerException)
        {
        }
    }
}
