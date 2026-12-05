namespace tesseract_sharp.Core
{
    /// <summary>
    /// <see cref="IOcrPostProcessor"/> that wraps <see cref="OcrTextCorrector"/> for DI / options chains.
    /// </summary>
    public sealed class OcrTextCorrectorProcessor : IOcrPostProcessor
    {
        /// <inheritdoc />
        public OcrResult Process(OcrResult result)
        {
            ArgumentNullException.ThrowIfNull(result);
            return new OcrResult
            {
                Text = OcrTextCorrector.Correct(result.Text),
                Confidence = result.Confidence,
                IsReliable = result.IsReliable,
                LowConfidenceWords = result.LowConfidenceWords,
                Words = result.Words,
                Lines = result.Lines,
                Paragraphs = result.Paragraphs,
                Blocks = result.Blocks,
                Hocr = result.Hocr,
                Alto = result.Alto,
                PageXml = result.PageXml,
                Tsv = result.Tsv,
                BoxText = result.BoxText,
                LstmBoxText = result.LstmBoxText
            };
        }
    }
}
