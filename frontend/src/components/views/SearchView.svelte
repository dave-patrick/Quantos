<script lang="ts">
  import { api } from '../../lib/api';
  import { app } from '../../lib/state.svelte';
  import { layout, type Tab } from '../../lib/layout.svelte';
  import { openNode, whereFrom } from '../../lib/links.svelte';
  import { snippetHtml } from '../../lib/text';
  import { editTab } from '../../lib/editResults';
  import type { SearchHit } from '../../lib/types';
  import Icon from '../Icon.svelte';
  import { onMount, untrack } from 'svelte';
  import { ai } from '../../lib/ai.svelte';

  let { tab }: { tab: Tab } = $props();
  let query = $state(untrack(() => tab.arg) ?? '');
  let scope = $state<'all' | 'active'>('all');
  // Words: the full-text index. Meaning: the AI embedding index, when it's set up (Release 1.1).
  let mode = $state<'words' | 'meaning'>('words');
  onMount(() => { ai.load(); });
  let hits = $state<SearchHit[]>([]);
  let busy = $state(false);
  let timer: ReturnType<typeof setTimeout>;

  // Global search grouped by workspace (BUILD-PLAN 8C.13).
  const groups = $derived.by(() => {
    const map = new Map<string, SearchHit[]>();
    for (const h of hits) map.set(h.workspace || 'global', [...(map.get(h.workspace || 'global') ?? []), h]);
    return [...map].sort(([a], [b]) => (a === app.workspace ? -1 : b === app.workspace ? 1 : a.localeCompare(b)));
  });

  async function search() {
    const q = query.trim();
    tab.arg = q;
    tab.title = q ? `Search: ${q}` : 'Search';
    layout.persist();
    if (!q) { hits = []; return; }
    busy = true;
    try {
      if (mode === 'meaning') {
        const found = await ai.search(q, scope === 'active' ? app.workspace : undefined);
        hits = found.map((h) => ({ id: h.id, title: h.title, workspace: h.workspace, path: h.path, type: app.titleIndex.get(h.id)?.type ?? 'note',
          snippet: h.text.replace(/^[^\n]*\n\n/, '').slice(0, 220) + (h.text.length > 220 ? '…' : '') }));
      } else hits = await api.get<SearchHit[]>(`search?q=${encodeURIComponent(q)}&limit=200${scope === 'active' ? `&workspace=${app.workspace}` : ''}`);
    }
    catch (e) { app.error(e); }
    finally { busy = false; }
  }

  $effect(() => { void scope; void mode; clearTimeout(timer); timer = setTimeout(search, 200); });
  const delay = $derived(mode === 'meaning' ? 600 : 200);
  function openHit(e: MouseEvent, hit: SearchHit) {
    if (hit.id.startsWith('doc:')) {
      if (hit.type.toLowerCase() === 'pdf') {
        void layout.open({ kind: 'pdf', arg: hit.path, title: hit.title }, whereFrom(e));
      } else {
        window.open(`/api/attachments/${encodeURI(hit.path)}`, '_blank', 'noopener');
      }
      return;
    }
    void openNode(hit.id, whereFrom(e), hit.title);
  }
</script>

<div class="scroll view phone-search">
  <div class="inner">
    <div class="box">
      <Icon name="search" size={18} />
      <!-- svelte-ignore a11y_autofocus -->
      <input class="q" aria-label="Search" bind:value={query} oninput={() => { clearTimeout(timer); timer = setTimeout(search, delay); }} placeholder="Search every note, task, daily entry and document" autofocus />
      {#if ai.searchReady}<select class="input scope" aria-label="Match by" bind:value={mode}><option value="words">Words</option><option value="meaning">Meaning</option></select>{/if}
      <select class="input scope" aria-label="Search in" bind:value={scope}><option value="all">All workspaces</option><option value="active">This workspace</option></select>
      <button class="icon-btn" title="Find and replace across notes (Ctrl+Shift+H)" aria-label="Find and replace" onclick={() => layout.open({ kind: 'replace', title: 'Find and replace' }, 'current')}><Icon name="replace" /></button>
    </div>
    {#if mode === 'words' && hits.some((h) => !h.id.startsWith('doc:'))}
      <p class="edit"><button class="btn ghost" onclick={() => layout.open(editTab({ find: query.trim(), everywhere: scope === 'all' }), 'current')}><Icon name="edit" size={14} /> Edit these results</button></p>
    {/if}
    {#if busy}<p class="faint">Searching…</p>{/if}
    {#if query.trim() && !busy && hits.length === 0}<div class="empty-state"><h3>No matches</h3><p>Try fewer words or a different spelling.</p></div>{/if}
    {#each groups as [ws, list] (ws)}
      <section>
        <h2 class="label">{ws} <span class="faint">· {list.length}</span></h2>
        {#each list as hit (hit.id)}
          <button class="hit" onclick={(e) => openHit(e, hit)}>
            <span class="title">
              <Icon name={hit.type === 'task' ? 'check-square' : hit.type === 'daily' ? 'calendar' : hit.id.startsWith('doc:') ? 'paperclip' : 'file-text'} size={14} />
              {hit.title}
              {#if hit.id.startsWith('doc:')}<span class="doc-badge">{hit.type.toUpperCase()}</span>{/if}
            </span>
            <span class="snippet">{@html snippetHtml(hit.snippet)}</span>
            <span class="path faint mono">{hit.path}</span>
          </button>
        {/each}
      </section>
    {/each}
  </div>
</div>

<style>
  .view { flex: 1; padding: 0 24px; }
  .inner { max-width: 860px; margin: 0 auto; padding: 24px 0 80px; }
  .box { display: flex; align-items: center; gap: 10px; padding: 0 12px; border: 1px solid var(--line-strong); border-radius: var(--radius); background: var(--bg-input); margin-bottom: 20px; }
  .box:focus-within { border-color: var(--accent); }
  .q { flex: 1; height: 46px; border: 0; background: transparent; font-size: var(--fs-lg); }
  .q:focus { outline: none; }
  .scope { width: auto; height: 30px; }
  .edit { margin: -8px 0 12px; }
  section { margin-bottom: 24px; }
  h2 { margin-bottom: 6px; }
  .hit { display: grid; gap: 4px; width: 100%; text-align: left; padding: 10px 12px; border: 0; border-radius: var(--radius); background: none; color: var(--text-soft); }
  .hit:hover { background: var(--bg-hover); }
  .title { display: flex; align-items: center; gap: 8px; font-weight: 650; color: var(--text); }
  .doc-badge { font: 700 10px/1 var(--font-mono); padding: 2px 5px; border-radius: 4px; background: var(--bg-raised); border: 1px solid var(--line-strong); color: var(--text-soft); }
  .snippet { font-size: var(--fs-md); }
  .snippet :global(mark) { background: color-mix(in srgb, var(--accent) 30%, transparent); color: var(--text); border-radius: var(--radius-sm); padding: 0 1px; }
  .path { font-size: var(--fs-xs); }
</style>
