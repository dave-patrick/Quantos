<script lang="ts">
  import { onMount } from 'svelte';
  import { priorityLabel } from '../../lib/taskLevels';
  import { day } from '../../lib/today.svelte';
  import { tasks, type TaskDto } from '../../lib/tasks.svelte';
  import { app } from '../../lib/state.svelte';
  import type { Tab } from '../../lib/layout.svelte';
  import { api } from '../../lib/api';
  import { onChange } from '../../lib/events';
  import { openNode, whereFrom } from '../../lib/links.svelte';
  import TaskRow from '../TaskRow.svelte';
  import QuickAdd from '../QuickAdd.svelte';
  import Icon from '../Icon.svelte';
  import { isCompactAndroid } from '../../lib/platform';

  interface InlineCheckbox {
    noteId: string;
    noteTitle: string;
    workspace: string;
    path: string;
    line: number;
    checked: boolean;
    text: string;
    taskId?: string | null;
  }

  let {}: { tab: Tab } = $props();

  type Group = 'none' | 'due' | 'project' | 'priority' | 'status' | 'stage' | 'assignee';
  let group = $state<Group>('due');
  let scope = $state<'workspace' | 'all'>('workspace');
  let mode = $state<'list' | 'board' | 'notes'>('list');
  let filter = $state('');
  let showDone = $state(false);
  let optionsOpen = $state(false);
  let inlineItems = $state<InlineCheckbox[]>([]);
  let inlineLoading = $state(false);
  const today = $derived(day.today);

  async function loadInline() {
    inlineLoading = true;
    try {
      const ws = scope === 'all' ? '' : `&workspace=${encodeURIComponent(app.workspace)}`;
      inlineItems = await api.get<InlineCheckbox[]>(`tasks/inline?include=all${ws}`);
    } catch { inlineItems = []; }
    finally { inlineLoading = false; }
  }

  onMount(() => {
    void loadInline();
    let timer: ReturnType<typeof setTimeout>;
    const off = onChange(() => { clearTimeout(timer); timer = setTimeout(() => void loadInline(), 300); });
    return () => { clearTimeout(timer); off(); };
  });
  $effect(() => { void scope; void app.workspace; void loadInline(); });

  const filteredInline = $derived(inlineItems.filter((i) =>
    !filter.trim() || i.text.toLowerCase().includes(filter.trim().toLowerCase()) || i.noteTitle.toLowerCase().includes(filter.trim().toLowerCase())));
  const openInline = $derived(filteredInline.filter((i) => !i.checked));
  const doneInline = $derived(filteredInline.filter((i) => i.checked));
  const inlineGroups = $derived.by(() => {
    const map = new Map<string, { noteId: string; noteTitle: string; path: string; items: InlineCheckbox[] }>();
    for (const item of openInline) {
      let g = map.get(item.noteId);
      if (!g) { g = { noteId: item.noteId, noteTitle: item.noteTitle, path: item.path, items: [] }; map.set(item.noteId, g); }
      g.items.push(item);
    }
    return [...map.values()];
  });

  async function toggleInline(item: InlineCheckbox, done: boolean) {
    const prev = item.checked;
    item.checked = done;
    try {
      await api.post('tasks/inline/toggle', { nodeId: item.noteId, line: item.line, done, taskId: item.taskId ?? null });
    } catch (e) {
      item.checked = prev;
      app.error(e);
    }
  }

  const label = (v: string | null) => (v ? (/\|([^\]]+)\]\]$/.exec(v)?.[1] ?? v) : null);

  const scoped = $derived(tasks.list.filter((t) => !t.archived && (scope === 'all' || t.workspace === app.workspace)
    && (!filter.trim() || t.title.toLowerCase().includes(filter.trim().toLowerCase()))));
  const open = $derived(scoped.filter((t) => t.status !== 'done' && t.status !== 'cancelled'));
  const done = $derived(scoped.filter((t) => t.status === 'done' || t.status === 'cancelled')
    .sort((a, b) => (b.completed ?? '').localeCompare(a.completed ?? '')).slice(0, 200));

  function sortTasks(list: TaskDto[]) {
    return [...list].sort((a, b) =>
      (a.priority ?? 9) - (b.priority ?? 9) || (a.due ?? '9999').localeCompare(b.due ?? '9999') || (a.planned ?? '9999').localeCompare(b.planned ?? '9999') || a.title.localeCompare(b.title));
  }

  // Overdue means a missed due date. A planned day only says when you meant to work on it, so a
  // task planned for today or earlier is in Today, even when it's due later.
  function dueBucket(t: TaskDto) {
    const due = t.due?.slice(0, 10);
    const planned = t.planned?.slice(0, 10);
    if (due && due < today) return 'Overdue';
    if (due === today || (planned && planned <= today)) return 'Today';
    const d = [due, planned].filter((x): x is string => !!x).sort()[0];
    if (!d) return 'No date';
    const days = Math.round((new Date(d + 'T00:00:00').getTime() - new Date(today + 'T00:00:00').getTime()) / 86400000);
    if (days <= 7) return 'Next 7 days';
    return 'Later';
  }

  const groups = $derived.by(() => {
    const map = new Map<string, TaskDto[]>();
    const key = (t: TaskDto): string[] => {
      switch (group) {
        case 'due': return [dueBucket(t)];
        case 'project': return [label(t.project) ?? 'No project'];
        case 'priority': return [t.priority ? priorityLabel(t.priority) : 'No priority'];
        case 'status': return [t.status];
        case 'stage': return [t.stage ?? 'No stage'];
        case 'assignee': return t.assignees.length ? t.assignees.map((a) => label(a)!) : ['Unassigned'];
        default: return ['All'];
      }
    };
    // Subtasks sit under their parent when the parent is in the list.
    const ids = new Set(open.map((t) => t.id));
    for (const t of sortTasks(open.filter((t) => !t.parent || !ids.has(t.parent)))) for (const k of key(t)) map.set(k, [...(map.get(k) ?? []), t]);
    const order = group === 'due' ? ['Overdue', 'Today', 'Next 7 days', 'Later', 'No date'] : group === 'status' ? ['doing', 'todo', 'waiting'] : [...map.keys()].sort();
    return order.filter((k) => map.has(k)).map((k) => [k, map.get(k)!] as const).concat([...map].filter(([k]) => !order.includes(k)));
  });

  const childrenOf = (id: string) => sortTasks(open.filter((t) => t.parent === id));

  // Kanban by status, or by the project's custom stages.
  const columns = $derived.by(() => {
    if (group === 'stage') {
      const stages = [...new Set(open.map((t) => t.stage ?? 'No stage'))];
      return stages.map((s) => [s, sortTasks(open.filter((t) => (t.stage ?? 'No stage') === s))] as const);
    }
    return (['todo', 'doing', 'waiting', 'done'] as const).map((s) => [s, sortTasks(scoped.filter((t) => t.status === s)).slice(0, 100)] as const);
  });

  let dragId: string | null = null;
  async function dropOn(column: string) {
    const id = dragId; dragId = null;
    if (!id) return;
    try {
      if (group === 'stage') await tasks.update(id, { stage: column === 'No stage' ? null : column });
      else await tasks.setStatus(id, column as TaskDto['status']);
    } catch (e) { app.error(e); }
  }

  async function exportCalendar() {
    try { const r = await api.post<{ path: string }>('tasks/calendar', { name: app.workspace }); app.toast(`Calendar saved to ${r.path}`, 'ok'); }
    catch (e) { app.error(e); }
  }
