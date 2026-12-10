# Quantos design guide

This guide describes what the code does today. The source of truth is
`frontend/src/styles/tokens.css` (tokens), `frontend/src/styles/base.css` (shared controls),
`frontend/src/styles/android.css` (phone and tablet), `frontend/src/lib/appearance.svelte.ts`
(accent and density) and `frontend/src/lib/look.ts` (custom themes). If they disagree with
this file, the code wins: update this file.

Rule for new code: use a token (`var(--…)`) for every colour, font, size, radius, shadow and
timing. Do not add new hex colours or pixel sizes in components when a token exists.

## Brand

- **Palette:** dark charcoal `#0c131d`, off-white `#edf2fa`, blue `#78b6ff`.
- **App icon:** `brand/quantos-icon.svg` (the Q on a transparent background since 0.3.5). Copy in the app:
  `frontend/src/assets/quantos-icon.svg`.
- **Wordmark:** the icon used as the letter Q followed by "UANTOS" in Bruno Ace SC, caps,
  outlined, flat treatment (locked 2026-10-15). The file is `brand/quantos-wordmark.svg`
  (copy in `frontend/src/assets/`). It fills from `currentColor`, so it takes the text colour
  and works on light and dark. Rules are in `brand/BRAND-SPEC.txt`:
  - the Q is always 1.99× the cap height; the gap is 0.15× the Q, ink edge to ink edge;
  - scale the whole wordmark, never re-space or resize the parts;
  - `quantos-wordmark-glow.svg` is an alternative, not the shipped asset.
- **In the app:** the wordmark is inlined in the header at 23.75px high (`color: var(--text)`)
  and hidden under 720px wide; the phone header shows it at 22px (max 80px wide under 440px).
  It always has `role="img"` and `aria-label="Quantos"`.

## Typography

| Token | Font | Used for |
|---|---|---|
| `--font-body` | Source Sans 3 (fallback Segoe UI, system-ui) | Interface and body text |
| `--font-mono` | IBM Plex Mono (fallback Cascadia Mono, Consolas) | Code, keys, labels, badges |
| `--font-display` | Chakra Petch Bold | Dialog titles, empty-state headings |

All three are bundled in `frontend/public/fonts/` (no network fonts).

Type scale: `--fs-xs` 11px, `--fs-sm` 12px, `--fs-base` 13px, `--fs-md` 14px, `--fs-lg` 16px.
Body text is `--fs-lg` at line height 1.5. Headings use line height 1.2 and balanced wrapping.
The editor has its own size and width: `--editor-size` (default 17px) and `--editor-width`
(default 760px), both set from Settings. The writing typeface setting offers Sans (Source
Sans 3), Serif (Georgia), Mono (IBM Plex Mono) and System.

Small caps-style labels (`.label`): mono, 600, `--fs-xs`, uppercase, letter spacing .09em,
`--text-faint`.

## Colour

Two built-in themes, dark (default) and light (`data-theme="light"`).

| Token | Dark | Light | Use |
|---|---|---|---|
| `--bg` | `#2a2b2d` | `#f5f7fb` | Page background |
| `--bg-raised` | `#252628` | `#ffffff` | Buttons, dialogs, header, status bar |
| `--bg-panel` | `#202123` | `#eef2f8` | Cards, sidebar, editor |
| `--bg-hover` | `#303133` | `#e4eaf3` | Hover |
| `--bg-active` | `#393a3c` | `#d9e4f2` | Pressed / current |
| `--bg-select` | `#254a70` | `#bcd6f5` | Text selection |
| `--bg-input` | `#1b1c1e` | `#ffffff` | Inputs |
| `--line` | `#414244` | `#d6dde8` | Dividers |
| `--line-strong` | `#505153` | `#c3cddc` | Control borders |
| `--line-focus` | `#78b6ff` | `#78b6ff` | Focus border |
| `--text` | `#edf2fa` | `#0c131d` | Main text |
| `--text-soft` | `#c5d0df` | `#26364a` | Secondary labels, button text |
| `--text-muted` | `#9fb0c6` | `#4f6078` | Metadata, hints |
| `--text-faint` | `#8b9bb2` | `#5e6c80` | Labels, placeholders |
| `--accent` | `#78b6ff` | `#1a66c4` | Links, primary buttons, focus |
| `--accent-strong` | `#a3ccff` | `#1559ad` | Accent hover / text on wash |
| `--accent-ink` | `#091321` | `#ffffff` | Text on accent |
| `--accent-wash` | `#142338` | `#e3eefc` | Accent background tint |
| `--danger` / `-wash` | `#ff8a8a` / `#3a1c22` | `#c43a3a` / `#fbe7e7` | Errors, delete |
| `--warn` / `-wash` | `#f4c46a` / `#33291a` | `#865a00` / `#fbf1dc` | Warnings |
| `--ok` / `-wash` | `#7fd8a6` / `#16302a` | `#17774a` / `#e2f5eb` | Success |

Area tokens: `--sidebar-bg`, `--editor-bg` (both `--bg-panel`), `--statusbar-bg`
(`--bg-raised`), `--header-bg` (a slight gradient from `--bg-raised`).

Other colours:
- **Task priority:** `--p1` `#e5484d` (Critical), `--p2` `#f4b35e` (High), `--p3` `#38a169`
  (Medium), `--p4` `#4f8ddb` (Low).
- **Categories** (graph and map nodes, workspaces): `--cat-1` to `--cat-8`: blue `#78b6ff`,
  green `#7fd8a6`, orange `#f4b35e`, violet `#c49bff`, red `#ff8a8a`, cyan `#78d3e8`,
  yellow `#f4e06a`, grey `#b8c4d6`.
