# Quantos project status and handoff

## Editable results & speed limits (2026-12-26, unreleased)

- **Editable results (no AI):** `src/Quantos.Core/Structure/EditableResults.cs` (part of `FindReplaceService`: `Excerpts`, `ApplyEdits`, shared undo), `POST /api/replace/excerpts` and `/excerpts/apply` (person-only), `frontend/src/components/EditResults.svelte` inside `ReplaceView.svelte` (**Edit by hand**), `frontend/src/lib/editResults.ts`. Task markers and link ids are hidden while editing and put back on save; an excerpt with a task can't gain or lose lines.
- **Speed limits:** `tests/Quantos.Tests/SpeedLimitTests.cs`, `tools/dev/speed.mjs`.

## Inline tasks & searchable documents (2026-12-15, build 2026.15.12.67, unreleased)

- **Inline checkboxes across notes:** `Links.PlainCheckboxes`, `CacheIndex.cs` (schema v14, `note_checkboxes`), `TaskService.ListInlineCheckboxes` / `ToggleInlineCheckbox`, `TaskEndpoints.cs` (`GET /api/tasks/inline`, `POST /api/tasks/inline/toggle`), `TasksView.svelte` (**In notes** mode), `tests/Quantos.Tests/InlineTasksAndDocumentSearchTests.cs`.
- **Searchable PDFs & text documents (no AI):** `src/Quantos.Core/Storage/DocumentTextExtractor.cs` (`PdfPig 0.1.16` + plain text/HTML), `CacheIndex.cs` (`doc_files` + `doc_search` FTS5 merged into `Search`), `Reconciler.cs` (`IndexDocuments`), `VaultEndpoints.cs` (live indexing on upload/trash), `SearchView.svelte` (document badges & PDF viewer routing).
- **Split-pane Notes:** `NotesView.svelte`, `links.svelte.ts`, `layout.svelte.ts`, `frontend/tests/notesPaneTarget.test.ts` (hides preview in split view, single-click opens directly in right pane).

## High-value upgrades (2026-12-15, build 2026.15.12.64, unreleased)

- **Encrypted backups & mirror folders:** `src/Quantos.Core/Backups/BackupService.cs` (`EncryptBytes`/`DecryptBytes` AES-256-GCM + PBKDF2-HMAC-SHA256, `ExportEncryptedAsync`, `RestoreEncryptedAsync`, `ExtraFolders` mirroring), `src/Quantos.Backend/Api/BackupEndpoints.cs` (`POST /api/backups/{name}/encrypt`, `POST /api/backups/restore-encrypted`, person-only), `frontend/src/components/BackupSettings.svelte`, `tests/Quantos.Tests/EncryptedBackupTests.cs`.
- **MCP concurrency, batching & diagnostics:** `src/Quantos.Core/Agents/McpDiagnostics.cs`, `McpTools.cs`, `VaultToolRunner.cs`, `src/Quantos.Cli/Mcp.cs`, `src/Quantos.Backend/Api/VaultEndpoints.cs` (`GET/DELETE /api/mcp/diagnostics`, person-only), `frontend/src/components/McpSettings.svelte`, `tests/Quantos.Tests/McpDiagnosticsAndConcurrencyTests.cs`.
- **Supertag rollups & reusable fields:** `src/Quantos.Core/Structure/SupertagService.cs` (`rollup` field type + `ComputeRollups`), `src/Quantos.Backend/Api/NodeEndpoints.cs` (`GET /api/nodes/{id}/rollups`), `frontend/src/lib/supertags.svelte.ts`, `frontend/src/lib/fields.ts`, `frontend/src/components/views/SupertagsView.svelte`, `frontend/src/components/Properties.svelte`, `tests/Quantos.Tests/SupertagRollupTests.cs`.
- **Whiteboard upgrades:** `frontend/src/lib/canvas.ts` (`renderCanvasToSvg`, `compact` link cards), `frontend/src/components/Whiteboard.svelte` (PNG/WebP export with grid/transparency options, Copy/Paste style `Alt+C`/`Alt+V`, compact link toggle).
- **Sync status pill & stacked tabs:** `frontend/src/components/StatusBar.svelte` (shared-vault sync status pill), `frontend/src/lib/layout.svelte.ts`, `frontend/src/components/Pane.svelte`, `frontend/src/lib/commands.svelte.ts`.

## Version 0.3.6 (2026-12-11, build 2026.11.12.63)

- **Core & Backend (`src/Quantos.Core/Agents/McpService.cs`, `src/Quantos.Backend/Api/VaultEndpoints.cs`, `src/Quantos.Backend/Program.cs`):** Added `KeepRunning` (default `true`) and `StartOnSignIn` (default `false`) to `McpSettings`, Windows `HKCU\...\Run` management for `Quantos.exe --background`, person-only partial-update `PUT /api/mcp/settings`, and a `FileStream` startup lock (`backend.start.lock`) to prevent concurrent backend startup races.
- **Windows Client (`src/Quantos.Client/BackendConnection.cs`, `Program.cs`, `MainForm.cs`):** Runs/attaches to detached `Quantos.Backend.exe` when `KeepRunning` is enabled, leaves it running on close (with clean in-process handoff if just enabled), adds tray *Exit and stop MCP server*, waits for external backend exit in `ShutdownAsync()` (for updates), and adds `--background` mode for windowless Windows sign-in startup.
- **CLI (`src/Quantos.Cli/Program.cs`):** Automatically starts `Quantos.Backend.exe` headlessly when no backend is running (`--no-autostart` opts out).
- **Frontend, Staging & Tests (`frontend/src/components/McpSettings.svelte`, `tools/dev/stage.ps1`, `tests/Quantos.Tests/McpBackgroundTests.cs`, `documentation/CONNECTING-AI.md`):** Added *Background server* toggles in *Settings › MCP*, stopped staged `Quantos.Backend.exe` in `stage.ps1`, and added backend/settings unit tests.

## Website polish (2026-12-15)

`site/` only. The hero app icon now sits in front of the demo window's top-right corner instead of half hidden behind it, and uses the `float` animation that was defined but never applied (off under reduced motion). Less empty space above the hero and between "Everything connects" and the first feature row. Under 760px the header keeps Features, Devices, What's new, Help and GitHub as a second row instead of hiding them, and the hero buttons go full width. The phone screenshot has its size set, and the CSS/JS cache key moved to `2026-12-15`. The 0.3.6 site edits from the release were never published: the Pages run on 2026-12-12 was cancelled when the `h66` runner shut down, so merging any `site/**` change republishes both. Not rendered in a browser before merge (no headless browser in the session that made it); check the live page after publishing.

## Website rebuilt (2026-12-09)

Second pass the same day: header uses the real wordmark (inline SVG, coloured Q), features cover the whole user guide (writing, planning, views, AI and MCP, files, appearance) with real screenshots in `site/assets/shots/` taken with the dev harness on an invented demo vault (projects Quarterly planning, Website relaunch, Garden redesign; people Maya Chen, Sam Ortiz, Priya Nair, Leo Park), plus authored illustrations. Android download links straight to the 0.3.5 APK.

`site/` (GitHub Pages) rewritten: the old page still called Quantos a "planned project". It now shows the real app at 0.3.5: a live hero demo (Markdown file beside the rendered note; ticking a task rewrites the file line), a live quick-add parser, features, a devices hub (Windows, Android, browser, own sync server, MCP agents), release history and downloads (Windows and Android 0.3.5). Follows system light/dark; motion is off under reduced-motion. `help.html` is now a getting-started guide. Removed the unused desk photo and Lexend font. **When publishing a release, update the version, date and "What's new" list in `site/index.html`.** Checked in headless Chrome at 1440px (light and dark) and 390px; not checked in Safari or Firefox.

## Version 0.3.5 (2026-12-07, build 2026.07.12.62)

- **Branding:** Stripped the dark rounded-square background tile from `brand/quantos-icon.svg` and `frontend/src/assets/quantos-icon.svg`, and regenerated the transparent 512px PNGs (`android/Resources/drawable/quantos_icon.png`, `frontend/public/brand/quantos-icon.png`) and multi-resolution Windows `src/Quantos.Client/Assets/quantos.ico`.
- **Release:** Bumped version to `0.3.5` (`305` on Android) and build ID to `2026.07.12.62`, updated `CHANGELOG.md`, verified tests (195/195 Vitest, 374/374 `Quantos.Tests`, 11/11 `Quantos.Client.Tests`), built the Windows x64 package, staged locally, and tagged `v0.3.5` to publish via `.github/workflows/release.yml`.

## Version 0.3.4 (2026-12-04, build 2026.04.12.60)

- **Client (`src/Quantos.Client/Program.cs`):** Replaced the single-instance OS mutex with a responsive named-pipe handshake (`TrySignalExisting` / `ListenForShow` on `Quantos.Client.Show.<UserName>`), verified by `tests/Quantos.Client.Tests/SingleInstanceTests.cs` (2/2 passed).
- **Release:** Bumped version to `0.3.4` (`304` on Android) and build ID to `2026.04.12.60`, updated `CHANGELOG.md`, staged locally, and tagged `v0.3.4`.

## Version 0.3.3 (2026-12-01, build 2026.01.12.59)

Bumped release version to `0.3.3` (`303` on Android) and build ID to `2026.01.12.59`, updated `CHANGELOG.md`, merged to `main`, and tagged `v0.3.3` to publish the Windows x64 ZIP and Android ARM64 APK via `.github/workflows/release.yml` for in-app updates.

