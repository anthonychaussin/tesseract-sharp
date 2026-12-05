namespace tesseract_sharp.Core
{
    /// <summary>
    /// Which official tessdata repository to prefer when downloading language models.
    /// </summary>
    public enum TessdataKind
    {
        /// <summary>
        /// <c>tessdata_fast</c> — integerized models, best throughput (default).
        /// </summary>
        Fast = 0,

        /// <summary>
        /// Classic <c>tessdata</c> models (balanced).
        /// </summary>
        Standard = 1,

        /// <summary>
        /// <c>tessdata_best</c> — float models, slower and more accurate.
        /// </summary>
        Best = 2
    }
}
