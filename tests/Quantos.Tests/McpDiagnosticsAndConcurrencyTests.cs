using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Builder;
using Quantos.Backend;
using Quantos.Backend.Hosting;
using Quantos.Core;
using Quantos.Core.Agents;
using Quantos.Core.Security;

namespace Quantos.Tests;

/// <summary>MCP optimistic concurrency (expected_hash), batch_edit, and in-app diagnostics.</summary>
public sealed class McpDiagnosticsAndConcurrencyTests : IAsyncLifetime
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "quantos-tests", Guid.NewGuid().ToString("N"));
    private WebApplication _app = null!;
    private AccessTokens _tokens = null!;
    private QuantosPaths _paths = null!;
    private string _url = "";

    public async Task InitializeAsync()
    {
        _paths = new QuantosPaths(Path.Combine(_root, "client-data"));
        _tokens = new AccessTokens();
        _app = Program.Build([], new BackendOptions { Vault = Path.Combine(_root, "Vault"), Port = 0 }, _paths, _tokens);
        await _app.StartAsync();
        _url = ((ServerAddress)_app.Services.GetService(typeof(ServerAddress))!).Url;
    }

    public async Task DisposeAsync()
    {
        await _app.StopAsync();
        await _app.DisposeAsync();
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        try { Directory.Delete(_root, true); } catch (IOException) { }
    }

    private ClientCredentials Credentials => (ClientCredentials)_app.Services.GetService(typeof(ClientCredentials))!;
    private VaultSession Session => ((VaultHost)_app.Services.GetService(typeof(VaultHost))!).Require();

    private HttpClient Client(string token)
    {
        var http = new HttpClient { BaseAddress = new Uri(_url) };
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return http;
    }

    [Fact]
    public void Update_and_append_enforce_expected_hash_and_record_diagnostics()
    {
        var agent = new Actor(ActorKind.Agent, "agent-1");
        Session.Permissions.Set(ActorKind.Agent, agent.Name, [Permission.Read, Permission.CreateEdit]);

        var note = Session.Writes.Create(new CreateNodeRequest { Title = "Concurrency Note", Body = "Initial" }, Actor.User);
        var runner = new VaultToolRunner(Session, agent, "http");

        var meta = JsonNode.Parse(runner.Call("read_note", new JsonObject { ["note"] = note.Id, ["include_meta"] = true }))!;
        var hash1 = meta["hash"]!.ToString();
        Assert.Equal(note.Hash, hash1);

        // Stale hash is rejected on update_note and append_to_note.
        var conflictUpdate = Assert.Throws<QuantosException>(() =>
            runner.Call("update_note", new JsonObject { ["note"] = note.Id, ["content"] = note.Content + "\nEdited", ["expected_hash"] = "stale-hash" }));
        Assert.Equal(409, conflictUpdate.Status);

        var conflictAppend = Assert.Throws<QuantosException>(() =>
            runner.Call("append_to_note", new JsonObject { ["note"] = note.Id, ["text"] = "Appended", ["expected_hash"] = "stale-hash" }));
        Assert.Equal(409, conflictAppend.Status);

        // Matching hash succeeds.
        runner.Call("append_to_note", new JsonObject { ["note"] = note.Id, ["text"] = "Appended OK", ["expected_hash"] = hash1 });
        Assert.Contains("Appended OK", Session.Writes.Require(note.Id).Content);

        var diag = Session.Mcp.Diagnostics.Recent();
        Assert.True(diag.Count >= 4);
        Assert.Contains(diag, d => d.Tool == "append_to_note" && d.Ok);
        Assert.Contains(diag, d => d.Tool == "update_note" && !d.Ok);
    }

    [Fact]
    public void Batch_edit_executes_operations_and_stops_on_error_by_default()
    {
        var agent = new Actor(ActorKind.Agent, "batch-bot");
        Session.Permissions.Set(ActorKind.Agent, agent.Name, [Permission.Read, Permission.CreateEdit]);
        var runner = new VaultToolRunner(Session, agent, "http");

        var ops = new JsonArray
        {
            new JsonObject { ["tool"] = "create_note", ["arguments"] = new JsonObject { ["title"] = "Batch One", ["body"] = "Hello" } },
            new JsonObject { ["tool"] = "create_task", ["arguments"] = new JsonObject { ["title"] = "Batch Task" } },
            new JsonObject { ["tool"] = "append_to_note", ["arguments"] = new JsonObject { ["note"] = "Missing Note", ["text"] = "Oops" } },
            new JsonObject { ["tool"] = "create_note", ["arguments"] = new JsonObject { ["title"] = "Should Not Run" } }
        };

        var result = JsonNode.Parse(runner.Call("batch_edit", new JsonObject { ["operations"] = ops }))!.AsArray();
        Assert.Equal(3, result.Count);
        Assert.True(result[0]!["ok"]!.GetValue<bool>());
        Assert.True(result[1]!["ok"]!.GetValue<bool>());
        Assert.False(result[2]!["ok"]!.GetValue<bool>());
    }

    [Fact]
    public async Task Diagnostics_endpoints_are_person_only_and_return_recorded_calls()
    {
        var userToken = _tokens.IssueNativeToken("windows");
        var agentCred = Credentials.Issue(ActorKind.Agent, "diag-bot");
        using var user = Client(userToken);
        using var agent = Client(agentCred.Token);

        Session.Mcp.Diagnostics.Record("diag-bot", "http", "search_notes", true, 12);

        var denied = await agent.GetAsync("api/mcp/diagnostics");
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);

        var list = await user.GetFromJsonAsync<JsonElement[]>("api/mcp/diagnostics");
        Assert.NotNull(list);
        Assert.Contains(list!, e => e.GetProperty("tool").GetString() == "search_notes");

        var cleared = await user.DeleteAsync("api/mcp/diagnostics");
        Assert.Equal(HttpStatusCode.NoContent, cleared.StatusCode);

        var after = await user.GetFromJsonAsync<JsonElement[]>("api/mcp/diagnostics");
        Assert.Empty(after!);
    }
}
