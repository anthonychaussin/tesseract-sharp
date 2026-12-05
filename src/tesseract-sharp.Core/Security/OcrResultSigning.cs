using System.Security.Cryptography;
using System.Text;

namespace tesseract_sharp.Core
{
    /// <summary>
    /// Signs and verifies OCR JSON payloads with HMAC-SHA256.
    /// </summary>
    /// <remarks>
    /// This is an integrity helper, not a full PKI / certificate chain. Keep the shared key secret.
    /// </remarks>
    public static class OcrResultSigning
    {
        /// <summary>
        /// Serializes <paramref name="result"/> to schema v1 JSON and signs it.
        /// </summary>
        /// <param name="result">OCR result to sign.</param>
        /// <param name="key">Shared HMAC key.</param>
        /// <param name="audit">Optional audit metadata to attach.</param>
        public static OcrSignedResult Sign(OcrResult result, string key, OcrAuditInfo? audit = null)
        {
            ArgumentNullException.ThrowIfNull(result);
            ArgumentException.ThrowIfNullOrWhiteSpace(key);
            string payload = OcrJson.Serialize(result);
            return new OcrSignedResult
            {
                PayloadJson = payload,
                SignatureHex = Compute(payload, key),
                Audit = audit
            };
        }

        /// <summary>
        /// Verifies an HMAC signature using constant-time comparison.
        /// </summary>
        /// <param name="signed">Previously signed payload.</param>
        /// <param name="key">Shared HMAC key.</param>
        /// <returns><see langword="true"/> when the signature matches.</returns>
        public static bool Verify(OcrSignedResult signed, string key)
        {
            ArgumentNullException.ThrowIfNull(signed);
            ArgumentException.ThrowIfNullOrWhiteSpace(key);
            string expected = Compute(signed.PayloadJson, key);
            return CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(expected),
                Encoding.UTF8.GetBytes(signed.SignatureHex));
        }

        private static string Compute(string payload, string key)
        {
            using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(key));
            return Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(payload)));
        }
    }
}
