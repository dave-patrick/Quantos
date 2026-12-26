# Changelog

What changed in each Quantos release. Dates are release dates; versions follow `MAJOR.MINOR.PATCH`.
The plan these releases implement is [BUILD-PLAN.md](BUILD-PLAN.md); the current state of the project
and how to work on it is [documentation/PROJECT-STATUS.md](documentation/PROJECT-STATUS.md).
Release downloads: <https://github.com/dave-patrick/Quantos/releases>.

## Unreleased

- **Edit search results in place.** *Find and replace* has an **Edit by hand** mode: every matching part of every note on one page, ready to type in. Save them together and undo them together. Links and tasks keep working, and a note that changed since the search is left alone. Open it from Search (**Edit these results**) or from a view (**Edit text**).
- **Speed limits.** Tests now fail if opening a vault, searching, querying or saving becomes slow.

## 0.3.7 - 2026-12-23

- **Inbox, capture, and query views:**
  - Added an Inbox triage view and moved Quick capture to the header.
  - Added a Table/Board toggle for query results with drag-drop status moves.
- **Imports:**
  - Added Markdown folder and CSV import (Backups and imports settings) and import endpoints.
- **Notes:**
  - Added a note-header attach-file button for uploads.

## 0.3.6 — 2026-12-11 (build 2026.11.12.63)

- **Background MCP server:**
  - The local MCP server (both stdio `quantos-cli mcp` and local Streamable HTTP `127.0.0.1:<port>/mcp`) now stays running in the background after closing Quantos on Windows (enabled by default; configurable in *Settings › MCP › Background server*). Use **Exit and stop MCP server** in the system tray to stop both.
  - `quantos-cli` automatically starts `Quantos.Backend.exe` headlessly when Quantos is closed (`--no-autostart` opts out), with a startup lock preventing concurrent launch races.
  - Added an optional **Start background server when I sign in to Windows** toggle in *Settings › MCP* (launches windowlessly via `Quantos.exe --background`).

## 0.3.5 — 2026-12-07 (build 2026.07.12.62)

- **Branding:**
  - The app icon (Windows `.ico`, Android launcher/browser PNGs and the master SVG) now has a transparent background: the dark rounded-square tile is removed and the glowing Q mark stands on its own.

## 0.3.4 — 2026-12-04 (build 2026.04.12.60)

- **Windows client:**
  - Replaced the OS mutex single-instance check with a responsive named-pipe handshake (`Quantos.Client.Show.<User>`) so an unresponsive or zombie process can no longer block launching Quantos.

## 0.3.3 — 2026-12-01 (build 2026.01.12.59)

- **Editor and links:**
  - Expanded the editor right-click menu with **Cut**, **Copy**, **Paste**, **Select all**, **Undo**, **Redo**, **Open link** (when a URL is selected or under the pointer), inline Markdown formatting (**Bold**, **Italic**, **Code**, **Strikethrough**, **Link**), **Convert to task**, **Extract to new note…**, **Make synced block**, and **Find in note**, plus viewport-clamped menus and read-only/raw editor support.
  - Bare URLs (`https://…`, `http://…`, `mailto:…`, `www.…`) and Markdown links are clickable in the editor (and `Ctrl`/`Cmd`+click on the cursor line) without interfering with right-clicking or drag-selecting text.
- **UI and build:**
  - Snapped UI spacing, type sizes, and corner radii to shared design tokens, and fixed maximized window bounds on multi-monitor/DPI setups.

## 0.3.2 — 2026-11-24 (build 2026.24.11.55)

- **Tasks and recurrence:**
  - Real recurrence settings selector (**Does not repeat**, **Daily**, **Weekdays (Mon–Fri)**, **Weekly**, **Monthly**, **Annually**, and **Custom…**) in task properties, new `#task` forms, and the task row context menu (*Set recurrence…*).
  - Custom recurrence dialog supporting any interval (every N days, weeks, months, or years), weekday selection, monthly day / last day / Nth weekday rules, annual scheduled / specific month-day / Nth weekday rules, optional end date (`UNTIL`) or occurrence count (`COUNT`), and live next-occurrence preview.
  - Human-readable recurrence tooltips and quick-add previews, plus `every N years` in quick add.

## 0.3.1 — 2026-11-11 (build 2026.11.11.54)

