namespace tesseract_sharp.Core
{
    /// <summary>
    /// Ready-made <see cref="OcrOptions"/> for common document types.
    /// </summary>
    public static class OcrPresets
    {
        /// <summary>
        /// Invoice / receipt style pages (French + English, layout + adaptive preprocess).
        /// </summary>
        public static OcrOptions Invoice { get; } = new()
        {
            Language = "fra+eng",
            PageSegMode = PageSegMode.Auto,
            IncludeWords = true,
            IncludeLines = true,
            ApplyTextCorrection = true,
            Preprocess = OcrPreprocessOptions.Auto
        };

        /// <summary>
        /// Fast single-block scan with minimal layout (good default for clean scans).
        /// </summary>
        public static OcrOptions Fast { get; } = new()
        {
            Language = "eng",
            TessdataKind = TessdataKind.Fast,
            PageSegMode = PageSegMode.SingleBlock,
            IncludeWords = false,
            IncludeLines = false
        };

        /// <summary>
        /// Accuracy-oriented preset using <see cref="TessdataKind.Best"/> models.
        /// </summary>
        public static OcrOptions Accurate { get; } = new()
        {
            Language = "eng",
            TessdataKind = TessdataKind.Best,
            PageSegMode = PageSegMode.Auto,
            IncludeWords = true,
            IncludeLines = true
        };

        /// <summary>
        /// IBAN-focused recognition with a restricted character whitelist.
        /// </summary>
        public static OcrOptions IbanOnly { get; } = new()
        {
            Language = "eng",
            PageSegMode = PageSegMode.SingleLine,
            ApplyTextCorrection = true,
            Variables = new Dictionary<string, string>
            {
                ["tessedit_char_whitelist"] = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789 "
            }
        };

        /// <summary>
        /// French license-plate style recognition.
        /// </summary>
        public static OcrOptions LicensePlate { get; } = new()
        {
            Language = "eng",
            PageSegMode = PageSegMode.SingleLine,
            ApplyTextCorrection = true,
            Preprocess = new OcrPreprocessOptions { Binarize = true, Scale = 2f, Adaptive = true },
            Variables = new Dictionary<string, string>
            {
                ["tessedit_char_whitelist"] = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-"
            }
        };

        /// <summary>
        /// Digits-only recognition (amounts, codes).
        /// </summary>
        public static OcrOptions DigitsOnly { get; } = new()
        {
            Language = "eng",
            PageSegMode = PageSegMode.SingleLine,
            Variables = new Dictionary<string, string>
            {
                ["tessedit_char_whitelist"] = "0123456789., "
            }
        };
    }
}
