using System.Text;
using System.Text.RegularExpressions;

namespace tesseract_sharp.Core
{
    /// <summary>
    /// Lightweight post-OCR text corrections for common OCR confusions.
    /// </summary>
    public static class OcrTextCorrector
    {
        private static readonly Regex MultiSpaceRegex = new(@"[ \t]{2,}", RegexOptions.Compiled);

        /// <summary>
        /// Applies generic OCR confusion fixes and normalizes whitespace around identifiers.
        /// </summary>
        public static string Correct(string text)
        {
            ArgumentNullException.ThrowIfNull(text);
            if (text.Length == 0)
                return text;

            var sb = new StringBuilder(text.Length);
            foreach (char ch in text)
            {
                sb.Append(ch switch
                {
                    'O' when IsLikelyDigitContext(sb) => '0',
                    'l' when IsLikelyDigitContext(sb) => '1',
                    'I' when IsLikelyDigitContext(sb) => '1',
                    'S' when IsLikelyDigitContext(sb) => '5',
                    _ => ch
                });
            }

            string corrected = sb.ToString();
            corrected = NormalizeIbanSpacing(corrected);
            corrected = NormalizeSiretSpacing(corrected);
            return MultiSpaceRegex.Replace(corrected, " ");
        }

        /// <summary>
        /// Corrects digit/letter confusions inside an IBAN-like token.
        /// </summary>
        public static string CorrectIbanToken(string token)
        {
            ArgumentNullException.ThrowIfNull(token);
            var sb = new StringBuilder(token.Length);
            for (int i = 0; i < token.Length; i++)
            {
                char ch = token[i];
                if (char.IsWhiteSpace(ch))
                    continue;

                ch = char.ToUpperInvariant(ch);
                if (i >= 2)
                {
                    ch = ch switch
                    {
                        'O' => '0',
                        'I' or 'L' => '1',
                        'S' => '5',
                        'B' => '8',
                        _ => ch
                    };
                }

                sb.Append(ch);
            }

            return sb.ToString();
        }

        private static bool IsLikelyDigitContext(StringBuilder sb)
        {
            if (sb.Length == 0)
                return false;

            char prev = sb[^1];
            return char.IsDigit(prev);
        }

        private static string NormalizeIbanSpacing(string text)
        {
            return Regex.Replace(
                text,
                @"\b([A-Za-z]{2})\s*(\d{2})(?:\s*[A-Za-z0-9]{1,4}){3,7}\b",
                m => string.Concat(m.Value.Where(c => !char.IsWhiteSpace(c))),
                RegexOptions.IgnoreCase);
        }

        private static string NormalizeSiretSpacing(string text)
        {
            return Regex.Replace(
                text,
                @"\b(?:SIRET\s*)?(\d[\d\s]{12,20}\d)\b",
                m =>
                {
                    string digits = DigitsOnly(m.Groups[1].Value);
                    if (digits.Length == 14)
                        return digits;
                    return m.Value;
                },
                RegexOptions.IgnoreCase);
        }

        private static string DigitsOnly(string value)
        {
            var sb = new StringBuilder(value.Length);
            foreach (char ch in value)
            {
                if (char.IsDigit(ch))
                    sb.Append(ch);
            }

            return sb.ToString();
        }
    }
}
