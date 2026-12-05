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

        [Fact]
        public void FindVatNumbers_ParsesFrenchVat()
        {
            IReadOnlyList<string> vats = OcrExtractors.FindVatNumbers("TVA FR 12 345 678 901");
            Assert.Contains("FR12345678901", vats);
        }

        [Fact]
        public void FindLicensePlates_NormalizesFrenchPlate()
        {
            IReadOnlyList<string> plates = OcrExtractors.FindLicensePlates("Vehicule AB-123-CD");
            Assert.Contains("AB-123-CD", plates);
        }

        [Fact]
        public void FindPostalAddresses_ReturnsCpAndCity()
        {
            IReadOnlyList<(string PostalCode, string City)> addresses =
                OcrExtractors.FindPostalAddresses("Livraison 75001 Paris");
            Assert.Contains(("75001", "Paris"), addresses);
        }

        [Fact]
        public void FindEanCodes_ValidatesChecksum()
        {
            // EAN-13 for 4006381333931
            IReadOnlyList<string> codes = OcrExtractors.FindEanCodes("Code 4006381333931");
            Assert.Contains("4006381333931", codes);
            Assert.Empty(OcrExtractors.FindEanCodes("4006381333932"));
        }

        [Fact]
        public void FindBics_RequiresBankingContext()
        {
            IReadOnlyList<string> bics = OcrExtractors.FindBics("BIC PSSTFRPPXXX IBAN nearby");
            Assert.Contains("PSSTFRPPXXX", bics);
        }

        [Fact]
        public void FindInvoiceNumbers_FindsLabeledNumber()
        {
            IReadOnlyList<string> numbers = OcrExtractors.FindInvoiceNumbers("Facture n° FA-2024-001");
            Assert.Contains("FA-2024-001", numbers);
        }
    }
}
