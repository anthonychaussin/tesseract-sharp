using System.Text.RegularExpressions;

namespace tesseract_sharp.Core
{
    /// <summary>
    /// One PII match found in OCR text.
    /// </summary>
    public sealed class OcrPiiMatch
    {
        public required string Kind { get; init; }
        public required string Value { get; init; }
        public int Index { get; init; }
        public int Length { get; init; }
    }

    /// <summary>
    /// Result of PII redaction.
    /// </summary>
    public sealed class OcrPiiRedaction
    {
        public required string Text { get; init; }
        public required IReadOnlyList<OcrPiiMatch> Matches { get; init; }
    }

    /// <summary>
    /// Masks common PII patterns in OCR text.
    /// </summary>
    public static class OcrPiiRedactor
    {
        private static readonly Regex Email = new(@"[A-Z0-9._%+-]+@[A-Z0-9.-]+\.[A-Z]{2,}", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex Phone = new(@"(?:\+33|0)\s*[1-9](?:[\s.-]*\d{2}){4}", RegexOptions.Compiled);
        private static readonly Regex Iban = new(@"\b[A-Z]{2}\d{2}(?:[\s-]?[A-Z0-9]){11,30}\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex Siret = new(@"\b\d{3}\s?\d{3}\s?\d{3}\s?\d{5}\b", RegexOptions.Compiled);

        public static OcrPiiRedaction Redact(
            OcrResult result,
            char mask = '*',
            bool iban = true,
            bool siret = true,
            bool email = true,
            bool phone = true)
        {
            ArgumentNullException.ThrowIfNull(result);
            return Redact(result.Text ?? string.Empty, mask, iban, siret, email, phone);
        }

        public static OcrPiiRedaction Redact(
            string text,
            char mask = '*',
            bool iban = true,
            bool siret = true,
            bool email = true,
            bool phone = true)
        {
            ArgumentNullException.ThrowIfNull(text);
            var matches = new List<OcrPiiMatch>();
            string result = text;

            if (email) result = Apply(Email, result, "email", mask, matches);
            if (phone) result = Apply(Phone, result, "phone", mask, matches);
            if (iban) result = Apply(Iban, result, "iban", mask, matches);
            if (siret) result = Apply(Siret, result, "siret", mask, matches);

            return new OcrPiiRedaction { Text = result, Matches = matches };
        }

        public static string RedactText(string text, char mask = '*', bool iban = true, bool siret = true, bool email = true, bool phone = true)
            => Redact(text, mask, iban, siret, email, phone).Text;

        public static OcrResult RedactResult(OcrResult result, char mask = '*')
        {
            ArgumentNullException.ThrowIfNull(result);
            OcrPiiRedaction redacted = Redact(result, mask);
            return new OcrResult
            {
                Text = redacted.Text,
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

        private static string Apply(Regex regex, string text, string kind, char mask, List<OcrPiiMatch> matches)
        {
            return regex.Replace(text, m =>
            {
                matches.Add(new OcrPiiMatch
                {
                    Kind = kind,
                    Value = m.Value,
                    Index = m.Index,
                    Length = m.Length
                });
                return new string(mask, m.Length);
            });
        }
    }
}