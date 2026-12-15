using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Quantos.Backend;
using Quantos.Backend.Hosting;
using Quantos.Core;
using Quantos.Core.Security;
using Quantos.Core.Storage;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Fonts.Standard14Fonts;
using UglyToad.PdfPig.Writer;

namespace Quantos.Tests;

/// <summary>Plain inline checkboxes across notes (Tasks › In notes) and searchable non-Markdown documents (PDF/TXT).</summary>
public sealed class InlineTasksAndDocumentSearchTests : IAsyncLifetime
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

    private HttpClient UserClient()
    {
        var http = new HttpClient { BaseAddress = new Uri(_url) };
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _tokens.IssueNativeToken("windows"));
        return http;
    }

    [Fact]
    public async Task Inline_checkboxes_are_indexed_skipping_code_fences_and_toggle_writes_back_to_note()
    {
        var body = """
            # Birthday plans
            - [ ] Choose the music
            - [x] Book the venue

            ```md
            - [ ] Ignore inside fenced code
            ```
            """;
        var note = Session.Writes.Create(new CreateNodeRequest { Title = "Birthday plans", Body = body }, Actor.User);

        var open = Session.Tasks.ListInlineCheckboxes(includeDone: false);
        var item = Assert.Single(open);
        Assert.Equal(note.Id, item.NoteId);
        Assert.Equal("Choose the music", item.Text);
        Assert.False(item.Checked);

        // Toggle via HTTP endpoint and confirm the source note file updates on disk.
        using var http = UserClient();
        var resp = await http.PostAsJsonAsync("api/tasks/inline/toggle", new { nodeId = note.Id, line = item.Line, done = true, taskId = item.TaskId });
        resp.EnsureSuccessStatusCode();

        var updated = Session.Writes.Require(note.Id);
        Assert.Contains("- [x] Choose the music", updated.Body);
        Assert.Empty(Session.Tasks.ListInlineCheckboxes(includeDone: false));
        Assert.Equal(2, Session.Tasks.ListInlineCheckboxes(includeDone: true).Count);
    }

    [Fact]
    public async Task Search_indexes_txt_and_pdf_attachments_with_no_ai()
    {
        // Build a minimal real PDF in memory using PdfPig's PdfDocumentBuilder.
        var builder = new PdfDocumentBuilder();
        var font = builder.AddStandard14Font(Standard14Font.Helvetica);
        var page = builder.AddPage(PageSize.A4);
        page.AddText("Confidential Lease Agreement for Evergreen Terrace", 14, new PdfPoint(50, 750), font);
        var pdfBytes = builder.Build();

        Directory.CreateDirectory(Session.Vault.Attachments);
        var pdfPath = Path.Combine(Session.Vault.Attachments, "lease-agreement.pdf");
        var txtPath = Path.Combine(Session.Vault.Attachments, "running-order.txt");
        await File.WriteAllBytesAsync(pdfPath, pdfBytes);
        await File.WriteAllTextAsync(txtPath, "Opening keynote starts at 09:30 in Meridian Hall.", Encoding.UTF8);

        // Reconcile indexes non-Markdown documents into the rebuildable cache.
        Session.Reconciler.Run();

        using var http = UserClient();
        var pdfHits = await http.GetFromJsonAsync<JsonElement[]>("api/search?q=Evergreen");
        Assert.NotNull(pdfHits);
        var pdfHit = Assert.Single(pdfHits!, h => h.GetProperty("title").GetString() == "lease-agreement.pdf");
        Assert.Equal("pdf", pdfHit.GetProperty("type").GetString());
        Assert.StartsWith("doc:", pdfHit.GetProperty("id").GetString());

        var txtHits = await http.GetFromJsonAsync<JsonElement[]>("api/search?q=Meridian");
        Assert.NotNull(txtHits);
        var txtHit = Assert.Single(txtHits!, h => h.GetProperty("title").GetString() == "running-order.txt");
        Assert.Equal("txt", txtHit.GetProperty("type").GetString());
    }
}
