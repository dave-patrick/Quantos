<script lang="ts">
  import { onMount } from 'svelte';
  import { api } from '../lib/api';
  import { app } from '../lib/state.svelte';
  import { layout } from '../lib/layout.svelte';
  import Icon from './Icon.svelte';
  import ServerMcpSettings from './ServerMcpSettings.svelte';
  import LocalConnections from './LocalConnections.svelte';
  import HttpMcpSettings from './HttpMcpSettings.svelte';
  import { isAndroidClient } from '../lib/platform';

  /** Settings › MCP: the Model Context Protocol server and how to point an agent at it. */
  interface McpInfo {
    program: string | null;
    savedProgram?: string;
    keepRunning: boolean;
    startOnSignIn: boolean;
    canStartOnSignIn: boolean;
    backgroundRunning: boolean;
    args: string[];
    clientData: string;
    tools: { name: string; description: string }[];
    configs: Record<string, Record<string, unknown>>;
  }

  interface McpDiagEntry {
    timestamp: string;
    agent: string;
    transport: string;
    tool: string;
    ok: boolean;
    durationMs: number;
    error?: string | null;
  }

  let info = $state<McpInfo | null>(null);
  let diagnostics = $state<McpDiagEntry[]>([]);
  let diagLoading = $state(false);
  let agent = $state('my-agent');
  let program = $state('');
  let saved = $state('');
  let keepRunning = $state(true);
  let startOnSignIn = $state(false);
  let busy = $state(false);
  let bgBusy = $state(false);
  let open = $state<string | null>('claudeDesktop');

  async function load() {
    const data = await api.get<McpInfo>('mcp?agent=' + encodeURIComponent(agent));
    info = data;
    if (saved === '' && program === '' && data.savedProgram) {
      program = data.savedProgram;
      saved = data.savedProgram;
    }
    keepRunning = data.keepRunning ?? true;
    startOnSignIn = data.startOnSignIn ?? false;
  }
  async function loadDiagnostics() {
    diagLoading = true;
    try { diagnostics = await api.get<McpDiagEntry[]>('mcp/diagnostics'); }
    catch { /* ignore on older backend */ }
    finally { diagLoading = false; }
  }

  async function clearDiagnostics() {
    try {
      await api.del('mcp/diagnostics');
      diagnostics = [];
      app.toast('MCP diagnostics cleared.', 'ok');
    } catch (e) { app.error(e); }
  }

  onMount(() => {
    if (!isAndroidClient) {
      load().catch((e) => app.error(e));
      loadDiagnostics();
    }
  });

  const clients = [
    { key: 'claudeDesktop', name: 'Claude Desktop', where: 'claude_desktop_config.json' },
    { key: 'claudeCode', name: 'Claude Code', where: 'a command you run once' },
    { key: 'cursor', name: 'Cursor', where: '.cursor/mcp.json' },
    { key: 'codex', name: 'Codex', where: '.codex/config.toml' },
    { key: 'opencode', name: 'OpenCode', where: 'opencode.jsonc' }
  ];

  const json = (key: string) => JSON.stringify(info?.configs?.[key] ?? {}, null, 2);
  const ps = (text: string) => "'" + text.replaceAll("'", "''") + "'";
  const pairingCommand = () => info ? `& ${ps(info.program ?? 'quantos-cli')} status --agent ${ps(agent)} --client-data ${ps(info.clientData)}` : '';

  async function copy(text: string, what: string) {
    try {
      await navigator.clipboard.writeText(text);
      app.toast(`${what} copied to the clipboard.`, 'ok');
    } catch (e) { app.error(e); }
  }

  async function saveProgram() {
    busy = true;
    try {
      await api.put('mcp/settings', { program: program.trim() });
      saved = program.trim();
      await load();
      app.toast('Saved. The settings below now use this program.', 'ok');
    } catch (e) { app.error(e); }
    finally { busy = false; }
  }

  async function toggleKeepRunning() {
    bgBusy = true;
    const next = keepRunning;
    try {
      await api.put('mcp/settings', { keepRunning: next });
      await load();
      app.toast(next
        ? 'The local MCP server will stay running after Quantos closes.'
        : 'The local MCP server will stop when Quantos exits.', 'ok');
    } catch (e) {
      keepRunning = info?.keepRunning ?? true;
      app.error(e);
    } finally { bgBusy = false; }
  }

  async function toggleStartOnSignIn() {
    bgBusy = true;
    const next = startOnSignIn;
    try {
      await api.put('mcp/settings', { startOnSignIn: next });
      await load();
      app.toast(next
        ? 'The background MCP server will start automatically when you sign in to Windows.'
        : 'Removed the background MCP server from Windows sign-in startup.', 'ok');
    } catch (e) {
      startOnSignIn = info?.startOnSignIn ?? false;
      app.error(e);
    } finally { bgBusy = false; }
  }

  function useDetected() {
    if (!info?.program) return;
    program = info.program;
  }
