# Quantos user guide

Local fixes awaiting publication (October 28, 2026):

- **Settings › Writing › Spell check** uses bundled US and UK English dictionaries offline. It checks prose in lists and quotes and skips code, numbers, identifiers and web addresses. Names and specialist vocabulary can still be underlined. Dictionary licences are available in About.
- **Settings › Plugins & permissions › Automations › Grants** lists newly saved rules as well as existing grants. Save a new or renamed rule first, then enable **Move and archive** for archive actions and approve the change in the native client. Grants stay on this device and use saved rule names; renaming does not transfer permissions.
- **Command palette › Insert today's date** inserts the current local date at the note's cursor or replaces selected text. Slash-menu **Today's date** and **Current time** use the device's date/time when inserted, including after midnight.
- **Command palette › Insert synced block…** opens a searchable, scrollable chooser for all returned blocks. Search titles or content, use arrow keys and Enter to insert, or Escape to cancel. Focus returns to the original editor.

Windows release: **0.2.3**. Latest public Android release: **0.2.2**. Private Android debug builds are separate from the
public signed Release APK; keep using the same build channel to preserve update compatibility.
About lists the release version and a separate build ID in `YYYY.DD.MM.revision` format (day before
month), matching the download filename.

Quantos is a personal productivity app for notes, tasks, projects and people. Everything you write
is a Markdown file with YAML frontmatter, kept in a folder you choose (your **vault**). You can open
and edit those files with any editor, and copy the folder to back it up.

Quantos keeps your vault on this device by default. If you connect a shared server, vault changes
are sent to that server over HTTPS. AI requests use only the providers you configure.

## Android, shared vault and server MCP

The Android app uses the same Quantos workspace, branding and note/task features on phones and
tablets. Phones start with Daily notes, Tasks, Capture, Today and More navigation. Capture opens
quick capture without leaving the current page and also stays in the top bar.
Open **More › Settings › Phone navigation** to choose and order up to four shortcuts. More stays
at the end, and these preferences stay on this device. Advanced tools remain under More and note
lists are always reachable directly through **More › Notes**. In phone Notes, tap a folder to
browse it; use the folder trail to return to a parent or **All notes**. Folder counts include notes
in nested folders, while the list shows notes directly inside the open folder. Search filters note
titles and tags in the open folder. Note properties open in Details. Tablets keep the wider workspace and split panes when there
is room. Use the **Commands** button for commands such as **Next tab**, **Previous tab** and
**Split down**. Android Back closes a menu or dialog before navigating back or leaving.

Android stores its vault privately. Before uninstalling, save a copy with **Settings › Shared vault
› Android files › Export vault**. **Import vault copy** opens a separate copy and preserves the
previous vault. PDF pages and citations work locally; a note's **More actions › Export › PDF**
opens Android's print dialog. The local Terminal uses Android `sh`; Windows PowerShell and global
Windows hotkeys require Windows. Folder links use filesystem paths; use vault copies and shared
sync to move notes between Android and other apps.

To share notes between devices, open **Settings › Shared vault**, enter your server's HTTPS address
and app server key, then choose **Connect**. You can keep editing offline. Changes sync when the
server is reachable; simultaneous edits keep both versions under **Versions to review**. Choosing
**Disconnect** keeps the device's vault and pending changes. A server is optional.

A folder managed by Google Drive or another app can also feed a shared workspace through the
optional **folder bridge** running on the server host. It syncs Markdown in both directions while
other programs continue using the original folder. Conflicting versions are kept, and an unavailable
drive pauses the bridge. See the **Shared vault & server** Help guide for installation and recovery.
Use the shared workspace in the Windows app instead of also linking the same originals locally.

The server's MCP works independently of the apps. In **Settings › MCP › Shared server MCP**, turn
**Allow the server MCP to create and edit notes and tasks** on or off, then choose **Save server
permissions**. The saved state is confirmed by the server. **Copy MCP connection** includes the
separate MCP key for your agent; keep that copied configuration private. MCP cannot grant itself
permissions, run shell commands or permanently delete files.

The bundled **Shared vault & server** Help guide covers server setup, keys and migration.

---

## 1. Starting Quantos

Unzip `Quantos-<version>-win-x64.zip` anywhere you can write, for example `Documents\Quantos`.
Nothing needs installing and you don't need admin rights.

```
Quantos\
  application\          the programs (Quantos.exe, Quantos.Backend.exe, quantos-cli.exe) and the files they share
  client-data\          created on first start: settings, cache, logs (safe to delete the cache)
  Start Quantos.cmd     opens the Windows client
  Open in browser.cmd   starts Quantos and opens it in your browser instead
  Self-check.cmd        checks this computer can run Quantos
  Example Vault\        a small vault to explore
```

- **Windows client:** double-click `Start Quantos.cmd` (or `application\Quantos.exe`).
- **Browser:** double-click `Open in browser.cmd`. The browser and the Windows client can be open at
  the same time; both edit the same vault through the same backend.
- **First start:** choose where your vault lives. The default is `C:\Users\<you>\Quantos\Vault`.
  To look around first, choose **Explore the example vault first**; open your own vault later from
  *Settings › Vault*.
  If you pick a folder inside OneDrive, Dropbox or another sync service, Quantos warns you: sync
  tools can lock files while Quantos saves, create conflict copies, and occasionally corrupt files.
  A folder that isn't synced is safer.

Closing the window **minimizes** Quantos; it keeps running for reminders and quick capture. To quit,
use **Exit** from the tray icon menu. Exit saves your open notes first and warns you if anything
couldn't be saved.
Drag the blank strip above the app toolbar to move the window. Drag it while maximized to restore
the window under the pointer and continue moving it.
To resize a restored Windows window, drag any outer edge or corner. The narrow border is
the resize area; restore a maximized window before resizing it.

