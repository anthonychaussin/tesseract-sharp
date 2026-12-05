using tesseract_sharp.Core;
using Xunit;

namespace tesseract_sharp.UnitTests
{
    public sealed class OcrExtractorsTests
    {
        [Fact]
        public void FindIbans_ReturnsValidNormalizedIban()
        {
            const string text = "Virement IBAN FR14 2004 1010 0505 0001 3M02 606 merci.";
            IReadOnlyList<string> ibans = OcrExtractors.FindIbans(text);

            Assert.Single(ibans);
            Assert.Equal("FR1420041010050500013M02606", ibans[0]);
            Assert.True(OcrExtractors.TryFindIban(text, out string first));
            Assert.Equal(ibans[0], first);
        }

        [Fact]
        public void FindIbans_RejectsInvalidChecksum()
        {
            IReadOnlyList<string> ibans = OcrExtractors.FindIbans("FR00 2004 1010 0505 0001 3M02 606");
            Assert.Empty(ibans);
        }

        [Fact]
        public void FindSirets_ReturnsValidLuhn()
        {
            // 73282932000074 is a commonly cited valid SIRET (Luhn).
            const string text = "SIRET 732 829 320 00074";
            IReadOnlyList<string> sirets = OcrExtractors.FindSirets(text);

            Assert.Single(sirets);
            Assert.Equal("73282932000074", sirets[0]);
            Assert.True(OcrExtractors.IsValidLuhn(sirets[0]));
        }

        [Fact]
        public void FindSirets_RejectsBadLuhn()
        {
            Assert.Empty(OcrExtractors.FindSirets("73282932000075"));
        }

        [Fact]
        public void FindDates_ParsesFrenchFormats()
        {
            IReadOnlyList<DateOnly> dates = OcrExtractors.FindDates("Facture du 05/12/2024 et 2023-01-15");
            Assert.Contains(new DateOnly(2024, 12, 5), dates);
            Assert.Contains(new DateOnly(2023, 1, 15), dates);
        }

        [Fact]
        public void FindAmounts_ParsesEuroAmounts()
        {
            IReadOnlyList<decimal> amounts = OcrExtractors.FindAmounts("Total 1 234,56 € HT et 10.00€");
            Assert.Contains(1234.56m, amounts);
            Assert.Contains(10.00m, amounts);
        }
    }
}
