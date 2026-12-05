namespace tesseract_sharp.Core
{
    /// <summary>
    /// A detected form field (label / value pair).
    /// </summary>
    public sealed class OcrKeyValue
    {
        public required string Key { get; init; }
        public required string Value { get; init; }
        public OcrRect? KeyBounds { get; init; }
        public OcrRect? ValueBounds { get; init; }
    }
}