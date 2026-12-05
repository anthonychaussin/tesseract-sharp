using System.Text;
using System.Text.RegularExpressions;

namespace tesseract_sharp.Core
{
    /// <summary>
    /// Masks common PII patterns (email, phone, IBAN, SIRET) in OCR text.
    /// </summary>
    /// <remarks>
    /// Patterns are heuristic and oriented toward French/EU documents.
    /// Pair with a redacted overlay renderer when word boxes are available.
    /// </remarks>
    public static partial class OcrPiiRedactor
    {
        [GeneratedRegex(@"[A-Z0-9._%+-]+@[A-Z0-9.-]+\.[A-Z]{2,}", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
        private static partial Regex EmailRegex();

        [GeneratedRegex(@"(?:\+33|0)\s*[1-9](?:[\s.-]*\d{2}){4}", RegexOptions.CultureInvariant)]
        private static partial Regex PhoneRegex();

        [GeneratedRegex(@"\b[A-Z]{2}\d{2}(?:[\s-]?[A-Z0-9]){11,30}\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
        private static partial Regex IbanRegex();

        [GeneratedRegex(@"\b\d{3}\s?\d{3}\s?\d{3}\s?\d{5}\b", RegexOptions.CultureInvariant)]
        private static partial Regex SiretRegex();

        /// <summary>
        /// Redacts PII patterns from an OCR result text payload.
        /// </summary>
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

        /// <summary>
        /// Redacts PII patterns from raw text and returns both masked text and match details.
        /// </summary>
        public static OcrPiiRedaction Redact(
            string text,
            char mask = '*',
            bool iban = true,
            bool siret = true,
            bool email = true,
            bool phone = true)
        {
            ArgumentNullException.ThrowIfNull(text);
            if (text.Length == 0)
                return new OcrPiiRedaction { Text = text, Matches = Array.Empty<OcrPiiMatch>() };

            var matches = new List<OcrPiiMatch>(8);
            Collect(EmailRegex(), text, email, "email", matches);
            Collect(PhoneRegex(), text, phone, "phone", matches);
            Collect(IbanRegex(), text, iban, "iban", matches);
            Collect(SiretRegex(), text, siret, "siret", matches);

            if (matches.Count == 0)
                return new OcrPiiRedaction { Text = text, Matches = matches };

            matches.Sort(static (a, b) =>
            {
                int cmp = a.Index.CompareTo(b.Index);
                return cmp != 0 ? cmp : b.Length.CompareTo(a.Length);
            });

            var kept = new List<OcrPiiMatch>(matches.Count);
            int coveredUntil = 0;
            OcrPiiMatch m;
            for (int i = 0; i < matches.Count; i++)
            {
                m = matches[i];
                if (m.Index < coveredUntil)
                    continue;
                kept.Add(m);
                coveredUntil = m.Index + m.Length;
            }

            var sb = new StringBuilder(text.Length);
            int cursor = 0;
            for (int i = 0; i < kept.Count; i++)
            {
                m = kept[i];
                if (m.Index > cursor)
                    sb.Append(text, cursor, m.Index - cursor);
                sb.Append(mask, m.Length);
                cursor = m.Index + m.Length;
            }

            if (cursor < text.Length)
                sb.Append(text, cursor, text.Length - cursor);

            return new OcrPiiRedaction { Text = sb.ToString(), Matches = kept };
        }

        /// <summary>
        /// Convenience overload that returns only the masked text.
        /// </summary>
        public static string RedactText(
            string text,
            char mask = '*',
            bool iban = true,
            bool siret = true,
            bool email = true,
            bool phone = true)
            => Redact(text, mask, iban, siret, email, phone).Text;

        /// <summary>
        /// Returns a shallow copy of <paramref name="result"/> with masked <see cref="OcrResult.Text"/>.
        /// Layout collections are preserved unchanged.
        /// </summary>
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

        private static void Collect(Regex regex, string text, bool enabled, string kind, List<OcrPiiMatch> matches)
        {
            if (!enabled)
                return;

            foreach (Match m in regex.Matches(text))
            {
                if (!m.Success || m.Length == 0)
                    continue;

                matches.Add(new OcrPiiMatch
                {
                    Kind = kind,
                    Value = m.Value,
                    Index = m.Index,
                    Length = m.Length
                });
            }
        }
    }
}
