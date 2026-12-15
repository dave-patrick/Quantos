using System.Globalization;
using System.Text.RegularExpressions;
using Quantos.Core.Cache;
using Quantos.Core.Markdown;
using Quantos.Core.Security;
using Quantos.Core.Storage;
using Quantos.Core.Tasks;

namespace Quantos.Core.Structure;

public static class FieldTypes
{
    public static readonly string[] All = ["text", "number", "date", "datetime", "checkbox", "select", "multiselect", "node", "nodes", "url", "email", "person", "status", "rollup"];
    public static readonly string[] RollupAggregates = ["count", "completed_percent", "sum", "avg", "min", "max"];
}

public sealed record RollupDef(string? Relation, string? Tag, string? Property, string Aggregate);
public sealed record RollupValue(object? Value, string Display, int Count);

public sealed record FieldDef(string Name, string Key, string Type, IReadOnlyList<string>? Options, bool Required, object? Default, string? Description, string? Inherited, RollupDef? Rollup = null);

public sealed record SupertagDto(
    string Id, string Name, string? Parent, string? Color, string? Icon, string Scope, IReadOnlyList<FieldDef> Fields, IReadOnlyList<FieldDef> AllFields,
    string? Template, bool AutoApplyTemplate, string? Layout, string Description, int Count, string Path, string? Error, string? Created);

public sealed record SupertagInput(string? Name, string? Parent, string? Color, string? Icon, string? Scope, List<Dictionary<string, object?>>? Fields,
    string? Template, bool? AutoApplyTemplate, string? Layout, string? Description);

/// <summary>
/// Supertags (BUILD-PLAN section 5): global definitions by default, optional workspace scope,
/// inheritance with loops blocked, namespaced keys when names conflict, linked templates and
/// per-type layouts. Schema changes never rewrite data unless the user explicitly migrates.
/// </summary>
public sealed partial class SupertagService(WriteService writes)
{
    private CacheIndex Cache => writes.Cache;
    public const string TaskDefinitionId = "builtin-task";

    private static NodeSummary DefaultTask() => new(TaskDefinitionId, "", "task", NodeTypes.Supertag, "", [], "", null, false, false,
        new Dictionary<string, object?> {
            ["color"] = "#78b6ff", ["icon"] = "check-square", ["layout"] = "table",
            ["description"] = "Task properties. Reminders, dependencies and completion are managed by Quantos.",
            ["fields"] = TaskFields().Select(f => (object?)new Dictionary<string, object?> {
                ["name"] = f.Name, ["key"] = f.Key, ["type"] = f.Type, ["options"] = f.Options,
                ["default"] = f.Default, ["description"] = f.Description
            }).ToList()
        }, []);

    public const string ImplicitPrefix = "implicit:";

    private static NodeSummary ImplicitDefinition(string name) => new(ImplicitPrefix + name, "", name, NodeTypes.Supertag, "", [], "", null, false, false,
        new Dictionary<string, object?>(), []);

    private static List<FieldDef> TaskFields() => [
        new("Status", "status", "status", Quantos.Core.Tasks.TaskStatus.All, false, "todo", null, null),
        new("Priority", "priority", "select", ["1", "2", "3", "4"], false, null, "1 Critical, 2 High, 3 Medium, 4 Low.", null),
        new("Due", "due", "date", null, false, null, null, null),
        new("Planned", "planned", "date", null, false, null, null, null),
        new("Effort", "effort", "select", ["low", "medium", "high"], false, null, "Effort level", null),
        new("Project", "project", "node", null, false, null, null, null),
        new("Stage", "stage", "text", null, false, null, null, null),
        new("Assignees", "assignees", "nodes", null, false, null, null, null),
        new("Waiting on", "waiting_on", "text", null, false, null, null, null),
        new("Recurrence", "recurrence", "text", null, false, null, "daily, weekdays, weekly, monthly, annually or RRULE", null)
    ];

    public static string FieldKey(string name) => Regex.Replace(name.Trim().ToLowerInvariant(), @"[^\p{L}\p{N}]+", "_").Trim('_');
    public static string NormalizeTag(string name) => name.Trim().TrimStart('#').Trim();

