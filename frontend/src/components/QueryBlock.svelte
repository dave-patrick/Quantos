<script lang="ts">
  import { onMount } from 'svelte';
  import { onChange, isContentChange, onResync } from '../lib/events';
  import { runQueryText, type QueryResult } from '../lib/query';
  import DataTable from './DataTable.svelte';
  import BoardView from './BoardView.svelte';
  import { exportRowsAsCsv } from '../lib/csvexport';
  import Icon from './Icon.svelte';

  let { text, onedit }: { text: string; onedit: () => void } = $props();
  let result = $state<QueryResult | null>(null);
  let mode = $state<'table' | 'board'>('table');
  let timer: ReturnType<typeof setTimeout>;

  async function run() {
    try { result = await runQueryText(text); }
    catch (e) { result = { rows: [], total: 0, columns: [], error: (e as Error).message }; }
  }

  onMount(() => {
    run();
    const off = onChange((e) => { if (isContentChange(e)) { clearTimeout(timer); timer = setTimeout(run, 500); } });
    const off2 = onResync(() => run());
    return () => { off(); off2(); };
  });
</script>

<div class="qblock">
  <div class="head">
    <Icon name="filter" size={13} /> <span>Query</span>
    {#if result && !result.error}<span class="faint">{result.total} result{result.total === 1 ? '' : 's'}</span>{/if}
    {#if result && !result.error && result.rows.length}
      <button class="edit" onclick={() => (mode = mode === 'table' ? 'board' : 'table')}>{mode === 'table' ? 'Board' : 'Table'}</button>
      <button class="edit" onclick={() => exportRowsAsCsv('query', result!.columns, result!.rows)}><Icon name="download" size={12} /> CSV</button>
    {/if}
    <button class="edit" onclick={onedit}><Icon name="code" size={12} /> Edit query</button>
  </div>
  {#if result?.error}
    <p class="error">{result.error}</p>
  {:else if result}
    {#if mode === 'board'}
      <BoardView rows={result.rows} columns={result.columns} onchanged={run} />
    {:else}
      <DataTable rows={result.rows} columns={result.columns} onchanged={run} />
    {/if}
  {/if}
</div>

<style>
  .qblock { margin: 6px 0; font-family: var(--font-body); }
  .head { display: flex; align-items: center; gap: 8px; font: 600 var(--fs-xs) var(--font-mono); text-transform: uppercase; letter-spacing: .07em; color: var(--text-faint); margin-bottom: 4px; }
  .edit { margin-left: auto; display: inline-flex; gap: 4px; align-items: center; border: 0; background: none; color: var(--text-faint); font: inherit; cursor: pointer; }
  .edit:hover { color: var(--accent); }
  .error { color: var(--warn); font-size: var(--fs-base); margin: 4px 0; }
</style>
