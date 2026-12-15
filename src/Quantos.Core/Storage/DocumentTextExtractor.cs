using System.Text;
using System.Text.RegularExpressions;
using UglyToad.PdfPig;

namespace Quantos.Core.Storage;

/// <summary>
/// Extracts plain searchable text from non-Markdown documents (PDFs and plain text files) stored
/// in the vault's attachments folder or linked folders. Output is cached in the rebuildable SQLite
/// FTS index so search finds details inside agreements, receipts, logs and manuals with no AI.
/// </summary>
public static partial class DocumentTextExtractor
{
    public const long MaxFileBytes = 20L * 1024 * 1024; // 20 MB
    public const int MaxExtractedChars = 200_000;

    private static readonly HashSet<string> PlainTextExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".txt", ".csv", ".tsv", ".json", ".log", ".xml", ".html", ".htm", ".yaml", ".yml", ".ini", ".cfg"
    };

    public static bool IsSupported(string path)
    {
        var ext = Path.GetExtension(path);
        return ext.Equals(".pdf", StringComparison.OrdinalIgnoreCase) || PlainTextExtensions.Contains(ext);
    }

    public static string? Extract(string absolutePath)
    {
        try
        {
            var info = new FileInfo(absolutePath);
            if (!info.Exists || info.Length == 0 || info.Length > MaxFileBytes) return null;
            var ext = info.Extension;
            if (ext.Equals(".pdf", StringComparison.OrdinalIgnoreCase))
                return ExtractPdf(absolutePath);
            if (!PlainTextExtensions.Contains(ext)) return null;

            var text = File.ReadAllText(absolutePath, Encoding.UTF8);
            if (ext.Equals(".html", StringComparison.OrdinalIgnoreCase) || ext.Equals(".htm", StringComparison.OrdinalIgnoreCase))
            {
                text = ScriptStylePattern().Replace(text, " ");
                text = HtmlTagPattern().Replace(text, " ");
                text = System.Net.WebUtility.HtmlDecode(text);
            }
            return Truncate(text);
        }
        catch
        {
            return null;
        }
    }

    private static string? ExtractPdf(string absolutePath)
    {
        var sb = new StringBuilder();
        using var pdf = PdfDocument.Open(absolutePath);
        foreach (var page in pdf.GetPages())
        {
            var pageText = page.Text;
            if (!string.IsNullOrWhiteSpace(pageText))
            {
                if (sb.Length > 0) sb.Append('\n');
                sb.Append(pageText);
                if (sb.Length >= MaxExtractedChars) break;
            }
        }
        return sb.Length == 0 ? null : Truncate(sb.ToString());
    }

    private static string Truncate(string text)
    {
        var cleaned = MultiWhitespacePattern().Replace(text, " ").Trim();
        return cleaned.Length > MaxExtractedChars ? cleaned[..MaxExtractedChars] : cleaned;
    }

    [GeneratedRegex(@"<(script|style)[\s\S]*?</\1>", RegexOptions.IgnoreCase)]
    private static partial Regex ScriptStylePattern();

    [GeneratedRegex(@"<[^>]+>")]
    private static partial Regex HtmlTagPattern();

    [GeneratedRegex(@"[ \t\r\n]+")]
    private static partial Regex MultiWhitespacePattern();
}
