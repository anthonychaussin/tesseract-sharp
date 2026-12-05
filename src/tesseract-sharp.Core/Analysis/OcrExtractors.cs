using System.Buffers;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace tesseract_sharp.Core
{
    /// <summary>
    /// Pure managed extractors for common business identifiers found in OCR text.
    /// </summary>
    public static partial class OcrExtractors
    {
        private static readonly SearchValues<char> Digits = SearchValues.Create("0123456789");

        [GeneratedRegex(@"\b([A-Z]{2}\s*\d{2}[A-Z0-9\s]{10,42})", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
        private static partial Regex IbanCandidateRegex();

        [GeneratedRegex(@"\b(\d[\d\s]{12,20}\d)\b", RegexOptions.CultureInvariant)]
        private static partial Regex SiretRegex();

        [GeneratedRegex(@"\b(?:(\d{1,2})[/\-.](\d{1,2})[/\-.](\d{2,4})|(\d{4})[/\-.](\d{1,2})[/\-.](\d{1,2}))\b", RegexOptions.CultureInvariant)]
        private static partial Regex DateRegex();

        [GeneratedRegex(@"(?<!\d)(?:€\s*)?(\d{1,3}(?:[ \u00A0]\d{3})*|\d+)([.,]\d{1,2})?(?:\s*€|€)?(?!\d)", RegexOptions.CultureInvariant)]
        private static partial Regex AmountRegex();

        [GeneratedRegex(@"\b(FR\s*[A-Z0-9]{2}\s*\d{3}\s*\d{3}\s*\d{3})\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
        private static partial Regex VatRegex();

        [GeneratedRegex(@"\b([A-Z]{4}[A-Z]{2}[A-Z0-9]{2}(?:[A-Z0-9]{3})?)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
        private static partial Regex BicRegex();

        [GeneratedRegex(@"\b(?:facture|invoice|n[o°º]|num(?:ero|éro)?|ref(?:erence|érence)?)[\s.:#-]*([A-Z0-9][A-Z0-9\-/]{4,20})\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
        private static partial Regex InvoiceNumberRegex();

        [GeneratedRegex(@"\b([A-Z]{2}[-\s]?\d{3}[-\s]?[A-Z]{2})\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
        private static partial Regex LicensePlateRegex();

        [GeneratedRegex(@"\b(\d{5})\s+([A-ZÀ-Ü][A-Za-zÀ-ü\-']+(?:\s+[A-ZÀ-Ü][A-Za-zÀ-ü\-']+){0,3})\b", RegexOptions.CultureInvariant)]
        private static partial Regex PostalAddressRegex();

        [GeneratedRegex(@"\b(\d{8}|\d{13}|\d{14})\b", RegexOptions.CultureInvariant)]
        private static partial Regex EanRegex();

        /// <summary>
        /// Tries to find the first valid IBAN in text.
        /// </summary>
        public static bool TryFindIban(string text, out string iban)
        {
            iban = string.Empty;
            foreach (string candidate in FindIbans(text))
            {
                iban = candidate;
                return true;
            }

            return false;
        }

        /// <summary>
        /// Finds all valid IBANs in text (normalized, no spaces).
        /// </summary>
        public static IReadOnlyList<string> FindIbans(string text)
        {
            ArgumentNullException.ThrowIfNull(text);

            var results = new List<string>();
            string normalized = string.Empty;
            string candidate = string.Empty;
            int maxLen;
            foreach (Match match in IbanCandidateRegex().Matches(text))
            {
                normalized = NormalizeIban(match.Value);
                maxLen = Math.Min(34, normalized.Length);
                for (int len = maxLen; len >= 15; len--)
                {
                    candidate = normalized[..len];
                    if (!IsValidIban(candidate))
                        continue;

                    if (!ContainsOrdinal(results, candidate))
                        results.Add(candidate);
                    break;
                }
            }

            return results;
        }

        /// <summary>
        /// Tries to find the first valid SIRET in text.
        /// </summary>
        public static bool TryFindSiret(string text, out string siret)
        {
            siret = string.Empty;
            foreach (string candidate in FindSirets(text))
            {
                siret = candidate;
                return true;
            }

            return false;
        }

        /// <summary>
        /// Finds all valid 14-digit SIRET numbers (Luhn checksum).
        /// </summary>
        public static IReadOnlyList<string> FindSirets(string text)
        {
            ArgumentNullException.ThrowIfNull(text);

            var results = new List<string>();
            string digits = string.Empty;
            foreach (Match match in SiretRegex().Matches(text))
            {
                digits = DigitsOnly(match.Value);
                if (digits.Length == 14 && IsValidLuhn(digits))
                    results.Add(digits);
            }

            return results;
        }

        /// <summary>
        /// Finds French-style dates in text.
        /// </summary>
        public static IReadOnlyList<DateOnly> FindDates(string text)
        {
            ArgumentNullException.ThrowIfNull(text);

            var results = new List<DateOnly>();
            DateOnly date;
            foreach (Match match in DateRegex().Matches(text))
            {
                if (TryParseDate(match, out date) && !results.Contains(date))
                    results.Add(date);
            }

            return results;
        }

        /// <summary>
        /// Finds monetary amounts (euro-style decimals) in text.
        /// </summary>
        public static IReadOnlyList<decimal> FindAmounts(string text)
        {
            ArgumentNullException.ThrowIfNull(text);

            var results = new List<decimal>();
            string raw = string.Empty;
            string integerPart = string.Empty;
            string decimalPart = string.Empty;
            string normalized = string.Empty;
            decimal amount;
            bool hasEuro;
            bool hasDecimal;
            foreach (Match match in AmountRegex().Matches(text))
            {
                // Prefer candidates that look like money (have euro sign or decimals).
                raw = match.Value;
                hasEuro = raw.Contains('€');
                hasDecimal = match.Groups[2].Success;
                if (!hasEuro && !hasDecimal)
                    continue;

                integerPart = match.Groups[1].Value.Replace(" ", string.Empty).Replace("\u00A0", string.Empty);
                decimalPart = match.Groups[2].Success
                    ? match.Groups[2].Value.Replace(',', '.')
                    : string.Empty;

                normalized = integerPart + decimalPart;
                if (decimal.TryParse(normalized, NumberStyles.Number, CultureInfo.InvariantCulture, out amount))
                    results.Add(amount);
            }

            return results;
        }

        /// <summary>
        /// Finds French intra-community VAT numbers (FR…).
        /// </summary>
        public static IReadOnlyList<string> FindVatNumbers(string text)
        {
            ArgumentNullException.ThrowIfNull(text);
            var results = new List<string>();
            string normalized = string.Empty;
            foreach (Match match in VatRegex().Matches(text))
            {
                normalized = NormalizeIban(match.Value); // reuse upper+strip spaces
                if (normalized.Length == 13 && normalized.StartsWith("FR", StringComparison.Ordinal)
                    && !ContainsOrdinal(results, normalized))
                {
                    results.Add(normalized);
                }
            }

            return results;
        }

        /// <summary>
        /// Tries to find the first French VAT number.
        /// </summary>
        public static bool TryFindVatNumber(string text, out string vat)
        {
            vat = string.Empty;
            foreach (string candidate in FindVatNumbers(text))
            {
                vat = candidate;
                return true;
            }

            return false;
        }

        /// <summary>
        /// Finds BIC / SWIFT codes near banking context when possible.
        /// </summary>
        public static IReadOnlyList<string> FindBics(string text)
        {
            ArgumentNullException.ThrowIfNull(text);
            var results = new List<string>();
            string bic = string.Empty;
            int index;
            int windowStart;
            int windowLen;
            ReadOnlySpan<char> window;
            bool bankingContext;
            foreach (Match match in BicRegex().Matches(text))
            {
                bic = match.Value.ToUpperInvariant();
                if (bic.Length is not (8 or 11))
                    continue;

                index = match.Index;
                windowStart = Math.Max(0, index - 24);
                windowLen = Math.Min(text.Length - windowStart, 64);
                window = text.AsSpan(windowStart, windowLen);
                bankingContext = window.Contains("BIC", StringComparison.OrdinalIgnoreCase)
                    || window.Contains("SWIFT", StringComparison.OrdinalIgnoreCase)
                    || window.Contains("IBAN", StringComparison.OrdinalIgnoreCase)
                    || window.Contains("RIB", StringComparison.OrdinalIgnoreCase)
                    || bic.AsSpan().IndexOfAny(Digits) >= 0;

                if (!bankingContext)
                    continue;

                if (!ContainsOrdinal(results, bic))
                    results.Add(bic);
            }

            return results;
        }

        /// <summary>
        /// Finds IBAN + optional BIC pairs from text.
        /// </summary>
        public static IReadOnlyList<(string Iban, string? Bic)> FindIbanBicPairs(string text)
        {
            IReadOnlyList<string> ibans = FindIbans(text);
            IReadOnlyList<string> bics = FindBics(text);
            string? bic = bics.Count > 0 ? bics[0] : null;
            var pairs = new List<(string Iban, string? Bic)>(ibans.Count);
            for (int i = 0; i < ibans.Count; i++)
                pairs.Add((ibans[i], bic));
            return pairs;
        }

        /// <summary>
        /// Finds likely invoice numbers using FR/EN heuristics.
        /// </summary>
        public static IReadOnlyList<string> FindInvoiceNumbers(string text)
        {
            ArgumentNullException.ThrowIfNull(text);
            var results = new List<string>();
            string value = string.Empty;
            foreach (Match match in InvoiceNumberRegex().Matches(text))
            {
                value = match.Groups[1].Value.Trim().ToUpperInvariant();
                if (value.Length >= 5 && !ContainsOrdinal(results, value))
                    results.Add(value);
            }

            return results;
        }

        /// <summary>
        /// Finds French license plates (AA-123-AA style).
        /// </summary>
        public static IReadOnlyList<string> FindLicensePlates(string text)
        {
            ArgumentNullException.ThrowIfNull(text);
            var results = new List<string>();
            string raw = string.Empty;
            string normalized = string.Empty;
            foreach (Match match in LicensePlateRegex().Matches(text))
            {
                raw = match.Value.ToUpperInvariant().Replace(" ", string.Empty);
                normalized = raw.Contains('-')
                    ? raw
                    : $"{raw[..2]}-{raw[2..5]}-{raw[5..]}";
                if (!ContainsOrdinal(results, normalized))
                    results.Add(normalized);
            }

            return results;
        }

        /// <summary>
        /// Finds French postal addresses as (postal code, city) pairs.
        /// </summary>
        public static IReadOnlyList<(string PostalCode, string City)> FindPostalAddresses(string text)
        {
            ArgumentNullException.ThrowIfNull(text);
            var results = new List<(string, string)>();
            string cp = string.Empty;
            string city = string.Empty;
            foreach (Match match in PostalAddressRegex().Matches(text))
            {
                cp = match.Groups[1].Value;
                city = match.Groups[2].Value.Trim();
                if (!results.Contains((cp, city)))
                    results.Add((cp, city));
            }

            return results;
        }

        /// <summary>
        /// Finds long numeric codes that look like EAN-8/13/14 in OCR text (not a barcode decoder).
        /// </summary>
        public static IReadOnlyList<string> FindEanCodes(string text)
        {
            ArgumentNullException.ThrowIfNull(text);
            var results = new List<string>();
            string digits = string.Empty;
            foreach (Match match in EanRegex().Matches(text))
            {
                digits = match.Value;
                if (IsValidEanChecksum(digits) && !ContainsOrdinal(results, digits))
                    results.Add(digits);
            }

            return results;
        }

        /// <summary>
        /// Validates EAN-8 / EAN-13 / GTIN-14 checksum.
        /// </summary>
        public static bool IsValidEanChecksum(string digits)
        {
            if (digits.Length is not (8 or 13 or 14))
                return false;

            int sum = 0;
            int parity = digits.Length % 2;
            int n;
            for (int i = 0; i < digits.Length - 1; i++)
            {
                n = digits[i] - '0';
                sum += ((i % 2) == parity) ? n * 3 : n;
            }

            int check = (10 - (sum % 10)) % 10;
            return check == (digits[^1] - '0');
        }

        /// <summary>
        /// Normalizes an IBAN by uppercasing and removing whitespace.
        /// </summary>
        public static string NormalizeIban(string value)
        {
            ReadOnlySpan<char> span = value.AsSpan();
            Span<char> buffer = span.Length <= 64 ? stackalloc char[span.Length] : new char[span.Length];
            int n = 0;
            char ch;
            for (int i = 0; i < span.Length; i++)
            {
                ch = span[i];
                if (char.IsWhiteSpace(ch))
                    continue;
                buffer[n++] = char.ToUpperInvariant(ch);
            }

            return n == 0 ? string.Empty : new string(buffer[..n]);
        }

        /// <summary>
        /// Validates an IBAN using the ISO 13616 mod-97 checksum.
        /// </summary>
        public static bool IsValidIban(string iban)
        {
            if (iban.Length is < 15 or > 34)
                return false;

            char ch;
            for (int i = 0; i < iban.Length; i++)
            {
                ch = iban[i];
                if (!char.IsDigit(ch) && (ch < 'A' || ch > 'Z'))
                    return false;
            }

            // Move first 4 chars to the end, expand letters A=10..Z=35, mod 97 == 1.
            string rearranged = iban[4..] + iban[..4];
            int checksum = 0;
            int letterValue;
            for (int i = 0; i < rearranged.Length; i++)
            {
                ch = rearranged[i];
                if (char.IsDigit(ch))
                {
                    checksum = ((checksum * 10) + (ch - '0')) % 97;
                }
                else
                {
                    letterValue = ch - 'A' + 10;
                    checksum = ((checksum * 100) + letterValue) % 97;
                }
            }

            return checksum == 1;
        }

        /// <summary>
        /// Validates a numeric string with the Luhn checksum (used for SIRET).
        /// </summary>
        public static bool IsValidLuhn(string digits)
        {
            int sum = 0;
            bool alternate = false;
            int n;
            for (int i = digits.Length - 1; i >= 0; i--)
            {
                n = digits[i] - '0';
                if (alternate)
                {
                    n *= 2;
                    if (n > 9)
                        n -= 9;
                }

                sum += n;
                alternate = !alternate;
            }

            return sum % 10 == 0;
        }

        private static string DigitsOnly(string value)
        {
            ReadOnlySpan<char> span = value.AsSpan();
            if (span.IndexOfAnyExcept(Digits) < 0)
                return value;

            Span<char> buffer = span.Length <= 64 ? stackalloc char[span.Length] : new char[span.Length];
            int n = 0;
            char ch;
            for (int i = 0; i < span.Length; i++)
            {
                ch = span[i];
                if (char.IsDigit(ch))
                    buffer[n++] = ch;
            }

            return n == 0 ? string.Empty : new string(buffer[..n]);
        }

        private static bool ContainsOrdinal(List<string> items, string value)
        {
            for (int i = 0; i < items.Count; i++)
            {
                if (string.Equals(items[i], value, StringComparison.Ordinal))
                    return true;
            }

            return false;
        }

        private static bool TryParseDate(Match match, out DateOnly date)
        {
            date = default;

            if (match.Groups[1].Success)
            {
                if (!int.TryParse(match.Groups[1].Value, out int day)
                    || !int.TryParse(match.Groups[2].Value, out int month)
                    || !int.TryParse(match.Groups[3].Value, out int year))
                {
                    return false;
                }

                if (year < 100)
                    year += year >= 70 ? 1900 : 2000;

                return TryCreateDate(year, month, day, out date);
            }

            if (match.Groups[4].Success)
            {
                if (!int.TryParse(match.Groups[4].Value, out int year)
                    || !int.TryParse(match.Groups[5].Value, out int month)
                    || !int.TryParse(match.Groups[6].Value, out int day))
                {
                    return false;
                }

                return TryCreateDate(year, month, day, out date);
            }

            return false;
        }

        private static bool TryCreateDate(int year, int month, int day, out DateOnly date)
        {
            date = default;
            try
            {
                date = new DateOnly(year, month, day);
                return true;
            }
            catch (ArgumentOutOfRangeException)
            {
                return false;
            }
        }
    }
}
