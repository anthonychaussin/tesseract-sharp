namespace tesseract_sharp.Core
{
    /// <summary>
    /// High-level document category inferred from OCR text.
    /// </summary>
    public enum OcrDocumentKind
    {
        /// <summary>
        /// Could not classify.
        /// </summary>
        Unknown = 0,

        /// <summary>
        /// Invoice / facture.
        /// </summary>
        Invoice = 1,

        /// <summary>
        /// Identity card / piece d'identite.
        /// </summary>
        IdCard = 2,

        /// <summary>
        /// Bank account details (RIB / IBAN).
        /// </summary>
        Rib = 3,

        /// <summary>
        /// Generic printed page.
        /// </summary>
        Generic = 4
    }
}
