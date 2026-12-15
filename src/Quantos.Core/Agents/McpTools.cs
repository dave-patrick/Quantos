using System.Text.Json.Nodes;

namespace Quantos.Core.Agents;

/// <summary>
/// The tools an agent gets over the Model Context Protocol (BUILD-PLAN 8E.13). The schemas live
/// here so the CLI can serve them and the app can show them in Settings › AI agents.
/// </summary>
public static class McpTools
{
    public const int MaxBatchOperations = 60;

    /// <summary>The tool schemas, in the shape MCP expects.</summary>
    public static JsonArray All { get; } =
    [
        Tool("search_notes", "Full-text search across the vault. Returns titles, ids and matching snippets.",
            new JsonObject { ["query"] = Str("Words to search for"), ["workspace"] = Str("Optional workspace name") }, "query"),
        Tool("read_note", "Read a note's Markdown (with YAML frontmatter) by id or exact title. Set include_meta=true to return JSON with id, title, hash and content.",
            new JsonObject { ["note"] = Str("Note id or exact title"), ["include_meta"] = new JsonObject { ["type"] = "boolean", ["description"] = "Return JSON with id, title, hash and content" } }, "note"),
        Tool("create_note", "Create a note.",
            new JsonObject { ["title"] = Str("Title"), ["body"] = Str("Markdown body"), ["workspace"] = Str("Workspace (default: default)"), ["tags"] = new JsonObject { ["type"] = "array", ["items"] = new JsonObject { ["type"] = "string" } } }, "title"),
        Tool("update_note", "Replace a note's full Markdown content. Pass expected_hash from read_note(include_meta=true) to prevent overwriting concurrent edits.",
            new JsonObject { ["note"] = Str("Note id or exact title"), ["content"] = Str("Full Markdown content (including YAML frontmatter)"), ["expected_hash"] = Str("Optional hash from read_note; rejects the write if the note changed on disk") }, "note", "content"),
        Tool("append_to_note", "Append Markdown to the end of a note. Optionally pass expected_hash to guard against concurrent edits.",
            new JsonObject { ["note"] = Str("Note id or exact title"), ["text"] = Str("Markdown to append"), ["expected_hash"] = Str("Optional hash from read_note; rejects the append if the note changed on disk") }, "note", "text"),
        Tool("list_tasks", "List open tasks (or all with include_done).",
            new JsonObject { ["workspace"] = Str("Optional workspace"), ["include_done"] = new JsonObject { ["type"] = "boolean" } }),
        Tool("create_task", "Create a task.",
            new JsonObject { ["title"] = Str("Task title"), ["due"] = Str("Due date YYYY-MM-DD"), ["priority"] = new JsonObject { ["type"] = "integer", ["minimum"] = 1, ["maximum"] = 4 }, ["workspace"] = Str("Workspace") }, "title"),
        Tool("complete_task", "Mark a task done.", new JsonObject { ["task"] = Str("Task id or exact title") }, "task"),
        Tool("run_query", "Run a Quantos query (YAML: type, tags, where, sort, columns).", new JsonObject { ["query"] = Str("YAML query text") }, "query"),
        Tool("capture", "Quick capture text to today's daily note, a new note (inbox) or a task.",
            new JsonObject { ["text"] = Str("Text"), ["to"] = new JsonObject { ["type"] = "string", ["enum"] = new JsonArray("daily", "inbox", "task") } }, "text"),
        Tool("batch_edit", "Run up to 60 write operations (create_note, update_note, append_to_note, create_task, complete_task, capture) in one call.",
            new JsonObject
            {
                ["operations"] = new JsonObject
                {
                    ["type"] = "array",
                    ["description"] = "Ordered list of { tool, arguments } operations (1 to 60)",
                    ["items"] = new JsonObject
                    {
                        ["type"] = "object",
                        ["properties"] = new JsonObject
                        {
                            ["tool"] = Str("Tool name: create_note, update_note, append_to_note, create_task, complete_task, or capture"),
                            ["arguments"] = new JsonObject { ["type"] = "object", ["description"] = "Arguments for the tool" }
                        },
                        ["required"] = new JsonArray("tool")
                    }
                },
                ["stop_on_error"] = new JsonObject { ["type"] = "boolean", ["description"] = "Stop remaining operations after the first error (default: true)" }
            }, "operations")
    ];

    /// <summary>Name and description of each tool, for showing in the app.</summary>
    public static IReadOnlyList<(string Name, string Description)> List =>
        All.Select(t => ((string)t!["name"]!, (string)t!["description"]!)).ToList();

    private static JsonObject Str(string description) => new() { ["type"] = "string", ["description"] = description };

    private static JsonObject Tool(string name, string description, JsonObject properties, params string[] required) => new()
    {
        ["name"] = name,
        ["description"] = description,
        ["inputSchema"] = new JsonObject { ["type"] = "object", ["properties"] = properties, ["required"] = new JsonArray(required.Select(r => (JsonNode)r).ToArray()) }
    };
}
