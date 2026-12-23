using Quantos.Backend.Hosting;
using Quantos.Core;
using Quantos.Core.Security;
using Quantos.Core.Storage;
using System.Text;

namespace Quantos.Backend.Api;

public static class ImportEndpoints
{
    public static void Map(WebApplication app)
    {
        var api = app.MapGroup("/api/import");
        api.AddEndpointFilter(async (context, next) =>
        {
            if (context.HttpContext.Actor().Kind is not ActorKind.User) throw new QuantosException("Only you can import files.", 403);
            return await next(context);
        });

        api.MapPost("/markdown-folder", (VaultHost host, HttpContext ctx, ImportMarkdownBody body) =>
        {
            var folder = (body.Folder ?? "").Trim();
            if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder))
                throw new QuantosException("Choose a folder that exists on this computer.", 400);
            var workspace = string.IsNullOrWhiteSpace(body.Workspace) ? Vault.DefaultWorkspace : body.Workspace.Trim();
            var writes = host.Require().Writes;
            var imported = 0;
            var skipped = 0;
            var errors = new List<string>();
            foreach (var path in Directory.EnumerateFiles(folder, "*.md", SearchOption.AllDirectories))
            {
                try
                {
                    var info = new FileInfo(path);
                    if (info.Length > 2_000_000) { skipped++; continue; }
                    var text = File.ReadAllText(path, Encoding.UTF8);
                    var title = Path.GetFileNameWithoutExtension(path);
                    if (string.IsNullOrWhiteSpace(title)) title = "Imported note";
                    writes.Create(new CreateNodeRequest
                    {
                        Title = title,
                        Type = NodeTypes.Note,
                        Workspace = workspace,
                        Body = text,
                        Folder = body.TargetFolder
                    }, ctx.Actor());
                    imported++;
                }
                catch (Exception ex)
                {
                    skipped++;
                    if (errors.Count < 10) errors.Add($"{Path.GetFileName(path)}: {ex.Message}");
                }
            }
            return Results.Ok(new { imported, skipped, errors });
        });

        api.MapPost("/csv", (VaultHost host, HttpContext ctx, ImportCsvBody body) =>
        {
            var csv = (body.Csv ?? "").Replace("\r", "");
            if (string.IsNullOrWhiteSpace(csv)) throw new QuantosException("Paste CSV content first.", 400);
            var lines = csv.Split('\n').Where(l => !string.IsNullOrWhiteSpace(l)).ToList();
            if (lines.Count < 2) throw new QuantosException("CSV needs a header row and at least one data row.", 400);
            var headers = SplitCsvLine(lines[0]).Select(h => h.Trim().ToLowerInvariant()).ToList();
            var titleIdx = headers.FindIndex(h => h is "title" or "name");
            if (titleIdx < 0) titleIdx = 0;
            var typeIdx = headers.FindIndex(h => h is "type");
            var bodyIdx = headers.FindIndex(h => h is "body" or "notes" or "description");
            var statusIdx = headers.FindIndex(h => h is "status");
            var dueIdx = headers.FindIndex(h => h is "due" or "due_date");
            var writes = host.Require().Writes;
            var workspace = string.IsNullOrWhiteSpace(body.Workspace) ? Vault.DefaultWorkspace : body.Workspace.Trim();
            var imported = 0; var skipped = 0; var errors = new List<string>();
            foreach (var line in lines.Skip(1))
            {
                try
                {
                    var cols = SplitCsvLine(line);
                    string Get(int idx) => idx >= 0 && idx < cols.Count ? cols[idx].Trim() : "";
                    var title = Get(titleIdx);
                    if (string.IsNullOrWhiteSpace(title)) { skipped++; continue; }
                    var type = Get(typeIdx);
                    if (string.IsNullOrWhiteSpace(type)) type = NodeTypes.Note;
                    var props = new Dictionary<string, object?>();
                    var status = Get(statusIdx); if (!string.IsNullOrWhiteSpace(status)) props["status"] = status;
                    var due = Get(dueIdx); if (!string.IsNullOrWhiteSpace(due)) props["due"] = due;
                    writes.Create(new CreateNodeRequest
                    {
                        Title = title,
                        Type = type,
                        Workspace = workspace,
                        Body = Get(bodyIdx),
                        Properties = props.Count > 0 ? props : null,
                        Folder = body.TargetFolder
                    }, ctx.Actor());
                    imported++;
                }
                catch (Exception ex)
                {
                    skipped++;
                    if (errors.Count < 10) errors.Add(ex.Message);
                }
            }
            return Results.Ok(new { imported, skipped, errors });
        });
    }

    private static List<string> SplitCsvLine(string line)
    {
        var result = new List<string>();
        var cur = new StringBuilder();
        var inQuotes = false;
        for (var i = 0; i < line.Length; i++)
        {
            var ch = line[i];
            if (ch == '"') { if (inQuotes && i + 1 < line.Length && line[i + 1] == '"') { cur.Append('"'); i++; } else inQuotes = !inQuotes; }
            else if (ch == ',' && !inQuotes) { result.Add(cur.ToString()); cur.Clear(); }
            else cur.Append(ch);
        }
        result.Add(cur.ToString());
        return result;
    }

    public sealed record ImportMarkdownBody(string? Folder, string? Workspace, string? TargetFolder);
    public sealed record ImportCsvBody(string? Csv, string? Workspace, string? TargetFolder);
}
