# Changelog

All notable changes to Claude Sessions are documented here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and the project aims to follow
[Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [0.2.0]

### Added
- **A click on a link to code in Cloyd's chat opens it in the IDE.** Cloyd asks the IDE that shows the project to open
  the file, at the line and column the link names or where the symbol is declared, in an editor of that project's
  window, with the focus in it. Cloyd then brings the window forward. A file outside the project, such as a worktree's,
  opens too. A Ctrl+click in Cloyd's picker opens one in the background, leaving the focus in Cloyd, and the picker
  marks the files open in the project's editors.
- **Tools > Show the Project in Cloyd, Ctrl+Alt+Shift+Y.** It brings the project's window in Cloyd forward, or opens it
  when you closed it, as opening the project does. A Cloyd window on another virtual desktop stays there, as it does when
  the project opens. Pressed again in Cloyd's window, the same keys open Cloyd's session history picker.

### Fixed
- **Each project's window goes back to its virtual desktop after a restart again.** Since the IDEs' update of
  2026-11-20 they hid the windows before Claude Sessions recorded where they were, so every window opened on the desktop
  shown. It now records them as the IDE starts closing, while they still show.

### Changed
- **The plugin says Cloyt, not Cloyd.** The action is now Tools > Show the Project in Cloyt, still Ctrl+Alt+Shift+Y,
  with the id `dev.magnus.claudesessions.ShowTheProjectInCloyt`: a keymap of your own that bound the old id,
  `dev.magnus.claudesessions.ShowTheProjectInCloyd`, is to bind the new one. The plugin's description, its
  notifications and what it writes to the IDE's log say Cloyt, as the application beside the IDE is called since
  2026-12-11.
- **Cloyd is run as Cloyt's UI, where Cloyt installs it.** Claude Sessions runs `cloyt-ui.exe` in
  `%LOCALAPPDATA%\Cloyt\bin\ui`, where Cloyt's switch to its new names moved it, not `Cloyd.exe` in
  `%LOCALAPPDATA%\Cloyd\bin`. A Cloyd installed only in the old place no longer shows the projects, and the notification
  says that Cloyd isn't installed.
- **While Cloyd's Projects Dashboard is open, opening a project opens no Cloyd window.** Claude Sessions now tells
  Cloyd why it asks for the project's window: because the project opened, or because you chose Show the Project in
  Cloyd. While the dashboard is open, Cloyd shows the project there and leaves its window closed. Show the Project in
  Cloyd still opens it. A Cloyd from before 2026-11-24 opens the window as before.
- **The sessions show in Cloyd, beside the IDE.** As a project opens, Claude Sessions has Cloyd show the project's
  window: Cloyd is an application of its own, with a window for each project, whose tabs each show a Claude Code
  session in its terminal. The sessions the tool window showed until now run on in their session hosts, and Cloyd shows
  them. Cloyd runs outside the IDE, so its windows stay open as the IDE exits or restarts. Its window comes in front of
  the IDE's as you open the project. When Cloyd isn't installed, or doesn't show the window, a notification says why.

### Removed
- **The Claude Sessions tool window, its chats, and the session history picker.** Cloyd shows the sessions in its own
  windows, for now as their terminals alone: the chat comes back in Cloyd later. The **+**, the history button and
  Ctrl+Alt+Shift+Y go with them.
- **The local API's `GET /sessions` and `POST /sessions/show`.** Clicking a notification about a session brings the
  IDE's window forward, and no longer shows the session: showing it in Cloyd comes next.

## [0.1.0]

### Added
- **The Claude Sessions tool window.** Each of its tabs runs a Claude Code session in your terminal shell: the **+** in
  its title bar asks for the new session's name, and Enter starts it in the project's folder, with that name, and its
  tab named after it. Left empty, the session starts without a name; Escape starts none. The name may have any
  characters, in PowerShell, Windows PowerShell, cmd or a POSIX shell such as bash, but cmd puts a variable's value in
  place of a `%NAME%` in it. When Claude Code exits, the tab stays at the shell's prompt,
  and keeps the session: `claude --resume <id>` typed there continues it in the same tab, as tooling that reloads
  sessions does. The tab closes when the shell exits. A terminal tab that comes into the tool window some other way is
  kept like the others. The tool window is shown again when the IDE starts, if it was
  shown as the IDE closed, with the tab that was selected selected again.
- **Sessions run on when the IDE exits, crashes or restarts.** Each tab's shell, and Claude Code in it, runs in a
  session host of the Claude tooling's hub, outside the IDE, and the tab shows it. When the IDE goes, the sessions run
  on, mid-turn included, and when the project opens again every tab comes back as it was, in the same order, showing
  its session as it is now. Closing a tab ends its session. A session host that a very busy machine doesn't start
  within 20 seconds is tried once more before a notification says the session didn't start.
- **Each tab shows its session as a chat.** In place of Claude Code's own UI, a tab shows the conversation rendered as
  the desktop app renders it, in the IDE's theme, and an input box that is an editor, one line tall until you write
  more, growing up to two fifths of the chat. The box is rounded, as the desktop app's is, with a send button at its
  right, which stops Claude instead while Claude is busy and the box is empty. While Claude works on a turn, a line over
  the box says so, as Claude Code's own spinner line does: whether Claude thinks, writes, writes a tool call or runs
  one, and which, how long the turn has taken, its output tokens, and how many commands it has run. What Claude writes,
  and its thinking, shows at the conversation's end as it comes, rendered, before Claude Code has it in the
  transcript. A line under the
  box says whether Claude is busy, idle or waiting for you in the terminal, and at its right what Claude Code shows in
  its status line: the model, the effort level, the permission mode and the context used, such as "Opus 5.5 · xhigh ·
  Auto · context 31%". What you said shows shaded, at the right, as you wrote it; a message from
  another session, a background task's notice or a scheduled wake-up is one line, which says where it came from and
  what it's about, and opens to the whole of it. What Claude said shows as rendered markdown, with headings a little
  larger than the text, lists, tables, code and links, and its thinking dimmed.
  Each tool call is one line, which opens to its input and result, and tool calls Claude made one after the other are
  one line that counts them, such as "Ran 2 commands, read 1 file", which opens to theirs; a failed call says so in red.
  File paths and symbols are links, as in the terminal. Find works in it with the IDE's Find shortcuts, such as Ctrl+F
  and F3, and opens what hides the text it finds. A `/clear` shows as a divider, with the conversation going on below
  it. Ctrl+Enter sends, Enter starts a new line, as in any editor, and so does Shift+Enter,
  as in Claude Code's own box; Escape interrupts Claude, Shift+Tab changes
  its permission mode, and the IDE's paste takes text and images. Each image pasted shows as a thumbnail over the box,
  captioned with its place-holder, such as `[Image #1]`; clicking it opens the image at full size in the IDE's image
  viewer. The box is free for the next message at once; a
  message Claude Code doesn't get comes back into the box, and the status line says why. Claude Code's own UI is under
  the tab's Terminal tab, beside its Chat tab, and Ctrl+H switches between them in a Claude Sessions tab, where it
  takes the place of Replace; the tab shows the terminal by itself while Claude Code waits in a dialog, and for a slash
  command. Texts with Windows line endings, such as a tool's output, show as any other.
- **Nothing written in a chat is lost when the IDE goes.** What is in a chat's input box is saved half a second after
  each change, and as the IDE closes, and comes back as it was after a restart, a crash or a plugin update, the caret
  included. Messages that waited to be given to Claude Code come back into the box, marked as not sent, and are never
  sent again by themselves. The conversation comes back scrolled to where it was, with the tool calls you opened open,
  and a tab shows the chat or the terminal as you chose.
- **Each solution's window goes back to its virtual desktop after a restart.** When the IDE starts again, each
  project's window is moved to the Windows virtual desktop it was on as the IDE closed, rather than opening on the one
  shown then. A desktop removed since is skipped.
- **Other tools can restart the IDE.** Claude Sessions' local API lists the IDE's project windows, with their virtual
  desktops, and restarts the IDE when asked, as after a plugin update: for the
  Claude tooling's tool that restarts Rider. Asking to restart takes a token from the API's announcement. A tool may
  name a command to run once the IDE has exited, before it starts again, as the IDE's own updater does with a patch.
- **Sessions survive a reboot.** When a tab's session host is gone too, as after a reboot, its session is resumed in a
  new tab, in its own folder, in the same order. That includes a session switched to with `/resume` or started with
  `/clear` in a tab, and one whose Claude Code had exited in a tab left open. A session archived or deleted since,
  whose transcript Claude Code no longer has, isn't.
- **Resume any earlier session from the session history picker.** The history button beside the **+**, or
  Ctrl+Alt+Shift+Y, lists the sessions Claude Code has kept, most recently active first: each by its name, or the title
  Claude Code gave it, with its last prompt and when it was last active. Typing filters them, word by word. It lists
  the sessions of the project's worktree at first; all worktrees of its git repository, or all projects, are a click
  away. Enter or a double click resumes the session in a new tab, in the project's folder, wherever it ran before. A
  session whose Claude Code exited in a tab is resumed in that tab. A session that runs is never resumed again: one
  running in a tab, in this IDE or another, is marked running in green, and choosing it brings its tab forward; one
  running elsewhere, as in a plain terminal, is greyed out, and can't be chosen. Sessions `claude -p` ran are left out.
- **Other tools on the machine can show a session's tab.** Each IDE announces a local API in
  `%LOCALAPPDATA%\ClaudeSessions\ides\<its process id>.json`. A tool whose notification about a Claude Code session
  you click can ask it to show the session's tab: it selects the tab, and shows the tool window.
- **Sessions run on through an update of the plugin.** While the plugin reloads, the sessions run on in their session
  hosts, and the tabs come back as they were when it has, with the same tab selected, and the tool window shown as it
  was. That includes a tab whose Claude Code has exited. A terminal tab that came into the tool window some other way
  runs its shell itself, and its session is resumed in a new tab's session host.

### Changed
- **Which session each tab runs comes from the Claude tooling's hub.** Claude Sessions follows the hub, the Claude
  tooling's resident server, which each Claude Code session starts, for the Claude Codes that run and the session each
  runs, instead of reading Claude Code's own records of them. When a new build of the hub replaces the old one, Claude
  Sessions follows the new one within a second. Should the hub speak a protocol this build of Claude Sessions doesn't
  know, a notification asks you to restart the IDE.
- **The hub starts Claude Code in a tab's shell.** The `claude` line a tab runs, with the session's name or the session
  to resume, is typed into the shell by the hub, quoted for that shell as before. When no hub runs, as when the IDE
  resumes its sessions after a reboot, Claude Sessions starts it. Should the hub not type the line, the tab stays at the
  shell's prompt, and a notification says why.

### Fixed
- **A tab shows Claude Code at the tab's size.** A tab opened by the **+**, or by the session history picker, often
  showed Claude Code drawn 80 columns wide and 20 rows tall until the tool window was resized, and so did the tab
  selected as the IDE started.
