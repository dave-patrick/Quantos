using System.Text;
using Quantos.Core.Cache;
using Quantos.Core.Storage;

namespace Quantos.Core;

public sealed record Diagnostic(string Severity, string Code, string Message, string? Path = null, string? Id = null);

public sealed record ReconcileReport(
    int Scanned, int Changed, int Added, int Removed, int Adopted, int TempFilesRemoved,
    IReadOnlyList<RecoveryResult> Recovered, IReadOnlyList<Diagnostic> Diagnostics, TimeSpan Elapsed,
    bool Rebuilt = false); // the cache started empty (first open, new cache version, or a rebuild): every file counts as added

/// <summary>
/// Startup reconciliation (BUILD-PLAN section 6): before accepting writes, finish or roll back
/// interrupted journal operations, then bring the cache in line with the vault, recording history
/// for files changed outside the app while the backend was stopped.
/// </summary>
public sealed class Reconciler(WriteService writes)
{
    private Vault Vault => writes.Vault;

    public ReconcileReport Run(bool fullRebuild = false) => writes.Exclusive(() => RunLocked(fullRebuild));

    private ReconcileReport RunLocked(bool fullRebuild)
    {
        var started = System.Diagnostics.Stopwatch.StartNew();
        var diagnostics = new List<Diagnostic>();
        var temps = AtomicFile.CleanupTempFiles(Vault.Root);
        var recovered = writes.Journal.Recover();
        foreach (var r in recovered)
            foreach (var problem in r.Problems) diagnostics.Add(new Diagnostic("warning", "journal", $"{r.Description}: {problem}"));

        if (fullRebuild) writes.Cache.Clear();
        using var batch = writes.Cache.Batch();
        var cached = writes.Cache.AllFiles().ToDictionary(f => f.Path, StringComparer.OrdinalIgnoreCase);
        var rebuilt = cached.Count == 0;
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var pending = new List<(string Abs, string Rel, Node Node, bool IsNew)>();
        int scanned = 0, changed = 0, added = 0, adopted = 0;
        var ids = new Dictionary<string, string>(); // id -> rel path that owns it

        // Pass 1: which files changed since the cache last saw them (cheap: size and time only).
        var files = new List<(string Abs, string Rel, FileInfo Info, CachedFile? Hit, bool Unchanged)>();
        foreach (var abs in Vault.EnumerateNodeFiles())
        {
            var rel = Vault.Relative(abs);
            var info = new FileInfo(abs);
            var hit = cached.GetValueOrDefault(rel);
            files.Add((abs, rel, info, hit, hit is not null && hit.MTime == info.LastWriteTimeUtc.Ticks && hit.Size == info.Length && Ulid.IsValid(hit.Id)));
        }

        // Pass 2: read and parse the changed files on all cores. This is most of the time on a first
        // open or a rebuild, and parsing one file doesn't depend on any other.
        var parsed = new (Node? Node, string? Error)[files.Count];
        Parallel.For(0, files.Count, i =>
        {
            if (files[i].Unchanged) return;
            try { parsed[i] = (Node.FromText(files[i].Rel, AtomicFile.ReadAllText(files[i].Abs)), null); }
            catch (IOException ex) { parsed[i] = (null, ex.Message); }
        });

        // Pass 3: in the original order, so identity decisions are the same as before.
        for (var i = 0; i < files.Count; i++)
        {
            var (abs, rel, info, hit, unchanged) = files[i];
            scanned++;
            seen.Add(rel);
            if (unchanged)
            {
                if (!ids.TryAdd(hit!.Id, rel)) pending.Add((abs, rel, Node.FromText(rel, AtomicFile.ReadAllText(abs)), false));
                continue;
            }
            if (parsed[i].Node is not { } node) { diagnostics.Add(new Diagnostic("error", "unreadable", parsed[i].Error ?? "", rel)); continue; }
            if (hit is not null && hit.Hash == node.Hash && Ulid.IsValid(node.Id) && ids.TryAdd(node.Id, rel))
            {
                writes.Cache.Upsert(node, info.LastWriteTimeUtc.Ticks, info.Length); // only the timestamp moved
                continue;
            }
            pending.Add((abs, rel, node, hit is null));
        }

        foreach (var (abs, rel, node, isNew) in pending)
        {
            if (node.YamlError is not null)
            {
                diagnostics.Add(new Diagnostic("warning", "yaml", $"Frontmatter isn't valid YAML ({node.YamlError}). The file opens in source mode.", rel, node.Id));
                writes.Index(abs, node.Content);
                continue;
            }
            var duplicateOf = Ulid.IsValid(node.Id) && ids.TryGetValue(node.Id, out var owner) && !string.Equals(owner, rel, StringComparison.OrdinalIgnoreCase) ? owner : null;
            if (!Ulid.IsValid(node.Id) || duplicateOf is not null)
            {
                // Keep the identity with the file the cache already knew; give copies a new one.
                if (duplicateOf is not null && string.Equals(writes.Cache.PathOf(node.Id), rel, StringComparison.OrdinalIgnoreCase))
                {
                    var other = Vault.Absolute(duplicateOf);
                    ids[node.Id] = rel;
                    writes.Index(abs, node.Content);
                    var adoptedOther = writes.Adopt(other, "duplicate id");
                    ids[adoptedOther.Id] = adoptedOther.Path;
                    diagnostics.Add(new Diagnostic("info", "duplicate-id", $"{duplicateOf} was a copy of {rel}; it now has its own identity.", duplicateOf, adoptedOther.Id));
                    adopted++;
                    continue;
                }
                var reason = duplicateOf is null ? "no id" : "duplicate id";
                var adoptedNode = writes.Adopt(abs, reason);
                ids[adoptedNode.Id] = adoptedNode.Path;
                diagnostics.Add(new Diagnostic("info", "adopted",
                    duplicateOf is null ? $"{rel} had no identity; one was added." : $"{rel} was a copy of {duplicateOf}; it now has its own identity.", rel, adoptedNode.Id));
                adopted++;
                continue;
            }
            ids[node.Id] = rel;
            if (isNew) added++; else changed++;
            // Edited outside the app: keep the version so it's recoverable. A file seen for the first time is
            // its own only version, so there's nothing to copy yet.
            if (!isNew || Directory.Exists(Path.Combine(Vault.History, node.Id)))
                writes.History.Record(node.Id, Encoding.UTF8.GetBytes(node.Content), HistoryStore.External);
            writes.Index(abs, node); // already parsed above
            if (node.Workspace.Length > 0 && Vault.WorkspaceOf(rel) is { Length: > 0 } folderWs && folderWs != node.Workspace)
                diagnostics.Add(new Diagnostic("warning", "workspace-mismatch", $"Frontmatter says workspace '{node.Workspace}' but the file is in '{folderWs}'. The folder wins.", rel, node.Id));
            writes.Changes.Publish(new ChangeEvent(isNew ? ChangeKind.Created : ChangeKind.Updated, node.Id, rel, Hash: node.Hash, Origin: "external"));
        }

        var removed = 0;
        foreach (var gone in cached.Keys.Where(p => !seen.Contains(p)))
        {
            var id = cached[gone].Id;
            writes.Cache.Remove(gone);
            removed++;
            // A file removed outside the app is gone from the vault, but history still has it.
            if (Ulid.IsValid(id) && writes.Cache.PathOf(id) is null)
            {
                diagnostics.Add(new Diagnostic("warning", "deleted-outside", $"{gone} was deleted outside the app. Its last version is in history.", gone, id));
                writes.Changes.Publish(new ChangeEvent(ChangeKind.Deleted, id, null, gone, Origin: "external"));
            }
        }

        IndexDocuments();

        return new ReconcileReport(scanned, changed, added, removed, adopted, temps, recovered, diagnostics, started.Elapsed, rebuilt);
    }