</script>

<div class="scroll view">
  <div class="inner" class:wide={mode === 'board'}>
    <header>
      <h1>Tasks</h1>
      <button class="btn ghost phone-task-options" aria-expanded={optionsOpen} onclick={() => (optionsOpen = !optionsOpen)}><Icon name="sliders" size={18} /> Options</button>
      <div class="controls" class:phone-collapsed={!optionsOpen}>
        <input class="input" aria-label="Filter tasks" placeholder="Filter" bind:value={filter} />
        <select class="input" bind:value={group} aria-label="Group by">
          <option value="due">By date</option><option value="project">By project</option><option value="priority">By priority</option>
          <option value="status">By status</option><option value="stage">By stage</option><option value="assignee">By person</option><option value="none">No grouping</option>
        </select>
        <select class="input" aria-label="Workspaces" bind:value={scope}><option value="workspace">{app.workspace}</option><option value="all">All workspaces</option></select>
        <div class="seg">
          <button class:on={mode === 'list'} onclick={() => (mode = 'list')} title="List"><Icon name="list" size={14} /></button>
          <button class:on={mode === 'board'} onclick={() => (mode = 'board')} title="Board"><Icon name="kanban" size={14} /></button>
          <button class:on={mode === 'notes'} onclick={() => (mode = 'notes')} title="Open checkboxes inside notes">In notes{#if openInline.length} <span class="badge-n">{openInline.length}</span>{/if}</button>
        </div>
        <button class="icon-btn" title="Save a calendar file (.ics) to the exports folder" onclick={exportCalendar}><Icon name="calendar" size={15} /></button>
      </div>
    </header>

    <QuickAdd placeholder={isCompactAndroid() ? 'Add a task…' : undefined} />

    {#if mode === 'list'}
      {#each groups as [name, list] (name)}
        <section>
          <h2 class="label" class:danger={name === 'Overdue'}>{name} <span class="faint">{list.length}</span></h2>
          {#each list as t (t.id)}
            <TaskRow task={t} />
            {#each childrenOf(t.id) as c (c.id)}<div class="sub"><TaskRow task={c} compact /></div>{/each}
          {/each}
        </section>
      {:else}
        <div class="empty-state"><h3>Nothing to do</h3><p>Add a task above, or type <code>- [ ]</code> in any note.</p></div>
      {/each}

      <!-- Completed-task drawer (BUILD-PLAN 8B.3) -->
      <section class="drawer">
        <button class="drawer-toggle" onclick={() => (showDone = !showDone)}>
          <Icon name={showDone ? 'chevron-down' : 'chevron-right'} size={13} /> Completed <span class="faint">{done.length}</span>
        </button>
        {#if showDone}{#each done as t (t.id)}<TaskRow task={t} compact />{/each}{/if}
      </section>
    {:else if mode === 'notes'}
      {#each inlineGroups as g (g.noteId)}
        <section>
          <h2 class="label">
            <button class="note-jump" onclick={(e) => openNode(g.noteId, whereFrom(e), g.noteTitle)}><Icon name="file-text" size={13} /> {g.noteTitle}</button>
            <span class="faint">{g.items.length}</span>
          </h2>
          <div class="inline-list">
            {#each g.items as item (`${item.noteId}:${item.taskId ?? item.line}:${item.text}`)}
              <div class="inline-row">
                <input type="checkbox" aria-label={item.text} checked={item.checked} onchange={(e) => toggleInline(item, (e.target as HTMLInputElement).checked)} />
                <button class="inline-text" onclick={(e) => openNode(item.noteId, whereFrom(e), item.noteTitle)}>{item.text}</button>
              </div>
            {/each}
          </div>
        </section>
      {:else}
        <div class="empty-state"><h3>{inlineLoading ? 'Scanning notes…' : 'No open checkboxes in notes'}</h3><p>Type <code>- [ ]</code> in any note and it will show up here, while staying inside its note.</p></div>
      {/each}

      <section class="drawer">
        <button class="drawer-toggle" onclick={() => (showDone = !showDone)}>
          <Icon name={showDone ? 'chevron-down' : 'chevron-right'} size={13} /> Completed in notes <span class="faint">{doneInline.length}</span>
        </button>
        {#if showDone}
          <div class="inline-list">
            {#each doneInline.slice(0, 200) as item (`${item.noteId}:${item.taskId ?? item.line}:${item.text}`)}
              <div class="inline-row done">
                <input type="checkbox" aria-label={item.text} checked={item.checked} onchange={(e) => toggleInline(item, (e.target as HTMLInputElement).checked)} />
                <button class="inline-text" onclick={(e) => openNode(item.noteId, whereFrom(e), item.noteTitle)}>{item.text}</button>
                <span class="faint inline-src">{item.noteTitle}</span>
              </div>
            {/each}
          </div>
        {/if}
      </section>
    {:else}
      <div class="board">
        {#each columns as [name, list] (name)}
          <div class="column" role="list" ondragover={(e) => e.preventDefault()} ondrop={() => dropOn(name)}>
            <h2 class="label">{name} <span class="faint">{list.length}</span></h2>
            {#each list as t (t.id)}
              <div class="card" role="listitem"><TaskRow task={t} compact draggable ondragstart={() => (dragId = t.id)} /></div>
            {/each}
          </div>
        {/each}
      </div>
    {/if}
  </div>
</div>

<style>
  .phone-task-options { display: none; }
  .view { flex: 1; padding: 0 24px; }
  .inner { max-width: 920px; margin: 0 auto; padding: 24px 0 80px; }
  .inner.wide { max-width: none; }
  header { display: flex; align-items: center; justify-content: space-between; gap: 12px; flex-wrap: wrap; }
  h1 { font: 700 28px/1.2 var(--font-display); }
  .controls { display: flex; flex-wrap: wrap; gap: 6px; align-items: center; min-width: 0; max-width: 100%; }
  .controls .input { height: 30px; width: auto; max-width: 100%; min-width: 0; font-size: var(--fs-base); }
  .seg { display: inline-flex; border: 1px solid var(--line-strong); border-radius: var(--radius); overflow: hidden; }
  .seg button { border: 0; background: none; color: var(--text-muted); padding: 6px 10px; display: inline-flex; align-items: center; gap: 5px; font-size: var(--fs-sm); }
  .seg button.on { background: var(--accent-wash); color: var(--accent); }
  .badge-n { font: 700 11px/1 var(--font-mono); padding: 1px 5px; border-radius: 999px; background: var(--bg-raised); color: var(--text-soft); }
  .note-jump { display: inline-flex; align-items: center; gap: 6px; border: 0; background: none; padding: 0; color: var(--text); font: inherit; cursor: pointer; }
  .note-jump:hover { color: var(--accent); text-decoration: underline; }
  .inline-list { display: grid; gap: 2px; }
  .inline-row { display: flex; align-items: center; gap: 10px; padding: 6px 8px; border-radius: var(--radius); }
  .inline-row:hover { background: var(--bg-hover); }
  .inline-row input[type='checkbox'] { width: 16px; height: 16px; flex: none; cursor: pointer; }
  .inline-text { flex: 1; text-align: left; border: 0; background: none; padding: 0; color: var(--text); font: var(--fs-md)/1.4 var(--font-body); cursor: pointer; }
  .inline-row.done .inline-text { text-decoration: line-through; color: var(--text-muted); }
  .inline-src { font-size: var(--fs-xs); white-space: nowrap; }
  section { margin-top: 16px; }
  h2 { margin: 0 0 4px 4px; }
  h2.danger { color: var(--danger); }
  .sub { margin-left: 24px; }
  .drawer { border-top: 1px solid var(--line); padding-top: 10px; margin-top: 32px; }
  .drawer-toggle { display: flex; gap: 6px; align-items: center; border: 0; background: none; color: var(--text-muted); font-weight: 600; padding: 4px; }
  .board { display: grid; grid-auto-flow: column; grid-auto-columns: minmax(260px, 1fr); gap: 12px; margin-top: 12px; overflow-x: auto; align-items: start; }
  .column { background: var(--bg-raised); border: 1px solid var(--line); border-radius: var(--radius); padding: 10px; min-height: 200px; }
  .column h2 { text-transform: uppercase; }
  /* Board cards are narrow: the title gets the whole first line and the chips move below it. */
  .card :global(.task) { flex-wrap: wrap; row-gap: 4px; }
  .card :global(.task .title) { flex: 1 1 0; white-space: normal; }
  .card :global(.task .chips) { order: 1; flex-basis: 100%; flex-wrap: wrap; padding-left: 24px; }
  .card { background: var(--bg); border: 1px solid var(--line); border-radius: var(--radius); margin-bottom: 6px; }
  code { color: var(--accent); }
</style>
