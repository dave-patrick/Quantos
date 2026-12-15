/**
 * Whiteboards (Release 1.2). A whiteboard is a note (`type: canvas`) whose body holds one fenced
 * ```canvas block in the JSON Canvas 1.0 format (jsoncanvas.org), so it can be read by other tools.
 * Cards for notes keep the note's id (`node`) as well as its path, so they survive renames and moves.
 */
export type Side = 'top' | 'right' | 'bottom' | 'left';
export interface CanvasNode {
  id: string;
  type: 'text' | 'file' | 'link' | 'group';
  x: number; y: number; width: number; height: number;
  color?: string;
  text?: string;          // text cards (Markdown)
  file?: string;          // file cards: vault path
  node?: string;          // file cards: Quantos note id
  url?: string;           // link cards
  compact?: boolean;      // link cards: compact button-mark style
  label?: string;         // groups
}
export interface CanvasEdge { id: string; fromNode: string; toNode: string; fromSide?: Side; toSide?: Side; toEnd?: 'arrow' | 'none'; label?: string; color?: string }
export interface Canvas { nodes: CanvasNode[]; edges: CanvasEdge[] }

const FENCE = /```canvas[ \t]*\r?\n([\s\S]*?)\r?\n```/;

export const COLORS: Record<string, string> = { '1': '#ff8a8a', '2': '#f4b35e', '3': '#f4e06a', '4': '#7fd8a6', '5': '#78d3e8', '6': '#b49cff' };

export function emptyCanvas(): Canvas { return { nodes: [], edges: [] }; }

export function parseCanvas(body: string): { canvas: Canvas; error: string | null } {
  const m = FENCE.exec(body);
  if (!m) return { canvas: emptyCanvas(), error: null };
  try {
    const data = JSON.parse(m[1]);
    const nodes = (Array.isArray(data.nodes) ? data.nodes : []).filter((n: CanvasNode) => n && typeof n.id === 'string' && ['text', 'file', 'link', 'group'].includes(n.type))
      .map((n: CanvasNode) => ({ ...n, x: +n.x || 0, y: +n.y || 0, width: Math.max(40, +n.width || 240), height: Math.max(30, +n.height || 120) }));
    const ids = new Set(nodes.map((n: CanvasNode) => n.id));
    const edges = (Array.isArray(data.edges) ? data.edges : []).filter((e: CanvasEdge) => e && ids.has(e.fromNode) && ids.has(e.toNode));
    return { canvas: { nodes, edges }, error: null };
  } catch (e) {
    return { canvas: emptyCanvas(), error: (e as Error).message };
  }
}

/** Writes the canvas back into the body, keeping any text around the block (a description, say). */
export function serializeCanvas(body: string, canvas: Canvas): string {
  const round = (n: CanvasNode) => ({ ...n, x: Math.round(n.x), y: Math.round(n.y), width: Math.round(n.width), height: Math.round(n.height) });
  const json = JSON.stringify({ nodes: canvas.nodes.map(round), edges: canvas.edges }, null, 1);
  const block = '```canvas\n' + json + '\n```';
  return FENCE.test(body) ? body.replace(FENCE, () => block) : (body.trim() ? body.trimEnd() + '\n\n' : '') + block + '\n';
}

export function newId() {
  return Array.from(crypto.getRandomValues(new Uint8Array(8)), (b) => b.toString(16).padStart(2, '0')).join('');
}

export interface Box { x: number; y: number; width: number; height: number }

/** The point on a box's side where an edge attaches. */
export function anchor(b: Box, side: Side): { x: number; y: number } {
  switch (side) {
    case 'top': return { x: b.x + b.width / 2, y: b.y };
    case 'bottom': return { x: b.x + b.width / 2, y: b.y + b.height };
    case 'left': return { x: b.x, y: b.y + b.height / 2 };
    default: return { x: b.x + b.width, y: b.y + b.height / 2 };
  }
}

/** The sides that face each other, for edges saved without sides. */
export function facing(a: Box, b: Box): [Side, Side] {
  const dx = b.x + b.width / 2 - (a.x + a.width / 2), dy = b.y + b.height / 2 - (a.y + a.height / 2);
  return Math.abs(dx) > Math.abs(dy) ? (dx > 0 ? ['right', 'left'] : ['left', 'right']) : dy > 0 ? ['bottom', 'top'] : ['top', 'bottom'];
}

