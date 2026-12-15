using System.Text.Json;
using System.Text.Json.Nodes;
using Quantos.Core.Agents;

namespace Quantos.Cli;

/// <summary>
/// Agent interface (BUILD-PLAN 8E.13): a Model Context Protocol server over stdin/stdout. Every
/// tool call goes through the backend as the named agent, so the agent can only do what its
/// grants allow (read by default). Shell commands always need approval in the Windows client.
/// </summary>
public static class Mcp
{
    // Relaxed escaping: this goes to an agent over stdin/stdout, never into HTML, so \u0022-style escapes only waste tokens.
    private static readonly JsonSerializerOptions Compact = new() { WriteIndented = false, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>The tools the agent gets. The schemas live in Core, so the app can show them too.</summary>
    private static JsonArray Tools => McpTools.All;

    /// <summary>
    /// The same tools in the shapes other agent frameworks take (Release 1.2 adapters): "openai" for
    /// Chat Completions / Responses function tools, "anthropic" for the Messages API, "json" for a plain list
    /// of name, description and JSON Schema. Frameworks then run a tool with <c>quantos-cli call</c>.
    /// </summary>
    public static string Export(string format)
    {
        var list = Tools.Select(t => t!.AsObject()).ToList();
        JsonNode result = format switch
        {
            "openai" => new JsonArray(list.Select(t => (JsonNode)new JsonObject
            {
                ["type"] = "function",
                ["function"] = new JsonObject { ["name"] = t["name"]!.DeepClone(), ["description"] = t["description"]!.DeepClone(), ["parameters"] = t["inputSchema"]!.DeepClone() }
            }).ToArray()),
            "anthropic" => new JsonArray(list.Select(t => (JsonNode)new JsonObject
            {
                ["name"] = t["name"]!.DeepClone(), ["description"] = t["description"]!.DeepClone(), ["input_schema"] = t["inputSchema"]!.DeepClone()
            }).ToArray()),
            "json" => new JsonArray(list.Select(t => (JsonNode)new JsonObject
            {
                ["name"] = t["name"]!.DeepClone(), ["description"] = t["description"]!.DeepClone(), ["parameters"] = t["inputSchema"]!.DeepClone()
            }).ToArray()),
            "mcp" => new JsonObject { ["tools"] = Tools.DeepClone() },
            _ => throw new ArgumentException($"Unknown format '{format}'. Use openai, anthropic, json or mcp.")
        };
        return result.ToJsonString(new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
    }

    /// <summary>Runs one tool outside an MCP session (for frameworks that call tools as commands).</summary>
    public static async Task<(string Text, bool IsError)> Invoke(Client client, Options options, string name, JsonNode? arguments)
    {
        if (!Tools.Any(t => t!["name"]!.ToString() == name)) return ($"Unknown tool '{name}'. Run quantos-cli tools to list them.", true);
        var result = await Call(client, options, new JsonObject { ["name"] = name, ["arguments"] = arguments ?? new JsonObject() });
        return (result["content"]![0]!["text"]!.ToString(), result["isError"]?.GetValue<bool>() == true);
    }

    public static async Task<int> Serve(Client client, Options options)
    {
        string? line;
        while ((line = await Console.In.ReadLineAsync()) is not null)
        {
            if (line.Trim().Length == 0) continue;
            JsonNode? request;
            try { request = JsonNode.Parse(line); }
            catch (JsonException) { Write(Error(null, -32700, "Parse error")); continue; }
            var id = request?["id"]?.DeepClone();
            var method = request?["method"]?.ToString();
            if (id is null) continue; // notifications need no reply
            try
            {
                var v = typeof(Mcp).Assembly.GetName().Version;
                var ver = v is null ? "0.3.6" : v.Revision > 0 ? v.ToString(4) : v.ToString(3);
                var result = method switch
                {
                    "initialize" => new JsonObject
                    {
                        ["protocolVersion"] = request?["params"]?["protocolVersion"]?.ToString() ?? "2025-06-18",
                        ["capabilities"] = new JsonObject { ["tools"] = new JsonObject() },
                        ["serverInfo"] = new JsonObject { ["name"] = "quantos", ["version"] = ver },
                        ["instructions"] = "Quantos is the user's personal knowledge vault of Markdown notes and tasks. Notes link with [[id|Title]]. Prefer reading before writing; keep the user's formatting."
                    },
                    "ping" => new JsonObject(),
                    "tools/list" => new JsonObject { ["tools"] = Tools.DeepClone() },
                    "tools/call" => await Call(client, options, request?["params"] ?? new JsonObject()),
                    _ => throw new McpError(-32601, $"Method not found: {method}")
                };
                Write(new JsonObject { ["jsonrpc"] = "2.0", ["id"] = id, ["result"] = result });
            }
            catch (McpError e) { Write(Error(id, e.Code, e.Message)); }
            catch (Exception e) { Write(Error(id, -32603, e.Message)); }
        }
        return 0;
    }

    private static async Task<JsonObject> Call(Client c, Options o, JsonNode p)
    {
        var name = p["name"]?.ToString();
        var a = p["arguments"] ?? new JsonObject();
        string S(string key) => a[key]?.ToString() ?? "";
        try
        {
            string text = name switch
            {
                // Snippets mark hits with [[[ ]]] for the interface; agents would read those as wiki links.
                "search_notes" => Json(await c.Get($"search?q={Uri.EscapeDataString(S("query"))}{(a["workspace"] is null ? "" : "&workspace=" + Uri.EscapeDataString(S("workspace")))}")).Replace("[[[", "").Replace("]]]", ""),
                "read_note" => await ReadNote(c, S("note"), a["include_meta"]?.GetValue<bool>() == true),
                "create_note" => Json(await c.Post("nodes", new
                {
                    title = S("title"), body = S("body"), workspace = a["workspace"]?.ToString() ?? "default",
                    tags = a["tags"]?.AsArray().Select(t => t!.ToString()).ToList()
                })),
                "update_note" => await UpdateNote(c, S("note"), S("content"), a["expected_hash"]?.ToString()),
                "append_to_note" => await AppendNote(c, S("note"), S("text"), a["expected_hash"]?.ToString()),
                "list_tasks" => Json(await c.Get($"tasks?include={(a["include_done"]?.GetValue<bool>() == true ? "all" : "open")}{(a["workspace"] is null ? "" : "&workspace=" + Uri.EscapeDataString(S("workspace")))}")),
                "create_task" => Json(await c.Post("tasks", new
                {
                    title = S("title"), due = a["due"]?.ToString(), priority = a["priority"]?.GetValue<int?>(), workspace = a["workspace"]?.ToString() ?? "default"
                })),
                "complete_task" => Json(await c.Post($"tasks/{await Program.Resolve(c, S("task"), null)}/status", new { status = "done" })),
                "run_query" => Json(await c.Post("query/text", new { text = S("query") })),
                "capture" => Json(await c.Post("capture", new { text = S("text"), target = a["to"]?.ToString() ?? "daily" })),
                "batch_edit" => await BatchEdit(c, o, a["operations"] as JsonArray ?? throw new McpError(-32602, "'operations' array is required."), a["stop_on_error"]?.GetValue<bool>() ?? true),
                _ => throw new McpError(-32602, $"Unknown tool: {name}")
            };
            return new JsonObject { ["content"] = new JsonArray(new JsonObject { ["type"] = "text", ["text"] = text }) };
        }
        catch (ApiException ex)
        {
            var hint = ex.Status == 403 ? " (this agent hasn't been granted that; the user can grant it in Quantos Settings › Plugins & permissions)" : "";
            return new JsonObject { ["isError"] = true, ["content"] = new JsonArray(new JsonObject { ["type"] = "text", ["text"] = ex.Message + hint }) };
        }
    }

    private static async Task<string> ReadNote(Client c, string note, bool includeMeta)
    {
        var n = await c.Get($"nodes/{await Program.Resolve(c, note, null)}");
        if (!includeMeta) return n!["content"]!.ToString();
        return Json(new JsonObject
        {
            ["id"] = n!["id"]?.DeepClone(),
            ["title"] = n["title"]?.DeepClone(),
            ["hash"] = n["hash"]?.DeepClone(),
            ["path"] = n["path"]?.DeepClone(),
            ["content"] = n["content"]?.DeepClone()
        });
    }

    private static async Task<string> UpdateNote(Client c, string note, string content, string? expectedHash)
    {
        var id = await Program.Resolve(c, note, null);
        var res = await c.Put($"nodes/{Uri.EscapeDataString(id)}", new { content, baseHash = string.IsNullOrWhiteSpace(expectedHash) ? null : expectedHash.Trim() });
        return Json(res);
    }

    private static async Task<string> AppendNote(Client c, string note, string text, string? expectedHash)
    {
        var id = await Program.Resolve(c, note, null);
        if (!string.IsNullOrWhiteSpace(expectedHash))
        {
            var current = await c.Get($"nodes/{Uri.EscapeDataString(id)}");
            var hash = current?["hash"]?.ToString();
            if (!string.Equals(hash, expectedHash.Trim(), StringComparison.Ordinal))
                throw new ApiException(409, $"Conflict: the note changed on disk (current hash: {hash}). Read it again before appending.");
        }
        var res = await c.Post($"nodes/{Uri.EscapeDataString(id)}/append", new { text });
        return $"Appended to {res?["title"] ?? id}.";
    }

    private static async Task<string> BatchEdit(Client c, Options o, JsonArray operations, bool stopOnError)
    {
        if (operations.Count == 0) throw new McpError(-32602, "Provide at least one operation in 'operations'.");
        if (operations.Count > McpTools.MaxBatchOperations) throw new McpError(-32602, $"A batch can contain at most {McpTools.MaxBatchOperations} operations.");
        var allowed = new HashSet<string>(StringComparer.Ordinal) { "create_note", "update_note", "append_to_note", "create_task", "complete_task", "capture" };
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
            if (!allowed.Contains(tool))
            {
                results.Add(new JsonObject { ["index"] = i, ["tool"] = tool, ["ok"] = false, ["error"] = $"Tool '{tool}' is not allowed inside batch_edit." });
                if (stopOnError) break;
                continue;
            }
            var sub = await Call(c, o, new JsonObject { ["name"] = tool, ["arguments"] = op["arguments"]?.DeepClone() ?? new JsonObject() });
            var isErr = sub["isError"]?.GetValue<bool>() == true;
            var msg = sub["content"]?[0]?["text"]?.ToString() ?? "";
            results.Add(isErr
                ? new JsonObject { ["index"] = i, ["tool"] = tool, ["ok"] = false, ["error"] = msg }
                : new JsonObject { ["index"] = i, ["tool"] = tool, ["ok"] = true, ["result"] = msg });
            if (isErr && stopOnError) break;
        }
        return Json(results);
    }

    // Compact: tool results go into an agent's context, where indentation only costs tokens.
    private static string Json(JsonNode? n) => n?.ToJsonString(Compact) ?? "null";

    private static JsonObject Error(JsonNode? id, int code, string message) =>
        new() { ["jsonrpc"] = "2.0", ["id"] = id, ["error"] = new JsonObject { ["code"] = code, ["message"] = message } };

    private static void Write(JsonObject message)
    {
        Console.Out.WriteLine(message.ToJsonString(Compact));
        Console.Out.Flush();
    }

    private sealed class McpError(int code, string message) : Exception(message)
    {
        public int Code { get; } = code;
    }
}
