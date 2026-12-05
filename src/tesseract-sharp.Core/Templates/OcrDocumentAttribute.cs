namespace tesseract_sharp.Core
{
    /// <summary>
    /// Marks a DTO type as an OCR document template eligible for source generation.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class)]
    public sealed class OcrDocumentAttribute : Attribute
    {
        /// <summary>
        /// Creates a document template attribute.
        /// </summary>
        /// <param name="kind">Optional document kind hint (invoice, RIB, etc.).</param>
        public OcrDocumentAttribute(OcrDocumentKind kind = OcrDocumentKind.Generic) => Kind = kind;

        /// <summary>
        /// Document classification hint associated with the DTO.
        /// </summary>
        public OcrDocumentKind Kind { get; }
    }
}
