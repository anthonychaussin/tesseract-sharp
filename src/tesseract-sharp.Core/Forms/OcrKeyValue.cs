namespace tesseract_sharp.Core
{
    /// <summary>
    /// A detected form field represented as a label/value pair with optional bounding boxes.
    /// </summary>
    public sealed class OcrKeyValue
    {
        /// <summary>
        /// Field label text (left-hand side of a <c>Label : Value</c> pair).
        /// </summary>
        public required string Key { get; init; }

        /// <summary>
        /// Field value text (right-hand side of the pair).
        /// </summary>
        public required string Value { get; init; }

        /// <summary>
        /// Optional bounding box of the label in image coordinates.
        /// </summary>
        public OcrRect? KeyBounds { get; init; }

        /// <summary>
        /// Optional bounding box of the value in image coordinates.
        /// </summary>
        public OcrRect? ValueBounds { get; init; }
    }
}