The top bar has a taller header with a larger Quantos wordmark and an 8px gap before the main
content. The dark appearance uses a slightly lighter neutral gray background. Its quick actions can
be changed in *Settings › Toolbar*. Daily stream, My Day and Tasks remain available through their navigation shortcuts and app navigation,
but are no longer offered as top-bar actions.
The *New* action sits beside the workspace on the left. *Split* and *Quick Capture* sit beside Search on
the right. In *Settings › Toolbar*, one *Show button labels* option controls labels on all four buttons;
when it is off, each button shows only its icon.

The left navigation sits in one softly raised panel. Its rows are unboxed; the current view and
hovered row use a light fill to show their state.

Split views appear as two separate cards with a clear gutter between them. The right sidebar aligns
to the same gutter as the center view. Drag the center handle to resize the panes. The focused pane
has a quiet neutral emphasis on its outline; each pane has its own close button. The right sidebar
keeps its panels on the same neutral card color as the rest of the app, with an 8px inset at the
window edge. Its Tasks panel uses one heading, a compact add field, and a simple list rather than
nested task cards. Tasks and My Day sidebar rows put the title on the first line, with smaller
dates, assigned priority (P1–P4), status and other task details underneath. Long details wrap and tasks
without details stay on one line. Hover over a truncated title to see its full text. Sidebar
cards have an 8px gap. Drag the small grip between two cards to resize
them; it appears on hover or keyboard focus. The left and right sidebar toggle icons in the top bar
stay unboxed.

In Windows and the browser, click a task title or a task label inside a note to edit it in a popup.
Close it with the **X** or **Escape** to return to the same page, scroll position and focused control.
Changes save before closing; if a write fails or conflicts, retry it or resolve the conflict first.
If adding a subtask succeeds but saving its tags or My Day flag fails, choose **Retry saving task**
to finish saving the same subtask.
Links opened inside the popup stay there so the underlying workspace remains in place.
**Ctrl-click** opens a normal tab and **Shift-click** opens the other pane. Android tasks continue
opening as normal pages.

Use **Add a panel** at the bottom of the right sidebar to add **My Day** alongside Files, Tasks,
Scratchpad and the other available panels. Each panel is its own card; drag the subtle grip between
cards to give them more or less room. The right sidebar can hold three or more panels at once.
Quantos automatically saves the panels, their order, and their relative heights for the next launch.
The Notes browser shows the selected note in the lower card when the layout stacks vertically. Drag
the horizontal grip between the list and preview to adjust their heights; in a side-by-side layout,
drag the vertical grip to adjust their widths.

The active vault may contain `Demo —` sample records for each supported item type. They include
representative properties, links, schedules, trackers, reminders, focus details and canvas edges.
They are ordinary vault records and can be edited or moved to the trash from Quantos.

### If something blocks Quantos

Run `Self-check.cmd`. It checks the things a managed work laptop can block: whether the programs
are allowed to run, whether Quantos can listen on `127.0.0.1`, whether the WebView2 runtime is
installed, and which PowerShell language mode is enforced. The report is saved in `client-data\logs`.

If the Windows client can't run but the backend can, use **Open in browser**. Everything except the
Windows-only features (below) works the same.

---

## 2. Writing

- **New note:** `Ctrl+N`. Type a title, press Enter, write.
- **Slash commands:** type `/` on a line and a list of things to put in the note appears: a task,
  a heading, a list, a quote, a callout, a code block, a table, a divider, today's date. Type a
  word to narrow the list, press Enter to use it.
- **Right-click text or a block** for editing and block actions: cut, copy, paste, select all,
  undo/redo, **Open link** (when a URL is selected or under the pointer), inline formatting (bold,
  italic, code, strikethrough, link), convert to task, extract to a new note, make synced block, find
  in note, and block actions (copy block, duplicate, move up or down, delete, or turn into a task,
  heading, bullet or quote). For a task there are more: mark it done, set it to doing or waiting,
  give it a due date or a priority. `Shift+F10` opens the same menu from the keyboard.
- **Collapsible headings:** every heading has a small arrow in front of it. Click the arrow and the
  section under that heading folds away, down to the next heading of the same level; a deeper
  heading goes with it. Click again to bring it back. The arrow in the left margin does the same.
  Turn the arrows off in *Settings › Writing › Collapsible headings*.
  - **A heading that starts folded:** type `/` and choose *Collapsible heading 1*, *2* or *3*. It
    writes `## [-] Title`: the section under it is folded, and stays folded when you come back to
    the note, because the mark is saved in the file.
  - **Fold the heading you are in:** type `/` and choose *Fold the heading here*. The section under
    the nearest heading above the cursor folds. Nothing is written to the note, so it opens again
    next time.
- **Several blocks at once:** `Ctrl`-click a block to select it, and `Ctrl`-click others to add
  them. `Ctrl`-`Shift`-click stretches the selection over everything between. The selected blocks
  are shaded, and you can
  - **drag** them to move them: the line under the pointer shows where they will land;
  - **right-click** them for the same menu, now working on all of them at once: copy, duplicate,
    move up or down, delete, or turn them into tasks, headings, bullets or quotes.
- **Links:** type `[[` and pick a note. Links keep working when notes are renamed or moved, and a
  rename updates the link text everywhere, including links in properties like *Owner*. If two
  notes share a title, Quantos asks which one you mean; it never guesses.
