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

using var stream = File.OpenRead(imagePath);
var result = Ocr.Read(stream, new OcrOptions
{
    Language = "eng"
});

Console.WriteLine("Text:");
Console.WriteLine(result.Text);
Console.WriteLine();
Console.WriteLine($"Confidence: {result.Confidence}");
