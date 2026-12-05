namespace tesseract_sharp.Core
{
    /// <summary>
    /// Dual-engine recognition strategy used when building an <see cref="OcrResult"/>.
    /// </summary>
    public enum OcrConsensusMode
    {
        /// <summary>
        /// Single pass using <see cref="OcrOptions.EngineMode"/>.
        /// </summary>
        Single = 0,

        /// <summary>
        /// Force LSTM-only recognition for this run.
        /// </summary>
        LstmOnly = 1,

        /// <summary>
        /// Force legacy Tesseract-only recognition for this run.
        /// </summary>
        LegacyOnly = 2,

        /// <summary>
        /// Run LSTM and legacy engines, then merge words by spatial overlap and confidence.
        /// </summary>
        Dual = 3
    }
}
