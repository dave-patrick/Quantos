/**
 * Speed limits for the real interface.
 *
 *   pwsh tools/dev/start.ps1        # test vault, backend, headless Edge
 *   node tools/dev/speed.mjs        # exits 1 when a limit is missed; --report only prints
 *
 * Makes a long note in the test vault, opens it, and times what a person would notice. Never point
 * the harness at the owner's vault. Against the Vite server, start-up includes unbundled modules, so
 * that limit is only checked when the page is the backend's own built frontend.
 */
const LIMITS = {
  'open the app (ms)': 6000,
  'open a long note (ms)': 2500,
  'typing, typical key (ms)': 50,
  'typing, slowest 5% (ms)': 120,
  'scrolling, slowest 5% of frames (ms)': 60
};
const reportOnly = process.argv.includes('--report');
const port = process.argv.find((a) => /^\d+$/.test(a)) ?? '9333';
const sleep = (ms) => new Promise((r) => setTimeout(r, ms));

const tabs = await fetch(`http://127.0.0.1:${port}/json/list`).then((r) => r.json()).catch(() => []);
const page = tabs.find((t) => t.type === 'page' && /127\.0\.0\.1|localhost/.test(t.url));
if (!page) { console.error('Quantos is not open in the harness. Run: pwsh tools/dev/start.ps1'); process.exit(2); }
const ws = new WebSocket(page.webSocketDebuggerUrl);
await new Promise((r) => ws.addEventListener('open', r, { once: true }));
let id = 0;
const waiting = new Map();
ws.addEventListener('message', (ev) => { const m = JSON.parse(ev.data); waiting.get(m.id)?.(m.result); waiting.delete(m.id); });
const send = (method, params = {}) => new Promise((r) => { waiting.set(++id, r); ws.send(JSON.stringify({ id, method, params })); });
const evaluate = async (expression) => {
  const r = await send('Runtime.evaluate', { expression, awaitPromise: true, returnByValue: true });
  if (r?.exceptionDetails) throw new Error(r.exceptionDetails.exception?.description ?? r.exceptionDetails.text);
  return r?.result?.value;
};
async function until(expression, what, limit = 30000) {
  const start = performance.now();
  while (!(await evaluate(expression).catch(() => false))) {
    if (performance.now() - start > limit) throw new Error('did not happen: ' + what);
    await sleep(20);
  }
  return performance.now() - start;
}
const key = async (k, modifiers = 0) => {
  const code = k.length === 1 ? 'Key' + k.toUpperCase() : k;
  const vk = k === 'Enter' ? 13 : k.toUpperCase().charCodeAt(0);
  await send('Input.dispatchKeyEvent', { type: 'keyDown', key: k, code, modifiers, windowsVirtualKeyCode: vk });
  await send('Input.dispatchKeyEvent', { type: 'keyUp', key: k, code, modifiers, windowsVirtualKeyCode: vk });
};

const measured = {};
const title = 'Speed check ' + Date.now();
const body = Array.from({ length: 700 }, (_, i) => `## Section ${i}\n\nSome *plain* text with **bold** words, long enough to wrap over more than one line on most screens, as real notes do.\n\n- one\n- [ ] two\n\n\`\`\`js\nconst a = ${i}\n\`\`\`\n`).join('\n');
const made = await evaluate(`(async () => {
  const r = await fetch('/api/nodes', { method: 'POST', headers: { 'Content-Type': 'application/json', 'X-Quantos-Request': '1' }, body: JSON.stringify(${JSON.stringify({ title, body })}) });
  return { status: r.status, text: (await r.text()).slice(0, 300) };
})()`);
if (made.status >= 300) { console.error(`Could not make the test note (${made.status}): ${made.text}`); process.exit(2); }

await send('Page.enable');
const reloaded = performance.now();
await evaluate('window.__old = true');
await send('Page.reload', { ignoreCache: true });
await until(`!window.__old && !!document.querySelector('nav, aside') && document.body.innerText.length > 40`, 'the app loaded');
measured['open the app (ms)'] = performance.now() - reloaded;
await sleep(1500);

await key('k', 2);
await sleep(400);
await send('Input.insertText', { text: title });
await until(`document.body.innerText.includes(${JSON.stringify(title)})`, 'quick open found the note');
await sleep(500);
const pressed = performance.now();
await key('Enter');
await until(`[...document.querySelectorAll('.cm-content')].some((e) => e.innerText.includes('Section 0'))`, 'the note opened');
measured['open a long note (ms)'] = performance.now() - pressed;
await sleep(2000);

await evaluate(`(() => {
  const el = [...document.querySelectorAll('.cm-content')].find((e) => e.innerText.includes('Section 0'));
  el.focus();
  const line = [...el.querySelectorAll('.cm-line')].find((l) => l.textContent.startsWith('Some'));
  const walker = document.createTreeWalker(line, NodeFilter.SHOW_TEXT); getSelection().collapse(walker.nextNode(), 3);
  window.__keys = [];
  el.addEventListener('beforeinput', () => { const t = performance.now(); requestAnimationFrame(() => { const c = new MessageChannel(); c.port1.onmessage = () => window.__keys.push(performance.now() - t); c.port2.postMessage(0); }); }, true);
})()`);
for (let i = 0; i < 60; i++) { await send('Input.insertText', { text: 'abcde '[i % 6] }); await sleep(60); }
const at = (list, share) => [...list].sort((a, b) => a - b)[Math.min(list.length - 1, Math.floor(list.length * share))] ?? Infinity;
const keys = await evaluate('window.__keys') ?? [];
measured['typing, typical key (ms)'] = at(keys, 0.5);
measured['typing, slowest 5% (ms)'] = at(keys, 0.95);

const frames = await evaluate(`new Promise((done) => {
  let el = [...document.querySelectorAll('.cm-content')].find((e) => e.innerText.includes('Section'));
  while (el && !(el.scrollHeight - el.clientHeight > 1000 && /auto|scroll/.test(getComputedStyle(el).overflowY))) el = el.parentElement;
  if (!el) return done([]);
  const out = []; let last = performance.now(), n = 0;
  const step = () => { const now = performance.now(); out.push(now - last); last = now; el.scrollTop += 180; ++n < 150 ? requestAnimationFrame(step) : done(out.slice(5)); };
  requestAnimationFrame(step);
})`);
measured['scrolling, slowest 5% of frames (ms)'] = at(frames, 0.95);

let slow = 0;
const built = !page.url.includes(':5173');
for (const [name, value] of Object.entries(measured)) {
  const skip = name.startsWith('open the app') && !built;
  const ok = skip || value <= LIMITS[name];
  if (!ok) slow++;
  console.log(`${ok ? 'PASS' : 'SLOW'}  ${name}: ${value.toFixed(value < 100 ? 1 : 0)}  (${skip ? 'not limited on the dev server' : 'limit ' + LIMITS[name]})`);
}
ws.close();
process.exit(slow && !reportOnly ? 1 : 0);
