<script lang="ts" module>
  /** One line in a context menu. */
  export interface ContextMenuItem {
    /** The text on the line. */
    label?: string;
    /** The icon in front of it. */
    icon?: string;
    /** Optional keyboard shortcut hint shown on the right. */
    shortcut?: string;
    /** Disabled items cannot be clicked and are skipped by keyboard navigation. */
    disabled?: boolean;
    /** Red, for anything destructive. */
    danger?: boolean;
    /** What the line does. */
    run?: () => void;
    /** A line between items. */
    separator?: boolean;
    /** A heading, with the items under it. */
    group?: string;
  }
</script>

<script lang="ts">
  import { menu } from '../lib/menu';
  import Icon from './Icon.svelte';

  /** The right-click menu: a list of things that can be done with whatever was clicked. */
  let {
    x,
    y,
    items,
    onclose
  }: { x: number; y: number; items: ContextMenuItem[]; onclose: () => void } = $props();

  let menuEl = $state<HTMLDivElement | null>(null);
  let pos = $derived({ left: x, top: y });

  $effect(() => {
    const el = menuEl;
    const targetX = x;
    const targetY = y;
    void items;
    if (!el) return;
    const rect = el.getBoundingClientRect();
    const pad = 8;
    const left = Math.max(pad, Math.min(targetX, window.innerWidth - rect.width - pad));
    const top = Math.max(pad, Math.min(targetY, window.innerHeight - rect.height - pad));
    pos = { left, top };
  });
</script>

<button class="backdrop" aria-label="Close menu" onclick={onclose} oncontextmenu={(e) => { e.preventDefault(); onclose(); }}></button>
<div class="menu" role="menu" tabindex="-1" bind:this={menuEl} style="left:{pos.left}px; top:{pos.top}px" use:menu={{ onclose }}>
  {#each items as item, i (i)}
    {#if item.separator}
      <hr />
    {:else if item.group}
      <div class="grouplabel">{item.group}</div>
    {:else}
      <button role="menuitem" class:danger={item.danger} disabled={item.disabled}
        onclick={() => { if (item.disabled) return; onclose(); item.run?.(); }}>
        <Icon name={item.icon ?? 'zap'} size={14} />
        <span class="label">{item.label}</span>
        {#if item.shortcut}<span class="shortcut">{item.shortcut}</span>{/if}
      </button>
    {/if}
  {/each}
</div>

<style>
  .backdrop { position: fixed; inset: 0; border: 0; background: transparent; z-index: 45; cursor: default; }
  .menu { position: fixed; z-index: 46; min-width: 210px; max-height: calc(100vh - 16px); overflow-y: auto; padding: 6px; border-radius: var(--radius); background: var(--bg-raised); border: 1px solid var(--line-strong); box-shadow: var(--shadow); display: grid; }
  .menu button { display: flex; align-items: center; gap: 8px; text-align: left; padding: 7px 10px; border: 0; border-radius: var(--radius-md); background: none; color: var(--text-soft); font-size: var(--fs-base); }
  .menu button:not(:disabled):hover { background: var(--bg-hover); color: var(--text); }
  .menu button:disabled { opacity: 0.45; cursor: default; }
  .menu button.danger:not(:disabled):hover { color: var(--danger); }
  .label { flex: 1; }
  .shortcut { margin-left: 16px; font: 500 var(--fs-xs)/1 var(--font-mono); color: var(--text-faint); }
  .grouplabel { padding: 6px 10px 2px; font: 600 var(--fs-xs)/1 var(--font-mono); letter-spacing: .08em; text-transform: uppercase; color: var(--text-faint); }
  hr { border: 0; border-top: 1px solid var(--line); margin: 4px 0; }
</style>
