using System.Text;
using System.Text.RegularExpressions;

namespace tesseract_sharp.Core
{
    /// <summary>
    /// Lightweight post-OCR text corrections for common OCR confusions.
    /// </summary>
    public static partial class OcrTextCorrector
    {
        /// <summary>
        /// Applies generic OCR confusion fixes and normalizes whitespace around identifiers.
        /// </summary>
        public static string Correct(string text)
        {
            ArgumentNullException.ThrowIfNull(text);
            if (text.Length == 0)
                return text;

            var sb = new StringBuilder(text.Length);
            char ch;
            for (int i = 0; i < text.Length; i++)
            {
                ch = text[i];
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
            return MultiSpaceRegex().Replace(corrected, " ");
        }

        /// <summary>
        /// Corrects digit/letter confusions inside an IBAN-like token.
        /// </summary>
        public static string CorrectIbanToken(string token)
        {
            ArgumentNullException.ThrowIfNull(token);
            var sb = new StringBuilder(token.Length);
            char ch;
            for (int i = 0; i < token.Length; i++)
            {
                ch = token[i];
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
            => sb.Length > 0 && char.IsDigit(sb[^1]);

        private static string NormalizeIbanSpacing(string text)
            => IbanSpacingRegex().Replace(text, static m => RemoveWhitespace(m.Value));

        private static string NormalizeSiretSpacing(string text)
        {
            return SiretSpacingRegex().Replace(text, static m =>
            {
                string digits = DigitsOnly(m.Groups[1].ValueSpan);
                return digits.Length == 14 ? digits : m.Value;
            });
        }

        private static string RemoveWhitespace(string value)
        {
            int whitespace = 0;
            for (int i = 0; i < value.Length; i++)
            {
                if (char.IsWhiteSpace(value[i]))
                    whitespace++;
            }

            if (whitespace == 0)
                return value;

            return string.Create(value.Length - whitespace, value, static (span, src) =>
            {
                int o = 0;
                char ch;
                for (int i = 0; i < src.Length; i++)
                {
                    ch = src[i];
                    if (!char.IsWhiteSpace(ch))
                        span[o++] = ch;
                }
            });
        }

        private static string DigitsOnly(ReadOnlySpan<char> value)
        {
            Span<char> buffer = stackalloc char[32];
            int o = 0;
            char ch;
            for (int i = 0; i < value.Length; i++)
            {
                ch = value[i];
                if (!char.IsDigit(ch))
                    continue;
                if (o >= buffer.Length)
                    break;
                buffer[o++] = ch;
            }

            return o == 0 ? string.Empty : new string(buffer[..o]);
        }

        [GeneratedRegex(@"[ \t]{2,}")]
        private static partial Regex MultiSpaceRegex();

        [GeneratedRegex(@"\b([A-Za-z]{2})\s*(\d{2})(?:\s*[A-Za-z0-9]{1,4}){3,7}\b", RegexOptions.IgnoreCase)]
        private static partial Regex IbanSpacingRegex();

        [GeneratedRegex(@"\b(?:SIRET\s*)?(\d[\d\s]{12,20}\d)\b", RegexOptions.IgnoreCase)]
        private static partial Regex SiretSpacingRegex();
    }
}
