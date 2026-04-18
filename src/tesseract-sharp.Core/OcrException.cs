namespace tesseract_sharp.Core
{
    /// <summary>
    /// Represents errors that occur during OCR operations.
    /// </summary>
    public sealed class OcrException : Exception
    {
        /// <summary>
        /// Initializes a new OCR exception with a message.
        /// </summary>
        /// <param name="message">Error message.</param>
        public OcrException(string message) : base(message) { }

        /// <summary>
        /// Initializes a new OCR exception with a message and inner exception.
        /// </summary>
        /// <param name="message">Error message.</param>
        /// <param name="innerException">Inner exception.</param>
        public OcrException(string message, Exception innerException)
            : base(message, innerException) { }
    }
}
