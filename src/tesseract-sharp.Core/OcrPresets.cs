namespace tesseract_sharp.Core
{
    /// <summary>
    /// Ready-made <see cref="OcrOptions"/> for common document types.
    /// </summary>
    public static class OcrPresets
    {
        /// <summary>
        /// Invoice / receipt style pages (French + English, layout + words).
        /// </summary>
        public static OcrOptions Invoice { get; } = new()
        {
            Language = "fra+eng",
            PageSegMode = PageSegMode.Auto,
            IncludeWords = true,
            IncludeLines = true,
            ApplyTextCorrection = true,
            Preprocess = new OcrPreprocessOptions { Deskew = true, Binarize = true }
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
            Preprocess = new OcrPreprocessOptions { Binarize = true, Scale = 2f },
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
