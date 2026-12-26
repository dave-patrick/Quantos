/** Editable search results: what the page holds, and what it sends back. */
export interface Excerpt { start: number; end: number; text: string; matches: number }
export interface EditableNote { id: string; title: string; path: string; hash: string; locked: boolean; excerpts: Excerpt[]; edited: string[] }
export interface EditablePage { notes: EditableNote[]; total: number; truncated: boolean }

export const isEdited = (n: EditableNote) => n.excerpts.some((e, i) => n.edited[i] !== e.text);

/** Only the excerpts that changed, so the rest of the note isn't touched. */
export const editPayload = (notes: EditableNote[]) => notes.map((n) => ({
  id: n.id,
  hash: n.hash,
  edits: n.excerpts.flatMap((e, i) => (n.edited[i] === e.text ? [] : [{ start: e.start, end: e.end, text: n.edited[i] }]))
}));

/** How a tab says which results to open with. Kept in the tab, so it survives a restart. */
export interface EditScope { find?: string; everywhere?: boolean; ids?: string[]; from?: string }
export const editTab = (scope: EditScope) => ({ kind: 'replace' as const, title: 'Edit results', arg: 'edit:' + JSON.stringify(scope) });
export function parseEditTab(arg: string | null | undefined): EditScope | null {
  if (!arg?.startsWith('edit:')) return null;
  try { return JSON.parse(arg.slice(5)) as EditScope; } catch { return {}; }
}
