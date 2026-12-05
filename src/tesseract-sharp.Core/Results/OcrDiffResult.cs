namespace tesseract_sharp.Core
{
    /// <summary>
    /// Text comparison result between two OCR outputs or against expected text.
    /// </summary>
    public sealed class OcrDiffResult
    {
        /// <summary>
        /// Similarity ratio in [0, 1] (token Jaccard / Dice hybrid).
        /// </summary>
        public float Similarity { get; init; }

        /// <summary>
        /// Tokens present in B but not A.
        /// </summary>
        public IReadOnlyList<string> Added { get; init; } = Array.Empty<string>();

        /// <summary>
        /// Tokens present in A but not B.
        /// </summary>
        public IReadOnlyList<string> Removed { get; init; } = Array.Empty<string>();

        /// <summary>
        /// Tokens shared by both texts.
        /// </summary>
        public IReadOnlyList<string> Shared { get; init; } = Array.Empty<string>();
    }
}
