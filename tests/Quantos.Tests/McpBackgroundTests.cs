using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Quantos.Backend;
using Quantos.Backend.Hosting;
using Quantos.Core;
using Quantos.Core.Agents;
using Quantos.Core.Security;

namespace Quantos.Tests;

/// <summary>Background MCP server settings, startup command generation, and /api/mcp settings API.</summary>
public sealed class McpBackgroundTests : IAsyncLifetime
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

    private HttpClient Client(string token)
    {
        var http = new HttpClient { BaseAddress = new Uri(_url) };
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return http;
    }

    [Fact]
    public void Legacy_mcp_json_without_keepRunning_defaults_to_true()
    {
        var dir = Path.Combine(_root, "legacy-data");
        var paths = new QuantosPaths(dir);
        Directory.CreateDirectory(paths.Settings);
        File.WriteAllText(Path.Combine(paths.Settings, "mcp.json"), """{"program":"C:\\tools\\quantos-cli.exe"}""");

        var loaded = new McpService(paths).Load();
        Assert.Equal(@"C:\tools\quantos-cli.exe", loaded.Program);
        Assert.True(loaded.KeepRunning);
        Assert.False(loaded.StartOnSignIn);
    }

    [Fact]
    public void Windows_startup_command_requires_Quantos_exe_and_targets_background_mode()
    {
        var appDir = Path.Combine(_root, "fake-app");
        Directory.CreateDirectory(appDir);
        var mcp = new McpService(_paths);

        Assert.Null(mcp.WindowsStartupCommand(appDir));

        var fakeExe = Path.Combine(appDir, "Quantos.exe");
        File.WriteAllText(fakeExe, "");
        var command = mcp.WindowsStartupCommand(appDir);
        Assert.NotNull(command);
        Assert.Contains("--background", command);
        Assert.Contains(_paths.ClientData, command);
        Assert.StartsWith($"\"{Path.GetFullPath(fakeExe)}\"", command);
    }

    [Fact]
    public async Task Mcp_settings_endpoint_merges_partial_updates_and_rejects_agents()
    {
        using var user = Client(_tokens.IssueNativeToken("windows"));
        using var agent = Client(Credentials.Issue(ActorKind.Agent, "tester").Token);

        // Initial GET reflects defaults.
        var initial = await user.GetFromJsonAsync<JsonElement>("api/mcp");
        Assert.True(initial.GetProperty("keepRunning").GetBoolean());
        Assert.False(initial.GetProperty("startOnSignIn").GetBoolean());

        // Agents cannot modify MCP host settings.
        var denied = await agent.PutAsJsonAsync("api/mcp/settings", new { keepRunning = false });
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);

        // Partial update: set program without overwriting keepRunning.
        var saveProg = await user.PutAsJsonAsync("api/mcp/settings", new { program = @"C:\custom\quantos-cli.exe" });
        Assert.Equal(HttpStatusCode.NoContent, saveProg.StatusCode);

        // Partial update: disable keepRunning without clearing program.
        var saveKeep = await user.PutAsJsonAsync("api/mcp/settings", new { keepRunning = false });
        Assert.Equal(HttpStatusCode.NoContent, saveKeep.StatusCode);

        var updated = await user.GetFromJsonAsync<JsonElement>("api/mcp");
        Assert.Equal(@"C:\custom\quantos-cli.exe", updated.GetProperty("savedProgram").GetString());
        Assert.False(updated.GetProperty("keepRunning").GetBoolean());
        Assert.False(updated.GetProperty("startOnSignIn").GetBoolean());
    }
}