- **Editor and UI:**
  - Main and Secondary text controls apply exact selected colours, with legacy override compatibility.
  - Consistent 8px shell spacing, tighter settings/editor padding and a rounded status bar.
  - Granular interface element theming in *Settings › Appearance*: custom colour pickers and hex inputs for interface elements across surfaces (sidebar, header, status bar, editor, panels, cards), interactive states (inputs, hover, active item, selection highlight), borders (subtle, strong, focus ring), main and secondary text, and feedback colours (accent ink/wash, danger, warning, success).
  - Miniature live theme preview in *Settings › Appearance* reflecting customisations in real time across simulated headers, sidebars, editor content, wikilinks, tags, and status bar.
  - Theme utility actions: "Copy CSS" export, per-element "Auto" reset, and one-click "Reset elements to auto".
  - Resolved dynamic DOM position lookups in editor widgets (`QueryWidget`, `EmbedWidget`, `ColumnsWidget`, `MathWidget`, `DiagramWidget`, `CheckWidget`) to avoid widget state thrashing during rapid typing.
  - Batched multi-block conversions (`turnInto`) in `BlockMenu` into a single dispatch transaction.
  - Initialised heading fold markers once on document load to eliminate keystroke re-scans.
  - Updated wikilink decorations on horizontal cursor movement so moving across a link cleanly expands its raw text.
  - Corrected active tab tracking when moving tabs between pane locations, and flushed tab state prior to pane closure.
  - Added 3-way typing merge handling and dirty-state guards in note raw saves.
  - Disregarded comment hashes inside fenced code blocks when zooming note outlines.
  - Reactive title index updates in UI state.
- **Security and permissions:**
  - Hardened plugin API proxy against path traversal (`..`, `.`, `//`) and restricted requests to permitted endpoints.
  - Blocked non-person actors (plugins and automations) from MCP endpoints and folder bridges.
  - Enforced actor permission checks on replace undo endpoints.
  - Guarded folder moves and node creations against sibling workspace prefix collisions.
  - Thread-synchronised permission grants and lookups.
- **Core, Backend and CLI:**
  - Added nested batch support in `CacheIndex.Batch()` and wrapped transaction scopes with try-finally cleanup.
  - Replaced N+1 graph link queries with single-query link loading (`AllResolvedLinks`).
  - Protected supertag renames with write serialization to prevent concurrent write races.
  - Read task titles from cache in `FocusSummary` and pre-indexed trash manifests during integrity checks.
  - Synchronised Google Tasks engine operations with gate locking.
  - Configured headless PDF print process pipes to prevent pipe deadlocks.
  - Targeted folder bridge sync cancellation to the matching active mapping ID.
  - Trimmed bearer tokens, guarded response status after headers started, and exposed dynamic assembly version in `/health`.
  - Switched CLI and MCP note append operations to use the atomic backend endpoint.
  - Hardened updater file replacement against in-use backup locks.

Standalone shared-server and external folder-bridge binaries remain separately deployed from source.

## 0.2.11 (2026-11-09)

Windows x64 and public release-signed Android ARM64. Build **2026.09.11.46**.

- **Workspace-specific tags.** New managed tags default to the current workspace. Settings › Vault › Tags sets the default; Manage supertags can share an individual definition or move it into a workspace. Existing note values are preserved.
- **Cleaner Notes browsing.** Supertag definitions and synced blocks stay out of Notes lists, trees and folder counts. Definitions remain available in Manage supertags and Files.
- **Copy note locations.** Right-click a note in Notes or Files to copy its filename, containing folder, or full path and filename. Linked folders use their original location.
- **Windows folder browsing.** Link a folder dialogs now support the native folder picker as well as manual path entry.
- **Folder bridge setup in the app.** Windows Settings › Shared vault can save, start, stop and remove a link between an original Markdown folder and a shared workspace. Links run while Quantos is open; other devices use the shared workspace. Saving a link does not start transfers. Original files, private credentials and recovery data are preserved.

Code-scan fixes (2026-11-06):

- Trashing a task whose subtasks have their own subtasks no longer stops halfway with "not found";
  every level goes to the trash, and restoring the top task brings them all back.
