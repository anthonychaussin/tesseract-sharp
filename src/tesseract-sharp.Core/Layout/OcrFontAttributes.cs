namespace tesseract_sharp.Core
{
    /// <summary>
    /// Estimated typographic attributes for a recognized word.
    /// Requires <see cref="OcrOptions.EstimateFontAttributes"/> (Tesseract 5.5.5+).
    /// </summary>
    public sealed class OcrFontAttributes
    {
        /// <summary>
        /// Word appears bold relative to typical page stroke width.
        /// </summary>
        public bool IsBold { get; init; }

        /// <summary>
        /// Word appears italic based on stroke slant.
        /// </summary>
        public bool IsItalic { get; init; }

        /// <summary>
        /// Word appears underlined.
        /// </summary>
        public bool IsUnderlined { get; init; }

        /// <summary>
        /// Word appears monospace.
        /// </summary>
        public bool IsMonospace { get; init; }

        /// <summary>
        /// Word appears serif.
        /// </summary>
        public bool IsSerif { get; init; }

        /// <summary>
        /// Word appears in small caps.
        /// </summary>
        public bool IsSmallCaps { get; init; }

        /// <summary>
        /// Estimated point size when available.
        /// </summary>
        public int PointSize { get; init; }
    }
}
