using tesseract_sharp.Core;
using Xunit;

namespace tesseract_sharp.UnitTests
{
    public sealed class OcrClassifierTests
    {
        [Fact]
        public void ClassifyText_DetectsInvoice()
        {
            OcrClassification result = OcrClassifier.ClassifyText(
                "Facture n° FA-2024-001 TVA FR12345678901 SIRET 73282932000074 Total 120,00 €");
            Assert.Equal(OcrDocumentKind.Invoice, result.Kind);
            Assert.True(result.Confidence > 0.2f);
            Assert.NotEmpty(result.Signals);
        }

        [Fact]
        public void ClassifyText_DetectsRib()
        {
            OcrClassification result = OcrClassifier.ClassifyText(
                "RIB IBAN FR14 2004 1010 0505 0001 3M02 606 BIC PSSTFRPPXXX");
            Assert.Equal(OcrDocumentKind.Rib, result.Kind);
        }

        [Fact]
        public void ClassifyText_EmptyIsUnknown()
        {
            OcrClassification result = OcrClassifier.ClassifyText("   ");
            Assert.Equal(OcrDocumentKind.Unknown, result.Kind);
        }
    }
}
