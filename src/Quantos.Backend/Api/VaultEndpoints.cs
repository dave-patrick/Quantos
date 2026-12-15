using System.Text.Json.Nodes;
using Quantos.Backend.Hosting;
using Quantos.Core;
using Quantos.Core.Agents;

namespace Quantos.Backend.Api;

public sealed record CaptureBody(string Text, string? Workspace, string? Target);
public sealed record PreserveBody(string Content, string? Label);
public sealed record ReadBody(List<string>? Ids);
public sealed record LayoutBody(JsonNode? Layout);
public sealed record ExportBody(string? Format, string? Path);
public sealed record PublishBody(string? Scope);
public sealed record TableExportBody(string? Name, string? Csv);
public sealed record McpSettingsBody(string? Program, bool? KeepRunning, bool? StartOnSignIn);

public static class VaultEndpoints
{
    private static async Task<Stream> Buffer(Stream s)
    {
        var ms = new MemoryStream();
        await s.CopyToAsync(ms);
        ms.Position = 0;
        return ms;
    }

    private static Core.Export.ExportFormat Format(string? f) => f?.ToLowerInvariant() switch
    {
        "html" => Core.Export.ExportFormat.Html, "pdf" => Core.Export.ExportFormat.Pdf, _ => Core.Export.ExportFormat.Markdown
    };

