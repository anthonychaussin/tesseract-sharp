# TesseractOcrNet.Hosting

Dependency injection extensions for [TesseractOcrNet](https://www.nuget.org/packages/TesseractOcrNet).

## Install

```powershell
dotnet add package TesseractOcrNet
dotnet add package TesseractOcrNet.Hosting
```

## Usage

```csharp
using tesseract_sharp.Hosting;

builder.Services.AddTesseractOcr(options =>
{
    options.Language = "fra+eng";
});

// Or with an explicit pool size:
// builder.Services.AddTesseractOcr(poolSize: 4, options => options.Language = "eng");
```

Resolve `OcrEnginePool` (singleton) for parallel work, or `IOcrEngine` (transient) for single-threaded use.

A rented engine must be used by one thread at a time.