- Vaults with more than 5,000 notes: the notes list, link lookups and query text search no longer
  silently stop at 5,000 (or 10,000/100,000/1,000,000 elsewhere).
- Linux (the Docker shared server): a second backend can no longer open a vault another one owns.
- Faster first open and cache rebuild (5,000 notes: 8.2 s → 2.4 s, 5.6 s → 1.8 s): full-text rows are
  removed by row id instead of scanning the table, index statements are reused, and changed files
  are parsed on all cores. Existing caches rebuild once (cache version 12).
- Opening a task no longer rereads every task; after a save the app refreshes only the changed
  notes' titles (new `GET /api/nodes/{id}/summary`) instead of the whole list; meaning search
  re-reads only notes whose files changed.
- The notes list draws 200 rows at a time and adds more as you scroll, instead of stopping at 600.
- Attachments over 200 MB are refused while uploading instead of after reading them into memory.
- Windows executables are published ReadyToRun (backend start ~23% faster in a Linux measurement;
  each executable is larger).
- Tests run on GitHub (Windows and Linux) for every push. Patch-level package updates. Type check
  now has zero warnings.

Five rebuilds (2026-11-07):

- **One shared runtime for the three programs.** Quantos.exe, Quantos.Backend.exe and quantos-cli.exe
  now share one set of .NET files in `application\` instead of each carrying its own inside a
  single-file .exe. Download 168 MB → 109 MB; installed size 427 MB → 254 MB; no unpacking to a
  temporary folder at start. Subfolders (PowerShell modules) travel as `quantos-folders.zip`, which
  Quantos.exe unpacks at start, so updates install through the updater already on people's PCs.
- **Version history keeps the last 10 versions of each note** by default (*Settings › Vault ›
  Version history*; 0 keeps everything). Older versions are deleted on the next save, and for every
  note when the vault opens or the setting changes.
- **Live updates carry the data.** Change events include the note's list entry and a sequence number;
  the app updates titles and tasks from the event (a note save no longer reloads every task), and
  reloads only after it missed events (a reconnect or a gap). Panels ignore notifications and approvals.
- **Indexed tags, folders and subtasks.** Tag, folder, type and subtask lookups run in the cache's
  indexes (cache version 13: rebuilds once). A tag query over 5,000 notes: 54 ms → about 1 ms.
- **Reads no longer wait for writes.** The cache has one writer and a pool of readers, so lists and
  search keep answering during a save, a sync or a rebuild.
- Frontend tests run on Node 25+ (in-memory storage when Node's own hides the page storage).

Frontend tooling (2026-11-07): Vite 6 → 8, Vitest 3 → 5, the Svelte Vite plugin 5 → 7, happy-dom 15 → 21
and TypeScript 5.9 → 6.0. The frontend build went from 38 s to 4 s. TypeScript 7 is not used yet:
it no longer includes the programming interface that svelte-check (the Svelte type checker) needs, and
svelte-check supports TypeScript 5 and 6 only. Math now uses KaTeX's own fonts: small fonts used to be
inlined as data: URLs, which the app's content security policy blocks, so some symbols fell back to
other fonts.

## 0.2.10 (2026-11-03)

Windows x64 release. Android downloads remain on 0.2.2.

- **Note toolbar clears the pane close button.** The ⋮ and trash buttons in a note's top-right toolbar sat right next to the pane's × and were easy to hit by mistake; the toolbar now keeps 36px clear on the right (popup notes are unchanged).
- **Shared server on Linux.** [SERVER.md](documentation/SERVER.md) now covers running the server on a Debian VM (for example a Google Cloud e2-micro) as a systemd service behind Caddy HTTPS, without Docker.

## 0.2.9 (2026-11-03)

Windows x64 release. Android downloads remain on 0.2.2.

- **Streamable HTTP MCP in the app.** The Windows app now serves `POST /mcp` on its own loopback address for AI clients that take a URL instead of starting a program. Create a key in Settings › MCP › HTTP endpoint (an ordinary agent connection: read-only to start, revocable under Paired connections). The same nine tools as the command-line MCP; this computer only.
- **Run the shared server without Docker.** `server/install-windows-native.ps1` builds and runs it as a hidden Windows program with a sign-in task, keys, optional `-Listen` network address and `-TailscaleHttpsPort`. `-Uninstall` removes it.
- The server's tools and the app's endpoint now share one implementation (`VaultToolRunner`).

## 0.2.8 (2026-11-03)

Windows x64 release. Android downloads remain on 0.2.2.

- The shared server can also listen on the local network: `server/install-windows-host.ps1 -LanAddress <ip>` (plain HTTP on `-LanPort`, default 47831; `-SkipTailscale` for hosts without Tailscale). Tailscale is no longer described as required.

## 0.2.7 (2026-11-03)

Windows x64 release. Android downloads remain on 0.2.2.

- Help now includes the new guide for connecting an AI on another machine, plus the HTTP API, security model and storage format pages. Links between guides open in Help instead of looking for a file that isn't there, and the guides are in the download.

## 0.2.6 (2026-11-03)

Windows x64 release. Android downloads remain on 0.2.2.

- Every tag used in a note now counts as a supertag: it is listed in the sidebar and *Manage supertags* with no fields until you edit it, instead of needing a separate definition first.
- Server MCP errors now say why (read-only key, note not found) instead of "An error occurred invoking…".
- New [documentation/CONNECTING-AI.md](documentation/CONNECTING-AI.md): connecting an AI on another machine to the server MCP (URL, headers, client configs, curl test, troubleshooting).

## 0.2.5 (2026-11-02)

Windows x64 release. Android downloads remain on 0.2.2.

- **Google Tasks sync (optional, off by default).** Settings › Google Tasks keeps chosen workspaces in step with Google Tasks lists:
  title, notes, due date, done state and one level of subtasks sync both ways; everything else stays local. You bring your own Google
  Cloud client; each list is previewed and confirmed before it first syncs; large batches of deletions are held for review. Verified
  two-way on an Android phone with a real Google account; the Windows walkthrough is still to do. Android finishes sign-in when you
  switch back to the app. Design: `documentation/GOOGLE-TASKS-SYNC-DESIGN.md`.

## 0.2.4 (2026-10-28)

Windows x64 release, build **2026.28.10.17**. Android downloads remain on 0.2.2.

- The Windows resize border, title bar and window buttons now follow the selected light, dark
  or custom appearance, both at startup and while changing the theme.
- The release version advances so existing Windows clients can detect this update; build IDs
  alone are not compared by the updater.

## 0.2.3 (2026-10-27)

Windows x64 release, build **2026.27.10.15**. Android downloads remain on 0.2.2.

- Windows and browser task clicks open an editor popup; closing saves changes and returns to the
  same page, scroll position and focused control. Android keeps normal task navigation.
- Sidebar task dates, priority and other details sit below the title in smaller text.
- Save failures retain task edits; resolved conflicts no longer restore an obsolete local draft.
- Separate native app, browser and paired personal CLI credentials. Discovery data does not grant
  content write access; Settings exposes local CLI pairing and revocation.
- Preserve editable task properties and improved note/folder navigation from the recent staging builds.

## 0.2.2 (2026-10-26)

- Public signed Android ARM64 Release APK for phones and tablets, alongside the Windows x64 package.
  Private debug builds remain a separate signing channel.
- Release and build identities are separate, following Lohe: 0.2.2, build 2026.26.10.2, visible in About
  and download filenames. Numeric release tags preserve compatibility with the in-app Windows updater.
- Fixed Windows edge and corner resizing: a narrow dark border now receives resize drags instead
  of the embedded browser. The border follows display scaling and disappears when maximized.
- Fixed the last right-panel close button so it hides the sidebar and preserves its configuration.
- Added shared-vault connection and server MCP write-access controls in the Windows app.
- Imported notes now appear in their physical workspace while preserving external frontmatter.

### Android and server features

- Workspace folders now decide a note's displayed scope even when externally managed frontmatter
  names a different workspace. Derived indexes rebuild without rewriting that source metadata.

- Optional host folder bridge shares externally managed Markdown folders through the server with
  offline clients, exact transfers, conflict/recovery copies and unavailable-drive/deletion guards.
  Server sync changes now enter its live index for MCP without requiring a restart.

- Android phones: choose and order bottom-bar shortcuts in Settings › Phone navigation. More stays
  available; choices persist on the device and leave tablet navigation unchanged.

- Simplified Android phone navigation with Notes, Tasks, Today and More, a focused notes list,
  separate Details screen, task Options and a settings section picker; tablets retain the workspace.
- Fixed the last right-panel close button: it now hides the sidebar and preserves it for reopening.

- An Android host for the existing Quantos interface and core, with phone/tablet layouts, touch
  splitters, system Back, Android Keystore, file import/export, PDF rendering/printing, notifications
  and an Android shell. Public Release and private Debug APKs are separate signing channels.
- An optional portable shared-vault server, initially deployed privately on T580, with durable
  offline device copies, conditional synchronisation and explicit conflict review.
- Server MCP over Streamable HTTP, with a separate agent key. Settings › MCP can enable or revoke
  note/task write access on the server and copy a remote connection configuration.

## 0.2.0 (2026-10-24)

- **A more usable split workspace.** The header and panes align, split views read as separate cards, and active panes are easier to identify. The right sidebar supports multiple resizable panels and remembers their layout automatically.
- **Notes list and preview controls.** List rows stay on one line, and the preview pane can be toggled on or off with the choice remembered.
- **Compact task cards.** My Day rows preserve the task title while showing key status and date details without letting metadata take over the card. Priority colors are distinct: red P1, orange P2, green P3 and blue P4.
- **Frameless window drawing and resizing.** The app removes the unwanted silver Windows edge, supports resizing on every edge and corner, and refreshes the native frame/layout after maximize, restore, hide and reopen so controls stay aligned.
- **Delete a note from its editor.** The note header has a *Move to trash* action; trashed notes remain recoverable until permanently deleted.
- **Version number no longer gets cut off** in the bottom-right corner of the window.


## 0.1.6.1

- **Red overdue pill for past-due tasks.** The due chip now reads red when a task's due date has passed, and overdue tasks roll forward into today's daily note until they're done or retargeted.
- **Title bar fix.** Dropping the system menu removed the duplicate min/max/close buttons, so only the app's caption bar shows, with Windows 11's rounded corners.
- **Version in the corner.** The version sits in the bottom-right corner of the window.

## 0.1.6

- **Collapsible headings as slash commands.** Type `/` and choose *Collapsible heading 1*, *2* or
  *3* to write a heading that starts folded (`## [-] Title`); it is still folded when you open the
  note again, because the mark is saved in the file. *Fold the heading here* folds the section under
  the nearest heading, without writing anything to the note.
