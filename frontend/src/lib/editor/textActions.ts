import { syntaxTree } from '@codemirror/language';
import type { EditorState } from '@codemirror/state';
import type { EditorView } from '@codemirror/view';
import { bridge, isNativeClient } from '../platform';

const SCHEME_URL = /^(https?:\/\/|mailto:)\S+$/i;
const WWW_URL = /^www\.\S+\.\S+$/i;
const MD_LINK = /^\[[^\]]*\]\(((?:https?:\/\/|mailto:|www\.)[^)\s]+)\)$/i;
const INLINE_MD_LINK = /(?<!!)\[([^\]]+)\]\(((?:https?:\/\/|mailto:|www\.)[^)\s]+)\)/gi;
const BARE_URL = /\b(?:https?:\/\/|mailto:|www\.)[^\s<>"'`\]]+/gi;
const TRAILING_PUNCT = /[.,;:!?]+$/;

/** Normalizes a candidate URL (adding https:// for bare www. links) and validates its scheme. */
export function normalizeExternalUrl(raw: string): string | null {
  let cleaned = raw.trim().replace(/^[<("']+|[>)"']+$/g, '');
  if (!cleaned) return null;
  if (!/^(https?:\/\/|mailto:)/i.test(cleaned)) {
    if (!WWW_URL.test(cleaned)) return null;
    cleaned = 'https://' + cleaned;
  }
  return /^(https?:\/\/|mailto:)/i.test(cleaned) ? cleaned : null;
}

/** Strips unbalanced trailing punctuation from a bare URL match in prose. */
function trimBareUrl(raw: string): string {
  let out = raw.replace(TRAILING_PUNCT, '');
  while (out.endsWith(')')) {
    const opens = (out.match(/\(/g) ?? []).length;
    const closes = (out.match(/\)/g) ?? []).length;
    if (closes <= opens) break;
    out = out.slice(0, -1).replace(TRAILING_PUNCT, '');
  }
  return out;
}

/** Extracts an external URL from selected text (either a bare URL or a Markdown link). */
export function extractUrlFromText(text: string): string | null {
  const trimmed = text.trim();
  if (!trimmed || /\n/.test(trimmed)) return null;
  const md = MD_LINK.exec(trimmed);
  if (md) return normalizeExternalUrl(md[1]);
  const unwrapped = trimmed.replace(/^<(.+)>$/, '$1').trim();
  if (SCHEME_URL.test(unwrapped) || WWW_URL.test(unwrapped)) {
    return normalizeExternalUrl(trimBareUrl(unwrapped));
  }
  return null;
}

/** Finds all external links (Markdown or bare URLs) on a line, with their document ranges. */
export function findLinksOnLine(lineFrom: number, lineText: string): { from: number; to: number; href: string; isMarkdown: boolean; labelFrom: number; labelTo: number }[] {
  const out: { from: number; to: number; href: string; isMarkdown: boolean; labelFrom: number; labelTo: number }[] = [];
  const covered: [number, number][] = [];

  INLINE_MD_LINK.lastIndex = 0;
  for (const m of lineText.matchAll(INLINE_MD_LINK)) {
    const idx = m.index!;
    const from = lineFrom + idx;
    const to = from + m[0].length;
    const href = normalizeExternalUrl(m[2]);
    if (!href) continue;
    covered.push([idx, idx + m[0].length]);
    out.push({ from, to, href, isMarkdown: true, labelFrom: from + 1, labelTo: from + 1 + m[1].length });
  }

  BARE_URL.lastIndex = 0;
  for (const m of lineText.matchAll(BARE_URL)) {
    const idx = m.index!;
    const trimmed = trimBareUrl(m[0]);
    if (!trimmed) continue;
    const endIdx = idx + trimmed.length;
    // Skip URLs inside Markdown link syntax [text](url) or ![alt](url) or relative links
    const before = idx > 0 ? lineText[idx - 1] : '';
    if (before === '(' && lineText.slice(0, idx).includes('](')) continue;
    if (covered.some(([s, e]) => idx < e && endIdx > s)) continue;
    const href = normalizeExternalUrl(trimmed);
    if (!href) continue;
    const from = lineFrom + idx;
    const to = lineFrom + endIdx;
    out.push({ from, to, href, isMarkdown: false, labelFrom: from, labelTo: to });
  }

  out.sort((a, b) => a.from - b.from);
  return out;
}

/** Returns true if the position is inside a code block or inline code. */
export function isInCode(state: EditorState, pos: number): boolean {
  let node: ReturnType<ReturnType<typeof syntaxTree>['resolveInner']> | null = syntaxTree(state).resolveInner(pos, 1);
  for (; node; node = node.parent) {
    if (/Code|CodeBlock|FencedCode|InlineCode|CodeText/.test(node.name)) return true;
  }
  return false;
}

/** Finds an external URL at a specific document position (cursor or right-click). */
export function urlAtPos(state: EditorState, pos: number): string | null {
  const line = state.doc.lineAt(pos);
  for (const link of findLinksOnLine(line.from, line.text)) {
    if (pos >= link.from && pos <= link.to) return link.href;
  }
  return null;
}

/** Opens an external HTTP(S) or mailto URL safely on native clients and browsers. */
export function openExternalUrl(url: string): boolean {
  const normalized = normalizeExternalUrl(url);
  if (!normalized) return false;
  if (isNativeClient) bridge.send({ type: 'open-external', url: normalized });
  else window.open(normalized, '_blank', 'noopener');
  return true;
}

/** Toggles an inline Markdown wrapper (e.g. **, *, `, ~~) around the main selection. */
export function toggleInlineWrap(view: EditorView, marker: string) {
  const { from, to } = view.state.selection.main;
  if (from === to) return;
  const doc = view.state.doc;
  const len = marker.length;
  const selected = doc.sliceString(from, to);

  // Case 1: markers are just outside the selection
  const before = from >= len ? doc.sliceString(from - len, from) : '';
  const after = to + len <= doc.length ? doc.sliceString(to, to + len) : '';
  if (before === marker && after === marker && !(marker === '*' && doc.sliceString(from - 2, from) === '**' && doc.sliceString(to, to + 2) === '**')) {
    view.dispatch({
      changes: [{ from: from - len, to: from, insert: '' }, { from: to, to: to + len, insert: '' }],
      selection: { anchor: from - len, head: to - len },
      userEvent: 'input.format'
    });
    view.focus();
    return;
  }

  // Case 2: markers are included inside the selection
  if (selected.length >= len * 2 && selected.startsWith(marker) && selected.endsWith(marker) && !(marker === '*' && selected.startsWith('**') && selected.endsWith('**'))) {
    const inner = selected.slice(len, -len);
    view.dispatch({
      changes: { from, to, insert: inner },
      selection: { anchor: from, head: from + inner.length },
      userEvent: 'input.format'
    });
    view.focus();
    return;
  }

  // Case 3: wrap selection
  view.dispatch({
    changes: { from, to, insert: marker + selected + marker },
    selection: { anchor: from + len, head: to + len },
    userEvent: 'input.format'
  });
  view.focus();
}

/** Wraps the main selection as a Markdown link [text](url). */
export function wrapAsMarkdownLink(view: EditorView) {
  const { from, to } = view.state.selection.main;
  if (from === to) return;
  const selected = view.state.sliceDoc(from, to);
  const url = extractUrlFromText(selected);
  if (url) {
    const insert = `[link](${url})`;
    view.dispatch({
      changes: { from, to, insert },
      selection: { anchor: from + 1, head: from + 5 },
      userEvent: 'input.format'
    });
  } else {
    const insert = `[${selected}](url)`;
    view.dispatch({
      changes: { from, to, insert },
      selection: { anchor: from + selected.length + 3, head: from + selected.length + 6 },
      userEvent: 'input.format'
    });
  }
  view.focus();
}