## Editor text context menu and clickable links (2026-12-01, build 2026.01.12.58)

- **Frontend (`frontend/src/`):** Added `lib/editor/textActions.ts` (URL extraction/normalization, line link detection, inline Markdown wrap toggling, Markdown link wrapping, and `openExternalUrl` native/browser routing). Updated `lib/editor/attachments.ts` to decorate bare URLs as well as Markdown links and open links on left-click without drag (or `Ctrl`/`Cmd`+click on the cursor line). Updated `lib/editor/blockmenu.ts`, `lib/editorMenu.svelte.ts`, `lib/editor/setup.ts`, `components/ContextMenu.svelte`, `components/Icon.svelte`, and `components/BlockMenu.svelte` to provide Cut, Copy, Paste, Select all, Undo/Redo, Open link, inline formatting, selection commands, Find in note, and viewport-clamped menus across normal, raw, and read-only editors.
- **Documentation:** Updated `documentation/USER-GUIDE.md`.
- **Verification:** `svelte-check` (0 errors, 0 warnings), 195/195 frontend Vitest tests (40 files), and frontend production build.

## Windows maximize fix and 0.3.2 merge (2026-11-24, build 2026.24.11.56)

Merged `origin/main` (`0.3.2`, build `2026.24.11.55`) with the local appearance-alignment edits (`ThemeEditor.svelte`, `look.ts`, `look.test.ts`, `USER-GUIDE.md`) and fixed the Windows frameless maximize/DPI bounds bug in `src/Quantos.Client/MainForm.cs` (`WM_GETMINMAXINFO` using `MonitorInfo.rcWork`, `OnDpiChanged` work-area re-fit while maximized, and clamped off-screen fallback bounds with `FormBorderStyle.None` set before bounds/state) plus `tests/Quantos.Client.Tests/WindowMaximizeTests.cs`. Build ID incremented to `2026.24.11.56`. Verified: `svelte-check` (0 errors, 0 warnings), 190/190 frontend Vitest tests (40 files), 374/374 Release `Quantos.Tests` (sequential after one pre-existing parallel `backend-20261124.log` cleanup race in `CredentialSecurityTests`), 9/9 `Quantos.Client.Tests` (Debug and Release across both monitors), and Windows package validation (`Quantos-0.3.2-build-2026.24.11.56-win-x64.zip`). Staged into `C:\Users\davem\Apps\Quantos\Quantos\application` and restarted (`Page loaded` HTTP 200 at 16:41:37). Also registered self-hosted GitHub Actions runners `h66` (Linux X64, systemd service under `/opt/actions-runner-quantos` with `gh` and `/opt/android-sdk`) and `gb5` (Windows X64, `C:\runners\quantos` via logon Scheduled Task `QuantosGitHubRunner`), verified both `online` via GitHub API, and updated `.github/workflows/*.yml` to target `[self-hosted, Linux, X64]` / `[self-hosted, Windows, X64]`.

### Version 0.3.2 (2026-11-24, build 2026.24.11.55)

- **Core (`src/Quantos.Core/Tasks/`):** Extended `Recurrence.cs` (`BYDAY` ordinals such as `1MO`/`-1FR`, `BYSETPOS`, `BYMONTHDAY=-1`, `BYMONTH`, `UNTIL`, `COUNT`, and `annually`/`anually` alias), `TaskService.cs` (`UNTIL`/`COUNT` enforcement in `GenerateNext`, initial series anchor sync when dates are updated on an uncompleted first occurrence, and series cleanup when recurrence is cleared), `QuickAdd.cs` (`every N years`), and `SupertagService.cs` (updated `#task` recurrence description).
- **Frontend (`frontend/src/`):** Added `lib/recurrence.ts`, `lib/recurrenceDialog.svelte.ts`, `components/RecurrencePicker.svelte`, and `components/RecurrenceDialog.svelte`; wired into `Properties.svelte`, `FormDialog.svelte`, `TaskRow.svelte` (*Set recurrence…* context menu and human-readable tooltip), `QuickAdd.svelte` (human-readable preview and `every N years`), `TaskPopup.svelte`, `Shell.svelte`, and `App.svelte` (including Android Back).
- **Release & CI (`.github/workflows/release.yml`):** Bumped version to `0.3.2` (`302` on Android) and build ID to `2026.24.11.55`; added release workflow building the Windows x64 package (via `build/build.ps1` + smoke check) and Android ARM64 APK, and publishing the Windows x64 ZIP + `SHA256SUMS.txt` (and signed Release APK if signing secrets are present) to GitHub Releases on `v*` tags.
- **Documentation:** Updated `STORAGE-SPEC.md`, `USER-GUIDE.md`, and `CHANGELOG.md`.
- **Verification:** 189/189 frontend Vitest tests, `svelte-check` (0 errors, 0 warnings), frontend production build, 344/344 Linux-filtered .NET tests (`Quantos.Tests`), headless Chrome + axe-core checks (`TaskPopup`, `RecurrencePicker`, `RecurrenceDialog`, `TaskRow` context menu, 390px narrow layout), and GitHub Actions CI (`ubuntu-latest`, `windows-latest`, `package`). Physical Android phone installation and private Release APK signing stay on the owner's Windows PC unless signing secrets are configured.

## Local appearance alignment (2026-11-12)

Release remains 0.3.1; private build 2026.12.11.55 aligns colour swatches and hex fields at 32px, reserves consistent Auto columns, removes browser-native swatch bevels, and previews focus colours using the selected accent in either theme. Browser checks pass all 18 rows with mixed automatic/custom colours in light and dark; typecheck has zero errors/warnings, mechanical UI scan is clean, and independent review found no issues. All 185 frontend and seven native tests passed. Backend suite passed 372/373; the Google Tasks credential-change/cancellation test failed on a missing JSON property, then passed in isolation. Windows package/archive checks and self-check passed (zero self-check warnings). Owner test copy staged/restarted with Page loaded HTTP 200 at 10:25:56; installed client executable and client/backend/CLI assembly hashes match the package. Native appearance was not visually recertified; screenshots are browser evidence. No push or release publication performed. On 2026-11-24, built private Android ARM64 Debug APK `0.3.1` / `2026.12.11.55` (`versionCode` 301, zero warnings/errors, SHA-256 `28d666f2951068671eb29f82945cc09df7cdd3dd44d534ad5407c04038d0e671`) using `AspNetRuntimeDirectory` from the cached `10.0.14` `win-arm64` runtime package, and installed via `adb install -r` over `0.2.4` on `SM-S948U` (`RFGL11TY6FK`), upgrading to `versionCode=301` / `versionName=0.3.1` and launching cleanly.

## Published 0.3.1 (2026-11-11)

Release 0.3.1, build 2026.11.11.54, is merged into main through PR #5 (7261c8c) and published at https://github.com/dave-patrick/Quantos/releases/tag/v0.3.1. Windows x64 ZIP, public release-signed Android ARM64 APK (versionCode 301), and SHA256SUMS.txt are uploaded; GitHub asset digests match local files. Android build: zero warnings/errors, signature and non-debug metadata verified. Public Windows package/self-check passed with zero self-check warnings. Private Google Tasks client configuration was excluded from public binaries and restored with unchanged hash. PR and merged-main Windows/Linux/package CI passed. Optional Claude review action failed before completing; independent local pending-change review returned no findings. Frontend 184 tests and seven native tests passed locally; backend 372/373 initially, discovery health-check passed isolated retry, and the full Windows suite passed CI. Browser colour fixture passed 38 checks; spacing checks passed desktop/800px (dynamic narrow-page harness was not recertified). Owner private Windows build 0.3.1 / 2026.11.11.54 was packaged, staged and restarted; startup Page loaded succeeded with HTTP 200 at 10:53:22. Installed executable and managed assembly hashes match the private package. No Android installation was requested or performed.

### Code improvement pass (2026-11-10, branch code-improvements)

Audited and improved core library, backend, hosts, and frontend:
- **Frontend / Editor & Theming:** Granular interface element theming in *Settings › Appearance* supporting individual colour selection for 21 UI elements (sidebar, header, status bar, editor, cards, inputs, hover, active item, selection, focus rings, borders, text tiers, feedback colours); interactive live miniature preview widget; CSS export and element-level auto resets; dynamic widget DOM position resolution instead of static range binding on equality; single-dispatch block conversion; single-scan heading fold markers; horizontal wikilink cursor expansions; active tab migration and pre-close flushing in layout; 3-way typing merge on raw saves; code-block comment isolation in node outline zoom; reactive title indexing; hardened plugin proxy path sanitization.
- **Core / Backend:** Nested batching support and safe rollback in `CacheIndex`; single-query graph resolution (`AllResolvedLinks`); atomic workspace directory prefix validation; thread-safe permission operations; serialized supertag renaming; cached task focus titles; pre-indexed trash manifests; semaphore gating on Google Tasks sync operations; unblocked PDF printing pipes; restricted non-person actor endpoints; targeted folder bridge pause cancellation; atomic append endpoint adoption in CLI and MCP; and robust updater backup locking handling.
- **Verification:** 179 frontend vitest tests passed; svelte-check passed (0 errors, 0 warnings); frontend production bundle built; 343 backend/core tests passed; CLI and Server builds succeeded with 0 warnings.

### Frontend tooling upgrade (2026-11-07, not yet released)