- **The window has rounded corners and its own title bar.** The client draws its own caption
  buttons — a thin dash, a square (two squares when the window is maximised) and a cross, each with a
  rounded hover patch and a red close — and carries the app's icon in the corner. The window keeps
  the Windows frame underneath, so it has the system shadow and Windows 11's rounded corners.
- **The daily stream opens with only today expanded.** Every other day starts closed, including days
  with writing in them; click a day to open it and it stays open.
- **Headings fold by level, with an arrow on every heading.** Each heading now has a small arrow in
  front of it: click it and the section under that heading folds away, down to the next heading of
  the same level, and a deeper heading goes with it. The setting *Settings › Writing › Collapsible
  headings* now really turns this off. A heading with nothing under it has no arrow, because there is
  nothing to fold.
- **Select several blocks and move them.** `Ctrl`-click adds a block to the selection and
  `Ctrl`-`Shift`-click stretches it over the blocks between. The selected blocks are shaded, can be
  dragged to a new place (a line shows where they will land), and the right-click menu now works on
  all of them at once: copy, duplicate, move up or down, delete, or turn them into tasks, headings,
  bullets or quotes.

## 0.1.5.7

- **Tabs can sit on any side of a pane.** Right-click a tab and choose *Move to left/right/top/bottom*;
  the split is made as needed. The settings navigation moves the same way.
