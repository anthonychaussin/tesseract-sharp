namespace tesseract_sharp.Core
{
    /// <summary>
    /// Represents errors that occur during OCR operations.
    /// </summary>
    public sealed class OcrException : Exception
    {
        /// <summary>
        /// Creates an OCR exception with a message.
        /// </summary>
        public OcrException(string message) : base(message) { }

        /// <summary>
        /// Creates an OCR exception with a message and inner exception.
        /// </summary>
        public OcrException(string message, Exception innerException)
            : base(message, innerException) { }

        /// <summary>
        /// Creates an OCR exception with a message and machine-readable <paramref name="code"/>.
        /// </summary>
        /// <param name="message">Human-readable error message.</param>
        /// <param name="code">Optional code such as <c>InputRejected</c>.</param>
        public OcrException(string message, string code)
            : base(message)
        {
            Code = code;
        }

        /// <summary>
        /// Optional machine-readable error code (for example <c>InputRejected</c>).
        /// </summary>
        public string? Code { get; }
    }
}
