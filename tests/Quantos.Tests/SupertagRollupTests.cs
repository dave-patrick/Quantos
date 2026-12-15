using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Quantos.Backend;
using Quantos.Backend.Hosting;
using Quantos.Core;
using Quantos.Core.Security;
using Quantos.Core.Structure;
using Quantos.Core.Tasks;

namespace Quantos.Tests;

/// <summary>Supertag rollup fields (count, completed_percent, sum/avg over backlinks and relation properties).</summary>
public sealed class SupertagRollupTests : IAsyncLifetime
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "quantos-tests", Guid.NewGuid().ToString("N"));
    private WebApplication _app = null!;
    private AccessTokens _tokens = null!;
    private string _url = "";

    public async Task InitializeAsync()
    {
        var paths = new QuantosPaths(Path.Combine(_root, "client-data"));
        _tokens = new AccessTokens();
        _app = Program.Build([], new BackendOptions { Vault = Path.Combine(_root, "Vault"), Port = 0 }, paths, _tokens);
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

    private VaultSession Session => ((VaultHost)_app.Services.GetService(typeof(VaultHost))!).Require();

    [Fact]
    public async Task Rollups_compute_count_completed_percent_and_numeric_aggregates()
    {
        // Define #project supertag with three rollup fields.
        Session.Supertags.Create(new SupertagInput(
            Name: "project",
            Parent: null, Color: "#78b6ff", Icon: null, Scope: "",
            Fields:
            [
                new Dictionary<string, object?> { ["name"] = "Task count", ["type"] = "rollup", ["rollup_relation"] = "backlinks", ["rollup_tag"] = "task", ["rollup_aggregate"] = "count" },
                new Dictionary<string, object?> { ["name"] = "Progress", ["type"] = "rollup", ["rollup_relation"] = "backlinks", ["rollup_tag"] = "task", ["rollup_property"] = "status", ["rollup_aggregate"] = "completed_percent" },
                new Dictionary<string, object?> { ["name"] = "Items", ["type"] = "nodes" },
                new Dictionary<string, object?> { ["name"] = "Total cost", ["type"] = "rollup", ["rollup_relation"] = "items", ["rollup_property"] = "cost", ["rollup_aggregate"] = "sum" }
            ],
            Template: null, AutoApplyTemplate: false, Layout: null, Description: null), Actor.User);

        var item1 = Session.Writes.Create(new CreateNodeRequest { Title = "Item 1", Properties = new Dictionary<string, object?> { ["cost"] = 100 } }, Actor.User);
        var item2 = Session.Writes.Create(new CreateNodeRequest { Title = "Item 2", Properties = new Dictionary<string, object?> { ["cost"] = 250 } }, Actor.User);

        var project = Session.Writes.Create(new CreateNodeRequest
        {
            Title = "Website Relaunch",
            Tags = ["project"],
            Properties = new Dictionary<string, object?>
            {
                ["items"] = new List<object?> { $"[[{item1.Id}|Item 1]]", $"[[{item2.Id}|Item 2]]" }
            }
        }, Actor.User);

        var t1 = Session.Tasks.Create(new CreateTaskRequest { Title = "Design", Body = $"Part of [[{project.Id}|Website Relaunch]]" }, Actor.User);
        var t2 = Session.Tasks.Create(new CreateTaskRequest { Title = "Build", Body = $"Part of [[{project.Id}|Website Relaunch]]" }, Actor.User);
        Session.Tasks.SetStatus(t1.Id, "done", Actor.User);

        var rollups = Session.Supertags.ComputeRollups(project.Id);
        Assert.Equal("2", rollups["task_count"].Display);
        Assert.Equal("50% (1/2)", rollups["progress"].Display);
        Assert.Equal("350", rollups["total_cost"].Display);

        // Verify HTTP endpoint returns the computed rollups.
        using var http = new HttpClient { BaseAddress = new Uri(_url) };
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _tokens.IssueNativeToken("windows"));
        var json = await http.GetFromJsonAsync<JsonElement>($"api/nodes/{project.Id}/rollups");
        Assert.Equal("50% (1/2)", json.GetProperty("progress").GetProperty("display").GetString());
        Assert.Equal("350", json.GetProperty("total_cost").GetProperty("display").GetString());
        Assert.NotNull(t2.Id);
    }
}