- **Split panes with a draggable splitter.** The divider between the two panes can be dragged to
  give one side more room.
- **The window draws its own title bar.** The minimise, maximise and close buttons are drawn by
  the app instead of the system ones, and the version now sits next to the wordmark.

## 0.1.5.6

- **Tab location via right-click.** Right-clicking a tab now offers Move to left/right/top/bottom to relocate it to that pane, creating the split as needed.
- **MCP client points at the single-exe build.** (config) Updated OpenCode MCP config to use the installed single-exe CLI.

## 0.1.5.5 — Single-exe build

- **Single executable.** The Windows client now runs the backend in-process instead of launching
  `Quantos.Backend.exe` as a separate service. Closing Quantos ends the whole application, so there's no
  orphaned backend left behind and the next launch starts clean. One downside: browser sessions end when
  the client closes (the backend no longer outlives it).

## 0.1.5.4

- **Collapsible headings.** Markdown headings (`#`, `##`, …) can now be folded in the editor. On by default; turn it off in Settings › Writing.
- **Spell check.** Unknown words are underlined with a red wavy line as you type. Off by default; turn it on in Settings › Writing. Skips code blocks, quotes, lists and tables.

## 0.1.5.3 (2026-10-20)

Fixes for three problems in 0.1.5.2.

- **Queries see every note again.** 0.1.5.2 read only the first few thousand notes when filtering, so
  on a big vault a filtered view left the rest out and the number of results was short. Every note in
  the vault is considered now.
