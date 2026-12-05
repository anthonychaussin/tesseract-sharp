# Tesseract-Sharp

[![NuGet](https://img.shields.io/nuget/v/TesseractOcrNet.svg)](https://www.nuget.org/packages/TesseractOcrNet)
[![NuGet Downloads](https://img.shields.io/nuget/dt/TesseractOcrNet.svg)](https://www.nuget.org/packages/TesseractOcrNet)
[![.NET](https://img.shields.io/badge/.NET-8.0%20%7C%2011.0-512BD4)](https://dotnet.microsoft.com/en-us/download/dotnet)
[![License: MIT](https://img.shields.io/badge/License-MIT-green.svg)](LICENSE.txt)

OCR SDK for .NET, powered by Tesseract, with native runtime packaging and a simple API.

## Features

- Simple API: extract text from an image with one method call.
- Native runtime packaging: Windows, Linux, macOS binaries included in the NuGet package.
- Automatic tessdata handling: on-demand language download and local cache.
- Layout: words, lines, paragraphs, blocks with bounding boxes.
- ROI: recognize a sub-rectangle of an image (`ReadRegion` / `OcrOptions.Region`).
- Search: `Contains`, `FindText`, `FindMatches` (string + regex).
- Tables: heuristic `ReadTable` from word boxes.
- Exports: hOCR, ALTO, PAGE XML, searchable PDF, TSV, BOX.
- Async / batch / pool: `ReadAsync`, `Ocr.Batch` (engine pool), `OcrEnginePool`.
- Progress + cancel: `IProgress<OcrProgress>` and cooperative mid-OCR cancellation.
- Preprocess: deskew / binarize / scale via Leptonica.
- Multipage: `ReadDocument` for multipage TIFF (single-page images supported; convert PDFs to TIFF/PNG).
- Quality: confidence gating, OSD language detect, presets, text correction.
- Business helpers: IBAN, BIC, SIRET, TVA FR, dates, amounts, plates, addresses, EAN-ish codes.
- Classify / Diff: `ClassifyDocument`, `Diff`, `CompareToExpected`.
- Overlay PNG (SkiaSharp) + stable JSON schema v1 (`schemas/ocr-result-v1.json`).
- DI: separate package `TesseractOcrNet.Hosting` (`AddTesseractOcr`, post-processors, OpenTelemetry source/meter).
- Forms / consensus: `ExtractFields`, dual-pass `ConsensusMode`, `IOcrPostProcessor` chain.
- Templates: `[OcrDocument]` / `[OcrField]` + `TesseractOcrNet.Generators` mapper.
- Security: PII redaction, audit SHA-256 trail, HMAC-signed results, HTML confidence report.
- Tooling: global CLI `tesseract-ocr-net`, HTTP/Blazor samples, `ReadDocumentAsyncEnumerable`, incremental ROI.
- Input policy + SkiaSharp/Leptonica decode (`OcrImageLoader`) — **no ImageSharp**.
- Tesseract **5.5.5** features: multi-column layout (`AutoColumns`) and LSTM font attributes (`EstimateFontAttributes`).
- Built for modern .NET (`net8.0` + `net11.0`) with nullable reference types enabled.

## NuGet

```powershell
dotnet add package TesseractOcrNet
dotnet add package TesseractOcrNet.Hosting      # optional DI helpers + OTel hooks
dotnet add package TesseractOcrNet.Generators  # optional OCR DTO source generator
dotnet tool install -g TesseractOcrNet.Cli     # optional global tool
```

## Usage

```csharp
using tesseract_sharp;
using tesseract_sharp.Core;

string text = Ocr.ReadText("path/to/image.png", new OcrOptions
{
    Language = "eng"
});

// Multi-column pages + per-word bold/italic/underline estimates (Tesseract 5.5.5+)
var result = Ocr.Read("path/to/newspaper.png", new OcrOptions
{
    Language = "eng",
    AutoColumns = true,
    EstimateFontAttributes = true,
    IncludeHocr = true
});

foreach (OcrWord word in result.Words ?? [])
{
    Console.WriteLine($"{word.Text} bold={word.FontAttributes?.IsBold} italic={word.FontAttributes?.IsItalic}");
}
```

### Lines / blocks

```csharp
IReadOnlyList<OcrLine> lines = Ocr.ReadLines("page.png");
IReadOnlyList<OcrBlock> blocks = Ocr.ReadBlocks("page.png");
```

### Region of interest

```csharp
var region = new OcrRect(left: 40, top: 120, width: 400, height: 80);
OcrResult crop = Ocr.ReadRegion("page.png", region);
```

### Search

```csharp
bool found = Ocr.Contains("page.png", "Oliver");
IReadOnlyList<OcrMatch> matches = Ocr.FindText("page.png", "Oliver", includeBoundingBoxes: true);
```

### Table (heuristic)

```csharp
OcrTable table = Ocr.ReadTable("invoice.png");
string cell = table.GetText(row: 1, column: 2);
```

### Exports

```csharp
var xml = Ocr.Read("page.png", new OcrOptions { IncludeAlto = true, IncludePageXml = true, IncludeTsv = true });
Ocr.WriteSearchablePdf("page.png", "out.pdf");
Ocr.WriteAlto("page.png", "out.alto.xml");
Ocr.WriteTsv("page.png", "out.tsv");
Ocr.WriteBox("page.png", "out.box");
```

### Async / batch / pool

```csharp
OcrResult asyncResult = await Ocr.ReadAsync("page.png");
IReadOnlyList<OcrBatchItem> batch = await Ocr.Batch(new[] { "a.png", "b.png" }, maxDegreeOfParallelism: 2);

using var pool = new OcrEnginePool(new OcrOptions { Language = "eng" }, maxSize: 4);
using OcrEnginePool.Lease lease = pool.RentLease();
OcrResult pooled = lease.Engine.Read("page.png");
```

> A rented / single `OcrEngine` instance is **not** thread-safe. Batch rents from a pool (one engine per worker).

### Progress + cancel

```csharp
var progress = new Progress<OcrProgress>(p => Console.WriteLine($"{p.Percent}% page={p.Page}"));
using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
OcrResult timed = await Ocr.ReadAsync("page.png", progress: progress, cancellationToken: cts.Token);
```

### Preprocess + presets

```csharp
OcrResult invoice = Ocr.Read("invoice.png", OcrPresets.Invoice);
OcrResult digits = Ocr.Read("code.png", OcrPresets.DigitsOnly);
```

### Multipage TIFF

```csharp
IReadOnlyList<OcrPageResult> pages = Ocr.ReadDocument("scan.tif");
// Image-only PDFs are not rendered by Leptonica — convert to TIFF/PNG or use Batch on page files.
```

### Overlay + JSON

```csharp
Ocr.RenderOverlay("page.png", "overlay.png");
string json = Ocr.Read("page.png", new OcrOptions { IncludeWords = true }).ToJson();
```

### Classify / Diff

```csharp
OcrClassification kind = Ocr.ClassifyDocument("doc.png");
OcrDiffResult diff = Ocr.CompareToExpected("page.png", expectedText: "Oliver");
```

### Business extractors

```csharp
if (Ocr.TryExtractIban("iban.png", out string iban))
    Console.WriteLine(iban);

IReadOnlyList<string> sirets = Ocr.ExtractSiretsFromText(ocrText);
IReadOnlyList<string> vats = Ocr.ExtractVatNumbersFromText(ocrText);
IReadOnlyList<string> plates = Ocr.ExtractLicensePlatesFromText(ocrText);
```

### ASP.NET DI (`TesseractOcrNet.Hosting`)

```csharp
using tesseract_sharp.Hosting;

builder.Services.AddTesseractOcr(poolSize: 4, options =>
{
    options.Language = "fra+eng";
});
builder.Services.AddOpenTelemetryOcr(); // ActivitySource/Meter: TesseractOcrNet
```

### Advanced / security / tooling

```csharp
// Key-value forms + dual-pass consensus
OcrFormResult fields = Ocr.ExtractFields("form.png");
OcrResult dual = Ocr.Read("scan.png", new OcrOptions { ConsensusMode = OcrConsensusMode.Dual });

// PII + signed audit
string safe = Ocr.RedactPii(rawText);
OcrAuditInfo audit = Ocr.CaptureAudit("scan.png");
OcrSignedResult signed = Ocr.SignResult(result, key: "hmac-secret", audit);

// Incremental ROI + user dictionary
OcrUserDictionary.ApplyTo(options, words: ["Tesseract", "Leptonica"]);
OcrResult next = Ocr.ReadIncremental("page.png", previous, dirtyRegions);

// HTML report / CLI
Ocr.WriteHtmlReport("page.png", "report.html");
// tesseract-ocr-net read page.png
// tesseract-ocr-net extract fields page.png
```

Samples: `samples/OcrHttpApi`, `samples/OcrBlazorWasm`, `samples/OcrTemplates`.

## Tessdata Management

Missing `*.traineddata` files are downloaded on demand from the official tessdata
repository and cached locally. Language packs are stored under:

- `%LOCALAPPDATA%\YourTesseract\tessdata` (Windows)
- `~/.local/share/YourTesseract/tessdata` (Linux)
- `~/Library/Application Support/YourTesseract/tessdata` (macOS)

You can also provide a custom directory via `OcrOptions.TessdataPath`.

## Platform Support

- `win-x64`, `win-arm64`
- `linux-x64`, `linux-arm64`
- `osx-arm64`, `osx-x64`

## Tests / benchmarks

Unit tests:

```powershell
dotnet test tests/tesseract-sharp.UnitTests/tesseract-sharp.UnitTests.csproj
```

Integration tests (includes network download checks):

```powershell
$env:TESSERACT_SHARP_RUN_NETWORK_TESTS="1"
dotnet test tests/tesseract-sharp.IntegrationTests/tesseract-sharp.IntegrationTests.csproj
```

Benchmarks:

```powershell
dotnet run -c Release --project tests/tesseract-sharp.Benchmarks/tesseract-sharp.Benchmarks.csproj
```

## Native Binaries

Native libraries are packaged per RID under `runtimes/<rid>/native/`. The loader
selects the folder based on the OS and process architecture (e.g. `win-x64`,
`linux-x64`, `osx-arm64`, `osx-x64`).

## JSON schema

Stable OCR JSON contract: [`schemas/ocr-result-v1.json`](schemas/ocr-result-v1.json) (`SchemaVersion = 1`).
