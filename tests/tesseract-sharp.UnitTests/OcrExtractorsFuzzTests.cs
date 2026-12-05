using tesseract_sharp.Core;
using Xunit;

namespace tesseract_sharp.UnitTests
{
    public sealed class OcrExtractorsFuzzTests
    {
        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("\0\0\0")]
        [InlineData("<<<<<<<<>>>>>>>>")]
        [InlineData("IBAN FR00 INVALID")]
        [InlineData("SIRET 00000000000000")]
        [InlineData("@@@@####$$$$%%%%")]
        [InlineData("<script>alert(1)</script> FR76 ACCT-000039 7890 185")]
        public void Extractors_DoNotThrow_OnAdversarialInput(string text)
        {
            RunExtractors(text);
        }

        [Fact]
        public void Extractors_DoNotThrow_OnLongNoise()
        {
            RunExtractors(new string('A', 10000));
            RunExtractors("FR7612345678901234567890185" + new string('x', 5000));
        }

        private static void RunExtractors(string text)
        {
            _ = OcrExtractors.FindIbans(text);
            _ = OcrExtractors.FindSirets(text);
            _ = OcrExtractors.FindDates(text);
            _ = OcrExtractors.FindAmounts(text);
            _ = OcrExtractors.FindVatNumbers(text);
            _ = OcrExtractors.FindLicensePlates(text);
            _ = OcrExtractors.FindBics(text);
            _ = OcrExtractors.FindEanCodes(text);
            _ = OcrPiiRedactor.Redact(text);
            _ = OcrFormExtractor.Extract(new OcrResult { Text = text });
        }

        [Fact]
        public void Extractors_Fuzz_RandomNoise()
        {
            var rng = new Random(42);
            for (int i = 0; i < 200; i++)
            {
                string noise = RandomString(rng, rng.Next(0, 512));
                _ = OcrExtractors.FindIbans(noise);
                _ = OcrExtractors.FindSirets(noise);
                _ = OcrExtractors.FindDates(noise);
                _ = OcrPiiRedactor.Redact(noise);
            }
        }

        private static string RandomString(Random rng, int length)
        {
            const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 \n:-@.";
            var chars = new char[length];
            for (int i = 0; i < length; i++)
                chars[i] = alphabet[rng.Next(alphabet.Length)];
            return new string(chars);
        }
    }
}