    public static void Map(WebApplication app)
    {
        var api = app.MapGroup("/api");

        api.MapGet("/config/{name}", (VaultHost host, string name) => Results.Json(host.Require().Config.Read(name)));

        // The Model Context Protocol server: what an agent needs to reach this vault, and where
        // its program is on this computer (Settings › AI agents).
        api.MapGet("/mcp", (VaultHost host, string? agent) =>
        {
            var mcp = host.Require().Mcp;
            var current = mcp.Load();
            var name = string.IsNullOrWhiteSpace(agent) ? "agent" : agent.Trim();
            var (program, args) = mcp.Command(name);
            var processName = Path.GetFileNameWithoutExtension(Environment.ProcessPath ?? "");
            var backgroundRunning = string.Equals(processName, "Quantos.Backend", StringComparison.OrdinalIgnoreCase);
            return new
            {
                program,
                savedProgram = current.Program,
                keepRunning = current.KeepRunning,
                startOnSignIn = current.StartOnSignIn,
                canStartOnSignIn = OperatingSystem.IsWindows() && mcp.WindowsStartupCommand() is not null,
                backgroundRunning,
                args,
                clientData = mcp.Paths.ClientData,
                tools = McpTools.List.Select(t => new { t.Name, t.Description }),
                configs = new
                {
                    claudeDesktop = mcp.ConfigFor("claude-desktop", name),
                    claudeCode = mcp.ConfigFor("claude-code", name),
                    cursor = mcp.ConfigFor("cursor", name),
                    codex = mcp.ConfigFor("codex", name),
                    opencode = mcp.ConfigFor("opencode", name)
                }
            };
        });

        api.MapPut("/mcp/settings", (VaultHost host, HttpContext ctx, McpSettingsBody body) =>
        {
            if (ctx.Actor().Kind is not (Core.Security.ActorKind.User or Core.Security.ActorKind.Cli))
                throw new QuantosException("Only you can change MCP server settings.", 403);
            var session = host.Require();
            var current = session.Mcp.Load();
            var next = current with
            {
                Program = body.Program is null ? current.Program : body.Program.Trim(),
                KeepRunning = body.KeepRunning ?? current.KeepRunning,
                StartOnSignIn = body.StartOnSignIn ?? current.StartOnSignIn
            };
            if (body.StartOnSignIn.HasValue && (body.StartOnSignIn.Value != current.StartOnSignIn || body.StartOnSignIn.Value))
                session.Mcp.ApplyStartOnSignIn(next.StartOnSignIn);
            session.Mcp.Save(next);
            return Results.NoContent();
        });

        api.MapGet("/mcp/diagnostics", (VaultHost host, HttpContext ctx) =>
        {
            if (ctx.Actor().Kind is not (Core.Security.ActorKind.User or Core.Security.ActorKind.Cli))
                throw new QuantosException("Only you can view MCP diagnostics.", 403);
            return host.Require().Mcp.Diagnostics.Recent();
        });

        api.MapDelete("/mcp/diagnostics", (VaultHost host, HttpContext ctx) =>
        {
            if (ctx.Actor().Kind is not (Core.Security.ActorKind.User or Core.Security.ActorKind.Cli))
                throw new QuantosException("Only you can clear MCP diagnostics.", 403);
            host.Require().Mcp.Diagnostics.Clear();
            return Results.NoContent();
        });

        api.MapPut("/config/{name}", (VaultHost host, HttpContext ctx, string name, JsonNode? body) =>
        {
            var session = host.Require();
            session.Config.Write(name, body, ctx.Actor());
            // The version-history limit lives in settings.json; apply a new limit to existing history now.
            if (name.Equals("settings.json", StringComparison.OrdinalIgnoreCase)) session.ApplyHistoryLimit();
            return Results.NoContent();
        });

        // Custom styling (Release 1.1): .css files in the vault's themes folder. The page's content
        // security policy keeps them local (no remote images, fonts or imports reach the network).
        api.MapGet("/themes", (VaultHost host) =>
        {
            var dir = host.Require().Vault.Themes;
            if (!Directory.Exists(dir)) return Results.Ok(Array.Empty<object>());
            return Results.Ok(Directory.EnumerateFiles(dir, "*.css").OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
                .Select(f => new FileInfo(f)).Select(f => new { name = f.Name, size = f.Length, modified = f.LastWriteTimeUtc }));
        });

        api.MapGet("/themes/{name}", (VaultHost host, string name) =>
        {
            // A plain file name in the themes folder only: no folders, no other extensions.
            if (name != Path.GetFileName(name) || !name.EndsWith(".css", StringComparison.OrdinalIgnoreCase)) return Results.NotFound();
            var path = Path.Combine(host.Require().Vault.Themes, name);
            return File.Exists(path) ? Results.Text(Core.Storage.AtomicFile.ReadAllText(path), "text/css") : Results.NotFound();
        });

        // Saving a look from Settings › Appearance as a theme file, so other devices can switch it on.
        // Only the person can write styles: they apply to every page of the app.
        api.MapPut("/themes/{name}", async (VaultHost host, HttpContext ctx, string name) =>
        {
            if (ctx.Actor().Kind is not (Core.Security.ActorKind.User or Core.Security.ActorKind.Cli)) throw new QuantosException("Only you can save styles.", 403);
            if (!System.Text.RegularExpressions.Regex.IsMatch(name, @"^[A-Za-z0-9][A-Za-z0-9 _-]{0,70}\.css$"))
                throw new QuantosException("A style is saved as a plain file name ending in .css.");
            using var reader = new StreamReader(ctx.Request.Body);
            var css = await reader.ReadToEndAsync();
            if (css.Length > 200_000) throw new QuantosException("That style is too large.");
            var dir = host.Require().Vault.Themes;
            Directory.CreateDirectory(dir);
            Core.Storage.AtomicFile.WriteAllText(Path.Combine(dir, name), css);
            return Results.Ok(new { name });
        });

        api.MapGet("/workspace-state/{workspace}", (VaultHost host, string workspace) =>
            Results.Json(host.Require().Config.ReadWorkspaceState(workspace) ?? new JsonObject()));

        api.MapPut("/workspace-state/{workspace}", (VaultHost host, HttpContext ctx, string workspace, JsonNode? body) =>
        {
            host.Require().Config.WriteWorkspaceState(workspace, body, ctx.Actor());
            return Results.NoContent();
        });

        api.MapPost("/capture", (VaultHost host, HttpContext ctx, CaptureBody b) =>
        {
            var session = host.Require();
            var target = b.Target?.ToLowerInvariant() switch { "inbox" => CaptureTarget.Inbox, "task" => CaptureTarget.Task, _ => CaptureTarget.Daily };
            var workspace = b.Workspace is { Length: > 0 } w ? w : host.Settings.LastWorkspace ?? Core.Storage.Vault.DefaultWorkspace;
            return NodeDto.From(session.Capture.Capture(b.Text, workspace, target, ctx.Actor()));
        });

        api.MapPost("/nodes/{id}/preserve", (VaultHost host, HttpContext ctx, string id, PreserveBody b) =>
            new { version = host.Require().Writes.PreserveCopy(id, b.Content, ctx.Actor()) });

        api.MapGet("/diagnostics/integrity", (VaultHost host) =>
        {
            var (diagnostics, checkedFiles) = Integrity.Check(host.Require().Writes);
            return new { diagnostics, @checked = checkedFiles };
        });

        api.MapPost("/export/node/{id}", (VaultHost host, HttpContext ctx, string id, ExportBody b) =>
            host.Require().Exports.ExportNode(id, Format(b.Format), ctx.Actor()));

        api.MapPost("/export/table", (VaultHost host, HttpContext ctx, TableExportBody b) =>
            host.Require().Exports.ExportTable(b.Name ?? "table", b.Csv ?? "", ctx.Actor()));

        api.MapPost("/export/folder", (VaultHost host, HttpContext ctx, ExportBody b) =>
            host.Require().Exports.ExportFolder(b.Path ?? throw new QuantosException("Choose a folder."), Format(b.Format), ctx.Actor()));

        // Publishes a workspace, or a folder linked in from elsewhere, as a small website.
        api.MapPost("/export/site", (VaultHost host, HttpContext ctx, PublishBody b) =>
            host.Require().Exports.Publish(b.Scope ?? throw new QuantosException("Choose what to publish."), ctx.Actor()));

        // Attachments (images in notes, PDFs): served read-only from the vault's attachments folder.
        // Files that sit next to a note in a linked folder are served too, so another app's notes
        // show their pictures here as well.
        api.MapGet("/files/{**path}", (VaultHost host, string path) =>
        {
            var session = host.Require();
            var abs = session.Vault.Absolute(path);
            var privateRoot = Path.GetFullPath(host.Paths.ClientData).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            if (abs.StartsWith(privateRoot, OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal)) return Results.NotFound();
            var allowed = Core.Storage.FileBoundary.ContainsFile(session.Vault.Attachments, abs)
                || session.Vault.IsLinkedFile(abs);
            if (!allowed || !File.Exists(abs)) return Results.NotFound();
            var type = Path.GetExtension(abs).ToLowerInvariant() switch
            {
                ".png" => "image/png", ".jpg" or ".jpeg" => "image/jpeg", ".gif" => "image/gif", ".webp" => "image/webp", ".svg" => "image/svg+xml",
                ".pdf" => "application/pdf", ".txt" or ".md" => "text/plain; charset=utf-8",
                ".mp3" => "audio/mpeg", ".m4a" => "audio/mp4", ".wav" => "audio/wav", ".webm" => "audio/webm", ".ogg" or ".opus" => "audio/ogg", ".mp4" => "video/mp4",
                _ => "application/octet-stream"
            };
            return Results.File(abs, type, enableRangeProcessing: true);
        });

        api.MapPost("/attachments", async (VaultHost host, HttpContext ctx, string name) =>
        {
            var session = host.Require();
            var (path, existed) = session.Attachments.Add(ctx.Request.Body is { } s ? await Buffer(s) : Stream.Null, name, ctx.Actor());
            if (Core.Storage.DocumentTextExtractor.IsSupported(path))
            {
                var abs = session.Vault.Absolute(path);
                var info = new FileInfo(abs);
                if (info.Exists && Core.Storage.DocumentTextExtractor.Extract(abs) is { Length: > 0 } extracted)
                    session.Cache.UpsertDocument(path, "", Path.GetFileName(abs), Path.GetExtension(abs).TrimStart('.').ToLowerInvariant(), info.LastWriteTimeUtc.Ticks, info.Length, extracted);
            }
            var isImage = Path.GetExtension(path) is ".png" or ".jpg" or ".jpeg" or ".gif" or ".webp" or ".svg";
            return new { path, existed, markdown = (isImage ? "!" : "") + $"[{name.Replace("]", "")}]({path})" };
        });
        api.MapGet("/attachments/audit", (VaultHost host) => host.Require().Attachments.Audit());
        api.MapPost("/attachments/trash", (VaultHost host, HttpContext ctx, ExportBody b) =>
        {
            var session = host.Require();
            var res = session.Attachments.TrashOrphan(b.Path ?? "", ctx.Actor());
            if (!string.IsNullOrWhiteSpace(b.Path)) session.Cache.RemoveDocument(b.Path);
            return res;
        });

        api.MapGet("/notifications", (VaultHost host) => host.Require().Notifications.List());

        api.MapPost("/notifications/read", (VaultHost host, ReadBody b) =>
        {
            host.Require().Notifications.MarkRead(b.Ids ?? []);
            return Results.NoContent();
        });
    }
}
