import type { EditorView } from '@codemirror/view';
import type { BlockInfo } from './editor/blockinfo';

/** The block & text menu: what the right mouse button offers in the editor. */
export interface BlockMenuState {
  open: boolean;
  x: number;
  y: number;
  /** The block the menu is about; the first of them when there are several. */
  block: BlockInfo | null;
  /** The blocks the menu works on: the ones that were selected, or just the one that was clicked. */
  blocks: BlockInfo[];
  /** The editor the menu was opened in. */
  view: EditorView | null;
  /** The document position where the menu was opened. */
  pos: number | null;
  /** Whether the editor is in raw Markdown mode. */
  raw: boolean;
}

export const editorMenu = $state<BlockMenuState>({ open: false, x: 0, y: 0, block: null, blocks: [], view: null, pos: null, raw: false });

export function openBlockMenu(x: number, y: number, blocks: BlockInfo[], view: EditorView, pos: number | null = null, raw = false) {
  editorMenu.open = true;
  editorMenu.x = x;
  editorMenu.y = y;
  editorMenu.blocks = blocks;
  editorMenu.block = blocks[0] ?? null;
  editorMenu.view = view;
  editorMenu.pos = pos;
  editorMenu.raw = raw;
}

export function closeBlockMenu() {
  editorMenu.open = false;
  editorMenu.block = null;
  editorMenu.blocks = [];
  editorMenu.view = null;
  editorMenu.pos = null;
  editorMenu.raw = false;
}
