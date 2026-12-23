<script lang="ts">
  import { api } from '../lib/api';
  import { app } from '../lib/state.svelte';
  import { openNode, whereFrom } from '../lib/links.svelte';
  import { cellValue, display, type QueryRow } from '../lib/query';

  let { rows, columns, groupBy = 'status', onchanged }: { rows: QueryRow[]; columns: string[]; groupBy?: string; onchanged?: () => void } = $props();
  let dragging = $state<string | null>(null);
  let over = $state<string | null>(null);
  let groupCol = $state(groupBy);

  $effect(() => { if (!columns.includes(groupCol)) groupCol = columns.includes('status') ? 'status' : (columns.find((c) => !['title','id','path','created','modified'].includes(c)) ?? columns[0] ?? 'status'); });

  const groups = $derived.by(() => {
    const map = new Map<string, QueryRow[]>();
    const defaults = groupCol === 'status' ? ['todo', 'doing', 'blocked', 'done', ''] : [''];
    for (const k of defaults) map.set(k, []);
    for (const r of rows) {
      const raw = cellValue(r, groupCol);
      const k = raw === null || raw === undefined || raw === '' ? '' : String(raw).toLowerCase();
      if (!map.has(k)) map.set(k, []);
      map.get(k)!.push(r);
    }
    return [...map.entries()].filter(([k, list]) => list.length > 0 || defaults.includes(k));
  });

  async function move(row: QueryRow, value: string) {
    try { await api.patch(`nodes/${row.id}`, { set: { [groupCol]: value } }); onchanged?.(); }
    catch (e) { app.error(e); }
  }

  function label(k: string) { return k || `No ${groupCol}`; }
  function onDrop(e: DragEvent, value: string) {
    e.preventDefault();
    const id = dragging || e.dataTransfer?.getData('text/plain') || null;
    const row = rows.find((r) => r.id === id);
    dragging = null; over = null;
    if (row) move(row, value);
  }
</script>

<div class="board-wrap">
  <div class="toolbar">
    <label>Group by
      <select class="input" bind:value={groupCol}>
        {#each columns.filter((c) => c !== 'title') as c (c)}<option value={c}>{c}</option>{/each}
      </select>
    </label>
  </div>
  <div class="board">
    {#each groups as [key, list] (key)}
      <section class="col" class:over={over === key} ondragover={(e) => { e.preventDefault(); over = key; }} ondragleave={() => { if (over === key) over = null; }} ondrop={(e) => onDrop(e, key)}>
        <header><span class="name">{label(key)}</span><span class="count">{list.length}</span></header>
        <div class="cards" role="list">
          {#each list as row (row.id)}
            <article class="card" role="listitem" draggable="true" ondragstart={(e) => { dragging = row.id; e.dataTransfer?.setData('text/plain', row.id); }} ondragend={() => { dragging = null; over = null; }}>
              <button class="title" onclick={(e) => openNode(row.id, whereFrom(e), row.title)}>{row.title}</button>
              <div class="meta">
                {#each columns.filter((c) => !['title', groupCol, 'id', 'path'].includes(c)).slice(0, 3) as col (col)}
                  {@const v = cellValue(row, col)}
                  {#if v !== null && v !== undefined && v !== '' && typeof v !== 'boolean'}<span>{col}: {display(v)}</span>{/if}
                {/each}
              </div>
              <div class="moves">
                {#each (groupCol === 'status' ? ['todo','doing','blocked','done'] : groups.map(([k]) => k).filter(Boolean).slice(0,6)) as s (s)}
                  {#if s !== key}<button class="move" onclick={() => move(row, s)}>{s}</button>{/if}
                {/each}
              </div>
            </article>
          {/each}
        </div>
      </section>
    {/each}
  </div>
</div>

<style>
  .board-wrap { display:flex; flex-direction:column; gap:10px; }
  .toolbar { display:flex; gap:10px; align-items:center; }
  .toolbar label { display:flex; gap:8px; align-items:center; font-size:var(--fs-sm); color:var(--text-muted); }
  .toolbar .input { height:30px; }
  .board { display:grid; grid-template-columns: repeat(auto-fit, minmax(220px, 1fr)); gap:12px; align-items:start; }
  .col { border:1px solid var(--line); border-radius:var(--radius); background:var(--bg-raised); min-height:120px; }
  .col.over { outline:2px solid var(--accent); outline-offset:-2px; }
  header { display:flex; justify-content:space-between; gap:8px; padding:10px 12px; border-bottom:1px solid var(--line); font:600 var(--fs-xs) var(--font-mono); text-transform:uppercase; letter-spacing:.06em; color:var(--text-muted); }
  .count { color:var(--text-faint); }
  .cards { display:flex; flex-direction:column; gap:8px; padding:10px; min-height:60px; }
  .card { border:1px solid var(--line); border-radius:var(--radius); padding:10px; background:var(--bg); display:flex; flex-direction:column; gap:6px; cursor:grab; }
  .title { border:0; background:none; padding:0; text-align:left; color:var(--text); font-weight:600; cursor:pointer; }
  .title:hover { color:var(--accent); text-decoration:underline; }
  .meta { display:flex; flex-direction:column; gap:2px; font-size:var(--fs-xs); color:var(--text-faint); }
  .moves { display:flex; gap:4px; flex-wrap:wrap; }
  .move { border:1px solid var(--line); background:none; color:var(--text-muted); border-radius:999px; padding:2px 6px; font-size:10px; cursor:pointer; }
  .move:hover { border-color:var(--accent); color:var(--accent); }
</style>