- **The notes browser shows the first lines of each note again.** 0.1.5.2 asked the cache for a
  column that isn't in that table, so the excerpts never arrived and the list's text search found
  nothing. The list works again.
- **A note's fields are read fresh after a change.** 0.1.5.2 kept the parsed frontmatter and didn't
  put it back after a change, so reading a field could give the value from before the change.

## 0.1.5.2 (2026-10-20)

A patch release that makes Quantos quicker and stops it hanging.

- **Quantos no longer hangs when a file is locked.** Saving a note retried for ever if Windows would
  not let go of the file; it now gives up after a few tries and says what happened.
- **Opening and saving notes is faster.** A note's frontmatter is parsed once and kept, instead of
  being read and parsed again on every lookup, and saving a note no longer reads it back off disk
  straight away.
- **The editor stops rebuilding itself** on every keystroke, so typing stays smooth in long notes.
- **The cache stays within bounds.** A query that would have read the whole vault now stops at
  50,000 rows, the cache has an index for link aliases, and its schema moves to version 10.
- **Watching a folder is quicker**, and the settings the app keeps are written less often, so the
  interface stops stuttering.
- **Finding a note by title is faster** when you type the start of the title.

## 0.1.5.1 (2026-10-19)

A patch release with the work that came after 0.1.5.

- **Right-click a task** in the task list (Tasks, My Day, the timeline) to mark it done, set it to
  doing or waiting, give it a due date or a priority, open it, or move it to the trash. In a note,
  right-clicking a task line can move the task itself to the trash, or take just the line out of
  the note.
- **Delete a task without opening it:** hover the row in a task list and press the **×** at the end
  of it. It goes to the trash, and the toast offers an undo.
- **Trashing a task takes its subtasks with it**, and restoring it brings them back.
- **Right-click a file in the file tree** for what can be done with it: open it, open it in the
  other pane, rename it, export it as Markdown or HTML, or move it to the trash.
- **The quick capture window takes Ctrl+T** for a task, and the "send to" keys you set for the
  scratchpad work there too.
- **Vault diagnostics** say what they found: the check now reports how many files it looked at and
  how many problems it found, instead of leaving the button looking idle. It also names a linked
  folder that has gone, a folder that can't be read, two linked folders over the same files, and a
  task line bound to a note that no longer exists.
- **Backups cover linked folders.** Folders linked in from elsewhere on the computer hold notes
  too, so they are now backed up with the vault, under the same `linked/<name>/` names. A restored
  backup points at its own copies, and restoring a single note from a linked folder brings it into
  the vault instead of overwriting the other app's file.
- **Publish a folder as a website:** *Publish this folder…* in the workspace menu makes a small
  site from the notes of a workspace, or of a folder linked in from elsewhere: a page per note with
  its backlinks and outgoing links, an index you can search, and a graph of how the notes connect.
  It is written to the vault's `exports` folder and can be put on any web host.
- The agent settings page is called **MCP**, and the release checklist now covers writing, linked
  folders, agents and security, not just 1.0.

## 0.1.5 (2026-10-19)

- **Linked folders:** link a folder of Markdown from another app and Quantos reads and writes those
  files where they are, so both apps work on the same notes — nothing is moved, copied or deleted.
  *Link a folder…* in the workspace menu; linked folders are listed as their own group and can be
  unlinked from the same menu. Quantos adds only an `id` to a file, and that id comes from the
  file's path, so a note keeps its identity even when the other app rewrites it. Pictures and files
  that sit next to a note show up, links to the note next door work, and task lines in a linked
  folder become real tasks. If both apps write at once, the newest write wins and the other
  version is kept in history.
