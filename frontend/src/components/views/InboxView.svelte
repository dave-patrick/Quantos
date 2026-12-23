<script lang="ts">
  import { onMount } from 'svelte';
  import { onChange, isContentChange, onResync } from '../../lib/events';
  import { app } from '../../lib/state.svelte';
  import { api } from '../../lib/api';
  import { openNode, whereFrom } from '../../lib/links.svelte';
  import Icon from '../Icon.svelte';

  type Row = { id:string; title:string; type:string; created?:string|null; modified?:string|null; properties?:Record<string,unknown>; tags?:string[]; archived?:boolean };
  let rows = $state<Row[]>([]);
  let capturedOnly = $state(false);
  let allWorkspaces = $state(false);
  let busy = $state('');
  let error = $state('');

  async function load() {
    error = '';
    try {
      const ws = encodeURIComponent(app.workspace || '');
      const url = allWorkspaces ? `nodes?archived=false` : `nodes?workspace=${ws}&archived=false`;
      const all = await api.get<Row[]>(url);
      rows = (all || []).filter((r) => r.type === 'note' || r.type === 'task').sort((a,b) => String(b.created ?? b.modified ?? '').localeCompare(String(a.created ?? a.modified ?? '')));
    } catch (e) { error = (e as Error).message; app.error(e); }
  }

  const shown = $derived.by(() => {
    const list = rows.slice(0, 100);
    if (!capturedOnly) return list;
    return list.filter((r) => !!r.properties?.captured);
  });

  async function markDone(row: Row) {
    busy = row.id;
    try { await api.patch(`nodes/${row.id}`, { set: { status: 'done' } }); await load(); }
    catch (e) { app.error(e); }
    finally { busy = ''; }
  }
  async function archiveRow(row: Row) {
    busy = row.id;
    try { await api.post(`nodes/${row.id}/archive`, { archived: true }); await load(); }
    catch (e) { app.error(e); }
    finally { busy = ''; }
  }

  onMount(() => {
    load();
    let t: ReturnType<typeof setTimeout>;
    const off = onChange((e) => { if (isContentChange(e)) { clearTimeout(t); t = setTimeout(load, 300); } });
    const off2 = onResync(() => load());
    return () => { clearTimeout(t); off(); off2(); };
  });
</script>

<div class="view">
  <div class="head">
    <div>
      <h1>Inbox</h1>
      <p class="faint">Recent notes and tasks for quick triage.</p>
    </div>
    <div class="actions">
      <label class="check"><input type="checkbox" bind:checked={capturedOnly} /> Captured only</label>
      <label class="check"><input type="checkbox" bind:checked={allWorkspaces} onchange={load} /> All workspaces</label>
      <button class="btn" onclick={load}><Icon name="refresh" size={14} /> Refresh</button>
    </div>
  </div>
  {#if error}<p class="error">{error}</p>{/if}
  {#if shown.length === 0}
    <p class="faint">No {capturedOnly ? 'captured ' : ''}items found in {allWorkspaces ? 'any workspace' : (app.workspace || 'this workspace')}.</p>
  {:else}
    <div class="triage">
      {#each shown as row (row.id)}
        <div class="row">
          <button class="title" onclick={(e) => openNode(row.id, whereFrom(e), row.title)}>{row.title}</button>
          <span class="faint">{row.type}</span>
          <span class="faint">{String(row.properties?.status ?? (row.properties?.captured ? 'captured' : ''))}</span>
          <div class="row-actions">
            {#if row.type === 'task' && String(row.properties?.status ?? '') !== 'done'}
              <button class="btn small" disabled={busy===row.id} onclick={() => markDone(row)}>Complete</button>
            {/if}
            <button class="btn small" disabled={busy===row.id} onclick={() => archiveRow(row)}>Archive</button>
          </div>
        </div>
      {/each}
    </div>
  {/if}
</div>

<style>
  .view { padding: 18px; display:flex; flex-direction:column; gap:12px; min-height:0; overflow:auto; }
  .head { display:flex; justify-content:space-between; gap:12px; align-items:flex-start; flex-wrap:wrap; }
  h1 { margin:0; font-family:var(--font-display); }
  p { margin:4px 0 0; }
  .actions { display:flex; gap:8px; align-items:center; flex-wrap:wrap; }
  .check { display:flex; gap:6px; align-items:center; font-size:var(--fs-sm); color:var(--text-muted); }
  .triage { display:flex; flex-direction:column; border:1px solid var(--line); border-radius:var(--radius); overflow:hidden; }
  .row { display:grid; grid-template-columns: minmax(0,1fr) 80px 110px 150px; gap:10px; align-items:center; padding:10px 12px; border-bottom:1px solid var(--line); }
  .row:last-child { border-bottom:0; }
  .title { border:0; background:none; padding:0; text-align:left; color:var(--text); font-weight:600; cursor:pointer; }
  .title:hover { color:var(--accent); text-decoration:underline; }
  .row-actions { display:flex; gap:6px; justify-content:flex-end; min-width:150px; }
  .btn.small { padding:4px 8px; font-size:12px; }
  .error { color: var(--danger); }
  @media (max-width: 800px) { .row { grid-template-columns: 1fr; } }
</style>
