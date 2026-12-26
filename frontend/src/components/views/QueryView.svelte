<script lang="ts">
  import { ago } from '../../lib/today.svelte';
  import { onMount, tick } from 'svelte';
  import { api } from '../../lib/api';
  import { app } from '../../lib/state.svelte';
  import { onChange, isContentChange, onResync } from '../../lib/events';
  import { layout, type Tab } from '../../lib/layout.svelte';
  import { views, type SavedView, type ViewLayout, type Filter } from '../../lib/views.svelte';
  import { supertags } from '../../lib/supertags.svelte';
  import { cellValue, display, parsePasted, propertyKey, runQuery, typedValue, type QueryRow } from '../../lib/query';
  import { exportRowsAsCsv } from '../../lib/csvexport';
  import { editTab } from '../../lib/editResults';
  import { openNode, whereFrom } from '../../lib/links.svelte';
  import DataTable from '../DataTable.svelte';
  import Icon from '../Icon.svelte';

  let { tab, presetTags = null, presetLayout = null, embedded = false }: { tab: Tab; presetTags?: string[] | null; presetLayout?: ViewLayout | null; embedded?: boolean } = $props();

  const blank = (): SavedView => ({
    id: crypto.randomUUID(), name: 'New view', query: { types: [], tags: presetTags ?? [], workspaces: 'active', filters: [] },
    layout: presetLayout ?? 'table', sort: [{ field: 'modified', dir: 'desc' }], group: [], columns: []
  });

  let view = $state<SavedView>(blank());
  let rows = $state<QueryRow[]>([]);
  let total = $state(0);
  let columns = $state<string[]>([]);
  let error = $state<string | null>(null);
  let editingSpec = $state(false);
  let pasteOpen = $state(false);
  let pasteText = $state('');
  let saved = $state(false);
  let timer: ReturnType<typeof setTimeout>;

  onMount(() => {
    if (tab.arg?.startsWith('folder:')) {
      // A real folder shown as a view: every note in it and below it.
      const path = tab.arg.slice(7);
      view = { ...blank(), name: path.split('/').pop() ?? 'Folder', query: { workspaces: 'all', folder: path, filters: [] }, layout: 'list', sort: [{ field: 'title', dir: 'asc' }] };
      saved = true;
    } else if (tab.arg && tab.arg !== 'new') {
      const existing = views.get(tab.arg);
      if (existing) { view = structuredClone($state.snapshot(existing)) as SavedView; saved = true; }
    }
    if (!saved && !embedded) editingSpec = true;
    run();
    const off = onChange((e) => { if (isContentChange(e)) { clearTimeout(timer); timer = setTimeout(run, 400); } });
    const off2 = onResync(() => run());
    return () => { off(); off2(); };
  });

  async function run() {
    try {
      const result = await runQuery({ ...view.query, sort: view.sort, columns: view.columns?.length ? view.columns : undefined, limit: 1000 });
      rows = result.rows; total = result.total; columns = result.columns; error = result.error;
    } catch (e) { error = (e as Error).message; }
  }

  function changed() { clearTimeout(timer); timer = setTimeout(run, 250); }

  async function save() {
    view.name = view.name.trim() || 'Untitled view';
    await views.save($state.snapshot(view) as SavedView);
    saved = true;
    tab.arg = view.id;
    tab.title = view.name;
    layout.persist();
    app.toast('View saved.', 'ok');
  }

  async function remove() {
    if (!(await app.confirm('Delete this view?', 'The notes it shows are not affected.', 'Delete view', 'danger'))) return;
    await views.remove(view.id);
    layout.close(layout.activePane, tab.key);
  }

  // Multi-level grouping: "status › priority".
  const grouped = $derived.by((): [string, QueryRow[]][] | null => {
    const keys = (view.group ?? []).filter(Boolean);
    if (!keys.length) return null;
    const map = new Map<string, QueryRow[]>();
    for (const r of rows) {
      const k = keys.map((g) => display(cellValue(r, g)) || '—').join(' › ');
      map.set(k, [...(map.get(k) ?? []), r]);
    }
    return [...map].sort(([a], [b]) => a.localeCompare(b));
  });

  const kanbanField = $derived(view.kanbanField || view.group?.[0] || 'status');
  const kanbanColumns = $derived.by(() => {
    const values = new Map<string, QueryRow[]>();
    // Predefined columns come only from this view's own supertags, or task statuses for task views.
    const tags = (view.query.tags ?? []).map((t) => t.toLowerCase());
    const def = supertags.list.filter((t) => tags.includes(t.name.toLowerCase())).flatMap((t) => t.allFields).find((f) => f.key === kanbanField);
    const preset = def?.options ?? (kanbanField === 'status' && view.query.types?.length === 1 && view.query.types[0] === 'task' ? ['todo', 'doing', 'waiting', 'done', 'cancelled'] : []);
    for (const o of preset) values.set(o, []);
    for (const r of rows) {
      const v = display(cellValue(r, kanbanField)) || '—';
      values.set(v, [...(values.get(v) ?? []), r]);
    }
    return [...values];
  });

  let dragId: string | null = null;
  let dragOver = $state<string | null>(null);
  async function dropKanban(value: string) {
    const id = dragId; dragId = null; dragOver = null;
    if (id) await moveCard(id, value);
  }
  async function moveCard(id: string, value: string) {
    try {
      await api.patch(`nodes/${id}`, value === '—' ? { remove: [kanbanField] } : { set: { [kanbanField]: value } });
      await run();
    } catch (e) { app.error(e); }
  }
  /** Alt+Left / Alt+Right moves the focused card to the next column; focus stays on the card. */
  async function cardKey(e: KeyboardEvent, id: string, column: number) {
    if (!e.altKey || (e.key !== 'ArrowLeft' && e.key !== 'ArrowRight')) return;
    e.preventDefault();
    const target = kanbanColumns[column + (e.key === 'ArrowLeft' ? -1 : 1)];
    if (!target) return;
    await moveCard(id, target[0]);
    await tick();
    (document.querySelector(`.board [data-card="${id}"] button`) as HTMLElement | null)?.focus();
  }

  /** A CSV file goes through the same preview as pasted rows, so nothing is created until you confirm. */
  async function importFile(e: Event) {
    const input = e.target as HTMLInputElement;
    const file = input.files?.[0];
    if (!file) return;
    if (file.size > 20_000_000) { app.toast('That file is over 20 MB. Split it and import the parts.', 'warn'); return; }
    pasteText = await file.text();
    input.value = '';
  }

  // Structured paste: rows from a spreadsheet, CSV or Markdown table become notes with properties.
  const pasted = $derived(pasteText.trim() ? parsePasted(pasteText) : null);
  async function createPasted() {
    if (!pasted) return;
    const titleIndex = Math.max(0, pasted.headers.findIndex((h) => /^(title|name)$/i.test(h)));
    const body = {
      type: view.query.types?.[0] ?? 'note', tags: view.query.tags ?? [], workspace: app.workspace,
      rows: pasted.rows.map((cells) => ({
        title: cells[titleIndex] ?? '',
        properties: Object.fromEntries(pasted.headers.map((h, i) => [propertyKey(h), cells[i] ?? '']).filter(([k, v], i) => i !== titleIndex && k && v !== '').map(([k, v]) => [k, typedValue(v)]))
      }))
    };
    try {
      const created = await api.post<unknown[]>('nodes/batch', body);
      app.toast(`Created ${created.length} note(s).`, 'ok');
      pasteText = ''; pasteOpen = false; run();
    } catch (e) { app.error(e); }
  }

  function addFilter() { view.query.filters = [...(view.query.filters ?? []), { field: 'status', op: 'eq', value: '' }]; }
  function addSort() { view.sort = [...(view.sort ?? []), { field: 'title', dir: 'asc' }]; }
  const types = ['note', 'task', 'daily', 'person', 'project', 'event', 'template'];
  const layouts: { key: ViewLayout; icon: string; label: string }[] = [
    { key: 'table', icon: 'table', label: 'Table' }, { key: 'list', icon: 'list', label: 'List' }, { key: 'kanban', icon: 'kanban', label: 'Board' },
    { key: 'grid', icon: 'grid', label: 'Grid' }, { key: 'gallery', icon: 'layers', label: 'Gallery' }
  ];
  const ops: [Filter['op'], string][] = [['eq', 'is'], ['neq', 'is not'], ['contains', 'contains'], ['lt', '<'], ['lte', '≤'], ['gt', '>'], ['gte', '≥'], ['empty', 'is empty'], ['notempty', 'has a value'], ['in', 'is one of']];
  // The backend picks the cover: an attachment named in the cover property, or the note's first image.
  const cover = (r: QueryRow) => (r.cover ? '/api/files/' + r.cover.split('/').map(encodeURIComponent).join('/') : null);
