using System.Security.Cryptography;
using System.Text;

namespace tesseract_sharp.Core
{
    /// <summary>
    /// Signs and verifies OCR JSON payloads with HMAC-SHA256.
    /// </summary>
    public static class OcrResultSigning
    {
        public static OcrSignedResult Sign(OcrResult result, string key, OcrAuditInfo? audit = null)
        {
            ArgumentNullException.ThrowIfNull(result);
            ArgumentException.ThrowIfNullOrWhiteSpace(key);
            string payload = OcrJson.Serialize(result);
            string signature = Compute(payload, key);
            return new OcrSignedResult
            {
                PayloadJson = payload,
                SignatureHex = signature,
                Audit = audit
            };
        }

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