using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;
using Quantos.Core.Security;

namespace Quantos.Core.Agents;

/// <summary>
/// Runs the agent tools (see <see cref="McpTools"/>) directly against an open vault, as one named agent.
/// The shared server's MCP and the app's own HTTP MCP endpoint both use it, so the two behave the same.
/// Every call goes through the same services as the apps, so the agent can do only what its grants allow.
/// </summary>
public sealed class VaultToolRunner(VaultSession vault, Actor agent, string transport = "http")
{
    public const int MaxBatchOperations = McpTools.MaxBatchOperations;
    private static readonly HashSet<string> BatchAllowedTools = new(StringComparer.Ordinal)
    {
        "create_note", "update_note", "append_to_note", "create_task", "complete_task", "capture"
    };
    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);
    private static string Json(object? value) => JsonSerializer.Serialize(value, Web);

    private string Resolve(string name)
    {
        if (Ulid.IsValid(name) && vault.Writes.Get(name) is not null) return name;
        var matches = vault.Cache.FindByTitle(name, null);
        return matches.Count == 1 ? matches[0].Id : throw new QuantosException(matches.Count == 0 ? "Note not found." : "Several notes have this title; use a note id.");
    }

    public string SearchNotes(string query, string? workspace = null) => Json(vault.Cache.Search(query, workspace)).Replace("[[[", "").Replace("]]]", "");
    public string ReadNote(string note, bool includeMeta = false)
    {
        var n = vault.Writes.Require(Resolve(note));
        if (!includeMeta) return n.Content;
        return Json(new { id = n.Id, title = n.Title, hash = n.Hash, path = n.Path, content = n.Content });
    }
    public string ListTasks(string? workspace = null, bool includeDone = false) => Json(vault.Tasks.List(workspace, includeClosed: includeDone));
    public string RunQuery(string query) => Json(vault.Queries.RunText(query, "default"));
    public string CreateNote(string title, string body = "", string workspace = "default", string[]? tags = null) =>
        Json(vault.Writes.Create(new() { Title = title, Body = body, Workspace = workspace, Tags = tags }, agent));
    public string UpdateNote(string note, string content, string? expectedHash = null)
    {
        var id = Resolve(note);
        var result = vault.Writes.Save(id, content, string.IsNullOrWhiteSpace(expectedHash) ? null : expectedHash.Trim(), agent);
        if (result.Status == SaveStatus.Conflict)
            throw new QuantosException($"Conflict: the note changed on disk (current hash: {result.DiskHash}). Read it again before writing.", 409);
        if (result.Status != SaveStatus.Saved || result.Node is null)
            throw new QuantosException(result.Message ?? "Couldn't save the note.", 422);
        return Json(new { id = result.Node.Id, title = result.Node.Title, hash = result.Node.Hash });
    }
    public string AppendToNote(string note, string text, string? expectedHash = null)
    {
        var id = Resolve(note);
        if (!string.IsNullOrWhiteSpace(expectedHash))
        {
            var current = vault.Writes.Require(id);
            if (!string.Equals(current.Hash, expectedHash.Trim(), StringComparison.Ordinal))
                throw new QuantosException($"Conflict: the note changed on disk (current hash: {current.Hash}). Read it again before appending.", 409);
        }
        return Json(vault.Writes.AppendToBody(id, text, agent));
    }
    public string CreateTask(string title, string? due = null, int? priority = null, string workspace = "default") =>
        Json(vault.Tasks.Create(new() { Title = title, Due = due, Priority = priority, Workspace = workspace }, agent));
    public string CompleteTask(string task) => Json(vault.Tasks.SetStatus(Resolve(task), "done", agent));
    public string Capture(string text, string to = "daily") => Json(vault.Capture.Capture(text, "default",
        Enum.TryParse<CaptureTarget>(to, true, out var target) ? target : throw new QuantosException("Use daily, inbox or task."), agent));

    public string BatchEdit(JsonArray operations, bool stopOnError = true)
    {
        if (operations.Count == 0) throw new QuantosException("Provide at least one operation in 'operations'.");
        if (operations.Count > MaxBatchOperations) throw new QuantosException($"A batch can contain at most {MaxBatchOperations} operations.");
        var results = new JsonArray();
        for (var i = 0; i < operations.Count; i++)
        {
            if (operations[i] is not JsonObject op)
            {
                results.Add(new JsonObject { ["index"] = i, ["ok"] = false, ["error"] = "Operation must be an object." });
                if (stopOnError) break;
                continue;
            }
            var tool = op["tool"]?.ToString() ?? "";
            if (!BatchAllowedTools.Contains(tool))
            {
                results.Add(new JsonObject { ["index"] = i, ["tool"] = tool, ["ok"] = false, ["error"] = $"Tool '{tool}' is not allowed inside batch_edit." });
                if (stopOnError) break;
                continue;
            }
            try
            {
                var res = Dispatch(tool, op["arguments"]);
                results.Add(new JsonObject { ["index"] = i, ["tool"] = tool, ["ok"] = true, ["result"] = res });
            }
            catch (Exception ex) when (ex is QuantosException or PermissionDeniedException or ApprovalRequiredException)
            {
                results.Add(new JsonObject { ["index"] = i, ["tool"] = tool, ["ok"] = false, ["error"] = ex.Message });
                if (stopOnError) break;
            }
        }
        return results.ToJsonString();
    }

    /// <summary>Runs a tool by name with MCP-style arguments. Throws <see cref="QuantosException"/> for a bad call.</summary>
    public string Call(string name, JsonNode? arguments)
    {
        var sw = Stopwatch.StartNew();
        try
        {
            var result = Dispatch(name, arguments);
            vault.Mcp.Diagnostics.Record(agent.Name, transport, name, true, sw.ElapsedMilliseconds);
            return result;
        }
        catch (Exception ex)
        {
            vault.Mcp.Diagnostics.Record(agent.Name, transport, name, false, sw.ElapsedMilliseconds, ex.Message);
            throw;
        }
    }

    private string Dispatch(string name, JsonNode? arguments)
    {
        var a = arguments as JsonObject ?? new JsonObject();
        string? Opt(string key) => a[key] is JsonValue v && v.TryGetValue<string>(out var s) ? s : a[key]?.ToString();
        string Req(string key) => Opt(key) is { Length: > 0 } s ? s : throw new QuantosException($"'{key}' is required.");
        if (!McpTools.All.Any(t => t!["name"]!.ToString() == name)) throw new QuantosException($"Unknown tool: {name}");
        vault.Permissions.Demand(agent, Permission.Read, "Read the vault");
        return name switch
        {
            "search_notes" => SearchNotes(Req("query"), Opt("workspace")),
            "read_note" => ReadNote(Req("note"), a["include_meta"]?.GetValue<bool>() == true),
            "list_tasks" => ListTasks(Opt("workspace"), a["include_done"]?.GetValue<bool>() == true),
            "run_query" => RunQuery(Req("query")),
            "create_note" => CreateNote(Req("title"), Opt("body") ?? "", Opt("workspace") ?? "default",
                a["tags"] is JsonArray tags ? tags.Select(t => t!.ToString()).ToArray() : null),
            "update_note" => UpdateNote(Req("note"), Req("content"), Opt("expected_hash")),
            "append_to_note" => AppendToNote(Req("note"), Req("text"), Opt("expected_hash")),
            "create_task" => CreateTask(Req("title"), Opt("due"), a["priority"] is JsonValue p && p.TryGetValue<int>(out var n) ? n : null, Opt("workspace") ?? "default"),
            "complete_task" => CompleteTask(Req("task")),
            "capture" => Capture(Req("text"), Opt("to") ?? "daily"),
            "batch_edit" => BatchEdit(a["operations"] as JsonArray ?? throw new QuantosException("'operations' array is required."),
                a["stop_on_error"]?.GetValue<bool>() ?? true),
            _ => throw new QuantosException($"Unknown tool: {name}")
        };
    }
}
