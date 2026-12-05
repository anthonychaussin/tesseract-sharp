using System.Net;
using System.Text;

namespace tesseract_sharp.Core
{
    /// <summary>
    /// Builds a standalone HTML confidence report for an OCR result.
    /// </summary>
    public static class OcrHtmlReport
    {
        public static string Build(OcrResult result, string? title = null)
        {
            ArgumentNullException.ThrowIfNull(result);
            var sb = new StringBuilder();
            sb.Append("<!DOCTYPE html><html><head><meta charset=\"utf-8\"/><title>")
              .Append(WebUtility.HtmlEncode(title ?? "OCR report"))
              .Append("</title><style>")
              .Append("body{font-family:Segoe UI,Arial,sans-serif;margin:1.5rem;} table{border-collapse:collapse;width:100%;}")
              .Append("th,td{border:1px solid #ccc;padding:.4rem;text-align:left;} .hi{background:#c8f7c5;} .mid{background:#ffe6a7;} .lo{background:#ffc9c9;}")
              .Append("pre{white-space:pre-wrap;background:#f6f6f6;padding:1rem;}</style></head><body>");
            sb.Append("<h1>").Append(WebUtility.HtmlEncode(title ?? "OCR report")).Append("</h1>");
            sb.Append("<p>Confidence: ").Append(result.Confidence?.ToString("0.0") ?? "n/a")
              .Append(" | Reliable: ").Append(result.IsReliable).Append("</p>");
            sb.Append("<h2>Text</h2><pre>").Append(WebUtility.HtmlEncode(result.Text)).Append("</pre>");

            if (result.Words is { Count: > 0 })
            {
                sb.Append("<h2>Words</h2><table><tr><th>Text</th><th>Conf</th><th>Box</th></tr>");
                foreach (OcrWord w in result.Words)
                {
                    string cls = w.Confidence >= 80 ? "hi" : w.Confidence >= 60 ? "mid" : "lo";
                    sb.Append("<tr class=\"").Append(cls).Append("\"><td>")
                      .Append(WebUtility.HtmlEncode(w.Text)).Append("</td><td>")
                      .Append(w.Confidence.ToString("0.0")).Append("</td><td>")
                      .Append(w.Left).Append(',').Append(w.Top).Append('-').Append(w.Right).Append(',').Append(w.Bottom)
                      .Append("</td></tr>");
                }
                sb.Append("</table>");
            }

            sb.Append("</body></html>");
            return sb.ToString();
        }

        public static void Write(OcrResult result, string outputPath, string? title = null)
        {
            string html = Build(result, title);
            string? dir = Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrWhiteSpace(dir))
                Directory.CreateDirectory(dir);
            File.WriteAllText(outputPath, html, Encoding.UTF8);
        }
    }
}