    public IReadOnlyList<SupertagDto> List(string? workspace = null)
    {
        var defs = Cache.List(type: NodeTypes.Supertag, includeArchived: false)
            .Where(d => d.Workspace.Length == 0 || workspace is null || d.Workspace == workspace)
            .ToList();
        // A workspace definition overrides a global one with the same name.
        var byName = new Dictionary<string, NodeSummary>(StringComparer.OrdinalIgnoreCase);
        foreach (var d in defs.OrderBy(d => d.Workspace.Length)) byName[d.Title] = d;
        var names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var counts = TagCounts(workspace, names);
        if (!byName.ContainsKey("task")) byName["task"] = DefaultTask();
        // Every tag in use is a supertag: one with no saved definition is listed with no fields until it's edited.
        foreach (var used in names.Values)
            if (!byName.ContainsKey(used)) byName[used] = ImplicitDefinition(used);

        var own = byName.Values.ToDictionary(d => d.Title, d => OwnFields(d), StringComparer.OrdinalIgnoreCase);
        // Namespacing: when two tags define the same key with different types, the newer definition's key becomes "tag.key".
        var owners = new Dictionary<string, (string Tag, string Type, string Created)>(StringComparer.OrdinalIgnoreCase);
        var taskKeys = TaskFields().Select(f => f.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var d in byName.Values.OrderBy(d => d.Created ?? "", StringComparer.Ordinal))
        {
            var fields = own[d.Title];
            for (var i = 0; i < fields.Count; i++)
            {
                var f = fields[i];
                // Native task properties retain their established keys without taking keys away
                // from existing, unrelated supertags that already use names such as "status".
                if (d.Title.Equals("task", StringComparison.OrdinalIgnoreCase) && taskKeys.Contains(f.Key)) continue;
                if (owners.TryGetValue(f.Key, out var o) && !o.Tag.Equals(d.Title, StringComparison.OrdinalIgnoreCase) && o.Type != f.Type && !IsAncestor(byName, d.Title, o.Tag))
                    fields[i] = f with { Key = FieldKey(d.Title) + "." + f.Key };
                else owners.TryAdd(f.Key, (d.Title, f.Type, d.Created ?? ""));
            }
        }

        var result = byName.Values.Select(d =>
        {
            var p = d.Properties;
            var (chain, error) = Chain(byName, d.Title);
            var all = new List<FieldDef>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var ancestor in chain.AsEnumerable().Reverse())
            {
                foreach (var f in own[ancestor])
                {
                    var inherited = ancestor.Equals(d.Title, StringComparison.OrdinalIgnoreCase) ? null : ancestor;
                    // A child redefining an inherited field with another type gets its own namespaced key.
                    var existing = all.FindIndex(x => x.Key.Equals(f.Key, StringComparison.OrdinalIgnoreCase));
                    if (existing >= 0)
                    {
                        if (all[existing].Type == f.Type) { all[existing] = f with { Inherited = inherited }; continue; }
                        all.Add(f with { Key = FieldKey(ancestor) + "." + f.Key, Inherited = inherited });
                        continue;
                    }
                    if (seen.Add(f.Key)) all.Add(f with { Inherited = inherited });
                }
            }
            return new SupertagDto(d.Id, d.Title, chain.Count > 1 || error is not null ? Props.Str(p, "parent") : Props.Str(p, "parent"),
                Props.Str(p, "color"), Props.Str(p, "icon"), d.Workspace, own[d.Title], all,
                Props.LinkId(Props.Str(p, "template")), string.Equals(Props.Str(p, "auto_apply_template"), "true", StringComparison.OrdinalIgnoreCase),
                Props.Str(p, "layout"), Props.Str(p, "description") ?? "", counts.GetValueOrDefault(d.Title.ToLowerInvariant()), d.Path, error, d.Created);
        }).ToList();
        return result.OrderBy(t => t.Name, StringComparer.OrdinalIgnoreCase).ToList();
    }

    public SupertagDto? Get(string nameOrId, string? workspace = null)
    {
        // Resolve IDs in their own scope, even when a local definition shadows a shared name.
        if (Cache.Get(nameOrId) is { Type: NodeTypes.Supertag } saved)
            return List(saved.Workspace).FirstOrDefault(t => t.Id == nameOrId);
        return List(workspace).FirstOrDefault(t => t.Id == nameOrId || t.Name.Equals(NormalizeTag(nameOrId), StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>Changes only a definition's scope. Tagged notes retain their data.</summary>
    public SupertagDto ChangeScope(string id, string scope, Actor actor) => writes.Exclusive(() =>
    {
        if (scope.Length > 0 && (writes.Vault.IsLinked(scope) || !writes.Vault.WorkspaceNames().Contains(scope)))
            throw new QuantosException("Choose an existing workspace or shared scope.");
        var synthetic = id == TaskDefinitionId || id.StartsWith(ImplicitPrefix);
        var current = synthetic ? null : Get(id) ?? throw new QuantosException("Supertag not found.", 404);
        var name = id == TaskDefinitionId ? "task" : synthetic ? NormalizeTag(id[ImplicitPrefix.Length..]) : current!.Name;
        var raw = Cache.List(type: NodeTypes.Supertag, includeArchived: true).ToList();
        if (raw.Any(t => t.Id != id && t.Workspace == scope && t.Title.Equals(name, StringComparison.OrdinalIgnoreCase)))
            throw new QuantosException($"#{name} already has a definition in that scope.", 409);
        if (synthetic)
        {
            var fields = (id == TaskDefinitionId ? TaskFields() : []).Select(f => new Dictionary<string, object?> {
                ["name"] = f.Name, ["key"] = f.Key, ["type"] = f.Type, ["options"] = f.Options,
                ["required"] = f.Required, ["default"] = f.Default, ["description"] = f.Description
            }).ToList();
            return CreateDefinition(new(name, null, id == TaskDefinitionId ? "#78b6ff" : null, id == TaskDefinitionId ? "check-square" : null, scope, fields,
                null, false, id == TaskDefinitionId ? "table" : null, null), actor, preserveUsedName: id.StartsWith(ImplicitPrefix));
        }
        var node = writes.Require(id);
        if (node.Type != NodeTypes.Supertag) throw new QuantosException("This is not a supertag.");
        if (node.ReadOnly || node.Locked || node.Archived || writes.Vault.LinkedFolderOf(node.Path) is not null)
            throw new QuantosException("Unlock or restore this definition before changing its scope; linked definitions stay in their original folder.");
        if (node.Workspace == scope) return current!;
        var after = raw.Select(t => t.Id == id ? t with { Workspace = scope } : t).ToList();
        foreach (var workspace in writes.Vault.WorkspaceNames().Append(""))
        {
            Dictionary<string, NodeSummary> Graph(List<NodeSummary> defs) => defs
                .Where(t => !t.Archived && (t.Workspace.Length == 0 || t.Workspace == workspace))
                .OrderBy(t => t.Workspace.Length).GroupBy(t => t.Title, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.Last(), StringComparer.OrdinalIgnoreCase);
            var beforeGraph = Graph(raw);
            var afterGraph = Graph(after);
            foreach (var graphName in afterGraph.Keys)
                if (Chain(afterGraph, graphName).Error is not null && Chain(beforeGraph, graphName).Error is null)
                    throw new QuantosException($"Changing scope would create an inheritance loop in {(workspace.Length == 0 ? "shared tags" : workspace)}.");
        }
        writes.MoveToWorkspace(id, scope, actor);
        return Get(id)!;
    });

    /// <summary>The tag and every tag that inherits from it (used by queries: #event matches #meeting if meeting extends event).</summary>
    public HashSet<string> WithDescendants(string tag, string? workspace = null)
    {
        // Only saved definitions can name a parent, so this reads just those (as List does, a workspace
        // definition overrides a global one) instead of building the full list, which counts every
        // tag use in the vault.
        var byName = new Dictionary<string, NodeSummary>(StringComparer.OrdinalIgnoreCase);
        foreach (var d in Cache.List(type: NodeTypes.Supertag, includeArchived: false)
                     .Where(d => d.Workspace.Length == 0 || workspace is null || d.Workspace == workspace)
                     .OrderBy(d => d.Workspace.Length))
            byName[d.Title] = d;
        var parents = byName.Values.Select(d => (d.Title, Parent: Props.Str(d.Properties, "parent"))).Where(x => x.Parent is not null).ToList();
        var result = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { NormalizeTag(tag) };
        for (var changed = true; changed;)
        {
            changed = false;
            foreach (var (name, parent) in parents)
                if (result.Contains(parent!) && result.Add(name)) changed = true;
        }
        return result;
    }

    private static bool IsAncestor(Dictionary<string, NodeSummary> byName, string tag, string candidate)
    {
        var (chain, _) = Chain(byName, tag);
        return chain.Contains(candidate, StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>The tag followed by its ancestors. A loop stops the walk and is reported, never followed.</summary>
    private static (List<string> Chain, string? Error) Chain(Dictionary<string, NodeSummary> byName, string tag)
    {
        var chain = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (var cursor = tag; cursor is not null && byName.ContainsKey(cursor);)
        {
            if (!seen.Add(cursor)) return (chain, $"Inheritance loop: {string.Join(" → ", chain)} → {cursor}. The loop is ignored.");
            chain.Add(byName[cursor].Title);
            cursor = Props.Str(byName[cursor].Properties, "parent");
        }
        return (chain, null);
    }

    private static List<FieldDef> OwnFields(NodeSummary d)
    {
        var list = new List<FieldDef>();
        foreach (var f in Props.Maps(d.Properties, "fields"))
        {
            var name = f.GetValueOrDefault("name");
            if (string.IsNullOrWhiteSpace(name)) continue;
            var type = f.GetValueOrDefault("type") is { } t && FieldTypes.All.Contains(t) ? t : "text";
            var options = OptionsOf(d.Properties, list.Count);
            RollupDef? rollup = null;
            if (type == "rollup")
            {
                var agg = f.GetValueOrDefault("rollup_aggregate") is { } a && FieldTypes.RollupAggregates.Contains(a) ? a : "count";
                rollup = new RollupDef(
                    string.IsNullOrWhiteSpace(f.GetValueOrDefault("rollup_relation")) ? "backlinks" : f.GetValueOrDefault("rollup_relation"),
                    string.IsNullOrWhiteSpace(f.GetValueOrDefault("rollup_tag")) ? null : f.GetValueOrDefault("rollup_tag"),
                    string.IsNullOrWhiteSpace(f.GetValueOrDefault("rollup_property")) ? null : f.GetValueOrDefault("rollup_property"),
                    agg);
            }
            list.Add(new FieldDef(name, f.GetValueOrDefault("key") ?? FieldKey(name), type, options,
                string.Equals(f.GetValueOrDefault("required"), "true", StringComparison.OrdinalIgnoreCase),
                f.GetValueOrDefault("default"), f.GetValueOrDefault("description"), null, rollup));
        }
        return list;
    }

    private static List<string>? OptionsOf(IReadOnlyDictionary<string, object?> props, int index)
    {
        if (!props.TryGetValue("fields", out var v)) return null;
        object? item = v switch
        {
            System.Text.Json.JsonElement { ValueKind: System.Text.Json.JsonValueKind.Array } e when e.GetArrayLength() > index => e[index],
            System.Collections.IList l when l.Count > index => l[index],
            _ => null
        };
        var options = item switch
        {
            System.Text.Json.JsonElement { ValueKind: System.Text.Json.JsonValueKind.Object } o when o.TryGetProperty("options", out var opts) => (object?)opts,
            System.Collections.IDictionary d when d.Contains("options") => d["options"],
            _ => null
        };
        return options is null ? null : Props.List(new Dictionary<string, object?> { ["o"] = options }, "o");
    }

    private Dictionary<string, int> TagCounts(string? workspace, Dictionary<string, string>? names = null)
    {
        var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var n in Cache.List(workspace, includeArchived: false))
            foreach (var t in n.Type == NodeTypes.Task ? n.Tags.Append("task").Distinct(StringComparer.OrdinalIgnoreCase) : n.Tags)
            {
                counts[t.ToLowerInvariant()] = counts.GetValueOrDefault(t.ToLowerInvariant()) + 1;
                if (names is not null && NormalizeTag(t).Length > 0) names.TryAdd(t, NormalizeTag(t));
            }
        return counts;
    }

    // ---- changes ------------------------------------------------------------------------------

    public SupertagDto Create(SupertagInput input, Actor actor) => CreateDefinition(input, actor);

    private SupertagDto CreateDefinition(SupertagInput input, Actor actor, bool preserveUsedName = false) => writes.Exclusive(() =>
    {
        var name = NormalizeTag(input.Name ?? "");
        var inUse = preserveUsedName && Cache.List(includeArchived: true).Any(n => n.Tags.Any(t => NormalizeTag(t).Equals(name, StringComparison.OrdinalIgnoreCase)));
        if (name.Length == 0 || (name.Contains(' ') && !inUse)) throw new QuantosException("A supertag name can't be empty or contain spaces.");
        var scope = input.Scope ?? "";
        if (Cache.List(type: NodeTypes.Supertag, includeArchived: true).Any(t => t.Title.Equals(name, StringComparison.OrdinalIgnoreCase) && t.Workspace == scope))
            throw new QuantosException($"#{name} already exists.", 409);
        var props = Properties(input, name, scope);
        var node = writes.Create(new CreateNodeRequest { Title = name, Type = NodeTypes.Supertag, Workspace = scope, Body = input.Description ?? "", Properties = props }, actor);
        return Get(node.Id) ?? throw new QuantosException("The supertag wasn't indexed.");
    });

    /// <summary>Saves the definition behind a tag that has only been used so far, so it can be edited or renamed.</summary>
    private SupertagDto Materialize(string id, Actor actor)
    {
        var name = id[ImplicitPrefix.Length..];
        if (Get(name) is { } saved && !saved.Id.StartsWith(ImplicitPrefix) && saved.Id != TaskDefinitionId) return saved;
        return Create(new SupertagInput(name, null, null, null, "", null, null, null, null, null), actor);
    }

    public SupertagDto Update(string id, SupertagInput input, Actor actor)
    {
        if (id == TaskDefinitionId)
        {
            var existing = Get("task");
            if (existing is not null && existing.Id != TaskDefinitionId) return Update(existing.Id, input, actor);
            return Create(input with { Name = "task", Scope = "" }, actor);
        }
        if (id.StartsWith(ImplicitPrefix)) return Update(Materialize(id, actor).Id, input, actor);
        var current = Get(id) ?? throw new QuantosException("Supertag not found.", 404);
        var props = Properties(input with { Name = current.Name }, current.Name, current.Scope);
        var remove = new List<string>();
        foreach (var key in new[] { "parent", "color", "icon", "template", "layout" })
            if (props.TryGetValue(key, out var v) && v is null) { props.Remove(key); remove.Add(key); }
        writes.UpdateFields(id, null, props, remove, actor, input.Description);
        return Get(id) ?? throw new QuantosException("Supertag not found.", 404);
    }

    private Dictionary<string, object?> Properties(SupertagInput input, string name, string scope)
    {
        var props = new Dictionary<string, object?>();
        if (input.Parent is not null)
        {
            var parent = NormalizeTag(input.Parent);
            if (parent.Length == 0) props["parent"] = null;
            else
            {
                // Block inheritance loops before they're written.
                var all = List(scope.Length == 0 ? null : scope).ToDictionary(t => t.Name, StringComparer.OrdinalIgnoreCase);
                var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                for (var cursor = parent; cursor is not null && visited.Add(cursor); cursor = all.GetValueOrDefault(cursor)?.Parent)
                    if (cursor.Equals(name, StringComparison.OrdinalIgnoreCase)) throw new QuantosException($"#{name} can't inherit from #{parent}: that would make a loop.");
                props["parent"] = parent;
            }
        }
        if (input.Color is not null) props["color"] = input.Color.Length == 0 ? null : input.Color;
        if (input.Icon is not null) props["icon"] = input.Icon.Length == 0 ? null : input.Icon;
        if (input.Layout is not null) props["layout"] = input.Layout.Length == 0 ? null : input.Layout;
        if (input.Template is not null) props["template"] = input.Template.Length == 0 ? null : input.Template;
        if (input.AutoApplyTemplate is not null) props["auto_apply_template"] = input.AutoApplyTemplate.Value;
        if (input.Fields is not null)
        {
            var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var fields = new List<object?>();
            foreach (var f in input.Fields)
            {
                var fieldName = Props.Str(f.GetValueOrDefault("name"))?.Trim();
                if (string.IsNullOrEmpty(fieldName)) continue;
                var type = Props.Str(f.GetValueOrDefault("type")) ?? "text";
                if (!FieldTypes.All.Contains(type)) throw new QuantosException($"Unknown field type '{type}'.");
                var fieldKey = Props.Str(f.GetValueOrDefault("key")) is { Length: > 0 } storedKey ? storedKey : FieldKey(fieldName);
                if (!keys.Add(fieldKey)) throw new QuantosException($"Two fields use the property key '{fieldKey}'.");
                var map = new Dictionary<string, object?> { ["name"] = fieldName, ["type"] = type };
                if (Props.Str(f.GetValueOrDefault("key")) is { Length: > 0 } key) map["key"] = key;
                if (f.GetValueOrDefault("options") is { } opts) map["options"] = Props.List(new Dictionary<string, object?> { ["o"] = opts }, "o");
                if (Props.Str(f.GetValueOrDefault("required")) is "true" or "True") map["required"] = true;
                if (Props.Str(f.GetValueOrDefault("description")) is { } desc) map["description"] = desc;
                if (Props.Str(f.GetValueOrDefault("default")) is { } def) map["default"] = def;
                if (type == "rollup")
                {
                    var rel = Props.Str(f.GetValueOrDefault("rollup_relation"))?.Trim();
                    map["rollup_relation"] = string.IsNullOrEmpty(rel) ? "backlinks" : rel;
                    if (Props.Str(f.GetValueOrDefault("rollup_tag"))?.Trim() is { Length: > 0 } rtag) map["rollup_tag"] = NormalizeTag(rtag);
                    if (Props.Str(f.GetValueOrDefault("rollup_property"))?.Trim() is { Length: > 0 } rprop) map["rollup_property"] = rprop;
                    var agg = Props.Str(f.GetValueOrDefault("rollup_aggregate"))?.Trim().ToLowerInvariant() ?? "count";
                    if (!FieldTypes.RollupAggregates.Contains(agg)) throw new QuantosException($"Unknown rollup aggregate '{agg}'.");
                    map["rollup_aggregate"] = agg;
                }
                fields.Add(map);
            }
            props["fields"] = fields;
        }
        return props;
    }

    /// <summary>
    /// Renames a tag everywhere it's really used: tags lists, #hashtags in bodies (not in code),
    /// and child definitions. History snapshots are left as they were. One journaled operation.
    /// </summary>
    public SupertagDto Rename(string id, string newName, Actor actor)
    {
        if (id.StartsWith(ImplicitPrefix)) id = Materialize(id, actor).Id;
        var tag = Get(id) ?? throw new QuantosException("Supertag not found.", 404);
        if (tag.Name.Equals("task", StringComparison.OrdinalIgnoreCase)) throw new QuantosException("#task is the built-in task type. Edit its properties instead of renaming it.");
        newName = NormalizeTag(newName);
        if (newName.Length == 0 || newName.Contains(' ')) throw new QuantosException("A supertag name can't be empty or contain spaces.");
        if (newName.Equals(tag.Name, StringComparison.Ordinal)) return tag;
        if (Get(newName) is { } clash && clash.Id != id) throw new QuantosException($"#{newName} already exists.", 409);
        writes.Permissions.Demand(actor, Permission.CreateEdit, $"Rename #{tag.Name} to #{newName}");

        return writes.Exclusive(() =>
        {
            var op = new JournalOperation { Description = $"Rename #{tag.Name} to #{newName}" };
            var touched = new List<string>();
            foreach (var n in Cache.List(includeArchived: true))
            {
                var usesTag = n.Tags.Any(t => t.Equals(tag.Name, StringComparison.OrdinalIgnoreCase));
                var isChild = n.Type == NodeTypes.Supertag && string.Equals(Props.Str(n.Properties, "parent"), tag.Name, StringComparison.OrdinalIgnoreCase);
                var node = writes.Get(n.Id);
                if (node is null || node.ReadOnly) continue;
                var doc = FrontmatterDocument.Parse(node.Content);
                var changed = false;
                if (usesTag)
                {
                    doc.Set(NodeKeys.Tags, doc.GetStringList(NodeKeys.Tags).Select(t => t.TrimStart('#').Equals(tag.Name, StringComparison.OrdinalIgnoreCase) ? newName : t).ToList());
                    changed = true;
                }
                if (isChild) { doc.Set("parent", newName); changed = true; }
                if (n.Id == id) { doc.Set(NodeKeys.Title, newName); changed = true; }
                var body = ReplaceHashtag(doc.Body, tag.Name, newName);
                if (body != doc.Body) { doc.SetBody(body); changed = true; }
                if (!changed) continue;
                doc.Set(NodeKeys.Modified, writes.Clock.Stamp());
                op.Steps.Add(JournalStep.Write(node.Path, node.Content, doc.ToString()));
                touched.Add(node.Path);
            }
            if (op.Steps.Count > 0) writes.Journal.Execute(op);
            foreach (var path in touched)
            {
                var updated = writes.Index(writes.Vault.Absolute(path));
                writes.Changes.Publish(new ChangeEvent(ChangeKind.Updated, updated.Id, path, Hash: updated.Hash, Origin: actor.ToString()));
            }
            return Get(id) ?? throw new QuantosException("Supertag not found.", 404);
        });
    }

    private static string ReplaceHashtag(string body, string from, string to)
    {
        var code = new CodeMap(body);
        return Regex.Replace(body, @"(?<![\w&/#])#" + Regex.Escape(from) + @"(?![\w\-/])", m => code.Contains(m.Index) ? m.Value : "#" + to, RegexOptions.IgnoreCase);
    }

    /// <summary>
    /// Explicit data migration after a schema change (the user chose it): converts a field's values
    /// on every node with the tag, or moves them to a new key. Values that don't convert are kept as they were.
    /// </summary>
    public (int Changed, int Skipped) Migrate(string id, string fieldKey, string? toType, string? toKey, Actor actor)
    {
        var tag = Get(id) ?? throw new QuantosException("Supertag not found.", 404);
        var tags = WithDescendants(tag.Name);
        int changed = 0, skipped = 0;
        foreach (var n in Cache.Find(new NodeFilter { IncludeArchived = true, TagSets = [tags] }).Where(n => n.Tags.Any(tags.Contains) || (n.Type == NodeTypes.Task && tags.Contains("task"))))
        {
            if (!n.Properties.TryGetValue(fieldKey, out var raw) || raw is null) continue;
            var value = Props.Str(raw);
            object? converted = value;
            if (toType is not null)
            {
                converted = toType switch
                {
                    "number" => double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var d) ? d : null,
                    "date" => DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt) ? dt.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : null,
                    "checkbox" => value?.ToLowerInvariant() switch { "true" or "yes" or "1" or "x" => true, "false" or "no" or "0" or "" => false, _ => null },
                    "multiselect" or "nodes" => Props.List(n.Properties, fieldKey),
                    _ => value
                };
                if (converted is null) { skipped++; continue; }
            }
            var set = new Dictionary<string, object?> { [toKey ?? fieldKey] = converted };
            var remove = toKey is not null && toKey != fieldKey ? new[] { fieldKey } : [];
            var r = writes.UpdateFields(n.Id, null, set, remove, actor);
            if (r.Status == SaveStatus.Saved) changed++; else if (r.Status != SaveStatus.Unchanged) skipped++;
        }
        return (changed, skipped);
    }

    /// <summary>
    /// Computes read-only rollup values for all <c>rollup</c> fields defined on a note's supertags.
    /// Relations can be <c>backlinks</c> (notes linking to this note) or a <c>node</c>/<c>nodes</c> property key.
    /// </summary>
    public Dictionary<string, RollupValue> ComputeRollups(string nodeId)
    {
        var summary = Cache.Get(nodeId);
        if (summary is null) return [];
        var tags = summary.Type == NodeTypes.Task
            ? summary.Tags.Append("task").Distinct(StringComparer.OrdinalIgnoreCase).ToList()
            : summary.Tags.ToList();
        if (tags.Count == 0) return [];

        var defs = List(summary.Workspace);
        var rollupFields = new List<FieldDef>();
        var seenKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var tagName in tags)
        {
            var def = defs.FirstOrDefault(t => t.Name.Equals(tagName, StringComparison.OrdinalIgnoreCase));
            if (def is null) continue;
            foreach (var f in def.AllFields)
                if (f.Type == "rollup" && f.Rollup is not null && seenKeys.Add(f.Key))
                    rollupFields.Add(f);
        }
        if (rollupFields.Count == 0) return [];

        IReadOnlyList<NodeSummary>? backlinkNodes = null;
        var results = new Dictionary<string, RollupValue>(StringComparer.OrdinalIgnoreCase);

        foreach (var field in rollupFields)
        {
            var r = field.Rollup!;
            var relation = string.IsNullOrWhiteSpace(r.Relation) ? "backlinks" : r.Relation!.Trim();
            List<NodeSummary> related;
            if (relation.Equals("backlinks", StringComparison.OrdinalIgnoreCase))
            {
                backlinkNodes ??= Cache.Backlinks(nodeId)
                    .Select(b => Cache.Get(b.SourceId))
                    .Where(n => n is not null && !n.Archived)
                    .Cast<NodeSummary>()
                    .DistinctBy(n => n.Id)
                    .ToList();
                related = [.. backlinkNodes];
            }
            else
            {
                related = [];
                foreach (var raw in Props.List(summary.Properties, relation))
                {
                    var targetId = Props.LinkId(raw) ?? (Ulid.IsValid(raw) ? raw : null);
                    if (targetId is null) continue;
                    var target = Cache.Get(targetId);
                    if (target is not null && !target.Archived) related.Add(target);
                }
            }

            if (!string.IsNullOrWhiteSpace(r.Tag))
            {
                var allowed = WithDescendants(r.Tag!, summary.Workspace);
                related = related.Where(n => n.Tags.Any(allowed.Contains) || (n.Type == NodeTypes.Task && allowed.Contains("task"))).ToList();
            }

            results[field.Key] = EvaluateRollup(related, r);
        }

        return results;
    }

    private static RollupValue EvaluateRollup(List<NodeSummary> related, RollupDef r)
    {
        var count = related.Count;
        switch (r.Aggregate)
        {
            case "completed_percent":
            {
                if (count == 0) return new RollupValue(0, "0% (0/0)", 0);
                var done = related.Count(n =>
                    string.Equals(Props.Str(n.Properties, r.Property ?? "status"), "done", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(Props.Str(n.Properties, r.Property ?? "status"), "true", StringComparison.OrdinalIgnoreCase));
                var pct = (int)Math.Round(done * 100.0 / count);
                return new RollupValue(pct, $"{pct}% ({done}/{count})", count);
            }
            case "sum":
            case "avg":
            case "min":
            case "max":
            {
                var prop = r.Property ?? "";
                var nums = new List<double>();
                foreach (var n in related)
                {
                    if (n.Properties.TryGetValue(prop, out var raw) && double.TryParse(Props.Str(raw), NumberStyles.Float, CultureInfo.InvariantCulture, out var d))
                        nums.Add(d);
                }
                if (nums.Count == 0) return new RollupValue(null, "—", count);
                var val = r.Aggregate switch
                {
                    "sum" => nums.Sum(),
                    "avg" => nums.Average(),
                    "min" => nums.Min(),
                    _ => nums.Max()
                };
                var display = Math.Abs(val - Math.Round(val)) < 1e-9
                    ? Math.Round(val).ToString(CultureInfo.InvariantCulture)
                    : val.ToString("0.##", CultureInfo.InvariantCulture);
                return new RollupValue(val, display, nums.Count);
            }
            default:
                return new RollupValue(count, count.ToString(CultureInfo.InvariantCulture), count);
        }
    }
}
