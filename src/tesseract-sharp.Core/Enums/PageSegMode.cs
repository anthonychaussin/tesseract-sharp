namespace tesseract_sharp.Core
{
    /// <summary>
    /// Tesseract page segmentation mode.
    /// </summary>
    public enum PageSegMode
    {
        /// <summary>
        /// Orientation and script detection only.
        /// </summary>
        OsdOnly = 0,

        /// <summary>
        /// Automatic page segmentation with orientation and script detection.
        /// </summary>
        AutoOsd = 1,

        /// <summary>
        /// Automatic page segmentation without orientation and script detection.
        /// </summary>
        AutoOnly = 2,

        /// <summary>
        /// Fully automatic page segmentation, but no orientation and script detection.
        /// </summary>
        Auto = 3,

        /// <summary>
        /// Assume a single column of text of variable sizes.
        /// </summary>
        SingleColumn = 4,

        /// <summary>
        /// Assume a single uniform block of vertically aligned text.
        /// </summary>
        SingleBlockVertText = 5,

        /// <summary>
        /// Assume a single uniform block of text.
        /// </summary>
        SingleBlock = 6,

        /// <summary>
        /// Treat the image as a single text line.
        /// </summary>
        SingleLine = 7,

        /// <summary>
        /// Treat the image as a single word.
        /// </summary>
        SingleWord = 8,

        /// <summary>
        /// Treat the image as a single word in a circle.
        /// </summary>
        CircleWord = 9,

        /// <summary>
        /// Treat the image as a single character.
        /// </summary>
        SingleChar = 10,

        /// <summary>
        /// Find as much text as possible in no particular order.
        /// </summary>
        SparseText = 11,

        /// <summary>
        /// Sparse text with orientation and script detection.
        /// </summary>
        SparseTextOsd = 12,

        /// <summary>
        /// Treat the image as a single text line, bypassing extra layout analysis.
        /// </summary>
        RawLine = 13
    }
}
