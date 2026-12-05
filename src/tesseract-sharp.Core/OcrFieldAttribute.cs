namespace tesseract_sharp.Core
{
    /// <summary>
    /// Marks a DTO property as an OCR-mapped field for source generators.
    /// </summary>
    [AttributeUsage(AttributeTargets.Property)]
    public sealed class OcrFieldAttribute : Attribute
    {
        public OcrFieldAttribute(string name) => Name = name;
        public string Name { get; }
        public string? Kind { get; set; }
    }

    /// <summary>
    /// Marks a DTO type as an OCR document template.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class)]
    public sealed class OcrDocumentAttribute : Attribute
    {
        public OcrDocumentAttribute(OcrDocumentKind kind = OcrDocumentKind.Generic) => Kind = kind;
        public OcrDocumentKind Kind { get; }
    }
}