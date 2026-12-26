using System.Text.RegularExpressions;
using Quantos.Core.Security;

namespace Quantos.Core.Structure;

/// <param name="Start">First line in the note's body, counted from 0.</param>
/// <param name="End">The line after the last one.</param>
/// <param name="Text">The lines as the note reads: links by their title, without task markers.</param>
public sealed record Excerpt(int Start, int End, string Text, int Matches);
public sealed record ExcerptNote(string Id, string Title, string Path, string Hash, bool Locked, IReadOnlyList<Excerpt> Excerpts);
public sealed record ExcerptPage(IReadOnlyList<ExcerptNote> Notes, int Total, bool Truncated);
public sealed record ExcerptEdit(int Start, int End, string Text);
public sealed record NoteEdits(string Id, string Hash, IReadOnlyList<ExcerptEdit> Edits);

/// <summary>
/// Search results that can be typed in: the matching part of every note on one page, saved together.
/// Uses the same rules as find and replace: one history entry per note, one undo for the lot, and a
/// note that changed since the search is left alone.
/// </summary>
public sealed partial class FindReplaceService
{
    private const int MaxExcerpts = 300;

    [GeneratedRegex(@"[ \t]*<!--task:[0-9A-HJKMNP-TV-Z]{26}-->")]
    private static partial Regex TaskMarker();

    [GeneratedRegex(@"\[\[(?<id>[0-9A-HJKMNP-TV-Z]{26})\|(?<title>[^\]\n]*)\]\]")]
    private static partial Regex IdLink();

    /// <summary>A body line as the note reads.</summary>
    private static string Shown(string raw) => IdLink().Replace(TaskMarker().Replace(raw.TrimEnd('\r'), ""), "[[${title}]]");

    public ExcerptPage Excerpts(ReplaceQuery q, Actor actor, int context = 1)
    {
        writes.Permissions.Demand(actor, Permission.Read, "Find text across notes");
        var re = Build(q);
        var notes = new List<ExcerptNote>();
        int total = 0, shown = 0;
        var truncated = false;
        foreach (var node in Candidates(q))
        {
            var lines = node.Body.Split('\n').Select(Shown).ToArray();
            var found = new List<(int Start, int End, int Matches)>();
            for (var i = 0; i < lines.Length; i++)
            {
                var matches = re.Matches(lines[i]).Count(m => m.Length > 0);
                if (matches == 0) continue;
                total += matches;
                int start = Math.Max(0, i - context), end = Math.Min(lines.Length, i + context + 1);
                if (found.Count > 0 && start <= found[^1].End) found[^1] = (found[^1].Start, end, found[^1].Matches + matches);
                else found.Add((start, end, matches));
            }
            if (found.Count == 0) continue;
            if (notes.Count > 0 && shown + found.Count > MaxExcerpts) { truncated = true; continue; }
            shown += found.Count;
            notes.Add(new ExcerptNote(node.Id, node.Title, node.Path, node.Hash, node.Locked,
                [.. found.Select(f => new Excerpt(f.Start, f.End, string.Join('\n', lines[f.Start..f.End]), f.Matches))]));
        }
        return new ExcerptPage(notes, total, truncated);
    }

    public ReplaceOutcome ApplyEdits(IReadOnlyList<NoteEdits> notes, Actor actor)
    {
        var undo = new List<(string, string, string)>();
        var skipped = new List<string>();
        var edits = 0;
        foreach (var item in notes)
        {
            var node = writes.Get(item.Id);
            if (node is null || node.ReadOnly) { skipped.Add((node?.Title ?? "A note") + (node is null ? " (no longer there)" : " (read-only)")); continue; }
            if (node.Hash != item.Hash) { skipped.Add(node.Title + " (changed meanwhile)"); continue; }

            var lines = node.Body.Split('\n').ToList();
            string? refused = null;
            // Last first, so the line numbers of earlier edits stay valid.
            foreach (var edit in item.Edits.OrderByDescending(e => e.Start))
            {
                if (edit.Start < 0 || edit.End > lines.Count || edit.Start >= edit.End) { refused = "changed meanwhile"; break; }
                var after = Restore(lines.GetRange(edit.Start, edit.End - edit.Start), edit.Text);
                if (after is null) { refused = "open the note to add or remove lines next to a task"; break; }
                lines.RemoveRange(edit.Start, edit.End - edit.Start);
                lines.InsertRange(edit.Start, after);
            }
            if (refused is not null) { skipped.Add($"{node.Title} ({refused})"); continue; }

            var result = writes.UpdateFields(node.Id, node.Hash, null, null, actor, string.Join('\n', lines));
            if (result.Status == SaveStatus.Saved && result.Node is not null)
            {
                undo.Add((node.Id, node.Content, result.Node.Hash));
                edits += item.Edits.Count;
            }
            else if (result.Status != SaveStatus.Unchanged) skipped.Add(node.Title + (node.Locked ? " (locked)" : result.Status == SaveStatus.Conflict ? " (changed meanwhile)" : ""));
        }
        return new ReplaceOutcome(Remember(undo), undo.Count, edits, skipped);
    }

    /// <summary>
    /// Puts back what <see cref="Shown"/> hid. A task marker belongs to its line, so lines can't be
    /// added or removed in an excerpt that has one (null).
    /// </summary>
    private static List<string>? Restore(List<string> original, string text)
    {
        var edited = text.Replace("\r\n", "\n").Split('\n');
        var hasTask = original.Any(l => TaskMarker().IsMatch(l));
        if (hasTask && edited.Length != original.Count) return null;

        var links = new Dictionary<string, Queue<string>>();
        foreach (Match m in original.SelectMany(l => IdLink().Matches(l)))
        {
            var shown = $"[[{m.Groups["title"].Value}]]";
            if (!links.TryGetValue(shown, out var ids)) links[shown] = ids = new Queue<string>();
            ids.Enqueue(m.Value);
        }
        var carriage = original.Any(l => l.EndsWith('\r')) ? "\r" : "";

        var result = new List<string>();
        for (var i = 0; i < edited.Length; i++)
        {
            var line = PlainLink().Replace(edited[i], m =>
                links.TryGetValue(m.Value, out var ids) ? (ids.Count > 1 ? ids.Dequeue() : ids.Peek()) : m.Value);
            var marker = hasTask ? TaskMarker().Match(original[i]).Value : "";
            // The body's last line has no line ending of its own.
            var ending = edited.Length == original.Count ? (original[i].EndsWith('\r') ? "\r" : "") : i < edited.Length - 1 || original[^1].EndsWith('\r') ? carriage : "";
            result.Add(line + marker + ending);
        }
        return result;
    }

    [GeneratedRegex(@"\[\[[^\]\n]*\]\]")]
    private static partial Regex PlainLink();
}