</script>

<div class="scroll query" class:embedded>
  <div class="inner">
    {#if !embedded}
      <header>
        <input class="name" bind:value={view.name} aria-label="View name" />
        <div class="tools">
          <div class="seg">
            {#each layouts as l (l.key)}<button class:on={view.layout === l.key} title={l.label} onclick={() => (view.layout = l.key)}><Icon name={l.icon} size={14} /></button>{/each}
          </div>
          <button class="btn ghost" onclick={() => (editingSpec = !editingSpec)}><Icon name="filter" size={14} /> {editingSpec ? 'Hide query' : 'Edit query'}</button>
          <button class="btn ghost" onclick={() => (pasteOpen = !pasteOpen)}><Icon name="upload" size={14} /> Paste or import</button>
          <button class="btn ghost" disabled={!rows.length} title="Find text in these notes and edit it in one list" onclick={() => layout.open(editTab({ find: view.query.text ?? '', ids: rows.map((r) => r.id), from: view.name || 'this view' }), 'new')}><Icon name="edit" size={14} /> Edit text</button>
          <button class="btn ghost" disabled={!rows.length} onclick={() => exportRowsAsCsv(view.name || 'view', columns, rows)}><Icon name="download" size={14} /> Export CSV</button>
          <label class="pin"><input type="checkbox" bind:checked={view.pinned} /> Pin</label>
          <label class="pin" title="Show as a folder in the sidebar"><input type="checkbox" bind:checked={view.virtualFolder} /> Folder</label>
          <button class="btn primary" onclick={save}>Save</button>
          {#if saved}<button class="icon-btn" title="Delete view" onclick={remove}><Icon name="trash" size={15} /></button>{/if}
        </div>
      </header>
    {/if}

    {#if editingSpec}
      <section class="spec">
        <div class="row">
          <span class="label">Types</span>
          {#each types as t (t)}
            <label class="filter-opt"><input type="checkbox" checked={view.query.types?.includes(t)} onchange={(e) => {
              const on = (e.target as HTMLInputElement).checked; view.query.types = on ? [...(view.query.types ?? []), t] : (view.query.types ?? []).filter((x) => x !== t); changed(); }} /> {t}</label>
          {/each}
        </div>
        <div class="row">
          <span class="label">Supertags</span>
          <input class="input" aria-label="Supertags" list="tag-list" value={(view.query.tags ?? []).join(', ')} placeholder="meeting, project"
            onchange={(e) => { view.query.tags = (e.target as HTMLInputElement).value.split(',').map((s) => s.trim().replace(/^#/, '')).filter(Boolean); changed(); }} />
          <datalist id="tag-list">{#each supertags.list as t (t.id)}<option value={t.name}></option>{/each}</datalist>
          <span class="label">Workspaces</span>
          <select class="input" aria-label="Workspaces" value={typeof view.query.workspaces === 'string' ? view.query.workspaces : 'active'} onchange={(e) => { view.query.workspaces = (e.target as HTMLSelectElement).value as 'active' | 'all'; changed(); }}>
            <option value="active">This workspace</option><option value="all">All workspaces</option>
          </select>
          <span class="label">Text</span>
          <input class="input" aria-label="Text" bind:value={view.query.text} oninput={changed} placeholder="contains words" />
          <label class="filter-opt"><input type="checkbox" bind:checked={view.query.includeArchived} onchange={changed} /> archived</label>
        </div>
        {#each view.query.filters ?? [] as f, i (i)}
          <div class="row">
            <span class="label">{i === 0 ? 'Where' : 'and'}</span>
            <input class="input" aria-label="Condition property" list="prop-list" bind:value={f.field} onchange={changed} placeholder="property" />
            <select class="input" bind:value={f.op} onchange={changed}>{#each ops as [k, l] (k)}<option value={k}>{l}</option>{/each}</select>
            {#if f.op !== 'empty' && f.op !== 'notempty'}<input class="input" value={String(f.value ?? '')} oninput={(e) => { f.value = (e.target as HTMLInputElement).value; changed(); }} placeholder="value, or today, today+7" />{/if}
            <button class="icon-btn" aria-label="Remove condition" onclick={() => { view.query.filters = view.query.filters!.filter((_, j) => j !== i); changed(); }}><Icon name="x" size={13} /></button>
          </div>
        {/each}
        <datalist id="prop-list">{#each ['title', 'type', 'tags', 'created', 'modified', ...new Set(rows.flatMap((r) => Object.keys(r.properties)))] as p (p)}<option value={p}></option>{/each}</datalist>
        <div class="row">
          <button class="btn ghost" onclick={addFilter}><Icon name="plus" size={13} /> Condition</button>
          <span class="label">Sort</span>
          {#each view.sort ?? [] as s, i (i)}
            <input class="input small" aria-label="Sort by" list="prop-list" bind:value={s.field} onchange={changed} />
            <select class="input small" aria-label="Sort direction" bind:value={s.dir} onchange={changed}><option value="asc">↑</option><option value="desc">↓</option></select>
            <button class="icon-btn" aria-label="Remove sort" onclick={() => { view.sort = view.sort!.filter((_, j) => j !== i); changed(); }}><Icon name="x" size={13} /></button>
          {/each}
          <button class="btn ghost" onclick={addSort}><Icon name="plus" size={13} /> Sort</button>
        </div>
        <div class="row">
          <span class="label">Group by</span>
          <input class="input" aria-label="Group by" list="prop-list" value={(view.group ?? []).join(', ')} placeholder="status, priority"
            onchange={(e) => (view.group = (e.target as HTMLInputElement).value.split(',').map((s) => s.trim()).filter(Boolean))} />
          <span class="label">Columns</span>
          <input class="input" aria-label="Columns" list="prop-list" value={(view.columns ?? []).join(', ')} placeholder="automatic"
            onchange={(e) => { view.columns = (e.target as HTMLInputElement).value.split(',').map((s) => s.trim()).filter(Boolean); changed(); }} />
          {#if view.layout === 'kanban'}<span class="label">Board field</span><input class="input small" aria-label="Board field" list="prop-list" bind:value={view.kanbanField} placeholder="status" />{/if}
        </div>
      </section>
    {/if}

    {#if pasteOpen}
      <section class="paste">
        <p class="muted">Paste rows from a spreadsheet or a Markdown table, or import a CSV file (comma, semicolon or tab separated). The first row names the properties; a “title” or “name” column becomes the note title. Plain numbers and true/false become typed values.
          New notes get this view's type and supertags.</p>
        <label class="btn ghost file"><Icon name="upload" size={14} /> Import a CSV file…<input type="file" accept=".csv,.tsv,.txt,text/csv" onchange={importFile} /></label>
        <textarea bind:value={pasteText} rows="6" placeholder={'title\tstatus\tdue\nQ4 budget\tdraft\t2026-11-01'}></textarea>
        {#if pasted}<p class="faint">{pasted.rows.length} row(s), properties: {pasted.headers.join(', ')}</p>{/if}
        <button class="btn primary" disabled={!pasted?.rows.length} onclick={createPasted}>Create {pasted?.rows.length ?? 0} note(s)</button>
      </section>
    {/if}

    {#if error}<p class="error">{error}</p>{/if}
    <p class="faint count">{total} result{total === 1 ? '' : 's'}{total > rows.length ? `, showing ${rows.length}` : ''}</p>

    {#if view.layout === 'table'}
      <DataTable {rows} {columns} groups={grouped} onchanged={run} />
    {:else if view.layout === 'list'}
      {#each grouped ?? [['', rows] as [string, QueryRow[]]] as [name, list] (name)}
        {#if name}<h3 class="label group">{name}</h3>{/if}
        {#each list as r (r.id)}
          <button class="list-row" onclick={(e) => openNode(r.id, whereFrom(e), r.title)}>
            <Icon name={r.type === 'task' ? 'check-square' : r.type === 'person' ? 'user' : 'file-text'} size={14} />
            <span class="t">{r.title}</span>
            <span class="faint">{columns.filter((c) => c !== 'title').slice(0, 3).map((c) => (c === 'modified' || c === 'created') ? ago(String(cellValue(r, c) ?? '')) : display(cellValue(r, c))).filter(Boolean).join(' · ')}</span>
          </button>
        {/each}
      {/each}
    {:else if view.layout === 'kanban'}
      <div class="board">
        {#each kanbanColumns as [value, list], ci (value)}
          <div class="col" class:over={dragOver === value} role="list" aria-label={value}
            ondragover={(e) => { e.preventDefault(); dragOver = value; }} ondragleave={(e) => { if (!(e.currentTarget as HTMLElement).contains(e.relatedTarget as Node)) dragOver = null; }}
            ondrop={() => dropKanban(value)}>
            <h3 class="label">{value} <span class="faint">{list.length}</span></h3>
            {#each list as r (r.id)}
              <div class="card" role="listitem" data-card={r.id} draggable="true" title="Drag, or Alt+Left / Alt+Right, to move"
                ondragstart={() => (dragId = r.id)} ondragend={() => (dragOver = null)}>
                <button class="t" onclick={(e) => openNode(r.id, whereFrom(e), r.title)} onkeydown={(e) => cardKey(e, r.id, ci)}>{r.title}</button>
                {#each columns.filter((c) => c !== 'title' && c !== kanbanField).slice(0, 3) as c (c)}
                  {#if display(cellValue(r, c))}<span class="meta">{c.replace(/_/g, ' ')}: {display(cellValue(r, c))}</span>{/if}
                {/each}
              </div>
            {/each}
          </div>
        {/each}
      </div>
    {:else}
      <div class="cards" class:gallery={view.layout === 'gallery'}>
        {#each rows as r (r.id)}
          <button class="doc-card" onclick={(e) => openNode(r.id, whereFrom(e), r.title)}>
            {#if view.layout === 'gallery'}
              {#if cover(r)}<img src={cover(r)} alt="" />{:else}<div class="cover-placeholder"><Icon name="file-text" size={26} /></div>{/if}
            {/if}
            <strong>{r.title}</strong>
            {#each r.tags as t (t)}<span class="tag">#{t}</span>{/each}
            {#each columns.filter((c) => c !== 'title').slice(0, 4) as c (c)}
              {#if display(cellValue(r, c))}<span class="meta">{c.replace(/_/g, ' ')}: {display(cellValue(r, c))}</span>{/if}
            {/each}
          </button>
        {/each}
      </div>
    {/if}
  </div>
</div>

<style>
  .query { flex: 1; padding: 0 24px; }
  .query.embedded { padding: 0; }
  .inner { padding: 16px 0 60px; }
  .embedded .inner { padding: 0; }
  header { display: flex; align-items: center; gap: 12px; flex-wrap: wrap; margin-bottom: 10px; }
  .name { flex: 1; min-width: 200px; border: 0; background: transparent; font: 700 26px/1.2 var(--font-display); color: var(--text); }
  .name:focus { outline: none; box-shadow: none; }
  .tools { display: flex; gap: 6px; align-items: center; flex-wrap: wrap; }
  .seg { display: inline-flex; border: 1px solid var(--line-strong); border-radius: var(--radius); overflow: hidden; }
  .seg button { border: 0; background: none; color: var(--text-muted); padding: 6px 10px; display: grid; }
  .seg button.on { background: var(--accent-wash); color: var(--accent); }
  .pin { display: flex; gap: 4px; align-items: center; font-size: var(--fs-base); color: var(--text-muted); }
  .spec, .paste { padding: 12px; border: 1px solid var(--line); border-radius: var(--radius); background: var(--bg-raised); margin-bottom: 12px; display: grid; gap: 8px; }
  .file { justify-self: start; cursor: pointer; }
  .file input { position: absolute; width: 1px; height: 1px; opacity: 0; }
  .file:focus-within { box-shadow: var(--focus-ring); }
  .row { display: flex; gap: 8px; align-items: center; flex-wrap: wrap; }
  .row .input { width: auto; min-width: 120px; height: 28px; font-size: var(--fs-base); }
  .row .input.small { min-width: 90px; }
  .filter-opt { display: inline-flex; gap: 4px; align-items: center; font-size: var(--fs-base); color: var(--text-soft); }
  textarea { width: 100%; font: var(--fs-base) var(--font-mono); background: var(--bg-input); border: 1px solid var(--line-strong); border-radius: var(--radius); padding: 8px; color: var(--text); }
  .error { color: var(--danger); }
  .count { font-size: var(--fs-sm); margin: 4px 0 8px; }
  .group { margin: 12px 0 4px; }
  .list-row { display: flex; gap: 10px; align-items: center; width: 100%; text-align: left; border: 0; background: none; padding: 8px 8px; border-radius: var(--radius-md); color: var(--text-soft); }
  .list-row:hover { background: var(--bg-hover); }
  .list-row .t { color: var(--text); font-weight: 600; }
  .board { display: grid; grid-auto-flow: column; grid-auto-columns: minmax(240px, 1fr); gap: 10px; overflow-x: auto; align-items: start; }
  .col { background: var(--bg-raised); border: 1px solid var(--line); border-radius: var(--radius); padding: 8px; min-height: 160px; }
  .col.over { border-color: var(--accent); background: var(--accent-wash); }
  .card { background: var(--bg); border: 1px solid var(--line); border-radius: var(--radius); padding: 8px 10px; margin-bottom: 6px; display: grid; gap: 2px; cursor: grab; }
  .card .t { border: 0; background: none; text-align: left; padding: 0; color: var(--text); font-weight: 600; }
  .meta { font-size: var(--fs-sm); color: var(--text-muted); overflow: hidden; text-overflow: ellipsis; white-space: nowrap; }
  .cards { display: grid; grid-template-columns: repeat(auto-fill, minmax(220px, 1fr)); gap: 12px; }
  .doc-card { display: grid; gap: 4px; align-content: start; text-align: left; border: 1px solid var(--line); border-radius: var(--radius); background: var(--bg-raised); padding: 12px; color: var(--text-soft); min-height: 110px; }
  .doc-card:hover { border-color: var(--accent); }
  .doc-card strong { color: var(--text); font-size: var(--fs-lg); }
  .gallery .doc-card { padding: 0 0 12px; overflow: hidden; }
  .gallery .doc-card > :not(img):not(.cover-placeholder) { margin: 0 12px; }
  .doc-card img, .cover-placeholder { width: 100%; height: 130px; object-fit: cover; background: var(--bg-panel); display: grid; place-items: center; color: var(--text-faint); margin-bottom: 6px; }
  .tag { font: var(--fs-xs) var(--font-mono); color: var(--accent); }
</style>
