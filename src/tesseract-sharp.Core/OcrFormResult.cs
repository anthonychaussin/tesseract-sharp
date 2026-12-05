namespace tesseract_sharp.Core
{
    /// <summary>
    /// Form field extraction result.
    /// </summary>
    public sealed class OcrFormResult
    {
        public required IReadOnlyList<OcrKeyValue> Fields { get; init; }
        public OcrResult? Source { get; init; }
    }
}