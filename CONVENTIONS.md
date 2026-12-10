# Quantos coding conventions

A short reference for anyone (person or model) writing code here. The full picture is in
[documentation/PROJECT-STATUS.md](documentation/PROJECT-STATUS.md); where the two differ, that file wins.

## Languages

- **Backend, CLI, client, server:** C# on .NET 10 (`net10.0`; the Windows client is `net10.0-windows`).
  `Nullable` and `ImplicitUsings` are on in every project. File-scoped namespaces (`namespace Quantos.Core;`).
- **Frontend:** Svelte 5 with TypeScript, built with Vite; tests with Vitest (happy-dom).
- **Android:** .NET Android project in `android/`.
- **Scripts:** PowerShell 7 (`pwsh`) for build and dev tooling; Node (`.mjs`) for browser helpers.

## Folder layout

| Folder | What's in it |
|---|---|
| `src/Quantos.Core` | Vault, storage, cache, AI, export and other shared logic |
| `src/Quantos.Backend` | Local web backend (binds to 127.0.0.1) |
| `src/Quantos.Cli` | `quantos-cli` and the MCP server |
| `src/Quantos.Client` | Windows desktop client (WebView2) |
| `src/Quantos.Server`, `src/Quantos.FolderBridge` | Shared server and folder bridge |
| `tests/Quantos.Tests`, `tests/Quantos.Client.Tests` | .NET tests |
| `frontend/src/components` | Svelte components |
| `frontend/src/lib` | TypeScript modules and Svelte state (`*.svelte.ts`) |
| `frontend/tests` | Vitest tests |
| `build/` | Build, versioning and Android scripts |
| `tools/dev/` | Dev harness (backend + Vite + headless Edge) |
| `site/` | The only published website (GitHub Pages) |
| `documentation/` | Handover, status and specs |

## Naming

- C#: one main type per file, file named after it in PascalCase (`ConfigStore.cs`). Tests end in
  `Tests` (`BackupTests.cs`).
- Svelte components: PascalCase (`BlockMenu.svelte`).
- TypeScript modules: camelCase (`automationGrants.ts`); rune-based state modules end `.svelte.ts`.
- Frontend tests: `<module>.test.ts` in `frontend/tests`.
- Match the indentation and style of the file you are editing.

## Rules that must not break

- Every vault write goes through `WriteService`. Files are the truth; cache must be rebuildable.
- New note keys are documented in [documentation/STORAGE-SPEC.md](documentation/STORAGE-SPEC.md).
- Nothing goes over the network unless the person asks. Never commit keys or private vault data.
- Accessible UI: labelled controls, keyboard path for every pointer action, run axe on new views.
- User-facing text: plain, specific English; update the user guide with visible changes.

## Build and test

```powershell
dotnet test tests/Quantos.Tests          # backend/core tests
dotnet test tests/Quantos.Client.Tests   # Windows client tests
cd frontend; npx vitest run              # frontend tests
cd frontend; npx svelte-check --threshold error
pwsh build/build.ps1                     # full build: frontend, all tests, package in publish/
pwsh tools/dev/start.ps1                 # run locally for checking in a browser
```

All tests must pass before a commit. Release and build ID rules are in [build/VERSIONING.md](build/VERSIONING.md).

## Commits

One clear sentence describing the user-visible change (for example "Make app icon background
transparent"). No attribution lines. Ask the owner before any release or publish.
