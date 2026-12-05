# Tesseract-Sharp

[![NuGet](https://img.shields.io/nuget/v/TesseractOcrNet.svg)](https://www.nuget.org/packages/TesseractOcrNet)
[![NuGet Downloads](https://img.shields.io/nuget/dt/TesseractOcrNet.svg)](https://www.nuget.org/packages/TesseractOcrNet)
[![.NET 11](https://img.shields.io/badge/.NET-11.0-512BD4)](https://dotnet.microsoft.com/en-us/download/dotnet/11.0)
[![License: MIT](https://img.shields.io/badge/License-MIT-green.svg)](LICENSE.txt)

OCR SDK for .NET, powered by Tesseract, with native runtime packaging and a simple API.

## Features

- Simple API: extract text from an image with one method call.
- Native runtime packaging: Windows, Linux, macOS binaries included in the NuGet package.
- Automatic tessdata handling: on-demand language download and local cache.
- Configurable OCR behavior via strongly-typed options (`Language`, `PageSegMode`, `EngineMode`, custom tessdata path).
- Tesseract **5.5.5** features: multi-column layout (`AutoColumns`) and LSTM font attributes (`EstimateFontAttributes`).
- Built for modern .NET (`net11.0`) with nullable reference types enabled.

## NuGet

```powershell
dotnet add package TesseractOcrNet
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

## Tessdata Management

Missing `*.traineddata` files are downloaded on demand from the official tessdata
repository and cached locally. Language packs are stored under:

- `%LOCALAPPDATA%\YourTesseract\tessdata` (Windows)
- `~/.local/share/YourTesseract/tessdata` (Linux)
- `~/Library/Application Support/YourTesseract/tessdata` (macOS)

You can also provide a custom directory via `OcrOptions.TessdataPath`.

## Platform Support

- `win-x64`
- `linux-x64`
- `osx-arm64`

## Tests

Unit tests:

```powershell
dotnet test tests/tesseract-sharp.UnitTests/tesseract-sharp.UnitTests.csproj
```

Integration tests (includes network download checks):

```powershell
$env:TESSERACT_SHARP_RUN_NETWORK_TESTS="1"
dotnet test tests/tesseract-sharp.IntegrationTests/tesseract-sharp.IntegrationTests.csproj
```

## Native Binaries

Native libraries are packaged per RID under `runtimes/<rid>/native/`. The loader
selects the folder based on the OS and process architecture (e.g. `win-x64`,
`linux-x64`, `osx-arm64`, `osx-x64`).