    private void IndexDocuments()
    {
        var existing = writes.Cache.AllDocuments().ToDictionary(d => d.Path, StringComparer.OrdinalIgnoreCase);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var sources = new List<(string Abs, string Rel, string Workspace)>();

        if (Directory.Exists(Vault.Attachments))
        {
            foreach (var abs in Directory.EnumerateFiles(Vault.Attachments, "*", SearchOption.AllDirectories))
            {
                if (!DocumentTextExtractor.IsSupported(abs)) continue;
                var rel = Vault.Relative(abs);
                sources.Add((abs, rel, ""));
            }
        }
        foreach (var (name, root) in Vault.LinkedRoots)
        {
            if (!Directory.Exists(root)) continue;
            try
            {
                foreach (var abs in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories))
                {
                    if (!DocumentTextExtractor.IsSupported(abs)) continue;
                    var fname = Path.GetFileName(abs);
                    if (fname.StartsWith('.') || fname.EndsWith(AtomicFile.TempSuffix, StringComparison.OrdinalIgnoreCase)) continue;
                    var rel = Vault.LinkedPrefix + "/" + name + "/" + Path.GetRelativePath(root, abs).Replace('\\', '/');
                    sources.Add((abs, rel, name));
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        foreach (var (abs, rel, workspace) in sources)
        {
            seen.Add(rel);
            FileInfo info;
            try { info = new FileInfo(abs); }
            catch (IOException) { continue; }
            if (!info.Exists || info.Length == 0 || info.Length > DocumentTextExtractor.MaxFileBytes) continue;
            if (existing.TryGetValue(rel, out var hit) && hit.MTime == info.LastWriteTimeUtc.Ticks && hit.Size == info.Length)
                continue;
            var text = DocumentTextExtractor.Extract(abs);
            if (string.IsNullOrWhiteSpace(text)) continue;
            var ext = Path.GetExtension(abs).TrimStart('.').ToLowerInvariant();
            writes.Cache.UpsertDocument(rel, workspace, Path.GetFileName(abs), ext, info.LastWriteTimeUtc.Ticks, info.Length, text);
        }

        foreach (var gone in existing.Keys.Where(p => !seen.Contains(p)))
            writes.Cache.RemoveDocument(gone);
    }
}
