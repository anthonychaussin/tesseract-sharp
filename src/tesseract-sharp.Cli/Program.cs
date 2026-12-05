using tesseract_sharp;
using tesseract_sharp.Core;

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
        "read" => CmdRead(args.Skip(1).ToArray()),
        "batch" => CmdBatch(args.Skip(1).ToArray()),
        "pdf" => CmdPdf(args.Skip(1).ToArray()),
        "overlay" => CmdOverlay(args.Skip(1).ToArray()),
        "extract" => CmdExtract(args.Skip(1).ToArray()),
        "redact" => CmdRedact(args.Skip(1).ToArray()),
        "report" => CmdReport(args.Skip(1).ToArray()),
        _ => Fail($"Unknown command '{command}'.")
    };
}
catch (Exception ex)
{
    Console.Error.WriteLine(ex.Message);
    return 1;
}

static int CmdRead(string[] a)
{
    string path = Require(a, 0, "usage: read <image>");
    Console.WriteLine(Ocr.ReadText(path));
    return 0;
}

static int CmdBatch(string[] a)
{
    if (a.Length == 0) return Fail("usage: batch <image> [image...]");
    var items = Ocr.Batch(a).GetAwaiter().GetResult();
    foreach (var item in items)
    {
        if (item.Exception is not null)
            Console.WriteLine($"{item.Path}: ERROR {item.Exception.Message}");
        else
            Console.WriteLine($"{item.Path}: {(item.Result?.Text ?? string.Empty).Replace('\n', ' ').Trim()}");
    }
    return 0;
}

static int CmdPdf(string[] a)
{
    string input = Require(a, 0, "usage: pdf <image> <out.pdf>");
    string output = Require(a, 1, "usage: pdf <image> <out.pdf>");
    Ocr.WriteSearchablePdf(input, output);
    Console.WriteLine(output);
    return 0;
}

static int CmdOverlay(string[] a)
{
    string input = Require(a, 0, "usage: overlay <image> <out.png>");
    string output = Require(a, 1, "usage: overlay <image> <out.png>");
    Ocr.RenderOverlay(input, output);
    Console.WriteLine(output);
    return 0;
}

static int CmdExtract(string[] a)
{
    string kind = Require(a, 0, "usage: extract <iban|siret|fields> <image>");
    string path = Require(a, 1, "usage: extract <iban|siret|fields> <image>");
    switch (kind.ToLowerInvariant())
    {
        case "iban":
            foreach (string v in Ocr.ExtractIbans(path)) Console.WriteLine(v);
            break;
        case "siret":
            foreach (string v in Ocr.ExtractSirets(path)) Console.WriteLine(v);
            break;
        case "fields":
            foreach (var f in Ocr.ExtractFields(path).Fields) Console.WriteLine($"{f.Key}={f.Value}");
            break;
        default:
            return Fail("extract kind must be iban|siret|fields");
    }
    return 0;
}

static int CmdRedact(string[] a)
{
    string input = Require(a, 0, "usage: redact <image> [out.png]");
    string output = a.Length > 1 ? a[1] : Path.ChangeExtension(input, ".redacted.png");
    Ocr.RenderRedactedOverlay(input, output);
    Console.WriteLine(output);
    return 0;
}

static int CmdReport(string[] a)
{
    string input = Require(a, 0, "usage: report <image> [out.html]");
    string output = a.Length > 1 ? a[1] : Path.ChangeExtension(input, ".html");
    Ocr.WriteHtmlReport(input, output);
    Console.WriteLine(output);
    return 0;
}

static string Require(string[] a, int index, string usage)
{
    if (a.Length <= index || string.IsNullOrWhiteSpace(a[index]))
        throw new InvalidOperationException(usage);
    return a[index];
}

static int Fail(string message)
{
    Console.Error.WriteLine(message);
    return 1;
}

static void PrintHelp()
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