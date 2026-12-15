using System.Text.RegularExpressions;

namespace Quantos.Core.Markdown;

public enum LinkKind { Link, Embed }

/// <summary>A wiki link found in a body: <c>[[target#fragment|display]]</c> or <c>![[...]]</c>.</summary>
public sealed record WikiLink(LinkKind Kind, string Target, string? Fragment, string? Display, int Start, int Length)
{
    public bool IsResolved => Ulid.IsValid(Target);

    /// <summary>For an unresolved link: optional <c>workspace:</c> prefix and the title text.</summary>
    public (string? Workspace, string Title) TitleTarget
    {
        get
        {
            var colon = Target.IndexOf(':');
            return colon > 0 ? (Target[..colon].Trim(), Target[(colon + 1)..].Trim()) : (null, Target.Trim());
        }
    }
}

public static partial class Links
{
    public static IEnumerable<WikiLink> Find(string body)
    {
        var code = new CodeMap(body);
        foreach (Match m in WikiPattern().Matches(body))
        {
            if (code.Contains(m.Index)) continue;
            yield return new WikiLink(
                m.Groups["bang"].Success ? LinkKind.Embed : LinkKind.Link,
                m.Groups["target"].Value.Trim(),
                m.Groups["frag"].Success ? m.Groups["frag"].Value : null,
                m.Groups["display"].Success ? m.Groups["display"].Value : null,
                m.Index, m.Length);
        }
    }

    public static string Format(LinkKind kind, string target, string? fragment, string? display) =>
        (kind == LinkKind.Embed ? "!" : "") + "[[" + target + (fragment is null ? "" : "#" + fragment) +
        (display is null ? "" : "|" + display) + "]]";

    /// <summary>Rewrites links in <paramref name="body"/>; the callback returns the replacement or null to keep the link.</summary>
    public static string Rewrite(string body, Func<WikiLink, string?> replace)
    {
        var links = Find(body).ToList();
        if (links.Count == 0) return body;
        var sb = new System.Text.StringBuilder(body.Length);
        var pos = 0;
        foreach (var link in links)
        {
            var replacement = replace(link);
            if (replacement is null) continue;
            sb.Append(body, pos, link.Start - pos).Append(replacement);
            pos = link.Start + link.Length;
        }
        sb.Append(body, pos, body.Length - pos);
        return sb.ToString();
    }

    /// <summary>
    /// Body text as a reader sees it, for search: wiki and Markdown links become their text, and Quantos markers
    /// (task and sync comments, block anchors) are removed.
    /// </summary>
    public static string PlainText(string body)
    {
        var text = Rewrite(body, l => l.Display ?? (l.IsResolved ? l.Fragment ?? "" : l.TitleTarget.Title));
        text = MarkdownLinkPattern().Replace(text, "${text}");
        text = CommentPattern().Replace(text, "");
        text = AnchorPattern().Replace(text, "");
        // Structure, not words: heading hashes, quote and callout markers, bullets and checkboxes,
        // fences, bold/strike/highlight markers and backticks. Single * and _ stay (snake_case, maths).
        text = FenceLinePattern().Replace(text, "");
        text = LineMarkerPattern().Replace(text, "");
        return InlineMarkerPattern().Replace(text, "");
    }

    [GeneratedRegex(@"^[ \t]*(?:```|~~~).*$", RegexOptions.Multiline)]
    private static partial Regex FenceLinePattern();
    [GeneratedRegex(@"^[ \t]*(?:(?:>[ \t]?)+(?:\[![\w-]+\][+-]?[ \t]*)?)?(?:#{1,6}[ \t]+|[-*+][ \t]+(?:\[[ xX]\][ \t]+)?|\d{1,3}[.)][ \t]+)?", RegexOptions.Multiline)]
    private static partial Regex LineMarkerPattern();
    [GeneratedRegex(@"\*\*|__|~~|==|`")]
    private static partial Regex InlineMarkerPattern();

    /// <summary>Ids of task nodes bound to inline task lines (<c>&lt;!--task:ID--&gt;</c>).</summary>
    public static IEnumerable<(string Id, bool Checked, string Text, int LineStart)> InlineTasks(string body)
    {
        foreach (Match m in InlineTaskPattern().Matches(body))
            yield return (m.Groups["id"].Value, m.Groups["check"].Value is "x" or "X", m.Groups["text"].Value.Trim(), m.Index);
    }

    /// <summary>
    /// Plain Markdown checkboxes (<c>- [ ] ...</c> / <c>- [x] ...</c>) outside fenced code blocks,
    /// excluding lines already bound to a full task node (<c>&lt;!--task:ID--&gt;</c>).
    /// Line numbers are 1-based within <paramref name="body"/>.
    /// </summary>
    public static IEnumerable<(int Line, bool Checked, string Text)> PlainCheckboxes(string body)
    {
        if (string.IsNullOrEmpty(body)) yield break;
        var lines = body.Replace("\r\n", "\n").Split('\n');
        var inFence = false;
        for (var i = 0; i < lines.Length; i++)
        {
            var raw = lines[i];
            var trimmed = raw.TrimStart();
            if (trimmed.StartsWith("```") || trimmed.StartsWith("~~~")) { inFence = !inFence; continue; }
            if (inFence) continue;
            if (raw.Contains("<!--task:", StringComparison.Ordinal)) continue;
            var m = PlainCheckboxPattern().Match(raw);
            if (!m.Success) continue;
            var text = m.Groups["text"].Value.Trim();
            if (text.Length == 0) continue;
            yield return (i + 1, m.Groups["check"].Value is "x" or "X", text);
        }
    }