- **Web links:** `[text](https://…)` reads as its text away from the cursor, and bare URLs
  (`https://…`, `www.…`, `mailto:…`) are also clickable; click a link away from the cursor line (or
  `Ctrl`-click on the cursor line) to open it in your browser, or right-click and choose **Open
  link**. Paste a web address over selected words to link them. Links to stored files read as their
  names the same way.
- **Shift-click** a link to open it in the other pane. `Ctrl`-click opens a new tab.
- **Convert to task:** `Ctrl+Alt+T` turns the line you're on (or every selected line) into a task,
  whether it's plain text, a list item, a heading or a quote.
- **Tasks:** type `- [ ] Something to do` in any note. It becomes a real task, kept in sync both
  ways: tick it in the note or in the task list and both change. Enter on an empty item ends the list.
  Quick-add words work on these lines too: `- [ ] Call Sam due:fri !1` keeps *Call Sam* in the note
  and puts the date and priority on the task.
- **Delete a task:** hover the task in any task list and press the **×** at the end of the row — it
  goes to the trash and the toast offers an undo. Right-clicking the task gives the same thing
  plus marking it done, setting it to doing or waiting, a due date and a priority. In a note,
  right-click the task line to move the task itself to the trash, or *Delete this block* to take
  just the line out of the note. A task in the trash can be brought back from *Trash* in the
  sidebar. Trashing a task takes its subtasks with it, and restoring it brings them back.
- **Embeds:** `![[Note]]` shows another note (or `![[Note#Heading]]`, `![[Note#^block]]`) inline.
- **Synced blocks:** select text, open the command palette (`Ctrl+Shift+P`) and choose
  *Make selection a synced block*. Insert it elsewhere with *Insert synced block*. Editing any copy
  updates all of them.
- **Columns:** `:::columns`, then text, `+++`, more text, `:::`.
- **Callouts:** `> [!note]- Title` makes a collapsible callout (`-` starts it folded).
- **Footnotes:** `[^1]` with `[^1]: text` at the end; hover to preview.
- **Queries:** a fenced block marked `query` shows live results you can edit in place:

  ````
  ```query
  tags: [meeting]
  where:
    - status = Planned
    - when >= today
  sort: when
  columns: [title, when, status]
  ```
  ````

- **Math:** `$E = mc^2$` in a line, or `$$` on lines of their own around a block of TeX. A dollar
  followed by a number stays a dollar, so prices are safe. Click rendered math to edit it.
