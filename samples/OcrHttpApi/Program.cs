using Microsoft.AspNetCore.Mvc;
using tesseract_sharp;
using tesseract_sharp.Core;
using tesseract_sharp.Hosting;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddTesseractOcr(o =>
{
    o.Language = "eng";
    o.EngineMode = EngineMode.LstmOnly;
});
builder.Services.AddOpenTelemetryOcr();

var app = builder.Build();

app.MapPost("/ocr", async (HttpRequest request, [FromServices] IOcrEngine engine) =>
{
    if (!request.HasFormContentType)
        return Results.BadRequest("multipart/form-data expected");

    IFormFile? file = request.Form.Files.GetFile("file") ?? request.Form.Files.FirstOrDefault();
    if (file is null || file.Length == 0)
        return Results.BadRequest("file required");

    await using Stream stream = file.OpenReadStream();
    using var activity = OcrTelemetry.StartRead("http", "eng");
    var sw = System.Diagnostics.Stopwatch.StartNew();
    try
    {
        OcrResult result = await engine.ReadAsync(stream);
        OcrTelemetry.RecordRead("http", sw.Elapsed.TotalMilliseconds, true, "eng");
        activity?.SetTag("ocr.success", true);
        return Results.Json(new
        {
            text = result.Text,
            meanConfidence = result.Confidence,
            words = result.Words?.Count ?? 0,
            fields = OcrFormExtractor.Extract(result).Fields
        });
    }
    catch
    {
        OcrTelemetry.RecordRead("http", sw.Elapsed.TotalMilliseconds, false, "eng");
        activity?.SetTag("ocr.success", false);
        throw;
    }
});

app.MapPost("/ocr/fields", async (HttpRequest request, [FromServices] IOcrEngine engine) =>
{
    IFormFile? file = request.Form.Files.GetFile("file") ?? request.Form.Files.FirstOrDefault();
    if (file is null) return Results.BadRequest("file required");
    await using Stream stream = file.OpenReadStream();
    OcrResult result = await engine.ReadAsync(stream);
    return Results.Json(OcrFormExtractor.Extract(result).Fields);
});

app.MapPost("/ocr/redact", async (HttpRequest request, [FromServices] IOcrEngine engine) =>
{
    IFormFile? file = request.Form.Files.GetFile("file") ?? request.Form.Files.FirstOrDefault();
    if (file is null) return Results.BadRequest("file required");
    await using Stream stream = file.OpenReadStream();
    OcrResult result = await engine.ReadAsync(stream);
    OcrPiiRedaction redacted = OcrPiiRedactor.Redact(result);
    return Results.Json(new { text = redacted.Text, matches = redacted.Matches.Count });
});

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

app.Run();

public partial class Program { }
