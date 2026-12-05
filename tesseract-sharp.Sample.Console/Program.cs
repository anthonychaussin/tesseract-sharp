using tesseract_sharp;
using tesseract_sharp.Core;

Console.WriteLine(Ocr.GetNativeVersion());
string imagePath = args.Length > 0
    ? args[0]
    : Path.Combine(AppContext.BaseDirectory, "assets", "test.png");

if (!File.Exists(imagePath))
{
    Console.WriteLine($"Image not found: {imagePath}");
    Console.WriteLine("Usage: tesseract-sharp.Sample.Console <image-path>");
    return;
}

bool enableNewFeatures = args.Any(a => string.Equals(a, "--features", StringComparison.OrdinalIgnoreCase));

using var stream = File.OpenRead(imagePath);
var result = Ocr.Read(stream, new OcrOptions
{
    Language = "eng",
    AutoColumns = enableNewFeatures,
    EstimateFontAttributes = enableNewFeatures,
    IncludeWords = enableNewFeatures,
    IncludeHocr = enableNewFeatures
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