Vite 8, Vitest 5, @sveltejs/vite-plugin-svelte 7, happy-dom 21, TypeScript 6.0.3 (lockfile regenerated).
TypeScript 7 is blocked: its npm package ships the native compiler without the JavaScript compiler API,
and svelte-check 4.7.8 accepts TypeScript ^5 || ^6 only; revisit when svelte-check supports 7.
`vite.config.ts` keeps fonts as files (`assetsInlineLimit`), fixing a CSP block on KaTeX fonts that
existed before the upgrade. Checked: 157 frontend tests, svelte-check 0/0, build, and a headless
browser session against a dev backend (note editing, live query, KaTeX, Mermaid, local graph,
Settings › Vault history limit with its confirmation) with no console errors.

### Five rebuilds (2026-11-07, not yet released)

Owner asked for all five proposed rebuilds; version-history default chosen as "last 10 versions per
note" (setting, 0 = all). Details in CHANGELOG "Unreleased". Where: `build/build.ps1` and
`src/Quantos.Client/PackedFolders.cs` (shared runtime folder; subfolders packed into
`quantos-folders.zip` because installed updaters copy only top-level files), `HistoryStore.cs` +
`VaultSession.ApplyHistoryLimit` + Settings › Vault, `Changes.cs` (`Summary`, `Seq`) +
`VaultHost.Emit` + `frontend/src/lib/events.ts` (`onResync`, `isContentChange`) + `state.svelte.ts` /
`tasks.svelte.ts`, `CacheIndex.cs` (`Find`/`NodeFilter`, `node_tags`, `nodes.parent`, `Descendants`,
reader pool). Verified on the owner's PC: Windows build passed 353 backend/core and 7 native tests and
157 frontend tests; package built (437 files, 254 MB; zip 109 MB) with no subfolders; client
self-check passed and unpacked the support folders; packaged backend answered and the CLI connected;
renaming every loaded file of a running backend works (the updater relies on that). Staged into the
owner's test copy: first start rebuilt the cache and trimmed history (page 8.9 s), next start page
1.6 s (was 2.5–3 s). **Not verified:** an update installed by the 0.2.10 updater from a published
release (the package layout is built for it, and CI checks the package), the PowerShell terminal in
the new layout, Android.

### Code-scan fixes (2026-11-06, not yet released)

Fixes from a code scan; details in CHANGELOG "Unreleased". New regression tests in
`tests/Quantos.Tests/ScanFixTests.cs`; new CI workflow `.github/workflows/tests.yml` (Windows full suite,
Linux minus the Windows-credential-store tests). Verified on Linux only: 316/316 backend/core tests in the
CI filter (the 28 left out need the Windows credential store or a Windows path), 154 frontend tests,
type check with zero errors and zero warnings, a win-x64 ReadyToRun publish of the backend. **Not
verified:** a Windows build/package, the native client tests, the notes list's scroll-to-load in a real
window, and an Android build. Left for an owner decision: version-history pruning (history is never
trimmed), splitting the cache's single connection/lock for concurrent reads, and the startup
`PRAGMA quick_check` cost on very large caches.

### 0.2.10 and the hosted shared server (2026-11-03, build 2026.03.11.40)

0.2.10 only moves the note toolbar 36px clear of the pane close ×; not checked on screen on a second PC. The owner's hosted shared server runs on a
Google Cloud e2-micro `quantosv1` (`us-west1-b`, Standard network tier, static IP, Debian 13) as a systemd service behind Caddy at
`https://35-212-231-104.sslip.io` (Linux steps in [SERVER.md](SERVER.md); the keys live only in `/opt/quantos/keys/` on the VM). The owner's work
network blocks `duckdns.org`, hence sslip.io. Not yet confirmed: the free-tier credit in Billing reports. There are no server-side backups (devices keep
full copies); deletion protection is on. Frontend tests on Node 26 need `NODE_OPTIONS=--no-experimental-webstorage` (two `taskConflict` tests fail
otherwise; the test setup is not fixed).

### Supertags and remote MCP docs (released in Windows 0.2.6/0.2.7, build 2026.03.11.35, 2026-11-03)

`SupertagService.List` now adds an `implicit:<name>` entry (no fields) for every tag used in a note without a saved definition, so every tag is a
supertag in the sidebar and Manage supertags; `Update` and `Rename` save the definition first (`Materialize`). Stored tags are unchanged. Server MCP tool
errors are now `McpException`s so agents see the reason (the MCP SDK hides other messages). [CONNECTING-AI.md](CONNECTING-AI.md) is the guide for an AI on
another machine (server `/mcp`, MCP key, `Origin` header gives 403). Not verified: the supertag change in the real UI; the client configurations in that guide against real clients.
The server's `/health` version is hard-coded `0.2.0`.

### Google Tasks sync (released in Windows 0.2.5, build 2026.02.11.31, 2026-11-02)

Public 0.2.5 has no built-in Google client; the owner's client lives in the git-ignored `build/google-client.json` and is embedded only in
private builds (move the file aside before a public build). Frontend tests on Node 26 need `NODE_OPTIONS=--no-experimental-webstorage`.

Optional two-way sync of title, notes, due date, done state and one level of subtasks between Quantos tasks and Google Tasks lists.
Off by default; the owner brings their own Google Cloud Desktop-app client. Design (six reviewed drafts, with every owner decision listed):
[GOOGLE-TASKS-SYNC-DESIGN.md](GOOGLE-TASKS-SYNC-DESIGN.md). Code: Core `GoogleTasks/` (`GoogleTasksSyncEngine`, `GoogleTasksApi`, `GoogleOAuth`,
`GoogleTasksMapper`, state and settings stores), Backend `Hosting/GoogleTasksCoordinator.cs`, `Hosting/GoogleOAuthCallback.cs` (called from
`RequestSecurity` before the Origin/Sec-Fetch-Site checks), `Api/GoogleTasksEndpoints.cs`; frontend `components/GoogleTasksSettings.svelte`,
`lib/googleTasks.ts`; Android `open-external` and `OnResume` in `MainActivity.cs`. Task frontmatter gains `gtask_id`/`gtask_list`.
Verified: 40 Core/API/OAuth tests and 7 Backend integration tests (callback through the real middleware with `Sec-Fetch-Site: cross-site`,
access control, settings/preview/confirm/sync rules), 5 frontend tests, browser fixture `frontend/tests/googleTasks.html` (16 checks, axe clean, no overflow at 390px).
**Not verified:** any real Google account (consent, token refresh beyond 7 days, real API behaviour), a real Windows walkthrough (Windows is not connected yet; the phone is, and syncs `default` to My Tasks). Owner decisions to keep in mind: local wins on same-field conflicts (not last-writer-wins),
`cancelled` pushes as completed, notes over 8,000 characters or with embeds are not synced, wiki-links become plain text through Google, one syncing device is recommended.

### Local feature-gap fixes (2026-10-28, awaiting publication)

Four audited user-facing gaps are fixed in source: spell checking uses lazy bundled US/UK Hunspell dictionaries; saved automation names obtain grant controls while retaining existing approval enforcement; palette and slash date/time commands insert fresh local values; and synced-block insertion uses a searchable chooser for every returned block. Regression failures were captured before fixes. All 144 frontend tests pass; type checking has zero errors and nine existing warnings. A browser fixture at `frontend/tests/featureGaps.html` exercises the visible flows against synthetic API responses; browser execution remains unverified because the browser tooling failed. No Android/native runtime acceptance is claimed. The changes remain local and must not be pushed or published without a request.

Delivered privately as Windows release `0.2.4`, build `2026.28.10.19`, with a dirty source mark. The full package passed all 391 tests (144 frontend, 242 backend/core, five native), archive validation and packaged self-check with zero warnings. Installed/restarted the owner's test copy: all executable hashes match, startup is HTTP 200, and served assets carry build 19. Dictionary licences, including the transitive library notice, are served successfully. Two independent reviews ended clean. Graft/Herald context is refreshed. Manual feature-flow and Android verification remain outstanding; the fixture is not evidence of a completed browser run. No commit, push or public release occurred for these fixes.

For anyone (person or AI agent) picking up work on Quantos. Read [HANDOVER.md](HANDOVER.md) (the owner,
open threads, the machine) and this, then
[BUILD-PLAN.md](../BUILD-PLAN.md) for the full plan and decision log, and [CHANGELOG.md](../CHANGELOG.md)
for what shipped when. Keep this file current when you finish a piece of work.

_Last updated: 2026-10-28. Windows 0.2.4, build 2026.28.10.17, is published and staged locally;
public Android remains 0.2.2. Optional server/folder bridge deployments remain separate._

The owner approved committing, pushing and publishing the Windows frame-theme fix after confirming
the appearance locally on private 0.2.3 build 2026.28.10.16. The numeric release advances to 0.2.4
because legacy updaters compare release versions rather than build IDs. See
[the release checklist](releases/0.2.4/RELEASE-CHECKLIST.md) for current delivery evidence.
Source/tag `960accd` is pushed. All 371 tests and package/self-check validations passed; public
download SHA-256 matches GitHub, latest-release updater metadata is correct, and the owner's
test copy restarted with matching executables and served build identity. Manual native
maximize/restore and the other machine's updater installation remain unverified.

### Earlier implementation and verification history

