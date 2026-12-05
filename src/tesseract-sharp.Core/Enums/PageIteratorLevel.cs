namespace tesseract_sharp.Core
{
    /// <summary>
    /// Granularity level used when iterating OCR results.
    /// </summary>
    public enum PageIteratorLevel
    {
        /// <summary>
        /// Block of text / image.
        /// </summary>
        Block = 0,

        /// <summary>
        /// Paragraph within a block.
        /// </summary>
        Paragraph = 1,

        /// <summary>
        /// Text line within a paragraph.
        /// </summary>
        TextLine = 2,

        /// <summary>
        /// Word within a text line.
        /// </summary>
        Word = 3,

        /// <summary>
        /// Symbol / character within a word.
        /// </summary>
        Symbol = 4
    }
}
