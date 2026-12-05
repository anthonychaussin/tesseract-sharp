using tesseract_sharp;
using tesseract_sharp.Core;

Console.WriteLine(Ocr.GetNativeVersion());
string imagePath = args.FirstOrDefault(a => !a.StartsWith('-', StringComparison.Ordinal))
    ?? Path.Combine(AppContext.BaseDirectory, "assets", "test.png");

if (!File.Exists(imagePath))
{
    Console.WriteLine($"Image not found: {imagePath}");
    Console.WriteLine("Usage: tesseract-sharp.Sample.Console <image-path> [--lines] [--table] [--region] [--pdf]");
    return;
}

bool enableFeatures = HasFlag(args, "--features");
bool showLines = HasFlag(args, "--lines");
bool showTable = HasFlag(args, "--table");
bool showRegion = HasFlag(args, "--region");
bool writePdf = HasFlag(args, "--pdf");

using var stream = File.OpenRead(imagePath);
var result = Ocr.Read(stream, new OcrOptions
{
    Language = "eng",
    AutoColumns = enableFeatures,
    EstimateFontAttributes = enableFeatures,
    IncludeWords = enableFeatures || showTable,
    IncludeLines = showLines,
    IncludeHocr = enableFeatures,
    IncludeAlto = enableFeatures
});

Console.WriteLine("Text:");
Console.WriteLine(result.Text);
Console.WriteLine();
Console.WriteLine($"Confidence: {result.Confidence}");

if (result.Words is { Count: > 0 })
{
    Console.WriteLine();
    Console.WriteLine($"Words: {result.Words.Count}");
    foreach (OcrWord word in result.Words.Take(20))
    {
        OcrFontAttributes? font = word.FontAttributes;
        string attrs = font is null
            ? string.Empty
            : $" bold={font.IsBold} italic={font.IsItalic} underline={font.IsUnderlined}";
        Console.WriteLine($"  [{word.Left},{word.Top}-{word.Right},{word.Bottom}] {word.Text}{attrs}");
    }
}

if (showLines)
{
    IReadOnlyList<OcrLine> lines = result.Lines ?? Ocr.ReadLines(imagePath);
    Console.WriteLine();
    Console.WriteLine($"Lines: {lines.Count}");
    foreach (OcrLine line in lines.Take(20))
        Console.WriteLine($"  [{line.Left},{line.Top}] {line.Text}");
}

if (showTable)
{
    OcrTable table = Ocr.ReadTable(imagePath);
    Console.WriteLine();
    Console.WriteLine($"Table: {table.RowCount}x{table.ColumnCount} ({table.Cells.Count} cells)");
    foreach (OcrTableCell cell in table.Cells.Take(30))
        Console.WriteLine($"  [{cell.Row},{cell.Column}] {cell.Text}");
}

if (showRegion && result.Words is { Count: > 0 })
{
    OcrWord word = result.Words[0];
    var region = new OcrRect(word.Left, word.Top, Math.Max(1, word.Right - word.Left), Math.Max(1, word.Bottom - word.Top));
    OcrResult cropped = Ocr.ReadRegion(imagePath, region);
    Console.WriteLine();
    Console.WriteLine($"Region {region}:");
    Console.WriteLine(cropped.Text);
}

if (writePdf)
{
    string pdfPath = Path.Combine(Path.GetTempPath(), $"tesseract-sharp-{Guid.NewGuid():N}.pdf");
    Ocr.WriteSearchablePdf(imagePath, pdfPath);
    Console.WriteLine();
    Console.WriteLine($"Searchable PDF: {pdfPath}");
}

static bool HasFlag(string[] args, string flag)
    => args.Any(a => string.Equals(a, flag, StringComparison.OrdinalIgnoreCase));
