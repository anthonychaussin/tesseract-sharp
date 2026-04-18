namespace tesseract_sharp.Core
{
    /// <summary>
    /// Tesseract engine mode selection.
    /// </summary>
    public enum EngineMode
    {
        /// <summary>
        /// Legacy Tesseract engine only.
        /// </summary>
        TesseractOnly = 0,
        /// <summary>
        /// LSTM engine only.
        /// </summary>
        LstmOnly = 1,
        /// <summary>
        /// Combined legacy and LSTM engines.
        /// </summary>
        TesseractAndLstm = 2,
        /// <summary>
        /// Default engine mode for the selected language.
        /// </summary>
        Default = 3
    }
}
