using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Jobs;
using BenchmarkDotNet.Running;

// Usage:
//   dotnet run -c Release --project tests/tesseract-sharp.Benchmarks -- --filter *Managed*
//   dotnet run -c Release --project tests/tesseract-sharp.Benchmarks -- --filter *Engine*
_ = BenchmarkSwitcher.FromAssembly(typeof(OcrEngineBenchmarks).Assembly).Run(args,
    ManualConfig.Create(DefaultConfig.Instance)
        .AddJob(Job.Default.WithWarmupCount(1).WithIterationCount(5)));
