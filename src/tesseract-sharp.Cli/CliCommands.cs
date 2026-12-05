using tesseract_sharp;
using tesseract_sharp.Core;

namespace tesseract_sharp.Cli
{
    /// <summary>
    /// Command handlers for the <c>tesseract-ocr-net</c> global tool.
    /// </summary>
    internal static class CliCommands
    {
        /// <summary>
        /// Dispatches a verb and returns a process exit code.
        /// </summary>
        public static int Run(string[] args)
        {
            if (args.Length == 0 || args[0] is "-h" or "--help")
            {
                PrintHelp();
                return 0;
            }

            string command = args[0].ToLowerInvariant();
            try
            {
                return command switch
                {
                    "read" => Read(args.AsSpan(1)),
                    "batch" => Batch(args.AsSpan(1)),
                    "pdf" => Pdf(args.AsSpan(1)),
                    "overlay" => Overlay(args.AsSpan(1)),
                    "extract" => Extract(args.AsSpan(1)),
                    "redact" => Redact(args.AsSpan(1)),
                    "report" => Report(args.AsSpan(1)),
                    _ => Fail($"Unknown command '{command}'.")
                };
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex.Message);
                return 1;
            }
        }

        private static int Read(ReadOnlySpan<string> a)
        {
            string path = Require(a, 0, "usage: read <image>");
            Console.WriteLine(Ocr.ReadText(path));
            return 0;
        }

        private static int Batch(ReadOnlySpan<string> a)
        {
            if (a.Length == 0)
                return Fail("usage: batch <image> [image...]");

            var items = Ocr.Batch(a.ToArray()).GetAwaiter().GetResult();
            foreach (var item in items)
            {
                if (item.Exception is not null)
                    Console.WriteLine($"{item.Path}: ERROR {item.Exception.Message}");
                else
                    Console.WriteLine($"{item.Path}: {(item.Result?.Text ?? string.Empty).Replace('\n', ' ').Trim()}");
            }

            return 0;
        }

        private static int Pdf(ReadOnlySpan<string> a)
        {
            string input = Require(a, 0, "usage: pdf <image> <out.pdf>");
            string output = Require(a, 1, "usage: pdf <image> <out.pdf>");
            Ocr.WriteSearchablePdf(input, output);
            Console.WriteLine(output);
            return 0;
        }

        private static int Overlay(ReadOnlySpan<string> a)
        {
            string input = Require(a, 0, "usage: overlay <image> <out.png>");
            string output = Require(a, 1, "usage: overlay <image> <out.png>");
            Ocr.RenderOverlay(input, output);
            Console.WriteLine(output);
            return 0;
        }

        private static int Extract(ReadOnlySpan<string> a)
        {
            string kind = Require(a, 0, "usage: extract <iban|siret|fields> <image>");
            string path = Require(a, 1, "usage: extract <iban|siret|fields> <image>");
            switch (kind.ToLowerInvariant())
            {
                case "iban":
                    foreach (string v in Ocr.ExtractIbans(path))
                        Console.WriteLine(v);
                    break;
                case "siret":
                    foreach (string v in Ocr.ExtractSirets(path))
                        Console.WriteLine(v);
                    break;
                case "fields":
                    foreach (OcrKeyValue f in Ocr.ExtractFields(path).Fields)
                        Console.WriteLine($"{f.Key}={f.Value}");
                    break;
                default:
                    return Fail("extract kind must be iban|siret|fields");
            }

            return 0;
        }

        private static int Redact(ReadOnlySpan<string> a)
        {
            string input = Require(a, 0, "usage: redact <image> [out.png]");
            string output = a.Length > 1 ? a[1] : Path.ChangeExtension(input, ".redacted.png");
            Ocr.RenderRedactedOverlay(input, output);
            Console.WriteLine(output);
            return 0;
        }

        private static int Report(ReadOnlySpan<string> a)
        {
            string input = Require(a, 0, "usage: report <image> [out.html]");
            string output = a.Length > 1 ? a[1] : Path.ChangeExtension(input, ".html");
            Ocr.WriteHtmlReport(input, output);
            Console.WriteLine(output);
            return 0;
        }

        private static string Require(ReadOnlySpan<string> a, int index, string usage)
        {
            if (a.Length <= index || string.IsNullOrWhiteSpace(a[index]))
                throw new InvalidOperationException(usage);
            return a[index];
        }

        private static int Fail(string message)
        {
            Console.Error.WriteLine(message);
            return 1;
        }

        private static void PrintHelp()
        {
            Console.WriteLine("""
tesseract-ocr-net commands:
  read <image>
  batch <image> [image...]
  pdf <image> <out.pdf>
  overlay <image> <out.png>
  extract <iban|siret|fields> <image>
  redact <image> [out.png]
  report <image> [out.html]
""");
        }
    }
}
