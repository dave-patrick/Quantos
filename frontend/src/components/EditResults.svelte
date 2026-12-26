<script lang="ts">
  import { api } from '../lib/api';
  import { app } from '../lib/state.svelte';
  import { openNode, whereFrom } from '../lib/links.svelte';
  import { editPayload, isEdited, type EditablePage } from '../lib/editResults';
  import Icon from './Icon.svelte';

  /** Search results you can type in: the matching part of every note, saved together. */
  let { query, onundo, dirty = $bindable(false) }: {
    query: { find: string; regex: boolean; matchCase: boolean; wholeWord: boolean; workspace: string | null; ids?: string[] };
    onundo: (id: string) => Promise<void>;
    dirty?: boolean;
  } = $props();

  let page = $state<EditablePage | null>(null);
  let problem = $state('');
  let busy = $state(false);
  let timer: ReturnType<typeof setTimeout> | undefined;
  let seq = 0;

  const changed = $derived(page?.notes.filter(isEdited) ?? []);
  $effect(() => { dirty = changed.length > 0; });
  $effect(() => () => { dirty = false; });

  // Follows the typing in the search box. The box is locked while there are unsaved edits.
  $effect(() => {
    const q = $state.snapshot(query);
    clearTimeout(timer);
    if (!q.find) { seq++; page = null; problem = ''; return; }
    timer = setTimeout(() => load(q), 300);
  });

  async function load(q = $state.snapshot(query)) {
    const mine = ++seq;
    try {
      const p = await api.post<Omit<EditablePage, 'notes'> & { notes: Omit<EditablePage['notes'][number], 'edited'>[] }>('replace/excerpts', { ...q, replace: '' });
      if (mine !== seq) return;
      page = { ...p, notes: p.notes.map((n) => ({ ...n, edited: n.excerpts.map((e) => e.text) })) };
      problem = '';
    } catch (e) { if (mine === seq) { page = null; problem = (e as Error).message; } }
  }

  function discard() { for (const n of page?.notes ?? []) n.edited = n.excerpts.map((e) => e.text); }

  async function save() {
    if (busy || !changed.length) return;
    busy = true;
    try {
      const r = await api.post<{ undoId: string | null; notes: number; skipped: string[] }>('replace/excerpts/apply', editPayload($state.snapshot(changed)));
      if (r.notes) app.toast(`Saved ${r.notes} ${r.notes === 1 ? 'note' : 'notes'}.`, 'ok', r.undoId ? { label: 'Undo', run: () => onundo(r.undoId!).then(() => load()) } : undefined);
      if (r.skipped.length) problem = `Not saved: ${r.skipped.join(', ')}. Your edits to ${r.skipped.length === 1 ? 'it are' : 'them are'} still here; copy what you need, then discard.`;
      else { problem = ''; await load(); }
      if (r.skipped.length && page) await keepSkipped();
    } catch (e) { app.error(e); }
    finally { busy = false; }
  }

  /** After a partial save: notes that were saved show their new text; the others keep the edits. */
  async function keepSkipped() {
    const mine = seq;
    const fresh = await api.post<EditablePage>('replace/excerpts', { ...$state.snapshot(query), replace: '' });
    if (mine !== seq || !page) return;
    const before = new Map(page.notes.map((n) => [n.id, n]));
    page.notes = fresh.notes.map((n) => {
      const old = before.get(n.id);
      const saved = !old || !isEdited(old) || (n.hash !== old.hash && n.excerpts.some((e) => old.edited.includes(e.text)));
      return saved ? { ...n, edited: n.excerpts.map((e) => e.text) } : old;
    });
  }

  function keys(e: KeyboardEvent) {
    if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 's') { e.preventDefault(); e.stopPropagation(); void save(); }
  }
</script>

<!-- svelte-ignore a11y_no_static_element_interactions -->
<div class="results" onkeydown={keys}>
  {#if problem}<p class="warn" role="status">{problem}</p>{/if}
  {#if page}
    <div class="summary">
      <span class="faint" role="status">{#if page.notes.length}{page.total} {page.total === 1 ? 'match' : 'matches'} in {page.notes.length}{page.truncated ? '+' : ''} {page.notes.length === 1 ? 'note' : 'notes'}{page.truncated ? '. Narrow the search to see the rest' : ''}{:else}No matches.{/if}</span>
      <button class="btn ghost" disabled={busy || !changed.length} onclick={discard}>Discard edits</button>
      <button class="btn primary" disabled={busy || !changed.length} onclick={save}>{busy ? 'Saving…' : changed.length ? `Save ${changed.length} ${changed.length === 1 ? 'note' : 'notes'}` : 'Save'}</button>
    </div>
    {#each page.notes as n (n.id)}
      <article>
        <div class="head">
          <button class="title" onclick={(e) => openNode(n.id, whereFrom(e) === 'current' ? 'new' : whereFrom(e), n.title)}>{n.title}</button>
          {#if n.locked}<span class="faint lock"><Icon name="lock" size={12} /> locked</span>{/if}
        </div>
        {#each n.excerpts as x, i (i)}
          <textarea class="input" class:edited={n.edited[i] !== x.text} rows={n.edited[i].split('\n').length} spellcheck="false" readonly={n.locked || busy}
            aria-label={`${n.title}, line ${x.start + 1}`} bind:value={n.edited[i]}></textarea>
        {/each}
      </article>
    {/each}
  {/if}
</div>

<style>
  .warn { color: var(--warn); font-size: var(--fs-base); margin-top: 10px; }
  .summary { position: sticky; top: 0; z-index: 1; display: flex; align-items: center; gap: 8px; margin: 16px 0 8px; padding: 8px 0; background: var(--bg); border-bottom: 1px solid var(--line); }
  .summary span { margin-right: auto; font-size: var(--fs-base); }
  article { padding: 8px 0 12px; border-bottom: 1px solid var(--line); }
  .head { display: flex; align-items: center; gap: 8px; margin-bottom: 6px; }
  .title { border: 0; background: none; color: var(--text); font: 600 var(--fs-md) var(--font-body); padding: 0; cursor: pointer; text-align: left; }
  .title:hover { color: var(--accent); text-decoration: underline; }
  .lock { display: inline-flex; gap: 4px; align-items: center; font-size: var(--fs-sm); }
  textarea { display: block; width: 100%; height: auto; field-sizing: content; resize: none; margin-bottom: 6px; padding: 6px 10px; font: var(--fs-base)/1.6 var(--font-mono); }
  textarea.edited { border-color: var(--accent); }
</style>