- **Diagrams:** a fenced block marked `mermaid` draws a flowchart, sequence, Gantt or other
  [Mermaid](https://mermaid.js.org) diagram in the app's colours. A mistake shows what went wrong
  under the source. Both work offline. Exports keep the TeX and Mermaid source as text.
- **Read-only:** *Lock* in a note's `⋮` menu stops anyone editing it, including agents, plugins and
  automations, until you choose *Unlock*. Links in it still follow renames. *Reading mode*
  (`Ctrl+Alt+R`, or the command palette) makes every note read-only on this device until you turn
  it off from the status bar.
- **Find and replace across notes:** `Ctrl+Shift+H` (or the button beside Search). Every change shows
  before anything happens; untick notes to leave them out. Match case, whole words and patterns
  (regular expressions, with `$1` for a captured group) are options. Properties, links and task
  markers are never changed, and locked notes are skipped. *Undo* in the message afterwards puts the
  notes back (any you've edited since keep your newer text), and each note's history has its old text.
- **Whiteboards:** *New whiteboard* in the command palette. Double-click the board for a text card
  (Markdown, math and diagrams work), or add a **Note** (shows the note and opens it on double-click),
  a **Link** or a **Group** (cards on a group move with it). Drag a card to move it, its corner to
  resize, and one of its edge dots onto another card to draw an arrow (or onto empty space for a new,
  connected card); double-click an arrow to label it. Shift-drag selects several; colour, `Del`,
  `Ctrl+D` duplicate, arrow keys nudge, `Ctrl+Z` undo. Drag the board to pan, `Ctrl`+scroll to zoom,
  *Fit* to see everything. A whiteboard is a note (`type: canvas`) holding a JSON Canvas block, the
  open format other tools read, so it has history and search like any note.
- **Mind maps:** *Mind map* in a note's `⋮` menu draws the note's headings and list items as
  branches. Collapse branches with their − button. To annotate a branch, select it and press `A` (or
  its 💬 button); click an annotation to change or remove it. Annotations are footnotes on that line
  (`[^m1]` with `[^m1]: your note` at the end), so they're plain Markdown in the note too.
- **Presenting:** *Present* in a note's `⋮` menu (or `Ctrl+Alt+P`) shows it full screen as slides. A
  `---` line with a blank line above it starts a new slide; a note without any is split at its `#` and
  `##` headings. Lines after a `Notes:` line are speaker notes: press `N` to see them. Arrows, Space
  or a click move on, `F` toggles full screen, `Esc` ends. Math, diagrams and images show as in the note.
- **Saving** is automatic. If a save fails (the backend restarting, say), Quantos keeps trying, and keeps
  a copy of the unsaved text in the browser until it's saved, restoring it the next time the note opens.
  If the backend stops unexpectedly, the Windows client starts it again within a few seconds and signs
  its windows back in; your unsaved text comes back with them.
- **Source view:** the `</>` button edits the raw Markdown, frontmatter included.
- **Writing tools:** table of contents and outline zoom (list button), typewriter scrolling,
  word count and reading time, writing targets (note menu; saved with the note as `writing_target`), multiple cursors (`Alt`-drag for a
  column selection), folding headings and lists, copy as Markdown or rich text.
- **Audio:** *Record audio here* in a note's `⋮` menu (or `Ctrl+Alt+A`, again to stop). A bar shows
  the time and the input level; *Stop and save* stores the recording in the vault (Opus audio, about
  half a megabyte a minute) and puts its link under the line you were on, or in today's daily note if
  no note is open. The first time, allow Quantos to use the microphone. Audio files (recordings, MP3,
  M4A, WAV, Ogg) play in the note, with a speed button for listening back faster.
- **Images and files:** paste or drag them into a note. Identical files are stored once.
  PDFs open in a viewer with *Cite this page*.

### Daily notes

The **Daily stream** shows today's note at the top, with earlier days below. Days with nothing
written collapse. A dot and a short summary ("120 words · 2 tasks") mark days that have something
in them; tick *Hide empty days* to leave out the rest. Quick capture adds to today's note without disturbing what you're typing.

### Browsing notes

*Notes* at the top of the sidebar (`Ctrl+Shift+B`) lists every note in compact, single-line rows,
newest edits first. Filter by words, type, tag or folder, sort by edited, created or title, and include
archived notes or other workspaces. Click a note to preview it beside the list; use *Preview* to show
or hide the pane (your choice is remembered), and double-click or press Enter to open a note. Tick notes
(or press Space) to tag, archive or trash several at once. *Tree* shows the same notes
nested in their folders (empty folders included); drag a note onto a folder to move it there.

### The sidebar

Drag sidebar items to reorder them, and drag a section by its heading (Saved queries, Supertags…)
to move the whole section. The sliders button next to *Settings* also customises the left sidebar: untick items to hide them, use
the arrows to reorder them, and hide whole sections (Pinned views, Folders, Saved queries, Supertags,
Vault). *Reset* brings back the standard layout. The choice is kept on this device. Everything hidden
is still in the command palette (`Ctrl+Shift+P`).

### Tabs and panes

Each pane holds up to ten tabs. The active view has a small close button at the upper-right corner;
tab names do not take up space above the view. Pin tabs you want to keep; when a pane is full, the
least recently used unpinned tab closes (after saving). Split the window with `Ctrl+\`; a visible
divider separates the panes and can be dragged or keyboard-resized. To switch tabs without a visible
tab strip, open the command palette with `Ctrl+Shift+P` and run *Next tab* or *Previous tab*. Each
workspace remembers its own tabs, splits and scroll positions.

---

## 3. Tasks and planning

- **Quick add:** `Call Sam due:fri !2 ~30m #client every week`
  - `!1` to `!4` priority (red, orange, green, blue), `due:` deadline, `@tomorrow` or `plan:` planned day,
    `~45m`/`~2h` effort, `#tag`, `+project` (links to the note with that title), `every day|weekday|week|month|year` (or `every 2 weeks`, `every 2 years`),
    `!myday`. The same words work in task lines in notes and in quick capture to a task.
- **Gantt:** *Gantt* in the sidebar shows tasks on a timeline, grouped by project. A bar runs from a
  task's planned day (or time block) to its due day; with only one of them, the effort estimate sets
  the length (striped bars are estimates). Arrows show `depends_on`; a red one means a task starts
  before what it depends on is due to finish. Drag a bar to move both dates, drag its right edge to
  change the due date, or focus it and use ← → (Shift to resize). Zoom by day, week or month; tasks
  without dates are listed below with *Plan for today*.
- **Sprints:** *Sprints* in the sidebar. A sprint is a note (`type: sprint`) with a start, an end,
  an optional goal and a capacity in hours. Add tasks from the backlog (open tasks in no sprint);
  each gets a `sprint` property linking the sprint. The sprint shows tasks by status, estimated work
  against capacity, and a burndown (by estimate when every task has one, otherwise by count). *Move
  unfinished* sends what's left to another sprint or back to the backlog.
- **Goals and analytics:** *Goals* in the sidebar. A goal is a note (`type: goal`) with an optional
  `target` date; sub-goals link it with `parent`, projects with `goal`, and tasks their project with
  `project`. Progress rolls up through all of them, and health (on track, at risk, off track) compares
  progress with the time passed to the target. Notes typed or tagged *project*, or named as a task's
  project, count as projects. Above the list: open, overdue, blocked and waiting tasks, what's due
  this week, the time from created to done, and tasks created and completed per week.
- **Focus timer:** *Focus* in the sidebar (`Ctrl+Alt+F`), or *Focus on this task* in a task's `⋮`
  menu. Pick a task (or just say what it's for) and a length; the time left shows in the status bar
  and the window title. When it ends you hear a short tone and can take a break. Each session is
  written to that day's daily note under **## Focus** and added to the task's `time_spent` (minutes).
  Stopping early still logs the minutes done. The Focus view shows today's sessions and totals per
  day and per task for the last week or month, read from those daily notes, so editing a line there
  changes the totals too.
- **Habits and metrics:** *Habits* in the sidebar. *Track something* adds a habit (done or not) or
  a number with a unit and an optional daily goal (or a limit to stay under). Click a day to tick it
  or type the number. Each value is a property on that day's daily note (`exercise: true`,
  `sleep: 7.5`), so it's in your files and works in queries. Rows show the current streak and the
  share of days done, or the average for numbers. Click a name to change or stop tracking it; the
  values already written stay in the notes. The list of trackers is kept in `settings.json`.
- **My Day:** pick what you'll do today. Tasks planned for earlier days can be moved to today with
  one click. This changes the **planned** date only; due dates never move by themselves.
- **Subtasks:** marking a task done also marks its open subtasks done (and theirs). Reopening it
  leaves them as they are.
- **Recurring tasks:** choose **Daily**, **Weekdays**, **Weekly**, **Monthly**, **Annually**, or **Custom**
  in a task's *Recurrence* property (or right-click a task and choose *Set recurrence…*). Custom
  settings support any interval (every N days, weeks, months, or years), specific weekdays, day of
  month, last day of the month, Nth weekday (such as the 1st Monday or last Friday), annual month/day
  rules, and optional end dates or occurrence counts. Each occurrence is a separate task with its own
  history. The next one is calculated from the scheduled date, not from when you finished. A monthly
  task on the 31st falls on the last day of shorter months and goes back to the 31st after.
- **Subtasks, dependencies, effort:** in a task's panel. Effort rolls up from subtasks; a task
  waiting on unfinished dependencies shows *blocked*.
- **Reminders:** add a date and time in the task panel. The Windows client shows a notification
  (once, however many windows are open). Without it, the browser shows the reminder in the page, or
  as a system notification if you allow them under Notifications. Every reminder is kept under
  Notifications. Snooze from the task panel.
- **Timeline:** drag tasks onto the day to block time.
- **Stale tasks:** a review of open tasks untouched for a while.
- **Calendar file:** the calendar button in Tasks saves a `.ics` file to the vault's `exports` folder.
  Open tasks with a date appear as all-day entries marked free (or half an hour at their due time);
  time blocks appear as meetings. Import it into Outlook or any calendar app.
- **Deleting a task** moves it to the trash. Notes that referred to it show a placeholder with
  **Restore**; restoring reconnects the same task everywhere.

---

### Syncing tasks with Google Tasks (optional)

**Settings › Google Tasks** keeps chosen workspaces in step with Google Tasks lists, so your tasks appear in Google's apps and
widgets. It is off until you connect, and nothing is sent to Google before that.

What syncs, both ways: a task's title, notes, due date (the date only), done or not done, and one level of subtasks. Everything else
(priority, effort, planned date, reminders, tags, recurrence, dependencies and the rest) stays in Quantos. Recurring tasks, archived
tasks and tasks that were finished more than 30 days before you set up are left out. If both sides changed the same thing, the Quantos
version wins. A cancelled task shows as completed in Google. Links to other notes become plain text in Google, and an edit to the notes
in Google turns links in that task's notes into plain text here. Notes over 8,000 characters, or containing embeds, are not synced.

To set up:
1. In the Google Cloud Console create a project, turn on the **Google Tasks API** and create an OAuth client of type **Desktop app**.
2. On the consent screen set the publishing status to **In production**. While it says “Testing”, Google signs you out after 7 days. Google
   shows an “unverified app” warning for your own client; that is expected.
3. Paste the client ID and secret into **Settings › Google Tasks**, press **Save**, then **Connect** and approve in your browser.
4. Add a row for each workspace and the Google list it should use (or make a new list), press **Review**, check the counts, then
   **Confirm and sync this list**. Nothing syncs for a list until you confirm it.

Deleting a task on one side deletes it on the other. If a lot of deletions turn up at once, Quantos holds them under **Deletions waiting**
until you press **Apply** or **Cancel**. A task you edited since the last sync is never deleted because the other side deleted it.

Use Google Tasks on one device at a time. On Android it syncs while the app is open. **Disconnect** signs out and stops syncing; your tasks stay.

## 4. Structure

- **Supertags** turn notes into typed records: `#meeting` with *When*, *Status*, *Attendees*.
  Supertags can inherit fields from a parent (`#standup` inherits from `#meeting`).
  Manage them under *Supertags* in the sidebar. Use **New #tag** for a form that checks required
  fields; editing properties directly warns but never blocks.
- **Changing a field's type never rewrites your notes.** When you're ready, use **Migrate…** to
  convert existing values; anything that can't be converted is kept as it was.
- **Templates** live in the vault's `templates` folder. A supertag can apply its template
  automatically when the tag is added.
- **Views:** *New view* under Saved queries builds tables, lists, boards, grids and galleries with
  multi-level sorting and grouping. Tables edit like a spreadsheet (arrow keys, Enter, Tab, Escape).
  On a board, drag a card to another column, or focus it and press Alt+Left / Alt+Right.
  Paste rows from Excel into *Paste rows* to create notes in bulk.
- **Search** (`Ctrl+Shift+F`) matches the start of words, across every workspace or just one.
  `"exact phrase"` matches words together, `budget OR forecast` either word, `launch -draft`
  leaves out notes with *draft*. A small typo still finds close matches when nothing else does.
- **Graph:** *Graph* in the sidebar. *Most connected* shows a workspace's best-linked notes, or the
  notes within one or two links of a note you choose. *Everything* is the whole knowledge graph, in
  this workspace or all of them: links from text, properties, embeds and synced blocks, bigger dots for
  more links, coloured by workspace or type, filtered by type, and with tags as hubs if you like.
  *Highlight* picks out matching titles. Scroll to zoom, drag to pan, hover to see a note's links.
- **Map:** *Map* in the sidebar shows notes with a location as pins on a world map. *Place a note*,
  then click the map, to give a note a `location` (`51.50720, -0.12760`); you can also type one, or
  use `coordinates: [lat, lng]`, a `geo:` map or `lat:`/`lng:` properties. An optional `place`
  property names it. Nearby pins group into a numbered bubble; click it to zoom in. The map ships
  with Quantos (country outlines from Natural Earth) and nothing is fetched from the internet, so it
  shows countries and coastlines, not streets.
- **Metadata dictionary** lists every property, how it's used and which supertags define it.

---

## 5. Files, history and recovery

- **History:** each note keeps its last 10 saved versions (`.history` in the vault). Change the number
  in *Settings › Vault › Version history* (0 keeps every version); lowering it deletes older versions.
  Open it from the clock button
  on any note and pick a version. *Since then* shows what changed from it to now; *Made in this
  version* shows what that save changed. Changed words are marked inside each line, property changes
  are listed in their own table, unchanged stretches fold away, and the arrows jump between changes.
  *Side by side* puts the two versions next to each other. *Restore this version* brings it back,
  keeping the current text in history.
- **Trash:** never empties itself. Restore puts a note back where it was, or under a new name if the
  old one is taken. Permanent deletion always asks for confirmation in the Windows client.
- **Editing outside Quantos:** fine. Quantos notices within a moment. If you also had unsaved changes
  to the same lines, it shows both versions side by side; you choose which to keep and the other is
  saved in history. Nothing is thrown away silently.
- **Vault diagnostics** shows what the last start-up check found, and can check integrity or
  rebuild the cache.
- **Export:** Markdown, HTML or PDF from a note's menu, or a zip of a whole workspace from the file
  tree. Queries are frozen into tables, embeds are included and properties are listed under the title,
  so exports read the same anywhere. A workspace zip carries the images and files its notes use.
  Exports go to the vault's `exports` folder. Workspace exports copy attachments only from the
  vault's attachments folder; links that climb out of it or pass through a symbolic link are excluded.
- **Publish:** *Publish this folder…* in the workspace menu makes a small website from the notes of
  the workspace, or of a linked folder: a page per note with the notes that link to it and the ones
  it links to, an index you can search, and a graph of how they connect. The site is written to the
  vault's `exports` folder and can be put on any web host; the notes themselves are not changed.

### Linked folders

Do you keep notes in another app? Link that folder into Quantos and both can work on the same
Markdown: Quantos reads and writes the files **where they are**, so nothing is moved, copied or
deleted, and your other app still sees every change.

- **Link a folder:** *Link a folder…* in the workspace menu (top left, next to the workspace name).
  Give it the folder's path; the name comes from the folder itself.
- **It appears as its own group** under *Linked folders* in the same menu, next to the workspaces.
  Pick it and Quantos shows the notes in that folder, and you can edit them as usual.
- **Your files stay yours.** Quantos adds only an `id` to a note so it can recognise it later; the
  rest of the frontmatter and the text are untouched. The id comes from the file's path, so a note
  keeps its identity even if the other app rewrites the file.
- **Both apps can write.** If you change a note in one app while Quantos has it open, the newest
  change wins and the other version is kept in the note's history, so you can get it back.
- **Unlink** with *Unlink “name”* in the same menu. Quantos stops reading the folder; the files
  are left exactly as they are.
- A linked folder can't be moved to another workspace or archived, and Quantos keeps its own
  layout settings in the vault rather than in your folder.

### Backups

Quantos backs up the vault automatically while it's running, by default once a day to
`client-data\backups`, keeping the newest 14. Change this in *Settings › Backups*:

- **Folder:** pick another drive, a OneDrive folder or a network share, so a backup survives the
  laptop. It must be outside the vault.
- **How often** (hourly to weekly), **how many to keep**, and whether to include version history
  (left out by default because it can be large).
- **Back up now** makes one straight away. **Check** re-reads a backup and compares every file with
  the fingerprint recorded when it was made.
- **Restore a note…** lists the notes in a backup. Restoring puts that note back as it was; its
  current text stays in the note's history. A note deleted since comes back where it was.
- **Restore all…** unpacks the whole backup into a new folder (never over your vault) and offers to
  open it. Switch back from *Settings › Vault*.

Each backup is one zip file. You can also open it with Windows Explorer and copy files out.
You don't need to back up `client-data\cache\`; it's rebuilt automatically.

### Scratchpad

The scratchpad is one note for quick jotting. Open it as an always-on-top window with `Ctrl+Alt+J`
(Windows client), or dock it in the right sidebar (its pencil tab); it's the same note in both.
Use **Add a panel** at the bottom of the right sidebar to stack panels (say, the scratchpad above the
file tree); drag the grip between cards to resize. Keys
move text out of it: the selection, or the paragraph the cursor is in, goes to a place and leaves the
scratchpad. By default `Ctrl+Enter` sends to today's daily note, `Ctrl+Shift+Enter` makes a new note
and `Ctrl+Alt+Enter` a new task; *Send to…* at the bottom lists them. Add your own in *Settings ›
Shortcuts › Scratchpad: send to*, for example the end of a project note under an *Inbox* heading,
each with its own keys. Editing commands such as *Convert to task* work in the scratchpad window too.

---

## 6. Windows client features

These need the Windows client; the browser labels them *Requires Windows client*.

| Feature | Default shortcut |
|---|---|
| Quick capture from anywhere | `Ctrl+Alt+Q` |
| Always-on-top scratchpad (also dockable in the right sidebar) | `Ctrl+Alt+J` |
| Native notifications for reminders | — |
| PowerShell terminal (left sidebar › Terminal) | — |

Change the global shortcuts in *Settings › Shortcuts*; if another program already uses one, Quantos
tells you. Each terminal session asks for confirmation before it starts, and PowerShell code blocks
in notes have a **Run** button that opens a native review window with the full script and starting
folder. Scroll through the script or select and copy it before choosing **Run**. Enter and Escape
cancel by default. Code in notes never runs by itself.

---

### Help and About

*Help* (`F1`, or the ? button at the bottom of the sidebar) has this guide, troubleshooting, the
command line and agent guides, and the keyboard shortcuts as they're currently set, all searchable
and available offline. *About Quantos* (the i button) shows the version, where your vault and app
data are, and the licences of the open-source projects Quantos includes.

### Updating

*Settings › Updates* shows your version. *Check for updates* asks GitHub for the latest release and
shows what's new; *Download* fetches it and checks it against the checksum GitHub publishes. In the
Windows client, *Install and restart* saves your notes, swaps in the new program files and restarts;
your vault and `client-data` aren't touched, and if anything goes wrong the old files are put back.
The status bar says when an update is waiting. Quantos only contacts GitHub when you check, or once a
day if you tick *Check once a day*. Updating by hand still works: close Quantos and copy the new
`application` folder over the old one.

## 7. Command line and agents

`application\quantos-cli.exe` works with the running app: `quantos-cli search budget`,
`quantos-cli tasks`, `quantos-cli capture "Call the bank"`, `quantos-cli task add "Pay rent" --due 2026-11-01`.
Add `--json` for scripts. See `CLI-REFERENCE.md`.

On first use, match the pairing code in the terminal with the confirmation in the native Quantos
window. Personal CLI pairing permits editing and opening signed-in browser windows. Each named
agent has a separate connection and receives only its own grants. Keep connection credentials private.

AI agents can connect with `quantos-cli mcp --agent <name>` (Model Context Protocol). A new agent can
only **read** until you grant more in *Settings › Plugins & permissions*. Granting permissions is
confirmed in the Windows client. Agents can never run commands or delete permanently without your
approval in the Windows client.

- **Set an agent up** in *Settings › MCP*: give the agent a name, check the program it will
  run, and copy the settings for Claude Desktop, Claude Code, Cursor, Codex or OpenCode into that
  agent's configuration file. The page also lists the nine tools an agent gets. Quantos has to be
  running, because the agent talks to the app and not to the files.
- Before starting the agent, choose **Copy pairing command** in *Settings › MCP*, run that command
  in a terminal, and approve the matching code in Quantos. This prevents background agent software
  from hiding the pairing request. Without a name, MCP/tool calls use the agent named `agent`.
- **Remove a local connection** in *Settings › MCP › Paired connections*: choose **Revoke** and
  confirm in the native window. Its next authenticated request is rejected. Run the pairing command
  again with `--pair` if you later want to reconnect it. Revoking a personal CLI credential does not
  close browser sessions it already opened.

---

## 8. Plugins and automations

- **Plugins** go in the vault's `plugins` folder (`plugin.json` + `main.js`). They run in a sandbox
  and get only the permissions you grant. **Safe mode** (Settings) turns all plugins off. To write one,
  see `PLUGINS.md`.
- **Automations** react to property changes, e.g. when a `#project` note's status becomes *Done*,
  stamp the date and create a follow-up task. Build them with the form in *Settings › Plugins &
  permissions* (or edit the JSON there). *Recent runs* shows what each one did.
- **AI** (*Settings › AI*, off until you switch it on): choose a provider for writing and answering
  and one for meaning search. Presets cover Ollama and LM Studio (on this computer: nothing leaves
  it), Anthropic Claude, OpenAI, Google Gemini, Mistral, Voyage AI, OpenRouter, Azure OpenAI, and any
  OpenAI-compatible server. *List models* asks the provider what it offers. Keys are encrypted for
  your Windows account and never stored in the vault.
  - **Ask your notes** (sidebar, `Ctrl+Shift+K`): answers from the notes that match, with links to them.
  - **Meaning search**: in Search, switch *Words* to *Meaning* to find notes by what they mean.
  - **On selected text** (command palette, “AI:”): rewrite, improve, fix spelling, make shorter,
    summarise, list action items, continue writing. The result opens in a window; the note changes
    only when you choose *Replace* or *Insert below*.
- **Theme** (*Settings › Appearance*): start from a theme (Quantos Dark and Light, Midnight, Graphite,
  Nord, Forest, Rosé, Solarized, Paper, Sky, High contrast), then change anything:
  - **Quantos Dark:** a lighter neutral gray page background with darker gray cards; the Windows app's
    title bar uses the same background colour.
  - **Windows frame:** the resize border, title bar and window buttons follow the selected light,
    dark or custom appearance immediately, including when reopening the app in light mode.
  - **Window size:** drag any edge or corner of the Windows app window to resize it.
  - Scrollbars are hidden to keep the workspace clear; wheel, touchpad, keyboard and touch scrolling
    continue to work.
  - **Background:** any colour. Panels, lines and softer text are worked out from it, light or dark,
    and kept readable.
  - **Text:** any colour, nudged if it would be hard to read.
  - **Accent:** a preset swatch or any colour, from the picker or as hex. Quantos adjusts it slightly
    if text in that colour would be hard to read, and says so.
  - **Fonts:** for the interface, headings, the editor and code. Pick from the list or *Another font…*
    to type any font installed on the PC.
  - **Interface size:** scales everything.

  *Save as a vault style…* writes the theme to the vault's `themes` folder so you can apply it
  from any device; otherwise the theme, density, editor text size, line spacing and width are per
  device.
- **Custom styles:** `.css` files in the vault's `themes` folder, applied in *Settings ›
  Appearance*. Colour swatches and hex fields have matching heights and consistent columns in both light and dark themes, including rows with custom colours. Automatic focus-colour previews follow your selected accent.
  One style is applied at a time: press the button for the style you want, or *None*
  to go back to Quantos's own look. Colours and sizes are CSS variables (`--accent`, `--bg`,
  `--text`…), so a few lines go a long way; the example vault includes `warm-paper.css`. Styles
  can't load anything from the internet, and safe mode turns them off.

---

## 9. Keyboard

| Action | Keys |
|---|---|
| Help | `F1` |
| Quick open | `Ctrl+P` or `Ctrl+K` |
| Command palette | `Ctrl+Shift+P` |
| New note | `Ctrl+N` |
| Daily stream / My Day / Tasks | `Ctrl+Shift+D` / `Ctrl+Shift+M` / `Ctrl+Shift+T` |
| Search | `Ctrl+Shift+F` |
| Ask your notes (AI) | `Ctrl+Shift+K` |
| Reading mode on / off | `Ctrl+Alt+R` |
| Find and replace across notes | `Ctrl+Shift+H` |
| Present the open note as slides | `Ctrl+Alt+P` |
| Focus timer | `Ctrl+Alt+F` |
| Record audio / stop | `Ctrl+Alt+A` |
| Convert line or selection to tasks | `Ctrl+Alt+T` |
| Browse notes | `Ctrl+Shift+B` |
| Back / forward | `Alt+←` / `Alt+→` |
| Split right / close tab | `Ctrl+\` / `Ctrl+W` |
| Toggle sidebars | `Ctrl+[` / `Ctrl+]` |
| Extract selection to new note | `Ctrl+Alt+E` |

All in-app shortcuts can be changed in *Settings › Shortcuts* (saved in the vault's `shortcuts.json`).

## Note folders on Android

Open **More → Notes** to browse the current workspace. Folders appear above the notes;
tap one to browse its contents. The folder trail takes you to a parent or **All folders**.
Folder counts include nested notes, while the list shows notes directly in the open folder.
Search filters titles and tags in that folder. **New note** creates the note inside the folder you are browsing. The actual folder tree includes containing folders such as Notes, Daily, Tasks and Archive, as well as empty folders. Archived notes are labelled. Use **New folder** to create a folder here, and the workspace picker to browse another workspace.

Use **Back** and **Forward** in the phone header to retrace folders and pages. After opening
a note from a folder, **Back** returns to that folder. The chosen folder is retained with the
workspace's page layout. Task chips open the task's normal page; no task popup is used.


### Sidebar groups and compact Appearance settings

The default sidebar groups destinations under **Everyday**, **Planning**, and **Explore and tools**. Expand a heading to see its destinations; opening a destination from another panel also reveals its group. **Customise sidebar** lets you choose visibility and order. Existing custom ordering stays unchanged.

In **Settings > Appearance**, choose a theme and interface size directly. Expand **Theme colours and fonts** for all theme previews, custom colours, fonts and saving a vault style. Writing controls stay below this section. Task controls and settings choices wrap when their pane is narrow; long task metadata wraps within its row.


Task priority is Critical, High, Medium, or Low (stored as 1–4 in that order). Task effort is Low, Medium, or High; quick add accepts `~low`, `~medium`, or `~high`. Older minute estimates remain until changed and continue to support duration-based planning; selecting an effort level replaces the old estimate.

Sidebar section expansion and custom navigation choices are retained on this device. The Windows client remembers its active browser profile when it must use a fallback profile.

## Browsing for a linked folder (Windows)

Open the workspace menu, choose **Link a folder…**, then **Browse…** to select an existing folder. The selected path appears in the dialog; choose **Next** to link it. Cancelling the folder picker keeps your entry. You can also type or paste a path. Browser and Android clients use path entry.

## Copy a note's file location (2026-11-09)

Right-click a note in Notes (list or tree) or the Files panel and choose **Copy filename** for its stored filename including `.md`, **Copy path** for its containing folder, or **Copy path + filename** for its full file location. Linked notes use their configured external folder. Copy failures display an error.

## Tag scope and defaults (2026-11-09)

In **Settings › Vault › Tags**, choose **Workspace-specific** (the default) or **Shared across workspaces** for new managed tags. This applies when creating a supertag or adding a new tag through note properties. Imported tags and inline hashtag text keep their existing values. A linked folder uses shared definitions because its files belong to another app.

In **Manage supertags**, select a tag and change **Scope**, then choose **Save scope**. Save any field changes first. Workspace definitions override a shared definition with the same name. Scope changes keep tagged notes and their stored values intact; duplicate definitions, locked/archived definitions, and new inheritance loops are refused. New scope choices apply to the definition, not to the note files using it.

On Windows, **Settings › Shared vault › Link an original folder** lets you browse an original folder, choose/name its shared workspace, and save a stopped link. Choose **Start sync** to begin, or **Stop sync** to pause. It runs while Quantos is open. Remove link keeps original files, server content and recovery state. If the folder is already linked locally, unlink that local link first without deleting its files. Android uses the resulting shared workspace; configure the source link on Windows.

### Notes browser content

Notes lists, trees and mobile folder counts exclude supertag definitions and synced blocks. Manage definitions in **Manage supertags**; their files remain available in the **Files** panel. Notes carrying supertags remain normal visible notes.

### Primary text colour

In Settings > Appearance > Theme colours, elements and fonts > Base palette, choose **Main text** for content and primary labels, and **Secondary text** for metadata, hints and placeholders. Pick a colour or enter its hex value; both controls use your exact colour without fading, on built-in or custom backgrounds. Choose Automatic to restore that group's automatic colours. Older saved shades remain until you change the corresponding group. The bottom status bar uses rounded corners matching the editor panes.


The desktop workspace uses compact, aligned outer gutters and a consistent gap above the rounded status bar. Closing either sidebar returns that space to the workspace. Header, note-title and settings padding are reduced without changing text size or reading width.