/** A smooth path between two anchors, leaving and entering perpendicular to their sides. */
export function edgePath(a: { x: number; y: number }, as: Side, b: { x: number; y: number }, bs: Side): string {
  const d = Math.max(40, Math.hypot(b.x - a.x, b.y - a.y) / 3);
  const out = (p: { x: number; y: number }, s: Side) => ({ x: p.x + (s === 'right' ? d : s === 'left' ? -d : 0), y: p.y + (s === 'bottom' ? d : s === 'top' ? -d : 0) });
  const c1 = out(a, as), c2 = out(b, bs);
  return `M${a.x},${a.y} C${c1.x},${c1.y} ${c2.x},${c2.y} ${b.x},${b.y}`;
}

/** The bounding box of some cards, for "fit to screen". */
export function bounds(nodes: Box[]): Box | null {
  if (!nodes.length) return null;
  const x = Math.min(...nodes.map((n) => n.x)), y = Math.min(...nodes.map((n) => n.y));
  const r = Math.max(...nodes.map((n) => n.x + n.width)), btm = Math.max(...nodes.map((n) => n.y + n.height));
  return { x, y, width: r - x, height: btm - y };
}

/** Cards inside a group move with it. */
export function contained(group: Box, n: Box) {
  return n.x >= group.x && n.y >= group.y && n.x + n.width <= group.x + group.width && n.y + n.height <= group.y + group.height;
}

export interface CanvasExportOptions {
  transparent?: boolean;
  grid?: boolean;
  background?: string;
  cardBackground?: string;
  borderColor?: string;
  textColor?: string;
  mutedColor?: string;
  padding?: number;
  titles?: Record<string, string>;
}

function escapeXml(text: string): string {
  return text.replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;');
}

function wrapText(text: string, maxChars: number, maxLines: number): string[] {
  const lines: string[] = [];
  for (const raw of text.split(/\r?\n/)) {
    const words = raw.trim().split(/\s+/).filter(Boolean);
    if (!words.length) { lines.push(''); continue; }
    let line = words[0];
    for (let i = 1; i < words.length; i++) {
      if ((line + ' ' + words[i]).length <= maxChars) line += ' ' + words[i];
      else { lines.push(line); line = words[i]; }
      if (lines.length >= maxLines) break;
    }
    if (lines.length < maxLines) lines.push(line);
    if (lines.length >= maxLines) break;
  }
  return lines.slice(0, maxLines);
}

/**
 * Renders a JSON Canvas into a self-contained cropped SVG string (ready for PNG/WebP rasterization).
 */
