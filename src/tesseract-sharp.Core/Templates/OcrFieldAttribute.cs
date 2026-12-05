namespace tesseract_sharp.Core
{
    /// <summary>
    /// Marks a DTO property as an OCR-mapped field for source generators.
    /// </summary>
    /// <remarks>
    /// Consumed by <c>TesseractOcrNet.Generators</c> to emit <c>{Type}OcrMapper.FromResult</c> helpers.
    /// </remarks>
    [AttributeUsage(AttributeTargets.Property)]
    public sealed class OcrFieldAttribute : Attribute
    {
        /// <summary>
        /// Creates a field mapping attribute.
        /// </summary>
        /// <param name="name">Logical field name used when matching key/value labels.</param>
        public OcrFieldAttribute(string name) => Name = name;

        /// <summary>
        /// Logical field name (for example <c>Total</c> or <c>IBAN</c>).
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// Optional specialized extractor kind (for example <c>iban</c>, <c>siret</c>).
        /// When set, the generator prefers dedicated extractors over generic key/value matching.
        /// </summary>
        public string? Kind { get; set; }
    }
}
