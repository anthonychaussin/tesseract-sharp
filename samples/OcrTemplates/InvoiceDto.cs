using tesseract_sharp.Core;

namespace OcrTemplates;

[OcrDocument(OcrDocumentKind.Invoice)]
public sealed class InvoiceDto
{
    [OcrField("IBAN", Kind = "iban")]
    public string? Iban { get; set; }

    [OcrField("SIRET", Kind = "siret")]
    public string? Siret { get; set; }

    [OcrField("Total")]
    public string? Total { get; set; }

    [OcrField("Date")]
    public string? Date { get; set; }
}