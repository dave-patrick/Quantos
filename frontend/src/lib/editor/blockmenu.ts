import { Prec, type Extension } from '@codemirror/state';
import { EditorView, keymap } from '@codemirror/view';
import { blockAt } from './blockinfo';
import { inSelection, selectionBlocks } from './blockselect';
import { openBlockMenu } from '../editorMenu.svelte';

/**
 * The right mouse button on text or a block: offers clipboard, link, formatting, and block actions.
 * When blocks are selected, block actions work on all of them. The keyboard way in is Shift+F10.
 */
export function blockMenu(options: { raw?: boolean } = {}): Extension {
  const raw = !!options.raw;
  return [
    EditorView.domEventHandlers({
      contextmenu(event, view) {
        const pos = view.posAtCoords({ x: event.clientX, y: event.clientY });
        if (pos === null) return false;
        event.preventDefault();
        const insideSelection = view.state.selection.ranges.some((r) => !r.empty && pos >= r.from && pos <= r.to);
        if (!insideSelection) {
          view.dispatch({ selection: { anchor: pos } });
        }
        const selected = !raw && inSelection(view.state, pos) ? selectionBlocks(view.state) : [];
        const blocks = raw ? [] : (selected.length ? selected : [blockAt(view.state, pos)]);
        openBlockMenu(event.clientX, event.clientY, blocks, view, pos, raw);
        view.focus();
        return true;
      }
    }),
    Prec.high(keymap.of([{ key: 'Shift-F10', run: (view) => { openBlockMenuAtCursor(view, raw); return true; } }]))
  ];
}

/** Opens the menu for the text/block at the cursor, for the keyboard. */
export function openBlockMenuAtCursor(view: EditorView, raw = false) {
  const pos = view.state.selection.main.head;
  const coords = view.coordsAtPos(pos);
  const selected = raw ? [] : selectionBlocks(view.state);
  const blocks = raw ? [] : (selected.length ? selected : [blockAt(view.state, pos)]);
  openBlockMenu(coords?.left ?? 0, coords?.bottom ?? 0, blocks, view, pos, raw);
}
