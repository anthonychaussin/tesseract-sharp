using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace tesseract_sharp.Core
{
    /// <summary>
    /// Pure managed extractors for common business identifiers found in OCR text.
    /// </summary>
    public static class OcrExtractors
    {
        private static readonly Regex IbanCandidateRegex = new(
            @"\b([A-Z]{2}\s*\d{2}[A-Z0-9\s]{10,42})",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex SiretRegex = new(
            @"\b(\d[\d\s]{12,20}\d)\b",
            RegexOptions.Compiled);

        private static readonly Regex DateRegex = new(
            @"\b(?:(\d{1,2})[/\-.](\d{1,2})[/\-.](\d{2,4})|(\d{4})[/\-.](\d{1,2})[/\-.](\d{1,2}))\b",
            RegexOptions.Compiled);

        private static readonly Regex AmountRegex = new(
            @"(?<!\d)(?:€\s*)?(\d{1,3}(?:[ \u00A0]\d{3})*|\d+)([.,]\d{1,2})?(?:\s*€|€)?(?!\d)",
            RegexOptions.Compiled);

        private static readonly Regex VatRegex = new(
            @"\b(FR\s*[A-Z0-9]{2}\s*\d{3}\s*\d{3}\s*\d{3})\b",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex BicRegex = new(
            @"\b([A-Z]{4}[A-Z]{2}[A-Z0-9]{2}(?:[A-Z0-9]{3})?)\b",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex InvoiceNumberRegex = new(
            @"\b(?:facture|invoice|n[o°º]|num(?:ero|éro)?|ref(?:erence|érence)?)[\s.:#-]*([A-Z0-9][A-Z0-9\-/]{4,20})\b",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex LicensePlateRegex = new(
            @"\b([A-Z]{2}[-\s]?\d{3}[-\s]?[A-Z]{2})\b",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex PostalAddressRegex = new(
            @"\b(\d{5})\s+([A-ZÀ-Ü][A-Za-zÀ-ü\-']+(?:\s+[A-ZÀ-Ü][A-Za-zÀ-ü\-']+){0,3})\b",
            RegexOptions.Compiled);

        private static readonly Regex EanRegex = new(
            @"\b(\d{8}|\d{13}|\d{14})\b",
            RegexOptions.Compiled);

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
            foreach (Match match in IbanCandidateRegex.Matches(text))
            {
                string normalized = NormalizeIban(match.Value);
                int maxLen = Math.Min(34, normalized.Length);
                for (int len = maxLen; len >= 15; len--)
                {
                    string candidate = normalized[..len];
                    if (!IsValidIban(candidate))
                        continue;

                    if (!results.Contains(candidate, StringComparer.Ordinal))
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
            foreach (Match match in SiretRegex.Matches(text))
            {
                string digits = DigitsOnly(match.Value);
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
            foreach (Match match in DateRegex.Matches(text))
            {
                if (TryParseDate(match, out DateOnly date) && !results.Contains(date))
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
            foreach (Match match in AmountRegex.Matches(text))
            {
                // Prefer candidates that look like money (have euro sign or decimals).
                string raw = match.Value;
                bool hasEuro = raw.Contains('€');
                bool hasDecimal = match.Groups[2].Success;
                if (!hasEuro && !hasDecimal)
                    continue;

                string integerPart = match.Groups[1].Value.Replace(" ", string.Empty).Replace("\u00A0", string.Empty);
                string decimalPart = match.Groups[2].Success
                    ? match.Groups[2].Value.Replace(',', '.')
                    : string.Empty;

                string normalized = integerPart + decimalPart;
                if (decimal.TryParse(normalized, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal amount))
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
            foreach (Match match in VatRegex.Matches(text))
            {
                string normalized = NormalizeIban(match.Value); // reuse upper+strip spaces
                if (normalized.Length == 13 && normalized.StartsWith("FR", StringComparison.Ordinal)
                    && !results.Contains(normalized, StringComparer.Ordinal))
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
            foreach (Match match in BicRegex.Matches(text))
            {
                string bic = match.Value.ToUpperInvariant();
                if (bic.Length is not (8 or 11))
                    continue;
                // Avoid matching random uppercase words: require digit or known bank context nearby.
                int index = match.Index;
                string window = text.Substring(Math.Max(0, index - 24), Math.Min(text.Length - Math.Max(0, index - 24), 64));
                bool bankingContext = window.Contains("BIC", StringComparison.OrdinalIgnoreCase)
                    || window.Contains("SWIFT", StringComparison.OrdinalIgnoreCase)
                    || window.Contains("IBAN", StringComparison.OrdinalIgnoreCase)
                    || window.Contains("RIB", StringComparison.OrdinalIgnoreCase)
                    || bic.Any(char.IsDigit);

                if (!bankingContext)
                    continue;

                if (!results.Contains(bic, StringComparer.Ordinal))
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
            return ibans.Select(iban => (iban, bic)).ToList();
        }

        /// <summary>
        /// Finds likely invoice numbers using FR/EN heuristics.
        /// </summary>
        public static IReadOnlyList<string> FindInvoiceNumbers(string text)
        {
            ArgumentNullException.ThrowIfNull(text);
            var results = new List<string>();
            foreach (Match match in InvoiceNumberRegex.Matches(text))
            {
                string value = match.Groups[1].Value.Trim().ToUpperInvariant();
                if (value.Length >= 5 && !results.Contains(value, StringComparer.Ordinal))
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
            foreach (Match match in LicensePlateRegex.Matches(text))
            {
                string raw = match.Value.ToUpperInvariant().Replace(" ", string.Empty);
                string normalized = raw.Contains('-')
                    ? raw
                    : $"{raw[..2]}-{raw[2..5]}-{raw[5..]}";
                if (!results.Contains(normalized, StringComparer.Ordinal))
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
            foreach (Match match in PostalAddressRegex.Matches(text))
            {
                string cp = match.Groups[1].Value;
                string city = match.Groups[2].Value.Trim();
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
            foreach (Match match in EanRegex.Matches(text))
            {
                string digits = match.Value;
                if (IsValidEanChecksum(digits) && !results.Contains(digits, StringComparer.Ordinal))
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
            for (int i = 0; i < digits.Length - 1; i++)
            {
                int n = digits[i] - '0';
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
            var sb = new StringBuilder(value.Length);
            foreach (char ch in value)
            {
                if (char.IsWhiteSpace(ch))
                    continue;
                sb.Append(char.ToUpperInvariant(ch));
            }

            return sb.ToString();
        }

        /// <summary>
        /// Validates an IBAN using the ISO 13616 mod-97 checksum.
        /// </summary>
        public static bool IsValidIban(string iban)
        {
            if (iban.Length is < 15 or > 34)
                return false;

            for (int i = 0; i < iban.Length; i++)
            {
                char ch = iban[i];
                if (!char.IsDigit(ch) && (ch < 'A' || ch > 'Z'))
                    return false;
            }

            // Move first 4 chars to the end, expand letters A=10..Z=35, mod 97 == 1.
            string rearranged = iban[4..] + iban[..4];
            int checksum = 0;
            foreach (char ch in rearranged)
            {
                if (char.IsDigit(ch))
                {
                    checksum = ((checksum * 10) + (ch - '0')) % 97;
                }
                else
                {
                    int value = ch - 'A' + 10;
                    checksum = ((checksum * 100) + value) % 97;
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
            for (int i = digits.Length - 1; i >= 0; i--)
            {
                int n = digits[i] - '0';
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
            var sb = new StringBuilder(value.Length);
            foreach (char ch in value)
            {
                if (char.IsDigit(ch))
                    sb.Append(ch);
            }

            return sb.ToString();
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
