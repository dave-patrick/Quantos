using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Quantos.Backend;
using Quantos.Backend.Hosting;
using Quantos.Core;
using Quantos.Core.Backups;
using Quantos.Core.Security;

namespace Quantos.Tests;

/// <summary>Encrypted backups (.qbak AES-256-GCM), presigned URL upload/restore, and extra backup mirror folders.</summary>
public sealed class EncryptedBackupTests : IAsyncLifetime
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
    public void EncryptBytes_and_DecryptBytes_round_trip_and_reject_wrong_password_or_tamper()
    {
        var payload = "Quantos secret vault bytes"u8.ToArray();
        const string pass = "correct-horse-battery-staple";

        var enc = BackupService.EncryptBytes(payload, pass, iterations: 20_000);
        Assert.Equal(payload, BackupService.DecryptBytes(enc, pass));

        Assert.Throws<QuantosException>(() => BackupService.DecryptBytes(enc, "wrong-password-1234"));

        var tampered = (byte[])enc.Clone();
        tampered[^1] ^= 0xFF;
        Assert.Throws<QuantosException>(() => BackupService.DecryptBytes(tampered, pass));

        Assert.Throws<QuantosException>(() => BackupService.EncryptBytes(payload, "too-short"));
    }

    [Fact]
    public async Task Local_encrypted_backup_and_restore_preserves_notes()
    {
        var created = Session.Writes.Create(new CreateNodeRequest { Title = "Encrypted Test Note", Body = "Top secret contents" }, Actor.User);
        var backup = await Session.Backups.BackUpAsync(Actor.User);

        var qbak = Path.Combine(_root, "offsite", "vault.qbak");
        var res = await Session.Backups.ExportEncryptedAsync(backup.Name, "super-strong-passphrase-2026", qbak, null, Actor.User);
        Assert.Equal(qbak, res.Path);
        Assert.True(File.Exists(qbak));
        Assert.Equal(64, res.Sha256.Length);

        var restoredDir = Path.Combine(_root, "restored-local");
        var outDir = await Session.Backups.RestoreEncryptedAsync("super-strong-passphrase-2026", qbak, null, restoredDir, Actor.User);
        Assert.Equal(restoredDir, outDir);

        var mdFiles = Directory.EnumerateFiles(restoredDir, "*.md", SearchOption.AllDirectories).ToList();
        Assert.Contains(mdFiles, f => File.ReadAllText(f).Contains("Top secret contents", StringComparison.Ordinal));
        Assert.NotNull(created.Id);
    }

    [Fact]
    public async Task Presigned_url_upload_and_restore_round_trip()
    {
        Session.Writes.Create(new CreateNodeRequest { Title = "Cloud Backup Note", Body = "Stored in R2" }, Actor.User);
        var backup = await Session.Backups.BackUpAsync(Actor.User);

        byte[]? uploaded = null;
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        await using var storage = builder.Build();
        storage.MapPut("/bucket/backup.qbak", async (HttpRequest req) =>
        {
            using var ms = new MemoryStream();
            await req.Body.CopyToAsync(ms);
            uploaded = ms.ToArray();
            return Results.Ok();
        });
        storage.MapGet("/bucket/backup.qbak", () => uploaded is null ? Results.NotFound() : Results.Bytes(uploaded, "application/octet-stream"));
        await storage.StartAsync();
        try
        {
            var baseUrl = storage.Urls.First();
            var presigned = baseUrl + "/bucket/backup.qbak?X-Amz-Signature=fake";
            var res = await Session.Backups.ExportEncryptedAsync(backup.Name, "cloud-passphrase-12345", null, presigned, Actor.User);
            Assert.NotNull(uploaded);
            Assert.Equal(uploaded!.Length, res.Size);
            Assert.DoesNotContain("X-Amz-Signature", res.UploadUrl);

            var restoredDir = Path.Combine(_root, "restored-cloud");
            await Session.Backups.RestoreEncryptedAsync("cloud-passphrase-12345", null, presigned, restoredDir, Actor.User);
            Assert.Contains(Directory.EnumerateFiles(restoredDir, "*.md", SearchOption.AllDirectories),
                f => File.ReadAllText(f).Contains("Stored in R2", StringComparison.Ordinal));
        }
        finally
        {
            await storage.StopAsync();
        }
    }

    [Fact]
    public async Task Extra_folders_mirror_backups_and_agent_cannot_encrypt()
    {
        var mirror = Path.Combine(_root, "mirror-drive");
        Session.Backups.SaveSettings(Session.Backups.Settings with { ExtraFolders = [mirror] });

        var backup = await Session.Backups.BackUpAsync(Actor.User);
        Assert.True(File.Exists(Path.Combine(mirror, backup.Name)));

        var agentToken = Credentials.Issue(ActorKind.Agent, "bot").Token;
        using var agentHttp = Client(agentToken);
        var encResp = await agentHttp.PostAsJsonAsync($"/api/backups/{Uri.EscapeDataString(backup.Name)}/encrypt",
            new { password = "strong-password-1234" });
        Assert.Equal(HttpStatusCode.Forbidden, encResp.StatusCode);

        var restoreResp = await agentHttp.PostAsJsonAsync("/api/backups/restore-encrypted",
            new { password = "strong-password-1234", filePath = Path.Combine(_root, "nope.qbak") });
        Assert.Equal(HttpStatusCode.Forbidden, restoreResp.StatusCode);
    }
}