    /// <summary>Synced block regions: &lt;!--sync:ID--&gt; content &lt;!--/sync--&gt;. Content offsets exclude the markers.</summary>
    public static IEnumerable<(string Id, int ContentStart, int ContentEnd, string Content)> SyncRegions(string body)
    {
        foreach (Match m in SyncPattern().Matches(body))
        {
            var g = m.Groups["content"];
            yield return (m.Groups["id"].Value, g.Index, g.Index + g.Length, g.Value);
        }
    }

    /// <summary>Text of a block anchored with ^id, or of a heading section, for embeds like ![[id#^b1]] or ![[id#Heading]].</summary>
    public static string? Fragment(string body, string fragment)
    {
        var lines = body.Replace("\r\n", "\n").Split('\n');
        if (fragment.StartsWith('^'))
        {
            var anchor = " " + fragment;
            for (var i = 0; i < lines.Length; i++)
            {
                if (!lines[i].TrimEnd().EndsWith(anchor, StringComparison.Ordinal) && lines[i].Trim() != fragment) continue;
                // A paragraph: walk back to its start.
                var start = i;
                while (start > 0 && lines[start - 1].Trim().Length > 0 && !lines[start - 1].TrimStart().StartsWith('#') && !lines[i].TrimStart().StartsWith("- ")) start--;
                var text = string.Join("\n", lines[start..(i + 1)]);
                return text[..text.LastIndexOf(fragment, StringComparison.Ordinal)].TrimEnd();
            }
            return null;
        }
        for (var i = 0; i < lines.Length; i++)
        {
            var h = Regex.Match(lines[i], @"^(#{1,6})\s+(.*?)\s*#*\s*$");
            if (!h.Success || !h.Groups[2].Value.Equals(fragment, StringComparison.OrdinalIgnoreCase)) continue;
            var level = h.Groups[1].Length;
            var end = i + 1;
            while (end < lines.Length && !(Regex.Match(lines[end], @"^(#{1,6})\s") is { Success: true } n && n.Groups[1].Length <= level)) end++;
            return string.Join("\n", lines[i..end]).TrimEnd();
        }
        return null;
    }

    /// <summary>True when <paramref name="index"/> is inside a fenced code block or inline code span.</summary>
    public static bool InCode(string text, int index) => new CodeMap(text).Contains(index);

    [GeneratedRegex(@"<!--(?:task|sync|/sync)[^>]*-->")]
    private static partial Regex CommentPattern();

    [GeneratedRegex(@"!?\[(?<text>[^\]\n]*)\]\([^)\s]+(?:\s+""[^""]*"")?\)")]
    private static partial Regex MarkdownLinkPattern();

    [GeneratedRegex(@"[ \t]+\^[A-Za-z0-9-]+[ \t]*$", RegexOptions.Multiline)]
    private static partial Regex AnchorPattern();

    [GeneratedRegex(@"<!--sync:(?<id>[0-9A-HJKMNP-TV-Z]{26})-->\r?\n?(?<content>[\s\S]*?)\r?\n?<!--/sync-->")]
    private static partial Regex SyncPattern();

    [GeneratedRegex(@"(?<bang>!)?\[\[(?<target>[^\[\]\|#\n]+?)(?:#(?<frag>[^\[\]\|\n]+))?(?:\|(?<display>[^\[\]\n]+))?\]\]")]
    private static partial Regex WikiPattern();

    [GeneratedRegex(@"^[ \t]*[-*+][ \t]+\[(?<check>[ xX])\][ \t]+(?<text>.*?)[ \t]*<!--task:(?<id>[0-9A-HJKMNP-TV-Z]{26})-->", RegexOptions.Multiline)]
    private static partial Regex InlineTaskPattern();

    [GeneratedRegex(@"^[ \t]*[-*+][ \t]+\[(?<check>[ xX])\][ \t]+(?<text>.+)$")]
    private static partial Regex PlainCheckboxPattern();
}

/// <summary>
/// Where the code is in a body, worked out once: fenced blocks from a single pass over the lines,
/// inline spans from the current line. Checking every link in a long note stays linear.
/// </summary>
public sealed class CodeMap
{
    private readonly string _text;
    private readonly List<int> _fenceLineEnds = [];

    public CodeMap(string text)
    {
        _text = text;
        for (var start = 0; start < text.Length;)
        {
            var end = text.IndexOf('\n', start);
            if (end < 0) break;
            var line = text.AsSpan(start, end - start).TrimStart();
            if (line.StartsWith("```") || line.StartsWith("~~~")) _fenceLineEnds.Add(end);
            start = end + 1;
        }
    }

    public bool Contains(int index)
    {
        // Fence lines that end before the index's own line: an odd count means we're inside a block.
        var fences = _fenceLineEnds.BinarySearch(index);
        fences = fences >= 0 ? fences : ~fences;
        if (fences % 2 == 1) return true;
        // Inline code on the same line: an odd number of backticks before the index.
        var lineStart = index == 0 ? 0 : _text.LastIndexOf('\n', index - 1) + 1;
        var ticks = 0;
        for (var i = lineStart; i < index; i++) if (_text[i] == '`') ticks++;
        return ticks % 2 == 1;
    }
}