Windows edge resizing is fixed and staged (October 26): the frameless host reserves a DPI-scaled
outer strip so WebView2 cannot intercept its resize input. The strip disappears when maximized.
Package/archive validation and startup HTTP 200 passed. Native mouse checks passed all four edges,
all four corners, title-bar movement and resizing after maximize/restore. Existing automated suite
counts below are unchanged; this native-only change was verified through compile/package and UI checks.

Security remediation is now in progress in source/build set `2026.26.10.3` (release version remains
0.2.2). The first batch tightens Windows native origins, displays full scripts before execution,
and closes calendar/attachment path escapes. See [SECURITY-REMEDIATION.md](SECURITY-REMEDIATION.md)
for the implemented scope and open audit findings. Published packages and owner installations
remain unchanged by this batch.
Validation passed 204 backend/core tests with test collections run sequentially and three native
dialog tests. Default parallel runs hit existing discovery/SSE timeouts; no timeout/assertion was
relaxed. Independent review finished clean after preserving linked-folder calendar export.

Compact phone Notes now browses note folders with a breadcrumb trail and recursive folder counts;
note rows use tighter spacing with a 48px minimum tap target. Search remains scoped to titles and tags
in the open folder. Empty folders are not shown because the phone view uses the existing note summaries.

### Android and shared vault (owner-approved scope, 2026-10-24)

- `src/Quantos.FolderBridge/` adds an optional host worker for a folder managed by Google Drive or
  another app. It exposes only that folder's Markdown as one shared workspace using the existing
  conditional three-way sync and WriteService. Runtime state/recovery stay outside the source;
  unavailable/empty folders and large removal batches pause. Ordinary device links remain local.
  Five bridge tests and live server-index integration pass. The owner's Videos folder is deployed
  read/write on T580; Android now renders 618 notes in `videos` plus 24 in `default`. Live temporary-note
  tests verified outside edits, Quantos/Android write-back and MCP reads with zero conflicts, then
  removed the probe. Source and server backups are retained; see HANDOVER and SERVER.md.
  On October 26, desktop sign-in restored the Drive mount; the direct windowless logon task started
  automatically and passed controlled stop/restart (zero then one worker). Docker Desktop was
  started, server health returned HTTP 200, and the 07:16 sync completed with zero conflicts.
- Imported/shared notes use their physical workspace folder for indexing, preserving other apps'
  frontmatter workspace fields. Cache version 11 rebuilds existing derived assignments. This fixes
  Videos files that arrived on Android but appeared under their legacy `video-processing` metadata.
  The full .NET suite passes 175 tests, including metadata-preserving scope/restart cases.
- **Phone navigation** settings now select and order one to four bottom-bar shortcuts; More stays
  last. Defaults follow the owner's choice: Daily notes, Tasks, Capture and Today. Capture opens
  quick capture without navigating away. Choices persist locally in device preferences, leaving
  tablets unchanged. Preference validation is covered by four tests; the full build passes
  101 frontend / 175 .NET tests, archive validation and self-check (zero self-check warnings).
  Windows was staged/restarted with Page loaded / HTTP 200. Both APKs build without warnings/errors.
  Native 360px tests verified changing/resetting the bar, restart persistence, enlarged text and a
  real Capture tap retaining the active page; tablet splits stayed expanded. The owner's 411px phone
  has the updated ARM64 build and requested default order, with 24 nodes and no sync errors/conflicts;
  server MCP write access is preserved.
  Finish review scored its sole reorder-button spacing fix resolved (ship for that fix). A later
  missing-notes report was traced to the phone's empty `video-processing` workspace; switching to
  `default` restored its 24 notes. Transient VPN DNS failure cleared and authenticated sync returned
  HTTP 200 with zero transfers/conflicts. Videos folder sharing and the workspace indexing fix
  are deployed as described above; More has a permanent Notes entry for the compact list.
- `android/` is a native .NET Android host using the existing Core, linked backend source and
  embedded Svelte frontend. It preserves the actual app brand and features, with phone/tablet
  layouts, system/IME insets, Android Back, Keystore, native files/printing/PDF rendering,
  notifications and Android `sh`. Windows global shortcuts and PowerShell remain platform-specific.
- The phone revision uses Notes, Tasks, Today and More with one page at a time, a separate closeable
  Details screen and simpler note/task controls. Advanced views remain in More; the editor stays
  mounted behind More/Details. Header search searches note bodies. Tablets retain split panes and
  sidebars. The last sidebar panel's X now hides the sidebar and preserves its configuration.
  Native checks at 360px, enlarged text and real IME passed, as did tablet close/reopen; independent
  review scored the requested search/Capture fixes resolved, disposition ship. The updated ARM64 APK
  is installed on the owner's phone: 24 nodes, production sync with no conflicts/errors, enabled MCP
  writes preserved, and Details closed by a real native tap. The updated Windows package passed
  97 frontend / 167 .NET tests, archive checks and self-check (zero self-check warnings), and was
  staged/restarted with Page loaded / HTTP 200.
- `src/Quantos.Server/` is the optional portable Docker shared-vault server. Devices retain their
  local vaults and sync using persisted three-way hashes. Concurrent edits and edit-versus-delete
  preserve both copies for review. Keys, grants, caches, linked paths and device layouts stay local.
- The backend hosts nine MCP tools with a separate agent key. **Settings › MCP › Shared server MCP**
  controls create/edit permission on the actual server; it starts read-only. MCP cannot grant itself
  permissions or use shell/admin APIs. **Settings › Shared vault** connects, disconnects and reviews
  conflicts. See [ANDROID.md](ANDROID.md), [SERVER.md](SERVER.md) and the updated API/security/storage guides.
- T580 production service is healthy at `https://t580.tail7a64f4.ts.net:8445`, Docker `quantos-server`,
  named volume `quantos-data`, time zone `America/Phoenix`. Runtime keys are protected in the host's
  `~/Apps/QuantosServer/keys/`; never commit/copy them into documentation. Existing Tailscale services
  were preserved. Port 8446 and `quantos-test-data` are an isolated synthetic QA vault.
- Verified: all **167 .NET tests**, including server auth/MCP grant persistence, offline/restart sync,
  conflict preservation and disconnect cancellation. Android x64 and ARM64 test APKs compile with
  zero warnings. Installed x64 Android phone/tablet emulators opened the full app. Phone edits
  survived app restart; a real offline edit with the test server stopped reached Windows after
  reconnect. MCP write toggle and native Copy action worked against T580. Tablet sync and split
  panes worked. Native PDF renderer returned a valid page PNG. Native export produced a valid
  13-file ZIP without device secrets; import restored its notes in a separate vault and kept the
  original. An approved Android shell command returned its expected marker. Frontend check: 0 errors, 9 warnings;
  desktop Settings/MCP axe scan: no violations.
- Independent native review preserved branding/layout/MCP UI and required keeping the active line
  visible when the IME resizes the note viewport. The Android editor now explicitly scrolls its
  focused selection on viewport resize. The reviewer scored that fix resolved (ship for the scored
  fix); the documenter verified incumbent assets/tokens without changing the existing system.
- The final Windows package passed 97 frontend / 167 .NET tests, archive checks and self-check
  (zero self-check warnings). It was staged and restarted with Page loaded / HTTP 200. After a
  verified 29-file backup, the owner's Windows vault connected to production: 28 portable files
  uploaded, zero conflicts. MCP write access is enabled and persisted across a server restart;
  real authenticated MCP initialize/tools-list returned all nine tools. The synthetic QA server
  is stopped; its volume is retained.
- Physical ARM64 install/connection verified on the owner's SM-S948U phone (2026-10-25): 24 nodes,
  successful production sync, zero conflicts/errors, and saved connection/MCP write status confirmed
  after app restart. The phone's Tailscale included-app list includes Quantos; this is necessary for
  its private server DNS/routing.
- Test APKs are debug-signed, not a public release. Broader physical-device acceptance, real
  microphone/notification delivery, full backup restore or every inherited view has not been manually
  exercised. Android may stop background work; reminders/sync resume when reopened. Server migration
  is documented and preserves the server id/data, but a hosted migration has not been performed.

## 1. Where things stand

Latest Windows release: **0.2.3**, build **2026.27.10.15**, published October 27, 2026 from tag/source
`05dada6`. Windows/browser task popups, sidebar metadata and credential separation are included.
The final release passed 124 frontend, 242 backend-core and four native tests, archive validation,
zero-warning self-check, startup HTTP 200, served build identity and installed executable hash checks.
The owner's local staging copy was updated and restarted. GitHub latest-release metadata and both
asset digests were verified publicly. Android's latest public APK remains 0.2.2; no phone update or
shared-server deployment was performed. Full evidence and manual limits are in
[the 0.2.3 release record](releases/0.2.3/RELEASE-CHECKLIST.md).

