namespace Quantos.Core.Agents;

/// <summary>One recorded MCP tool call for in-app diagnostics (Settings › MCP).</summary>
public sealed record McpDiagnosticEntry(
    DateTimeOffset Timestamp,
    string Agent,
    string Transport,
    string Tool,
    bool Ok,
    long DurationMs,
    string? Error = null);

/// <summary>
/// Bounded in-memory ring buffer of recent MCP tool calls and errors so the person can inspect
/// what agents have been doing without digging through log files.
/// </summary>
public sealed class McpDiagnostics(int capacity = 100)
{
    private readonly object _lock = new();
    private readonly Queue<McpDiagnosticEntry> _entries = new();
    private readonly int _capacity = Math.Max(10, capacity);

    public void Record(string agent, string transport, string tool, bool ok, long durationMs, string? error = null)
    {
        var trimmedError = string.IsNullOrWhiteSpace(error)
            ? null
            : error.Length > 300 ? error[..300] + "…" : error;
        var entry = new McpDiagnosticEntry(DateTimeOffset.UtcNow, agent, transport, tool, ok, durationMs, trimmedError);
        lock (_lock)
        {
            _entries.Enqueue(entry);
            while (_entries.Count > _capacity) _entries.Dequeue();
        }
    }

    public IReadOnlyList<McpDiagnosticEntry> Recent()
    {
        lock (_lock)
        {
            return _entries.Reverse().ToList();
        }
    }

    public void Clear()
    {
        lock (_lock)
        {
            _entries.Clear();
        }
    }
}
