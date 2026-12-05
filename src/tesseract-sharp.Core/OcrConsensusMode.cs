namespace tesseract_sharp.Core
{
    /// <summary>
    /// Dual-engine recognition strategy.
    /// </summary>
    public enum OcrConsensusMode
    {
        /// <summary>Single pass using <see cref="OcrOptions.EngineMode"/>.</summary>
        Single = 0,
        /// <summary>LSTM only.</summary>
        LstmOnly = 1,
        /// <summary>Legacy Tesseract only.</summary>
        LegacyOnly = 2,
        /// <summary>Run LSTM and Legacy, merge words by confidence.</summary>
        Dual = 3
    }
}