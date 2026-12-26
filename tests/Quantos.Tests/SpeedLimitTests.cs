using System.Diagnostics;
using Quantos.Core;
using Quantos.Core.Security;
using Quantos.Core.Structure;
using Xunit.Abstractions;

namespace Quantos.Tests;

/// <summary>
/// Speed limits checked on every test run, on a vault of 1,000 notes. PerformanceTests measures; this
/// one fails. Limits sit well above what was measured, because test machines are slow and shared: they
/// catch work that grows faster than the vault does, not small changes.
/// </summary>
[Collection("speed limits")]
public class SpeedLimitTests(ITestOutputHelper output)
{
    [Fact]
    public void Opening_searching_and_saving_stay_within_their_limits()
    {
        using var v = new TestVault(start: false);
        var dir = Path.Combine(v.VaultPath, "workspaces", "default", "nodes");
        Directory.CreateDirectory(dir);
        var ids = Enumerable.Range(0, 1000).Select(_ => Ulid.New()).ToList();
        for (var i = 0; i < ids.Count; i++)
            File.WriteAllText(Path.Combine(dir, $"note_{i:D4}.md"),
                $"---\nid: {ids[i]}\ntitle: Note {i}\ntype: note\nworkspace: default\nstatus: {(i % 3 == 0 ? "open" : "done")}\nschema: 1\n---\n"
                + string.Join("\n\n", Enumerable.Range(0, 6).Select(p => $"Paragraph {p} about the budget, a supplier meeting and note {i}.")) + "\n");

        var problems = new List<string>();
        void Limit(string name, double ms, Action run, int times = 1)
        {
            // Best of three: one pause by the machine is not a slow program.
            var best = Enumerable.Range(0, times == 1 ? 1 : 3).Min(_ =>
            {
                var sw = Stopwatch.StartNew();
                for (var i = 0; i < times; i++) run();
                return sw.Elapsed.TotalMilliseconds / times;
            });
            output.WriteLine($"{name}: {best:F1} ms (limit {ms:F0})");
            if (best > ms) problems.Add($"{name} took {best:F0} ms; the limit is {ms:F0} ms");
        }

        Limit("First open", 20_000, () => v.Session.Start());
        Limit("Restart with nothing changed", 3_000, () => v.Restart());
        Limit("Search", 100, () => v.Session.Cache.Search("budget supplier"), 10);
        Limit("Query", 250, () => v.Session.Queries.RunText("where: status = open\nsort: title\nlimit: 200", "default"), 5);
        Limit("Editable results", 2_000, () => v.Session.Replace.Excerpts(new ReplaceQuery("note 99", ""), Actor.User), 2);
        Limit("Save", 250, () =>
        {
            var note = v.Writes.Require(ids[500]);
            v.Writes.Save(note.Id, note.Content + "\nmore\n", note.Hash, Actor.User);
        }, 10);
        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }
}

/// <summary>Runs on its own: timing while other tests use the machine measures them, not Quantos.</summary>
[CollectionDefinition("speed limits", DisableParallelization = true)]
public class SpeedLimitCollection;