| | |
|---|---|
| Latest release | [0.2.2](https://github.com/dave-patrick/Quantos/releases/tag/v0.2.2), build `2026.26.10.2`; Windows x64 ZIP and public signed Android ARM64 Release APK. SHA-256 and verification: [release checklist](releases/0.2.2/RELEASE-CHECKLIST.md). |
| Branch | `main` (no long-lived branches; commits go straight to `main`) |
| Plan coverage | BUILD-PLAN Releases 1.0, 1.1 and 1.2 are built. Only the "Roadmap items without an assigned release" remain (section 4). |
| Tests | 175 .NET (xUnit, `tests/Quantos.Tests`) and 101 frontend (Vitest, `frontend/tests`); all pass in the current phone-navigation test build. |
| Released build | Version 0.2.2, build 2026.26.10.2, version commit `5a619c5`, tag `v0.2.2`. About displays both identities. All 276 automated tests and backend self-check pass; final Windows sample-vault startup/resize and Android Release-mode emulator navigation passed. Uploaded digests match, and the live updater downloaded/verified/unpacked the published ZIP. Owner Windows 0.2.1 reports 0.2.2 available for their own install click. Their phone runs private Debug 0.2.2 with 24 default + 618 Videos notes and zero sync errors/conflicts. |
| Accessibility | axe-core scans of every view show no serious or critical issues, in the built-in and custom themes. |

Version numbers are product versions (0.x.y) and are separate from the plan's "Release 1.x" names.
0.1.1 was the first public release and contained Releases 1.0 to 1.2.

## 2. Documents

| File | Purpose |
|---|---|
| [BUILD-PLAN.md](../BUILD-PLAN.md) | The approved plan: requirements, architecture, stages, acceptance tests, roadmap (section 14), decision log (section 17). Items are marked *(Built …)* as they land. |
| [CHANGELOG.md](../CHANGELOG.md) | Per-release changes. |
| [PRODUCT.md](../PRODUCT.md), [DESIGN.md](../DESIGN.md) | Product intent and design system (brand, tokens, tone). |
| [STORAGE-SPEC.md](STORAGE-SPEC.md) | The vault file format: frontmatter keys, folders, history, every property Quantos reads or writes. Update it for any format change. |
| [SECURITY-MODEL.md](SECURITY-MODEL.md) | Actors, permissions, approvals, network use, the Windows bridge. Update it for anything that touches trust. |
| [API.md](API.md) | Backend HTTP API contracts. |
| [USER-GUIDE.md](USER-GUIDE.md) | The user-facing guide (shipped in the zip and shown in Help). Every user-visible feature is described here. |
| [TROUBLESHOOTING.md](TROUBLESHOOTING.md), [CLI-REFERENCE.md](CLI-REFERENCE.md), [PLUGINS.md](PLUGINS.md), [AGENT-ADAPTERS.md](AGENT-ADAPTERS.md) | Shipped guides, also shown in Help. |
| [RELEASE-CHECKLIST.md](RELEASE-CHECKLIST.md) | Manual checks per release (build, packaging, writing, linked folders, agents, security, documents). |
| [PERFORMANCE.md](PERFORMANCE.md) | Measured performance. |
| [HANDOVER.md](HANDOVER.md) | How the owner works, open threads, machine and tool quirks. |
| [tools/dev/README.md](../tools/dev/README.md) | The development harness: run the app, drive a headless browser, accessibility scans. |
| `.herald/context/project.md`, `AGENTS.md` | Short project context loaded by agent tools. |

## 3. What's built, and where

Paths are relative to the repository root. "Core" is `src/Quantos.Core`, "Backend" `src/Quantos.Backend`,
"Client" `src/Quantos.Client`, "views" `frontend/src/components/views`, "lib" `frontend/src/lib`.

### Foundation (Release 1.0)
- **Vault and writes:** Core `WriteService.cs` (every vault change goes through it), `Storage/` (vault
  layout, atomic files, journal, history, trash), `Reconciler.cs`, `Cache/CacheIndex.cs` (SQLite, derived,
  rebuildable; bump `Version` when the schema or indexing changes).
- **Backend:** Backend `Program.cs` (DI and endpoint registration), `Api/*Endpoints.cs`, `Hosting/`
  (vault host, auth tokens, presence). Listens on 127.0.0.1 only.
- **Windows client:** Client `MainForm.cs` (WebView2 window, tray, bridge messages, exit and update
  flows), `BackendConnection.cs`, `HotKeys.cs`, `TerminalHost.cs`, `Updater.cs`.
- **CLI and MCP:** `src/Quantos.Cli` (`Program.cs` commands, `Mcp.cs` tools and the `tools`/`call` export).
- **Frontend:** Svelte 5 + CodeMirror 6 in `frontend/`. Shell `components/Shell.svelte`, tabs
  `lib/layout.svelte.ts` (`TabKind`) and `components/TabView.svelte`, commands `lib/commands.svelte.ts`
  and `lib/editorCommands.ts`, editor extensions `lib/editor/`, document store `lib/docs.svelte.ts`.

### Release 1.1 (all built)
| Feature | Main code |
|---|---|
| Custom styling, density | lib `appearance.svelte.ts`; vault `themes/*.css` |
| CSV import/export | lib `query.ts` (`parseCsv`, `toCsv`), `csvexport.ts`; Core `Export/ExportService.cs` |
| In-app AI, meaning search | Core `Ai/` (providers, encrypted keys, Anthropic SDK for Claude, OpenAI-style HTTP for others, `SemanticIndex`); Backend `Api/AiEndpoints.cs`; lib `ai.svelte.ts`; views `AskView.svelte` |
| Rolling backups | Core `Backups/BackupService.cs`; Backend `Api/BackupEndpoints.cs`; `components/BackupSettings.svelte` |
| Math, Mermaid | lib `diagrams.ts`, `editor/diagrams.ts` (KaTeX and Mermaid bundled, loaded on first use) |
| Read-only mode | Core `WriteService.LockRefusal` (`locked: true`); prefs `reading` |
| Find and replace | Core `Structure/FindReplaceService.cs`; views `ReplaceView.svelte` |
| Revision comparison | lib `diff.ts`; views `HistoryView.svelte` |
| Presentation | lib `slides.ts`, `present.svelte.ts`; `components/Presentation.svelte` |
| Focus timer | Core `Tasks/FocusService.cs`; lib `focus.svelte.ts`; views `FocusView.svelte` |
| Habits and metrics | Core `Tasks/HabitService.cs`; lib `habits.ts`; views `HabitsView.svelte` |
| Sprints, goals, analytics | Core `Tasks/PlanningService.cs`; views `SprintsView.svelte`, `GoalsView.svelte` |
| Audio | lib `recorder.svelte.ts`, `editor/attachments.ts` (player); Client `MainForm` permission handler |

### Release 1.2 (all built)
| Feature | Main code |
|---|---|
| Dependency Gantt | lib `gantt.ts`; views `GanttView.svelte` |
| Whiteboards (JSON Canvas in a `type: canvas` note) | lib `canvas.ts`; `components/Whiteboard.svelte` |
| Mind maps with annotations (footnotes) | lib `mindmap.ts`; views `MindmapView.svelte` |
| Global knowledge graph | Core `Structure/GraphService.cs`; views `GraphView.svelte`, `components/Graph.svelte` |
| Map (offline, Natural Earth via `world-atlas`) | Core `Structure/MapService.cs`; lib `geo.ts`; views `MapView.svelte` |
| Agent framework adapters | Cli `Mcp.cs` (`Export`, `Invoke`); `documentation/AGENT-ADAPTERS.md`; `examples/agents/quantos_tools.py` |

### Added after 1.2 (from use)
| Feature | Main code |
|---|---|
| In-app updates | Core `Updates/UpdateService.cs`; Backend `Api/UpdateEndpoints.cs`; Client `Updater.cs`, `MainForm.ApplyUpdateAsync`; lib `updates.svelte.ts`; `components/UpdateSettings.svelte` |
| Theming (any colours, fonts, presets) | lib `look.ts`, `appearance.svelte.ts`; `components/ThemeEditor.svelte`; Backend `PUT /api/themes/{name}` |
| Notes browser (list and tree) | views `NotesView.svelte`; Backend `GET /api/nodes/excerpts` |
| Help and About | views `HelpView.svelte` (guides imported from `documentation/`), `AboutView.svelte` |
| Scratchpad send-to, docking | lib `scratch.ts`; `components/Scratchpad.svelte`, `ScratchTargets.svelte`; Backend `POST /api/nodes/{id}/append` |
| Sidebars | `components/LeftSidebar.svelte` (customise, drag to reorder), `RightSidebar.svelte` (split panels) |
| Convert to task, breadcrumbs, daily markers, subtask completion | lib `totask.ts`, views `NodeView.svelte`, `DailyStream.svelte`, Core `Tasks/TaskService.SetStatus` |
| Linked folders (Markdown from another app, read and written in place) | Core `Storage/Vault.cs` (linked roots, `linked/<name>/…` paths), `WriteService.cs` (adopt by id, last write wins), `Storage/VaultWatcher.cs`; Backend `Api/NodeEndpoints.cs` (`/api/linked-folders`); `components/WorkspaceSwitcher.svelte`; `documentation/STORAGE-SPEC.md` section 9 |
| Publishing a folder as a website | Core `Export/ExportService.cs` (`Publish`); Backend `POST /api/export/site`; `components/WorkspaceSwitcher.svelte` |
| Slash commands and the block menu | lib `editor/slash.ts` (the `/` menu), `editor/blockinfo.ts`, `editor/blockmenu.ts`; `components/BlockMenu.svelte` |
| MCP settings page | Core `Agents/McpTools.cs`, `Agents/McpService.cs`; Backend `GET/PUT /api/mcp`; `components/McpSettings.svelte` |
| Speed (0.1.5.2) | Core `Cache/CacheIndex.cs` (bounded queries, `aliases_id` index, schema v10), `Markdown/Frontmatter.cs` (parse once, cache `Get`/`Values`), `Storage/AtomicFile.cs` (retry capped at 7), `Storage/VaultWatcher.cs` (chunk size 50), `Structure/QueryService.cs` (bounded fetch, `FirstImages` scoped to results), `WriteService.cs` (no read-back after save); lib `docs.svelte.ts`, `state.svelte.ts`, `links.svelte.ts`, `editor/` (rebuild only on doc/viewport/line change) |
| Fixes after 0.1.5.2 | Core `Structure/QueryService.cs` (every note in the vault is considered, not just the first page), `Cache/CacheIndex.cs` (`Excerpts` reads the body from the full-text table), `Markdown/Frontmatter.cs` (the parsed values are dropped when the document changes) |
| Collapsible headings and spell check | Frontend `lib/editor/setup.ts` (heading fold compartment), `lib/editor/headings.ts` (level-aware folding and the arrow on each heading), `lib/editor/spellcheck.ts` (new), `lib/prefs.svelte.ts` (`collapsibleHeadings`, `spellCheck`), `components/views/SettingsView.svelte` (toggles), `lib/editor/theme.ts` (`cm-spell-error`, `cm-heading-toggle`) |
| Block selection, dragging blocks and the block menu on a selection | Frontend `lib/editor/blockselect.ts` (Ctrl-click selection, drag to move, the drop line), `lib/editor/blockinfo.ts` (`fencedLines`), `lib/editor/blockmenu.ts` and `components/BlockMenu.svelte` (the menu works on every selected block), `lib/editorMenu.svelte.ts` (`blocks`) |
| Single-exe build | Client hosts Kestrel in-process (`src/Quantos.Client/BackendConnection.cs` calls `Quantos.Backend.Program.Build`); no separate `Quantos.Backend.exe` to orphan. Since 2026-11-07 the three programs share one runtime folder instead of being single-file executables (`build/build.ps1`, `src/Quantos.Client/PackedFolders.cs`) |
| Header and toolbar test update (2026-10-23) | `components/Shell.svelte` (60px header row, including mobile), `components/Header.svelte` (23.75px wordmark); `lib/toolbar.svelte.ts` and `lib/customize.svelte.ts` remove three navigation actions from defaults and clean persisted toolbar settings; `components/ToolbarSettings.svelte` excludes them from editor options. Daily stream, My Day and Tasks remain commands and views. |
| Neutral dark background (2026-10-23) | `styles/tokens.css` uses a lighter neutral gray page background (`#2a2b2d`) with darker tinted gray cards (`#202123`); `lib/look.ts` uses the same neutral base when deriving custom accents. `Quantos.Client/MainForm.cs` matches the native window bar to the page background. |
| Unified sidebar card (2026-10-23) | `components/LeftSidebar.svelte` uses a subtly lighter single panel with unboxed navigation rows and quiet hover/active fills. |
| Window and scrollbar refinements (2026-10-23) | `CaptionButton.cs` matches the neutral gray chrome; `MainForm.cs` keeps a native sizing frame with working edge hit-tests and subtle DWM corners; shared CSS hides scrollbar visuals while keeping scrolling; `Header.svelte` shows directional sidebar toggle glyphs. |
| Split panes (2026-10-23) | `components/Pane.svelte` hides the visible tab-name strip, keeps a small close button at the active pane's upper-right, and highlights the focused pane with a quiet neutral outline and surface tint. `components/PaneArea.svelte` renders two separate neutral cards with an 8px gutter and keyboard-resizable divider; `commands.svelte.ts` and the command palette provide Next tab/Previous tab. `Shell.svelte` removes a redundant spacer row and outer pane frame; `RightSidebar.svelte` removes the full-height divider and matches its card surface. `Header.svelte` gives pressed sidebar toggles neutral gray backgrounds. `MainForm.cs` suppresses the bright DWM frame border after the window appears while retaining all-edge resizing. |
| Build package validation (2026-10-23) | `build/build.ps1` checks the Vite exit code immediately; it cannot package a stale `wwwroot/index.html` after a failed frontend build. |
| Right Tasks panel, header and window edge (2026-10-23) | `components/TasksPanel.svelte` removes a duplicate heading and nested task cards, and makes the quick-add field and task list compact. `RightSidebar.svelte` adds a consistent 8px right inset and puts Add a panel inside the last card. `Header.svelte` places New left with the workspace and Split and Quick Capture before Search; one Toolbar setting toggles labels on all four buttons. `Quantos.Client/MainForm.cs` hides DWM's border during non-client paint and after Windows theme/composition changes, with a blended-color fallback. |

## 4. Roadmap

From BUILD-PLAN section 14. Each needs a scope decision from the owner before it is assigned to a release.

| Item | Notes and dependencies |
|---|---|
| Broader content importing | Independent of the rest. Candidates: Obsidian (closest format), Notion export, Evernote `.enex`, OneNote, Apple Notes, plain Markdown folders. Imports should go through `WriteService` and preserve links. |
| Containerized shared-vault server | Built for the approved single-owner/device scope; see SERVER.md. The complete local backend remains in each app. |
| Multiuser accounts and sign-in | Still deferred. The current shared server is one owner's vault/devices with separate app and MCP keys, not multiuser collaboration. |
| Hosted migration | Portable container, persistent volume and migration procedure built; an actual hosted move remains unverified. |
| Offline editing and sync | Built with complete local vaults, persisted checkpoints and conservative conflict review. |

Gaps noticed along the way (not in the plan): code signing of the executables (SmartScreen and
antivirus warnings, and a stronger update trust anchor than the checksum alone); public Android signing/distribution;
`RELEASE-CHECKLIST.md` needs the 1.1/1.2 features.

## 5. Verification status

- Windows frame theme (2026-10-28): local private build `2026.28.10.16` retains release `0.2.3`.
  The main WebView sends resolved background/text/interaction colors through the existing trusted
  bridge on initial render and CSS changes. Native frame, caption controls and WebView background
  update together; malformed palettes and popup messages cannot recolor the main window.
  Five native client tests pass, including the regression that failed against the old code;
  124 frontend tests pass. Browser fixture `frontend/tests/windowAppearance.html` passed runtime
  dark/light, light startup, custom stylesheet/inline background, translucent and modern CSS color,
  deduplication and observer teardown checks. Svelte check has zero errors and nine existing warnings.
  Full package/ZIP validation passed with 242 backend/core and five native tests. Packaged self-check
  passed with zero warnings. The owner's test copy was replaced/restarted; all three executable
  hashes match and startup reports Page loaded / HTTP 200. Native visual and maximize/restore
  verification remains pending: Computer Use returned inaccessible control geometry and an unrelated
  desktop screenshot, so no successful installed-window theme interaction is claimed.

- Task popup (2026-10-27): Windows/browser clicks use the full editor over the retained workspace;
  Android stays on normal pages. Popup state is transient; API writes are observed for pending or
  failed changes without changing their return values or auth. Browser acceptance verified a mounted
  source at 2200px, editor focus return, title/source-label refresh, nested source links, title and
  reminder failure/retry, nested due-date prompt layering and Escape, disk-conflict resolution that
  remains resolved on reopening, and closing a saved popup when list refresh is offline. Automated
  tests cover platform routing, modified navigation, write completion ordering, failed-field retry,
  and clearing resolved body/raw conflict drafts. Native Android interaction was not exercised.
  Delivery: private Windows build `2026.27.10.14`, release `0.2.2`, passed 124 frontend / 242
  backend-core / four native tests, typecheck (zero errors, nine existing warnings), independent
  review, ZIP validation and packaged self-check (zero warnings). A 390px browser popup had no
  horizontal overflow. The owner's staging copy was installed/restarted; all three executable
  hashes match, Page loaded reports HTTP 200 and served assets report the new build ID. The native
  Windows accessibility tree showed the full task popup open. Close/scroll/failure acceptance was
  exercised in the browser; no Android APK or public release was produced.

- Sidebar task layout (2026-10-27, frontend build `2026.27.10.12`): Tasks and docked My Day use
  title-first rows with smaller metadata underneath, including assigned priority and distinct planned
  dates. Existing badges are preserved. Browser checks in the isolated development vault covered
  264–266px rows, absent metadata, long unbroken waiting text without horizontal overflow, task
  opening/completion, Alt+Down reorder with retained focus and unchanged full-page Tasks layout.
  All 111 frontend tests passed; svelte-check reported zero errors and nine existing warnings;
  Vite build and independent review passed. The subsequent Windows staging package is build
  `2026.27.10.13`, release `0.2.2`: all 111 frontend, 242 backend/core and four native tests passed;
  backend ran sequentially after one log-lock cleanup failure. ZIP validation and packaged self-check
  passed (zero self-check warnings). The owner's local staging copy was replaced and restarted;
  executable hashes match, startup reports Page loaded / HTTP 200 and served assets contain the build
  ID. No Android installation or public publication was performed.

Verified: everything listed in section 3 has unit or acceptance tests for its logic and was exercised
in a browser against the dev backend (screenshots and accessibility scans). The in-app update check and
download were tested against the real GitHub release.

Verified on the owner's machine: the update *install and restart* step in the Windows client. The
owner updated 0.1.5.1 → 0.1.5.2 through *Settings › Updates* and the new version started. (The
v0.1.5.2 asset first published was packed wrongly and the updater refused it; it was replaced with
one built by `build/build.ps1`.)

Not yet verified (needs the owner's Windows machine, or a real account):
- The pop-up scratchpad window's send keys (the docked scratchpad is tested).
- Real AI providers (tested only against a local fake OpenAI-style server); Claude via the Anthropic SDK.
- The manual items in `RELEASE-CHECKLIST.md` on the target laptop (no admin rights): packaging,
  tray, native dialogs, sleep and time-zone changes, global shortcuts.

Known: convert-to-task was reported not working in the pop-up scratchpad (fixed in 0.1.4: the window
had no shortcut handling).

## 6. Rules that hold the design together

- **Every vault write goes through `WriteService`.** Never write vault files directly. Derived data
  (cache, embeddings) lives in `client-data/cache` and must be rebuildable.
- **Files are the truth.** Notes are Markdown with YAML frontmatter and a ULID `id`. New features store
  their data as plain properties or Markdown in notes where possible (habits on daily notes, focus
  sessions under `## Focus`, mind-map annotations as footnotes, whiteboards as JSON Canvas). Document
  new keys in `STORAGE-SPEC.md`.
- **Actors and permissions.** Every request has an actor (user, CLI, agent, plugin, automation,
  system). Agents start read-only. Person-only actions (backups, updates, bulk replace, unlocking,
  theme files) check `ActorKind.User or Cli`.
- **Local and private by default.** The backend binds to 127.0.0.1. Nothing goes over the network
  unless the person asks (AI providers they configure, update checks); the map and fonts are bundled.
- **Accessible.** WCAG AA contrast, keyboard paths for every pointer action, labelled controls. Run axe
  on any new view.
- **User-facing text** is plain, specific British-leaning English with no jargon; the user guide is
  updated with every visible change.

## 7. Working on it

- **Build and test:** `pwsh build/build.ps1` (frontend build, all .NET tests, three self-contained
  single-file exes, zip in `publish/`). Quicker loops: `dotnet test tests/Quantos.Tests`,
  `cd frontend && npx vitest run`, `npx svelte-check --threshold error`.
- **Run for development:** `pwsh tools/dev/start.ps1` starts the backend against a copy of the example
  vault in `.dev/`, Vite and a headless Edge, and opens the app signed in; `tools/dev/edge.mjs` drives it
  and `tools/dev/axe.mjs` scans it. See [tools/dev/README.md](../tools/dev/README.md).
- **Frontend pitfalls seen in this codebase:**
  - `bind:view` to a component prop with a fallback can't start as `undefined`; start it as `null`.
  - Several `svelte-ignore` codes: one comment per code, stacked directly above the element.
  - The Vite dev server reloads modules with new URLs; a `import('/src/...')` from a test script can get
    a stale copy, so drive views through the UI when testing.
  - The editor binds `Mod-Enter`; window-level handlers that must win use the capture phase.
- **Windows specifics:** `build/build.ps1` has CRLF line endings. Single-file exes are deliberately
  uncompressed (startup); `IncludeAllContentForSelfExtract` stays on for the client (PowerShell).

## 8. Releasing

1. Follow [build/VERSIONING.md](../build/VERSIONING.md): release and build ID are separate. Advance
   `build/build-id.txt` once per new source/build set with `pwsh build/next-build.ps1`; variants share it.
   Bump the release version when requested: `build/build.ps1` (`$Version`), `frontend/package.json` and the top two
   `version` fields in `frontend/package-lock.json`, `<Version>` in the Backend, Cli and Client `.csproj`
   files, and the MCP `serverInfo` version in `src/Quantos.Cli/Mcp.cs`. Android's display/backend version
   follows the release; its versionCode is `major*10000 + minor*100 + patch`, like Lohe.
2. `pwsh build/build.ps1` (must pass all tests). A released build has no build mark: the mark that
   names the commit is only for a staging copy (`-Mark`), so the app tells them apart.
3. Commit "Version x.y.z", tag `vx.y.z`, push `main` and the tag.
4. Publish the versioned Windows ZIP and public release-signed ARM64 APK. Use numeric tag `vx.y.z`
   for legacy Windows updater compatibility, with the build ID in the release title and asset names.
   The ZIP is `Quantos-x.y.z-build-YYYY.DD.MM.revision-win-x64.zip`: the in-app updater accepts its suffix and needs
   the SHA-256 `digest` GitHub records for it.
5. Add the release to `CHANGELOG.md` and update this file.
6. **Stage the new test build into the owner's app copy and restart it.** The owner tests from
   `C:\Users\davem\Apps\Quantos\Quantos\application` (their vault is `C:\Users\davem\Quantos\Vault`), so a
   build that isn't put there isn't being used. `pwsh tools/dev/stage.ps1` closes the running client,
   replaces the three programs in that `application` folder with the ones from
   `publish\Quantos\application` — renaming the old files to `*.old` first, because a running `.exe`
   can be renamed but not overwritten — copies the updated documents across, and starts `Quantos.exe`
   again. Confirm it came up from the `Startup:` and `Page loaded` lines in
   `client-data\logs\client-<date>.log`.

### Task popup, navigation and editable #task schema (2026-10-26)

Private Windows build `2026.26.10.6`, semantic version `0.2.2`, is staged in the owner's test copy
and restarted (Page loaded / HTTP 200). Inline task text/chips open the full task editor in a native
HTML dialog while retaining the note's editor, cursor and viewport. Close/Escape saves and restores
focus without scrolling; source task labels refresh after a popup rename. Common task properties
now come from editable `#task` fields. The default definition is synthesized until explicitly saved
and applies to existing tasks, tag queries, counts, inheritance and migrations without rewriting
files. Field display-name edits retain stable keys; native task keys do not rekey unrelated schemas.
Header Back/Forward stays available on compact layouts and retains note scroll, including long
CodeMirror documents after their measured heights settle. Existing and pinned tab navigation is recorded.

Validated: 109 frontend / 242 backend-core / 4 native client tests; Svelte check has zero errors
and nine existing warnings. Full .NET tests passed sequentially after unrelated parallel native
sign-in and log-disposal flakes. Browser acceptance verified task values/custom fields, source title
refresh, a real #task form, keyboard focus/Escape, exact 3671px note return and navigation, and a
390px popup with no horizontal overflow. Package/archive validation and self-check passed with
zero self-check warnings. Native Android runtime/installation remains unverified for this change.

### Android note folders supersede task popup scope (2026-10-26)

The owner clarified that note folders on Android are the intended feature; task popups were removed.
Phone Notes browses folders/subfolders, shows direct notes and recursive folder counts, and uses
`folder:` tab arguments so Back/Forward and returning from a note retain the folder. Empty folders
are not listed. Private Debug ARM64 build `2026.26.10.10` keeps release version `0.2.2` and the phone's
existing signing certificate. The preceding Windows-only delivery did not fulfill this scope.

105 frontend tests passed; Svelte check has zero errors and nine existing warnings. The Android
build has zero warnings/errors. Native 411px SM-S948U touch testing verified opening nested folders
and a note, returning to its folder, parent navigation, Forward and New note saving in the current
folder; the installed build identity is confirmed and the task-popup bundle is absent.
Original active counts stayed 24 default / 614 Videos after test cleanup. Existing server DNS failure
was recorded before and after the update (zero sync conflicts); no sync-health claim is implied.
See ignored `.dev/note-folders-phone-results.json` and native screenshot. No public release occurred.

### Android icon and physical folder tree (2026-10-26)

Build `2026.26.10.11` is installed privately on the owner's phone. Android launcher and browser icon
use the Quantos Q rendered from the canonical SVG, replacing the mistaken publisher raster.
Phone Notes now uses the actual folder API, preserving containing directories and empty folders,
and includes Archive with labelled archived notes. A workspace picker and New folder action are
available directly in Notes. New note, breadcrumbs and history retain full physical directory paths;
older phone layouts migrate their previous Notes-relative paths.

111 frontend tests pass; Svelte check has zero errors / nine existing warnings. Android build has
zero warnings/errors. Actual phone taps verified a folder list matching the API (5/5 Default and
17/17 Videos), empty folders, Archive, creation in the selected folder and navigation. Active counts
were unchanged by acceptance cleanup. APK icon extraction and Android App info both confirmed the
correct Q icon. This supersedes the earlier active-note-only folder limitation; no Windows staging
or public release was performed.


### Interface refinements (2026-10-28)

Private Windows and Android release 0.2.4/build 2026.28.10.21 is installed. All six review findings are fixed, plus native Android Capture naming/target size, the theme disclosure touch target, and embedded backend version identity. All 391 automated tests passed during the change; final adjustments passed typecheck (zero errors/nine existing warnings), 15 browser assertions and axe (no violations). Two independent review rounds ended clean. Windows ZIP/self-check passed (zero self-check warnings), all installed executable hashes match, and the client log confirms HTTP 200 at 14:24:24. Android built without warnings/errors, passed signature verification and install-r, and the physical SM-S948U confirms version/build, 48px controls, Notes/Back, real IME visibility, Tasks Options and Appearance reflow. Note/workspace counts are unchanged. Windows GUI automation remains unavailable; three source-supported host findings remain in UI-DESIGN-SCAN-2026-10-28.md. The owner confirmed that the phone theme change was intentional and requested keeping the current theme. No restoration or recovery preference writes were made; this item is resolved. No commit, push or public release. Preserve unrelated local feature-gap changes.


Task priority is Critical, High, Medium, or Low (stored as 1–4 in that order). Task effort is Low, Medium, or High; quick add accepts `~low`, `~medium`, or `~high`. Older minute estimates remain until changed and continue to support duration-based planning; selecting an effort level replaces the old estimate.

Task level changes are uncommitted and require a browser walkthrough: the development sign-in failed against the existing service. My Day no longer shows a duration total because effort levels cannot be summed as minutes.

Sidebar section expansion and custom navigation choices are retained on this device. The Windows client remembers its active browser profile when it must use a fallback profile.

## Link a folder: native Browse (2026-11-09)

Added an optional folder mode to Ask, a request-correlated frontend picker helper, and an origin-checked main-page Windows bridge handler. The native picker is deferred outside the WebView callback, owned by the client, and guarded against concurrent requests. Cancellation/error preserves text; dialog cleanup ignores late replies. Linked drive/UNC root paths retain their separators. Release remains 0.2.10; private build 2026.09.11.41. Validation: 163 frontend, 353 backend/core and seven native tests passed; svelte-check has zero errors/warnings. Independent design and code reviews passed with no remaining findings. Browser acceptance covered selection/root path, cancel, error, manual entry and late replies. Package/ZIP and self-check passed (zero self-check warnings). Staged/restarted owner copy: HTTP 200 and matching executable/managed assembly hashes. Actual Windows picker selection populated the path; cancelling a reopened picker preserved it. Dialog left empty and ready for the owner. Existing .NET test analyzer and WindowsBase reference warnings remain. No commit, push, public release or Android build.

## Note location clipboard commands (2026-11-09)

Notes list/tree and Files context menus now offer Copy filename, Copy path (containing folder), and Copy path + filename (full location). Linked-folder locations resolve against the configured external root. Shared helper preserves Windows/UNC/POSIX roots and reports clipboard failures. Private build 2026.09.11.42, release unchanged at 0.2.10. Design/readiness and independent code review passed. Nine focused tests, zero-error/warning typecheck and browser acceptance of all three commands in both menus plus failure feedback passed. Packaging/staging results recorded at handoff.

Validation complete: 172 frontend, 353 backend/core and seven native tests passed; initial backend run hit a temporary test-log access crash, isolated retry passed. Package/ZIP and self-check passed (zero self-check warnings). Owner copy staged/restarted with HTTP 200 and matching executable/managed assembly hashes. No commit, push or public release. Browser verified both menus using intercepted clipboard writes; native clipboard interaction was not separately exercised.


## Tag scope and folder bridge settings (2026-11-09)

Per-tag scope editing, workspace-filtered schema caches and a vault-wide new-tag scope preference are implemented. Default is workspace-specific. Owner requested existing tags in videos; offline maintenance uses verified backup, isolated rehearsal, atomic manifest and unchanged note hashes. App-hosted folder-bridge setup/status/start/stop/removal is implemented under Settings > Shared vault; Windows only, runs while app backend is open, saves stopped, preserves source and private recovery. Immutable encrypted connection binding and pause/drain lease cover disconnect, server reconfigure and vault changes. No live bridge mapping was configured. See final validation record appended after build.

Migration completed and verified: 836 formerly implicit tags now have Videos-specific definitions; all 1,278 preexisting note files have unchanged hashes. Existing names, including spaces, are preserved. Default setting saved as workspace-specific. Backup and manifest: C:\Users\davem\Projects\Quantos-maintenance\scope-migration-2026-11-09-3. Initial preflight attempts made no source changes. Inline-only hashtag text was left unchanged, matching existing app tag semantics. Validation: 175 frontend, 373 backend/core (sequential retry after native sign-in timeout), seven native tests; zero typecheck errors/warnings. Browser covers default persistence, both scope directions, explicit default-workspace selection under shared preference and bridge stopped-save/cancel-start/remove fixture. No actual folder bridge configured or started.


Delivery: private Windows release 0.2.10 build 2026.09.11.44 packaged/ZIP verified, self-check zero warnings; staged/restarted owner's copy with matching executable and managed-assembly hashes and startup HTTP 200. All 555 automated tests passed. Existing folder picker and clipboard work was preserved. No commit, push, public release, Android APK install, or real folder-bridge transfer. Owner vault migration verified separately above.


## Notes definition visibility fix (2026-11-09)

Desktop/phone Notes now excludes supertag definitions and synced blocks, including physical folder counts and the vault-owned Supertags directory. Tagged content remains visible; Files and Manage supertags unchanged. Frontend-only filter change, no vault data writes.

Delivery: Windows 0.2.10 build 2026.09.11.45 installed/restarted with HTTP 200 and matching executable/managed assembly hashes. All 178 frontend tests passed; svelte-check zero errors/warnings; independent review no findings. Browser before/after verified definition rows 3 to 0 with 20 content rows retained, tree schema rows absent, Manage supertags still retained all three test definitions. Package/ZIP and self-check passed (zero self-check warnings). Backend unchanged; its previously passing suites were not rerun for this frontend-only fix. No vault data changed, no commit/push or Android installation.

## Branch review and local build (2026-11-10)

Reviewed code-improvements independently in two rounds. Fixed encoded plugin queries being rejected while retaining endpoint and traversal restrictions; added a message-bridge regression test. Release remains 0.2.11; private build 2026.10.11.47. Merged through PR #4 (0e27aea). All GitHub Windows/Linux tests and Windows package checks passed. Local: 179 frontend and 7 native tests passed; svelte-check zero errors/warnings; package/ZIP checks and self-check passed (zero warnings). Initial local backend run: 371/373 passed; discovery and Edge PDF checks failed under severe memory pressure; extended sequential retry was interrupted after stalling, so those local failures remain unresolved. Claude CI review action failed during execution; two local independent review rounds completed clean after the plugin fix. Staged/restarted the owner copy with matching executable/assembly hashes and Page loaded HTTP 200 at 12:02:28. No public release or Android install. Broader interactive editor acceptance was not repeated.


## Antigravity theme preview test build (2026-11-10)

Built origin/code-improvements commit 5402b4c into private Windows release 0.2.11 build 2026.10.11.48. All 180 frontend tests passed; svelte-check zero errors/warnings; package/ZIP checks and packaged self-check passed (zero warnings). Staged/restarted the owner's usual copy; executable and managed assembly hashes match and current Page loaded reports HTTP 200. Backend code unchanged; backend/native suites and broader interactive theme acceptance were not repeated. No merge, push, public release or Android install for this build.

## Primary text picker and rounded status bar (2026-11-10)

Private Windows 0.2.11 build 2026.10.11.50 fixes primary text overrides being ignored without a custom background and silently contrast-adjusted with one. Exact selected text colours now apply independently; explicit secondary overrides retain precedence. StatusBar has a full rounded 12px border. Two regression tests failed before and pass after. Browser fixture textColour.html verifies live input events and exact computed text on light/dark bases plus rounded corners. Independent diagnosis agreed; review no findings. Delivery verified: 182 frontend tests passed, svelte-check zero errors/warnings, browser fixture 14 checks passed. Package and self-check passed with zero self-check warnings. Installed hashes match; restarted owner copy Page loaded HTTP 200 at 13:58:48. Backend/native suites not rerun for this frontend-only change. No commit, push, merge, public release or Android install.


## Main and secondary text groups (2026-11-10)

Private Windows 0.2.11 build 2026.10.11.52 replaces Soft/Muted/Faint text controls with Main text (content and primary labels) and Secondary text (metadata, hints, placeholders). Selected colours are exact; legacy shades remain until group editing. Automatic resets the group. Design gates and independent review clear. All 184 frontend tests passed after retrying an unrelated spellcheck timeout; svelte-check zero errors/warnings. Browser fixture verified 38 checks including actual labels/metadata, repeated input, legacy clearing and both group resets on light/dark bases. No backend/native suites rerun. Package/ZIP checks passed; self-check zero warnings. Staged/restarted owner copy with matching executable/managed assembly hashes and Page loaded HTTP 200 at 14:20:18. No commit, push, merge, public release or Android install.


## Interface spacing pass (2026-11-10)

Private Windows 0.2.11 build 2026.10.11.53 tightens shell/header, removes doubled panel-to-status margins and phantom sidebar grid gutters, aligns outer insets/gaps at8px, and reduces settings/editor padding. Android expanded header touch height retained; narrow overlays account for shell insets; right-panel resizing matches new padding. Browser spacing fixture passed1440/800/640px widths (outer/status gaps8px, no document overflow, both-sidebars-closed gutters removed). Actual appearance screenshot checked. Independent layout review no findings. All184 frontend tests pass; typecheck0 errors/warnings; Impeccable scans clean; Herald valid. Native CUA window inspection aborted; Android device not tested. Package/ZIP checks and self-check passed (zero self-check warnings). Staged/restarted owner copy with matching executable/managed assembly hashes and startup HTTP200 at14:38:06. No commit/push/public release or Android install.


## Version update and GitHub push (2026-11-11)

Owner requested release version 0.3.1; separate build ID is 2026.11.11.54. Includes the pending main/secondary text controls, exact text colours, rounded status bar and interface spacing work. Android versionCode is 301. Independent pending-change review: no findings; typecheck zero errors/warnings; browser text fixture 38 checks and desktop spacing fixture passed. Windows build and staging validation recorded below when complete. Owner subsequently requested merging all work to main and publishing v0.3.1 with Windows and release-signed Android artifacts. Validation: 184 frontend tests and seven native tests passed; backend suite 372/373 initially, discovery health-check passed on isolated retry.