</script>

<h2>MCP</h2>
<ServerMcpSettings />
{#if !isAndroidClient}
<h3>Local MCP</h3>
<p class="faint intro">
  MCP (Model Context Protocol) is how an AI agent reaches Quantos: it gets the same tools you use,
  to read and change your notes. Approve its first connection in the native prompt; it starts with
  read access, and you
  decide in
  <button class="link" onclick={() => layout.open({ kind: 'settings', title: 'Settings', arg: 'plugins' }, 'current')}>Settings › Plugins &amp; permissions</button>
  what else it may do.
</p>

<LocalConnections />
<HttpMcpSettings />

{#if info}
  <h3>Background server</h3>
  <label class="toggle">
    <input type="checkbox" bind:checked={keepRunning} disabled={bgBusy} onchange={toggleKeepRunning} />
    <span>Keep MCP server running when Quantos closes</span>
  </label>
  <p class="faint">
    Runs the local backend in the background so stdio (<code>quantos-cli mcp</code>) and HTTP MCP clients keep working after you close the app.
    {info.backgroundRunning ? 'Currently running as a standalone background server.' : 'Will hand off to the background server when you close Quantos.'}
    Use <strong>Exit and stop MCP server</strong> from the system tray to stop both.
  </p>

  <label class="toggle">
    <input type="checkbox" bind:checked={startOnSignIn} disabled={bgBusy || !info.canStartOnSignIn} onchange={toggleStartOnSignIn} />
    <span>Start background server when I sign in to Windows</span>
  </label>
  <p class="faint">
    {#if info.canStartOnSignIn}
      Launches the background server windowlessly at sign-in so HTTP MCP works even before you open Quantos.
    {:else}
      Available when running from the packaged Windows application folder.
    {/if}
  </p>

  <h3>Set up</h3>
  <p class="faint">
    Pair once in PowerShell while Quantos is open. Match the code in the native Quantos prompt,
    then copy the configuration below into your agent. Once paired, <code>quantos-cli</code> automatically
    starts the background server if Quantos is closed.
  </p>

  <div class="field">
    <span>Agent name</span>
    <input class="input" aria-label="Agent name" bind:value={agent} onchange={() => load().catch((e) => app.error(e))} />
    <span class="faint">what this agent is called in the permissions list</span>
  </div>

  <div class="field">
    <span>Program</span>
    <input class="input" aria-label="Program path" bind:value={program} placeholder={info.program ?? 'quantos-cli.exe'} />
    <span class="faint">{info.program ? 'found' : 'not found next to the app'}</span>
  </div>
  <div class="row">
    <button class="btn primary" disabled={busy || program.trim() === saved} onclick={saveProgram}>Save program</button>
    {#if info.program && program.trim() !== info.program}<button class="btn" onclick={useDetected}>Use the one next to the app</button>{/if}
  </div>

  <pre class="code">{pairingCommand()}</pre>
  <div class="row"><button class="btn" onclick={() => copy(pairingCommand(), 'Pairing command')}><Icon name="copy" size={14} /> Copy pairing command</button></div>

  <h3>Configuration</h3>
  <div class="tabs" role="tablist" aria-label="Agent">
    {#each clients as c (c.key)}
      <button role="tab" aria-selected={open === c.key} class:on={open === c.key} onclick={() => (open = c.key)}>{c.name}</button>
    {/each}
  </div>
  {#each clients as c (c.key)}
    {#if open === c.key}
      <p class="faint">Put this in {c.where}:</p>
      <pre class="code">{json(c.key)}</pre>
      <div class="row"><button class="btn" onclick={() => copy(json(c.key), c.name + ' settings')}><Icon name="copy" size={14} /> Copy</button></div>
    {/if}
  {/each}

  <h3>Diagnostics</h3>
  <p class="faint">Recent tool calls made over the local MCP endpoint, including errors and duration.</p>
  <div class="row">
    <button class="btn" disabled={diagLoading} onclick={loadDiagnostics}>{diagLoading ? 'Refreshing…' : 'Refresh'}</button>
    {#if diagnostics.length}<button class="btn ghost" onclick={clearDiagnostics}>Clear log</button>{/if}
  </div>
  {#if diagnostics.length}
    <ul class="diag-list">
      {#each diagnostics.slice(0, 30) as d (d.timestamp + d.tool + d.agent)}
        <li class:err={!d.ok}>
          <span class="diag-status" class:ok={d.ok}>{d.ok ? 'OK' : 'ERR'}</span>
          <code>{d.tool}</code>
          <span class="faint">{d.agent} ({d.transport}) · {d.durationMs} ms</span>
          <span class="faint diag-time">{new Date(d.timestamp).toLocaleTimeString()}</span>
          {#if d.error}<div class="diag-err">{d.error}</div>{/if}
        </li>
      {/each}
    </ul>
  {:else}
    <p class="faint">No recent MCP calls recorded in this session.</p>
  {/if}

  <h3>What the agent can do</h3>
  <ul class="tools">
    {#each info.tools as t (t.name)}
      <li><code>{t.name}</code><span class="faint">{t.description}</span></li>
    {/each}
  </ul>
  <p class="faint">
    The full guide, with examples for Python frameworks and plain function calling, is in
    <button class="link" onclick={() => layout.open({ kind: 'help', title: 'Help', arg: 'agents' }, 'current')}>Help › AI agents</button>.
  </p>
{:else}
  <p class="faint">Loading…</p>
{/if}

{/if}

<style>
  h2 { font: 700 24px/1.2 var(--font-display); margin-bottom: 8px; }
  h3 { font: 700 var(--fs-lg)/1.3 var(--font-display); margin: 24px 0 6px; }
  .intro { max-width: 60ch; margin-bottom: 12px; }
  .toggle { display: flex; align-items: center; gap: 10px; margin: 12px 0 4px; font-weight: 600; cursor: pointer; }
  .toggle input { width: 18px; height: 18px; flex-shrink: 0; }
  .field { display: flex; align-items: center; gap: 8px; margin: 8px 0; flex-wrap: wrap; }
  .field > span:first-child { min-width: 96px; color: var(--text-soft); font-size: var(--fs-base); }
  .field .input { flex: 1; min-width: 220px; }
  .row { display: flex; gap: 8px; align-items: center; margin: 8px 0 12px; }
  .tabs { display: flex; gap: 4px; flex-wrap: wrap; margin: 6px 0 10px; }
  .tabs button { padding: 6px 10px; border: 1px solid var(--line); border-radius: var(--radius); background: transparent; color: var(--text-soft); font-size: var(--fs-base); }
  .tabs button.on { border-color: var(--accent); color: var(--accent); }
  .code { margin: 0; padding: 10px 12px; border-radius: var(--radius); background: var(--bg-raised); border: 1px solid var(--line); font: var(--fs-sm)/1.5 var(--font-mono); color: var(--text-soft); overflow-x: auto; white-space: pre; }
  .tools { list-style: none; margin: 0; padding: 0; display: grid; gap: 6px; }
  .tools li { display: grid; grid-template-columns: 190px 1fr; gap: 10px; align-items: baseline; }
  .tools code { font: var(--fs-sm) var(--font-mono); color: var(--accent); }
  .tools span { font-size: var(--fs-base); }
  .diag-list { list-style: none; margin: 0 0 12px; padding: 0; display: grid; gap: 4px; max-height: 260px; overflow: auto; }
  .diag-list li { display: flex; flex-wrap: wrap; align-items: baseline; gap: 8px; padding: 6px 8px; border-radius: var(--radius); background: var(--bg-raised); border: 1px solid var(--line); font-size: var(--fs-sm); }
  .diag-list li.err { border-color: var(--danger, #c44); }
  .diag-status { font-weight: 700; font-size: 11px; padding: 1px 5px; border-radius: 4px; background: var(--danger, #c44); color: #fff; }
  .diag-status.ok { background: var(--ok, #3b8a57); }
  .diag-time { margin-left: auto; }
  .diag-err { width: 100%; color: var(--danger, #e06c75); font-family: var(--font-mono); font-size: var(--fs-xs, 12px); }
  .link { border: 0; background: none; padding: 0; color: var(--accent); text-decoration: underline; cursor: pointer; font: inherit; }
</style>