export function renderCanvasToSvg(canvas: Canvas, opts: CanvasExportOptions = {}): { svg: string; width: number; height: number } | null {
  const b = bounds(canvas.nodes);
  if (!b) return null;
  const pad = opts.padding ?? 48;
  const minX = b.x - pad;
  const minY = b.y - pad - 20; // extra room for group labels above frames
  const width = Math.max(100, Math.ceil(b.width + pad * 2));
  const height = Math.max(100, Math.ceil(b.height + pad * 2 + 20));
  const bg = opts.background ?? '#202123';
  const cardBg = opts.cardBackground ?? '#2a2b2d';
  const border = opts.borderColor ?? '#4a4c52';
  const textCol = opts.textColor ?? '#e8eaed';
  const mutedCol = opts.mutedColor ?? '#9aa0a6';
  const byId = new Map(canvas.nodes.map((n) => [n.id, n]));
  const ordered = [...canvas.nodes].sort((a, b2) => Number(b2.type === 'group') - Number(a.type === 'group'));
  const col = (c?: string) => (c ? COLORS[c] ?? c : undefined);

  const parts: string[] = [
    `<svg xmlns="http://www.w3.org/2000/svg" width="${width}" height="${height}" viewBox="${minX} ${minY} ${width} ${height}">`,
    `<defs>`,
    `<marker id="arrow" viewBox="0 0 10 10" refX="9" refY="5" markerWidth="8" markerHeight="8" orient="auto-start-reverse"><path d="M0,0 L10,5 L0,10 z" fill="${mutedCol}"/></marker>`,
    opts.grid ? `<pattern id="grid" width="24" height="24" patternUnits="userSpaceOnUse"><circle cx="2" cy="2" r="1.1" fill="${mutedCol}" fill-opacity="0.28"/></pattern>` : '',
    `</defs>`
  ];
  if (!opts.transparent) parts.push(`<rect x="${minX}" y="${minY}" width="${width}" height="${height}" fill="${bg}"/>`);
  if (opts.grid) parts.push(`<rect x="${minX}" y="${minY}" width="${width}" height="${height}" fill="url(#grid)"/>`);

  // Groups/frames first
  for (const n of ordered) {
    const stroke = col(n.color) ?? border;
    if (n.type === 'group') {
      const fill = col(n.color) ? col(n.color)! : mutedCol;
      parts.push(`<rect x="${n.x}" y="${n.y}" width="${n.width}" height="${n.height}" rx="10" fill="${fill}" fill-opacity="0.08" stroke="${stroke}" stroke-width="1.5" stroke-dasharray="6 4"/>`);
      if (n.label) {
        parts.push(`<text x="${n.x + 2}" y="${n.y - 8}" fill="${col(n.color) ?? mutedCol}" font-family="system-ui, sans-serif" font-size="14" font-weight="700">${escapeXml(n.label)}</text>`);
      }
      continue;
    }
    const rx = n.type === 'link' && n.compact ? 20 : 10;
    parts.push(`<rect x="${n.x}" y="${n.y}" width="${n.width}" height="${n.height}" rx="${rx}" fill="${cardBg}" stroke="${stroke}" stroke-width="1.5"/>`);
    const maxChars = Math.max(12, Math.floor((n.width - 24) / 7.5));
    const maxLines = Math.max(1, Math.floor((n.height - 20) / 18));
    if (n.type === 'text') {
      const lines = wrapText(n.text ?? '', maxChars, maxLines);
      lines.forEach((line, idx) => {
        parts.push(`<text x="${n.x + 12}" y="${n.y + 24 + idx * 18}" fill="${textCol}" font-family="system-ui, sans-serif" font-size="13">${escapeXml(line)}</text>`);
      });
    } else if (n.type === 'file') {
      const title = (n.node && opts.titles?.[n.node]) || n.file || 'Note';
      parts.push(`<text x="${n.x + 12}" y="${n.y + 24}" fill="${stroke}" font-family="system-ui, sans-serif" font-size="13" font-weight="600">${escapeXml(title.slice(0, maxChars))}</text>`);
    } else if (n.type === 'link') {
      const label = n.url ?? '';
      let hostLabel = label;
      try { hostLabel = new URL(label).host; } catch { /* keep raw */ }
      parts.push(`<text x="${n.x + 14}" y="${n.y + (n.compact ? n.height / 2 + 5 : 24)}" fill="${stroke}" font-family="system-ui, sans-serif" font-size="13" font-weight="600">${escapeXml(hostLabel.slice(0, maxChars))}</text>`);
      if (!n.compact && n.height >= 54) {
        parts.push(`<text x="${n.x + 14}" y="${n.y + 44}" fill="${mutedCol}" font-family="ui-monospace, monospace" font-size="11">${escapeXml(label.slice(0, maxChars + 6))}</text>`);
      }
    }
  }

  // Edges
  for (const e of canvas.edges) {
    const a = byId.get(e.fromNode), b2 = byId.get(e.toNode);
    if (!a || !b2) continue;
    const [fs, ts] = facing(a, b2);
    const s1 = e.fromSide ?? fs, s2 = e.toSide ?? ts;
    const p1 = anchor(a, s1), p2 = anchor(b2, s2);
    const d = edgePath(p1, s1, p2, s2);
    const stroke = col(e.color) ?? mutedCol;
    const marker = e.toEnd === 'none' ? '' : ' marker-end="url(#arrow)"';
    parts.push(`<path d="${d}" fill="none" stroke="${stroke}" stroke-width="2"${marker}/>`);
    if (e.label) {
      const mx = (p1.x + p2.x) / 2, my = (p1.y + p2.y) / 2;
      parts.push(`<text x="${mx}" y="${my - 4}" text-anchor="middle" fill="${textCol}" font-family="system-ui, sans-serif" font-size="12">${escapeXml(e.label)}</text>`);
    }
  }

  parts.push('</svg>');
  return { svg: parts.join(''), width, height };
}