- **Special surfaces:** `--bg-glow` `#15263c`, `--bg-viewer` `#525659` (document viewer),
  `--term-text` `#d6e2f1` (terminal), `--scrim` (dialog backdrop, near-black at 60%).

**Accent presets** (Settings › Appearance, per device), each with a dark and a light value:
Blue `#78b6ff`/`#1a66c4` (default), Teal `#5fd3c4`/`#0d7268`, Green `#7fd8a6`/`#17774a`,
Violet `#b6a2ff`/`#6741c9`, Amber `#f4c46a`/`#855a00`, Rose `#ff96b5`/`#b3264f`. A preset
also sets `--line-focus`, and derives `--accent-strong` (75% accent mixed with text),
`--accent-wash` (14% accent on the background) and `--accent-ink`.

**Custom themes** (`lib/look.ts`): a person can pick a background, main text, secondary text
and accent; panels, hover, lines and softer text are calculated from the background so text
stays readable. Every area token above can also be set one by one, plus the four fonts and an
interface text scale of 0.9–1.25. Themes can be saved as vault theme files.

## Spacing, size and shape

- **Spacing scale:** `--space-0` 2px, `-1` 4, `-2` 6, `-3` 8, `-4` 10, `-5` 12, `-6` 16,
  `-7` 20, `-8` 24, `-9` 32. Existing pixel values were snapped to these steps; new code should
  use the tokens.
- **Radius:** `--radius-sm` 4px, `--radius-md` 6px, `--radius` 8px (default), `--radius-lg`
  12px, `--radius-pill` 999px.
- **Shadows:** `--shadow-sm` (small lift), `--shadow-md` (menus, popovers), `--shadow`
  (dialogs; softer in light theme).
- **Motion:** `--dur-fast` .12s, `--dur-base` .25s, easing `--ease`. Reduced-motion turns all
  animation and transitions off.
- **Layout:** left sidebar `--sidebar-w` 248px, right sidebar `--rightbar-w` 296px, status bar
  `--statusbar-h` 26px (30px on Android).
- **Density** (Settings › Appearance, per device): `--d` is 0.82 compact, 1 comfortable,
  1.18 spacious. Tabs are `34px × --d` high.
- **Touch:** `--touch-min` 44px. On Android, buttons, selects, inputs and icon buttons are at
  least 48px.

## Components (shared classes in base.css)

- **`.btn`:** 30px high, 12px side padding, `--radius`, `--line-strong` border, `--bg-raised`,
  600 weight, `--fs-base`. Variants: `.primary` (accent fill, `--accent-ink` text),
  `.danger` (danger text and border, danger wash on hover), `.ghost` (no border or fill).
  Disabled is 50% opacity.
- **`.icon-btn`:** 28×28px, `--radius-sm`, no border, `--text-muted`. Pressed
  (`aria-pressed="true"`) shows accent on accent wash.
- **`.input`:** 32px high, `--radius`, `--bg-input`, `--line-strong` border; on focus the border
  turns accent with a 3px soft accent ring.
- **`.chip`:** small rounded tag, `--radius-lg`, `--fs-sm`; border turns accent on hover.
- **`.badge`:** pill, mono 600 `--fs-xs`. Variants `.accent` and `.warn`.
- **`kbd`:** mono `--fs-xs`, raised, with a thicker bottom border.
- **Dialog** (`components/Dialog.svelte`): centred on a `--scrim` backdrop, max 460px wide,
  `--bg-raised`, `--line-strong` border, `--radius`, `--shadow`, 20×24px padding; title in
  `--font-display` 18px bold; actions right-aligned, 8px apart.
- **Empty state:** centred, `--text-muted`; heading in `--font-display` bold `--fs-lg`.
- **Icons** (`components/Icon.svelte`): 24×24 line icons, `currentColor` stroke 1.8, round
  caps and joins, 16px by default.
- **Markdown:** quotes have a 3px `--line-strong` left bar; callouts use an accent bar on
  accent wash with a mono uppercase label; task checkboxes fill with accent when done.

## Accessibility

- Focus: `:focus-visible` shows `--focus-ring` (2px background gap, then 2px accent).
- Contrast: WCAG AA for all text tokens on both themes; run axe on any new view.
- Every pointer action has a keyboard path; every control has a label.
- Scrollbars are hidden but panels still scroll.

## Phone and Android

`android.css` changes only ergonomics: 48px targets, a two-row header under 700px wide, a
separate phone shell (`PhoneShell.svelte`) with 16px side padding, 28px note titles and
full-width settings. Desktop and browser layouts are unchanged.

## Website (site/)

Separate from the app, rebuilt 2026-12-09. Source of truth: `site/style.css`.

- **Themes:** light by default, dark when the visitor's system prefers it
  (`prefers-color-scheme`). Light: background `#f4f7fb`, panels `#ffffff`, text `#0e1a2b`,
  accent `#1a5fc0`. Dark: background `#0b1220`, panels `#111b2a`, text `#edf2fa`, accent
  `#78b6ff`. Code panels stay dark in both.
- **Fonts:** the same three as the app (Chakra Petch Bold headings, Source Sans 3 body, IBM Plex
  Mono code), hosted locally in `site/assets/fonts/`.
- **Pages:** `index.html` (hero, features, "One vault on every device", what's new, download)
  and `help.html` (offline help). The header shows the Quantos wordmark.
- **Images:** real app screenshots in `site/assets/shots/` (1440×900, each with a written
  description). No stock or decorative photos.
- **Layout:** content up to 1200px wide; narrower layout at 980px and a single column at 760px.
- **Accessibility:** 3px accent focus outline; animations only when the visitor allows motion;
  labelled landmarks and illustrations.
