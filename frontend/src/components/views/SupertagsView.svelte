<script lang="ts">
  import { onMount, untrack } from 'svelte';
  import { api } from '../../lib/api';
  import { app } from '../../lib/state.svelte';
  import { layout, type Tab } from '../../lib/layout.svelte';
  import { supertags, type Supertag, type FieldType } from '../../lib/supertags.svelte';
  import { templatesStore } from '../../lib/templates.svelte';
  import QueryView from './QueryView.svelte';
  import FormDialog from '../FormDialog.svelte';
  import Icon from '../Icon.svelte';
  import { vaultSettings } from '../../lib/vaultSettings.svelte';
  import { newTagScope } from '../../lib/tagScope';

  let { tab }: { tab: Tab } = $props();

  let selectedName = $state(untrack(() => tab.arg) ?? '');
  const selected = $derived(supertags.byName(selectedName));
  interface DraftField {
    name: string;
    key?: string;
    type: FieldType;
    options: string;
    required: boolean;
    description: string;
    rollupRelation: string;
    rollupTag: string;
    rollupProperty: string;
    rollupAggregate: 'count' | 'completed_percent' | 'sum' | 'avg' | 'min' | 'max';
  }
  let draft = $state<{ parent: string; color: string; icon: string; layout: string; template: string; autoApply: boolean; description: string; fields: DraftField[] } | null>(null);
  let reuseChoice = $state('');
  let newName = $state('');
  let newScope = $state('@default');
  let scope = $state('');
  let scopeFor = '';
  let scopeBusy = $state(false);
  let scopeReady = $state(false);
  let renameTo = $state('');
  let formOpen = $state(false);
  let migrate = $state<{ field: string; toType: string; toKey: string } | null>(null);

  const types: FieldType[] = ['text', 'number', 'date', 'datetime', 'checkbox', 'select', 'multiselect', 'node', 'nodes', 'person', 'url', 'email', 'status', 'rollup'];
  const aggregates = [
    { value: 'count', label: 'Count' },
    { value: 'completed_percent', label: '% Done' },
    { value: 'sum', label: 'Sum' },
    { value: 'avg', label: 'Average' },
    { value: 'min', label: 'Min' },
    { value: 'max', label: 'Max' }
  ] as const;

  const reusableFields = $derived.by(() => {
    const ownKeys = new Set((draft?.fields ?? []).map((f) => (f.key ?? f.name).toLowerCase()));
    const out: { id: string; tagName: string; field: import('../../lib/supertags.svelte').FieldDef }[] = [];
    for (const tag of supertags.list) {
      if (selected && tag.name.toLowerCase() === selected.name.toLowerCase()) continue;
      for (const f of tag.fields) {
        if (ownKeys.has(f.key.toLowerCase()) || ownKeys.has(f.name.toLowerCase())) continue;
        out.push({ id: `${tag.name}:${f.key}`, tagName: tag.name, field: f });
      }
    }
    return out;
  });

  function reuseField() {
    if (!draft || !reuseChoice) return;
    const hit = reusableFields.find((r) => r.id === reuseChoice);
    if (!hit) return;
    const f = hit.field;
    draft.fields.push({
      name: f.name,
      key: f.key,
      type: f.type,
      options: (f.options ?? []).join(', '),
      required: !!f.required,
      description: f.description ?? '',
      rollupRelation: f.rollup?.relation ?? 'backlinks',
      rollupTag: f.rollup?.tag ?? '',
      rollupProperty: f.rollup?.property ?? '',
      rollupAggregate: f.rollup?.aggregate ?? 'count'
    });
    reuseChoice = '';
  }

  onMount(() => { supertags.load(); templatesStore.load(); vaultSettings.load().then(() => { scopeReady = true; }); });

  // The list reloads whenever any note changes, so a fresh copy of the selected tag arrives often.
  // Unsaved edits to it are kept; the draft is rebuilt only for another tag or when nothing is edited.
  let draftFor = '';
  let baseline = $state('');
  const draftDirty = $derived(draft !== null && JSON.stringify(draft) !== baseline);
  $effect(() => {
    if (selected && scopeReady && scopeFor !== `${app.workspace}:${selected.id}:${selected.scope}`) {
      scope = selected.id === 'builtin-task' || selected.id.startsWith('implicit:')
        ? newTagScope(vaultSettings.data.defaultTagScope, app.workspace, app.workspaces) : selected.scope;
      scopeFor = `${app.workspace}:${selected.id}:${selected.scope}`;
    }
  });

  async function saveScope() {
    if (!selected || scopeBusy || draftDirty) return;
    scopeBusy = true;
    try {
      await api.put(`supertags/${encodeURIComponent(selected.id)}/scope`, { scope });
      await supertags.load();
      app.toast('Tag scope saved. Existing notes and values were kept.', 'ok');
    } catch (e) { app.error(e); }
    finally { scopeBusy = false; }
  }
  $effect(() => {
    const t = selected;
    untrack(() => {
      if (!t) { draft = null; draftFor = ''; return; }
      const fresh = {
        parent: t.parent ?? '', color: t.color ?? '', icon: t.icon ?? '', layout: t.layout ?? '', template: t.template ?? '', autoApply: !!t.autoApplyTemplate,
        description: t.description ?? '',
        fields: t.fields.map((f) => ({
          name: f.name, key: f.key, type: f.type, options: (f.options ?? []).join(', '), required: !!f.required, description: f.description ?? '',
          rollupRelation: f.rollup?.relation ?? 'backlinks',
          rollupTag: f.rollup?.tag ?? '',
          rollupProperty: f.rollup?.property ?? '',
          rollupAggregate: f.rollup?.aggregate ?? 'count'
        }))
      };
      const edited = draft !== null && draftFor === t.id && JSON.stringify(draft) !== baseline;
      if (edited) return;
      draft = fresh;
      baseline = JSON.stringify(fresh);
      if (draftFor !== t.id) renameTo = t.name;
      draftFor = t.id;
    });
  });

  function select(name: string) {
    selectedName = name;
    tab.arg = name;
    tab.title = name ? '#' + name : 'Supertags';
    layout.persist();
  }

  async function create() {
    const name = newName.trim().replace(/^#/, '');
    if (!name) return;
    try {
      await vaultSettings.load();
      await api.post('supertags', { name, scope: newScope === '@default' ? newTagScope(vaultSettings.data.defaultTagScope, app.workspace, app.workspaces) : newScope, fields: [] });
      await supertags.load();
      newName = '';
      select(name);
    } catch (e) { app.error(e); }
  }

  async function saveDraft() {
    if (!selected || !draft || scopeBusy || !scopeReady) return;
    const definition = selected;
    const edit = draft;
    const workspace = app.workspace;
    scopeBusy = true;
    try {
      const id = definition.id === 'builtin-task' || definition.id.startsWith('implicit:')
        ? (await api.put<Supertag>(`supertags/${encodeURIComponent(definition.id)}/scope`, { scope })).id : definition.id;
      await api.put(`supertags/${id}`, {
        parent: edit.parent, color: edit.color, icon: edit.icon, layout: edit.layout, template: edit.template, autoApplyTemplate: edit.autoApply,
        description: edit.description,
        fields: edit.fields.filter((f) => f.name.trim()).map((f) => ({
          name: f.name.trim(), key: f.key, type: f.type, required: f.type === 'rollup' ? false : f.required, description: f.description || undefined,
          options: f.type === 'select' || f.type === 'multiselect' || f.type === 'status' ? f.options.split(',').map((s) => s.trim()).filter(Boolean) : undefined,
          rollup_relation: f.type === 'rollup' ? (f.rollupRelation.trim() || 'backlinks') : undefined,
          rollup_tag: f.type === 'rollup' ? (f.rollupTag.trim() || undefined) : undefined,
          rollup_property: f.type === 'rollup' ? (f.rollupProperty.trim() || undefined) : undefined,
          rollup_aggregate: f.type === 'rollup' ? f.rollupAggregate : undefined
        }))
      });
      if (draft === edit) baseline = JSON.stringify(edit); // saved: next server copy replaces this draft
      await supertags.load(workspace);
      app.toast('Supertag saved. Existing values were kept as they are.', 'ok');
    } catch (e) { app.error(e); }
    finally { scopeBusy = false; }
  }

  async function rename() {
    if (!selected || !renameTo.trim() || renameTo.trim() === selected.name) return;
    const ok = await app.confirm(`Rename #${selected.name}?`, `Every note tagged #${selected.name} and every #${selected.name} in note text will change to #${renameTo.trim()}. Code blocks and history are left as they were.`, 'Rename');
    if (!ok) return;
    try {
      await api.post(`supertags/${selected.id}/rename`, { title: renameTo.trim() });
      await supertags.load();
      select(renameTo.trim().replace(/^#/, ''));
    } catch (e) { app.error(e); }
  }

  async function runMigration() {
    if (!selected || !migrate) return;
    try {
      const r = await api.post<{ changed: number; skipped: number }>(`supertags/${selected.id}/migrate`, { field: migrate.field, toType: migrate.toType || null, toKey: migrate.toKey || null });
      app.toast(`Converted ${r.changed} value(s). ${r.skipped ? `${r.skipped} couldn't be converted and were kept as they were.` : ''}`, 'ok');
      migrate = null;
    } catch (e) { app.error(e); }
  }
</script>

<div class="tags">
  <div class="scroll list" role="navigation" aria-label="Supertags">
    <form class="new" onsubmit={(e) => { e.preventDefault(); create(); }}>
      <input class="input" aria-label="New supertag name" bind:value={newName} placeholder="New supertag" />
      <select class="input" aria-label="New tag scope" bind:value={newScope} title="Scope"><option value="@default">Use default ({vaultSettings.data.defaultTagScope === 'shared' ? 'shared' : 'workspace-specific'})</option><option value="">Shared across workspaces</option>{#each app.workspaces as w (w)}<option value={w}>{w} only</option>{/each}</select>
      <button class="btn primary" type="submit">Add</button>
    </form>
    {#each supertags.tree as entry (entry.tag.id)}
      <button class="item" class:on={entry.tag.name === selectedName} style="padding-left:{10 + entry.depth * 16}px" onclick={() => select(entry.tag.name)}>
        <span class="swatch" style="background:{entry.tag.color ?? 'var(--accent)'}"></span> #{entry.tag.name}
        {#if entry.tag.scope}<span class="faint scope">{entry.tag.scope}</span>{/if}
        <span class="faint count">{entry.count}</span>
      </button>
    {:else}
      <p class="faint pad">No supertags yet. A supertag gives notes a type with fields, like #meeting with Date and Attendees.</p>
    {/each}
  </div>

  <section class="scroll detail">
    {#if selected && draft}
      <header>
        <h1><span class="swatch" style="background:{selected.color ?? 'var(--accent)'}" aria-hidden="true"></span>#{selected.name}</h1>
        <div class="tools">
          <button class="btn primary" onclick={() => (formOpen = true)}><Icon name="plus" size={14} /> New #{selected.name}</button>
          <button class="btn" onclick={saveDraft} disabled={scopeBusy || !scopeReady}>Save changes</button>
        </div>
      </header>
      {#if selected.error}<p class="warn"><Icon name="alert" size={14} /> {selected.error}</p>{/if}

      <div class="grid">
        <label class="wide">Scope
          <span class="inline"><select class="input" aria-label="Tag scope" bind:value={scope} disabled={scopeBusy}>
            <option value="">Shared across workspaces</option>
            {#each app.workspaces as w (w)}<option value={w}>{w} only</option>{/each}
          </select><button class="btn" onclick={saveScope} disabled={scopeBusy || !scopeReady || draftDirty || (scope === selected.scope && selected.id !== 'builtin-task' && !selected.id.startsWith('implicit:'))}>Save scope</button></span>
          <span class="faint">{draftDirty ? 'Save your field changes before changing scope.' : 'Changes where this definition is available. Existing note tags and values stay intact.'}</span>
        </label>
        <label>Inherits from
          <select class="input" bind:value={draft.parent}><option value="">Nothing</option>
            {#each supertags.list.filter((t) => t.name !== selected.name) as t (t.id)}<option value={t.name}>#{t.name}</option>{/each}</select></label>
        <label>Colour <input class="input color" type="color" bind:value={draft.color} /></label>
        <label>Layout
          <select class="input" bind:value={draft.layout}><option value="">Default</option><option value="table">Table</option><option value="kanban">Board</option><option value="gallery">Gallery</option><option value="list">List</option></select></label>
        <label>Template
          <select class="input" bind:value={draft.template}><option value="">None</option>{#each templatesStore.list as t (t.id)}<option value={t.id}>{t.title}</option>{/each}</select></label>
        <label class="check"><input type="checkbox" bind:checked={draft.autoApply} disabled={!draft.template} /> Apply the template when this tag is added</label>
        <label class="wide">Description <input class="input" bind:value={draft.description} /></label>
        {#if selected.name.toLowerCase() !== 'task'}<label class="wide">Rename
          <span class="inline"><input class="input" bind:value={renameTo} /><button class="btn" onclick={rename} disabled={renameTo.trim() === selected.name}>Rename everywhere</button></span></label>{/if}
      </div>

      <h2 class="label">Fields</h2>
      {#each selected.allFields.filter((f) => f.inherited) as f (f.key)}
        <div class="field inherited"><span>{f.name}</span><span class="faint">{f.type}</span><span class="faint">from #{f.inherited}</span><code class="faint">{f.key}</code></div>
      {/each}
      {#each draft.fields as f, i (i)}
        <div class="field">
          <input class="input name" bind:value={f.name} placeholder="Field name" aria-label="Field name" title={selected.fields[i] ? `Stored as “${selected.allFields.find((x) => x.name === selected.fields[i].name)?.key}” in each note` : ''} />
          <select class="input type" aria-label="Field type" bind:value={f.type}>{#each types as t (t)}<option value={t}>{t}</option>{/each}</select>
          {#if f.type === 'select' || f.type === 'multiselect' || f.type === 'status'}
            <input class="input opts" bind:value={f.options} placeholder="Options, comma separated" aria-label="Options for {f.name || 'this field'}" />
          {:else if f.type === 'rollup'}
            <select class="input rollup-agg" aria-label="Rollup aggregate" bind:value={f.rollupAggregate}>
              {#each aggregates as agg (agg.value)}<option value={agg.value}>{agg.label}</option>{/each}
            </select>
            <input class="input rollup-part" bind:value={f.rollupRelation} placeholder="backlinks or field key" aria-label="Rollup relation" title="Relation: 'backlinks' or a node/nodes field key" />
            <input class="input rollup-part" bind:value={f.rollupTag} placeholder="tag filter (e.g. task)" aria-label="Rollup tag filter" />
            {#if f.rollupAggregate !== 'count'}
              <input class="input rollup-part" bind:value={f.rollupProperty} placeholder={f.rollupAggregate === 'completed_percent' ? 'status' : 'property key'} aria-label="Rollup target property" />
            {/if}
          {:else}<span class="opts"></span>{/if}
          {#if f.type !== 'rollup'}<label class="check"><input type="checkbox" bind:checked={f.required} /> required</label>{/if}
          {#if selected.fields[i]}
            <button class="btn ghost" title="Convert existing values" onclick={() => (migrate = { field: selected.allFields.find((x) => x.name === selected.fields[i].name)?.key ?? '', toType: f.type, toKey: '' })}>Migrate…</button>
          {/if}
          <button class="icon-btn" aria-label="Remove field" onclick={() => (draft!.fields = draft!.fields.filter((_, j) => j !== i))}><Icon name="x" size={13} /></button>
        </div>
      {/each}
      <div class="field-actions">
        <button class="btn ghost" onclick={() => draft!.fields.push({ name: '', type: 'text', options: '', required: false, description: '', rollupRelation: 'backlinks', rollupTag: '', rollupProperty: '', rollupAggregate: 'count' })}><Icon name="plus" size={13} /> Add field</button>
        {#if reusableFields.length}
          <select class="input reuse-select" aria-label="Reuse a field from another supertag" bind:value={reuseChoice} onchange={reuseField}>
            <option value="">Reuse field from another supertag…</option>
            {#each reusableFields as r (r.id)}
              <option value={r.id}>{r.field.name} ({r.field.type}) — from #{r.tagName}</option>
            {/each}
          </select>
        {/if}
      </div>
      <p class="faint small">Changing a field's type never rewrites your notes. Use Migrate to convert existing values when you're ready; values that don't convert are kept.</p>

      {#if migrate}
        <div class="migrate">
          <strong>Migrate “{migrate.field}”</strong>
          <label>Convert to <select class="input" bind:value={migrate.toType}><option value="">Keep type</option>{#each types as t (t)}<option value={t}>{t}</option>{/each}</select></label>
          <label>Move to key <input class="input" bind:value={migrate.toKey} placeholder="(same key)" /></label>
          <button class="btn primary" onclick={runMigration}>Migrate values</button>
          <button class="btn" onclick={() => (migrate = null)}>Cancel</button>
        </div>
      {/if}

      <h2 class="label">Tagged notes</h2>
      {#key selected.name}
        <QueryView tab={{ ...tab, arg: 'new' }} presetTags={[selected.name]} presetLayout={(selected.layout || null) as never} embedded />
      {/key}
      {#if formOpen}<FormDialog tag={selected} onclose={() => (formOpen = false)} />{/if}
    {:else}
      <div class="empty-state"><h3>Choose a supertag</h3><p>Supertags turn notes into typed records with fields, templates and their own views.</p></div>
    {/if}
  </section>
</div>

<style>
  .tags { flex: 1; display: grid; grid-template-columns: 270px 1fr; min-height: 0; }
  .list { border-right: 1px solid var(--line); padding: 12px 8px; }
  .new { display: grid; grid-template-columns: 1fr auto; gap: 4px; margin-bottom: 10px; }
  .new .input { height: 30px; }
  .new select { grid-column: 1; }
  .item { display: flex; align-items: center; gap: 8px; width: 100%; text-align: left; border: 0; background: none; color: var(--text-soft); padding: 6px 10px; border-radius: var(--radius-md); }
  .item:hover { background: var(--bg-hover); }
  .item.on { background: var(--bg-active); color: var(--text); }
  .swatch { width: 9px; height: 9px; border-radius: var(--radius-sm); flex: none; }
  .count { margin-left: auto; font: var(--fs-xs) var(--font-mono); }
  .scope { font: var(--fs-xs) var(--font-mono); }
  .pad { padding: 8px; font-size: var(--fs-base); }
  .detail { padding: 20px 24px 60px; }
  header { display: flex; align-items: center; justify-content: space-between; gap: 12px; flex-wrap: wrap; }
  h1 { font: 700 28px/1.2 var(--font-display); display: flex; align-items: center; gap: 10px; }
  .swatch { width: 14px; height: 14px; border-radius: var(--radius-sm); flex: none; }
  .tools { display: flex; gap: 6px; }
  .warn { color: var(--warn); display: flex; gap: 6px; align-items: center; }
  .grid { display: grid; grid-template-columns: repeat(auto-fill, minmax(220px, 1fr)); gap: 10px 12px; margin: 16px 0; }
  .grid label { display: grid; gap: 4px; font-size: var(--fs-sm); color: var(--text-muted); }
  .grid .wide { grid-column: 1 / -1; }
  .grid .input { height: 30px; }
  .grid .color { width: 56px; padding: 2px; }
  .inline { display: flex; gap: 6px; }
  .check { display: flex !important; grid-auto-flow: column; gap: 6px; align-items: center; color: var(--text-soft); font-size: var(--fs-base); }
  h2 { margin: 24px 0 8px; }
  .field { display: flex; flex-wrap: wrap; gap: 6px; align-items: center; margin-bottom: 6px; }
  .field .input { height: 30px; min-width: 0; }
  .field .name { width: 190px; flex: none; }
  .field .type { width: 125px; flex: none; }
  /* The options box wraps to its own line rather than shrinking to nothing in a narrow pane. */
  .field input.opts { flex: 1 1 220px; min-width: 0; }
  .field span.opts { flex: 1 1 0; }
  .field .rollup-agg { width: 110px; flex: none; }
  .field .rollup-part { width: 140px; flex: 1 1 120px; }
  .field-actions { display: flex; flex-wrap: wrap; gap: 8px; align-items: center; margin-top: 4px; }
  .reuse-select { height: 30px; width: auto; max-width: 320px; }
  .field .check { white-space: nowrap; }
  .field .btn { flex: none; }
  .field.inherited { color: var(--text-soft); font-size: var(--fs-base); gap: 12px; padding: 4px 2px; }
  .small { font-size: var(--fs-sm); }
  .migrate { display: flex; gap: 10px; align-items: end; flex-wrap: wrap; padding: 12px; border: 1px solid var(--line-strong); border-radius: var(--radius); background: var(--bg-raised); margin: 10px 0; }
  .migrate label { display: grid; gap: 4px; font-size: var(--fs-sm); color: var(--text-muted); }
  .migrate .input { height: 30px; width: auto; }
  @container pane (max-width: 760px) {
    .tags { grid-template-columns: 1fr; grid-template-rows: auto 1fr; }
    .list { border-right: 0; border-bottom: 1px solid var(--line); max-height: 220px; }
  }
</style>
