// @vitest-environment happy-dom
import { describe, expect, it, vi, beforeEach } from 'vitest';

vi.mock('../src/lib/api', () => ({
  api: { get: vi.fn(), post: vi.fn(), put: vi.fn(), patch: vi.fn(), del: vi.fn() }
}));

import { layout } from '../src/lib/layout.svelte';
import { openNode } from '../src/lib/links.svelte';

describe('opening a note while Notes browser is in a split pane', () => {
  beforeEach(() => {
    layout.panes = [
      { id: 'p1', tabs: [], active: null, back: [], forward: [], tabSide: 'top' },
      { id: 'p2', tabs: [], active: null, back: [], forward: [], tabSide: 'top' }
    ];
    layout.split = 'vertical';
    layout.activePane = 0;
  });

  it('opens notes in the other pane instead of replacing the Notes browser', async () => {
    await layout.open({ kind: 'notes', title: 'Notes' }, 'current');
    expect(layout.panes[0].active).toBe('notes::');
    expect(layout.panes[1].tabs).toHaveLength(0);

    await openNode('01JQEXAMP0E000000000000030', 'current', 'Image_Generation');

    // Notes browser stays intact in pane 0; the note opens in pane 1 (the 3rd area from the left).
    expect(layout.panes[0].active).toBe('notes::');
    expect(layout.panes[1].active).toBe('node:01JQEXAMP0E000000000000030:');
    expect(layout.activePane).toBe(1);

    // Clicking another note in pane 0 replaces the unpinned note in pane 1 rather than piling up tabs.
    layout.activePane = 0;
    await openNode('01JQEXAMP0E000000000000031', 'current', 'Index');
    expect(layout.panes[0].active).toBe('notes::');
    expect(layout.panes[1].active).toBe('node:01JQEXAMP0E000000000000031:');
    expect(layout.panes[1].tabs).toHaveLength(1);
  });
});