- **Settings › MCP:** set an AI agent up without hunting for paths. It shows the program the
  agent runs, the settings for Claude Desktop, Claude Code, Cursor, Codex and OpenCode ready to
  copy, and the nine tools an agent gets.
- **Slash commands:** type `/` for a list of things to put in the note — a task, a heading, a list,
  a quote, a callout, a code block, a table, a divider, today's date.
- **Right-click a block** for what can be done with it: copy, duplicate, move, delete, or turn it
  into a task, a heading, a bullet or a quote. Tasks offer more: mark done, set to doing or
  waiting, set a due date or a priority. `Shift+F10` opens the same menu.
- **Custom styles** in Settings › Appearance are applied with buttons: one style at a time, "None"
  for the built-in look. Vaults that kept a list of enabled styles are moved to the new setting
  the first time they open.
- Right sidebar splits into two panels, each with its own tabs, with a draggable divider.
- Development harness in `tools/dev/` and handover notes in `documentation/HANDOVER.md`.

## 0.1.4 (2026-10-19)

- Scratchpad send-to keys move the selection (or the paragraph at the cursor) to today's daily note,
  a new note, a new task or a chosen note (optionally under a heading); destinations and keys are
  user-defined in Settings › Shortcuts.
- Scratchpad docks in the right sidebar (same note as the pop-up).
- Editing commands (Convert to task, AI) work in the scratchpad window.
- Settings › Shortcuts shows the global shortcuts actually registered (it showed a never-registered
  placeholder, `Ctrl+Shift+Space`), warns when another program owns one, and records new ones by key press.

## 0.1.3 (2026-10-19)

- In-app updates: check GitHub, download and verify against the release's SHA-256 digest, and (Windows
  client) install and restart, keeping the old program files until the new version starts.
- Help (`F1`) with the guides and live keyboard shortcuts, searchable and offline; About Quantos.
- Notes browser Tree layout with drag-to-move; daily stream content markers and *Hide empty days*;
  drag-and-drop sidebar ordering; completing a task completes its open subtasks.
- Faster start: single-file executables are no longer compressed; the client starts WebView2 while
  the backend starts; startup timings are logged.
- Interface size applies on slider release.

## 0.1.2 (2026-10-19)

- Theming: presets, any background/text/accent colour (kept readable), fonts per role, interface size,
  save a theme as a vault style.
- Notes browser (`Ctrl+Shift+B`), clickable breadcrumbs, Convert to task (`Ctrl+Alt+T`), customisable
  left sidebar, the wordmark in the header.
- Open notes re-check their files when the window regains focus (quick capture from the pop-up shows
  in the open daily note).

## 0.1.1 (2026-10-19): first public release

Everything in BUILD-PLAN Releases 1.0, 1.1 and 1.2.

**Release 1.0 foundation:** Markdown vault with YAML frontmatter and ULID ids, one write service with
journal, history, trash and reconciliation; derived SQLite cache; localhost backend with token and
cookie handoff; Svelte + CodeMirror 6 interface in a WebView2 Windows client and the browser; tasks as
first-class nodes with inline checkbox sync, My Day, timeline, boards, recurrence and reminders;
supertags, templates, queries and saved views; links, embeds, synced blocks, graph; capture,
scratchpad, PowerShell terminal, plugins sandbox, automations, safe mode; CLI and MCP server for
agents; export to Markdown, HTML and PDF; accessibility to WCAG AA.

**Release 1.1:** custom styling and density; CSV import/export; in-app AI (local and remote providers,
Ask your notes, meaning search, AI commands); rolling backups; math and Mermaid; read-only notes and
reading mode; find and replace across notes; detailed revision comparison; presentation mode; focus
timer; habits and metrics; sprints; goal rollups and task analytics; audio recording.

**Release 1.2:** dependency Gantt; whiteboards (JSON Canvas); mind maps with annotations; global
knowledge graph; offline map of located notes; agent framework adapters (`quantos-cli tools` / `call`).

## 0.1.0

Internal builds during the Release 1.0 work; not published.
