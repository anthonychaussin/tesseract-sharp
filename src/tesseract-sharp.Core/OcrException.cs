namespace tesseract_sharp.Core
{
    /// <summary>
    /// Represents errors that occur during OCR operations.
    /// </summary>
    public sealed class OcrException : Exception
    {
        public OcrException(string message) : base(message) { }

        public OcrException(string message, Exception innerException)
            : base(message, innerException) { }

        public OcrException(string message, string code)
            : base(message)
        {
            Code = code;
        }

        /// <summary>
        /// Optional machine-readable error code (e.g. InputRejected).
        /// </summary>
        public string? Code { get; }
    }
}