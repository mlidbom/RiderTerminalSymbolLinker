# How Claude Sessions works

Claude Sessions (plugin id `dev.magnus.claudesessions`, Kotlin package `dev.magnus.claudesessions`, Gradle project
`ClaudeSessions/`) runs `cloyt-ui.exe --project` when a project opens,
and Cloyd, the .NET application beside the IDEs (`C:/Dev/Cloyt/dev_docs/cloyd/cloyd-as-a-dotnet-application.md`), shows the project's window. It
also has the IDE's local API, which Cloyd uses to open files and the hub uses to restart the IDE, and puts each
project window back on its virtual desktop after a restart. It runs in any JetBrains IDE: it uses only the platform and
its JNA. Magnus asked for it on 2026-11-17: shutting down 3-8 IDEs with 1-4 Claude sessions each, and starting them all
again by hand, was a real pain.

It lives in this repository as a project of its own. **Decided, not yet done (Magnus, 2026-11-19):** Claude Sessions and
the symbol linker become one plugin, a Claude Code enhancement plugin, under the symbol linker's id,
`dev.magnus.riderterminalsymbollinker`, with a new name, so that the symbol linker's users get it as an update. The
symbol linking becomes an optional part, in a config file of its own that loads only when the .NET
Analysis&Refactoring MCP plugin is installed, and the plugin runs in every JetBrains IDE. Its working name is Cloyd (Magnus,
2026-11-19), which plays on Claude as Royder, the MCP plugin's coming name, plays on Rider; the .NET application took
the name since. Renaming the GitHub repository is still Magnus's to choose.

Its packages, below `dev.magnus.claudesessions`, which holds what it tells the user (`ClaudeSessionsNotifications`):

- **`cloyd`:** Cloyd as the plugin reaches it: Cloyd's folder, and the command that has it show a project.
- **`api`:** the local API through which other tools see the IDE's windows, and have it restart.
- **`windows`:** the IDE's project windows, their native handles and virtual desktops, and putting each back on its
  desktop after a restart.
- **`observation`:** the development observation channel, which only the sandbox IDE runs.

## Showing each project in Cloyd

- **`ShowTheProjectInCloyd`,** a project activity, has Cloyd show the project's window (`ProjectWindowInCloyd`) as each
  project opens, and again as the plugin reloads, which runs the startup again: it runs `cloyt-ui.exe --project <the
  project's folder> --because ideOpenedTheProject` (`CloydCommand`). It logs what came of it to `idea.log`; when Cloyd
  isn't installed, the command fails, or it doesn't end within 2 minutes, a notification says why.
- **Why it asks** (`WhyTheWindowIsAskedFor`, since 2026-11-24): `--because` tells Cloyd, whose log, `cloyd.log` in
  Cloyd's folder, says why each window opened. While Cloyd's Projects Dashboard is open, Cloyd leaves the window of a
  project an IDE opened closed, as the dashboard shows the project (Magnus, 2026-11-24: "If it is open please do not go
  opening any other windows automatically"). A Cloyd from before then ignores `--because`.
- **Tools > Show the Project in Cloyd, Ctrl+Alt+Shift+Y** (`ShowTheProjectInCloydAction`, since 2026-11-20): the same,
  on the user's ask, `--because magnusAsked`, as the way from the IDE to the project's window once it's behind others
  or closed, which opens even while the dashboard is open. A window on
  another virtual desktop stays there, as Cloyd's `--project` leaves it. Specified in the sandbox through the
  observation channel's `POST /actions/perform`, which performs an action as the user would.
- **Where Cloyd is:** its program, `cloyt-ui.exe` (`CloytUisProgram`), is in `%LOCALAPPDATA%\Cloyt\bin\ui`, or in the
  folder `CLOYT_UI_PROGRAM_FOLDER` names, as the sandbox Rider's environment does. Cloyt's `src/publish.ps1`, in
  `C:\Dev\Cloyt`, installs it there. The variable is the plugin's own: Cloyt's programs know their installation from
  where they run, and Cloyt's `CLOYT_UI_FOLDER` names the UI's data, which the plugin doesn't read.
- **The command** finds the Cloyd application, or starts it outside the IDE's job, and exits once the project's window
  shows: in 0.16 s when the application runs, 0.84 s when it starts it. It inherits the IDE's environment, and the
  application it starts inherits the command's. Its output goes to a file, not a pipe, so that a command that hangs
  can't hold the plugin past its time.
- **The window comes in front of the IDE's:** the IDE is in front as the user opens a project, and the command, which it
  starts, lets the application bring its window there, with Windows' `AllowSetForegroundWindow`.

## The IDE’s local API

Cloyd opens files and locates windows through this API. The hub uses it to restart the IDE for a deploy.

- **`LocalApi`,** an application service that the first project's `LocalApiStartup` starts, listens on a free
  port of the loopback address. **`LocalApiAnnouncement`** names it in
  `%LOCALAPPDATA%\ClaudeSessions\ides\<the IDE's process id>.json`, `{"protocol": 1, "processId": …, "port": …,
  "token": …}`, and deletes the file as the API stops.
- **`GET /windows`** and **`POST /restart`,** for the tooling owner's tool for restarting Rider
  (`C:/Dev/Cloyt/dev_docs/restarting-the-ides.md`), agreed with it on 2026-11-19. `GET /windows`: each project window's
  folder, title, native handle (`HWND`), and its virtual desktop's GUID. The hub tells whether a Rider window is in
  front from Windows' foreground window itself (the tooling's fd212d6). Cloyd asks it every 2 s for each of its
  project windows, which keeps to its IDE window's desktop (`C:/Dev/Cloyt/dev_docs/cloyd/cloyd-as-a-dotnet-application.md`). `POST /restart` `{"why", "askedBy",
  "beforeItStartsAgain"}`: 202, then `ApplicationEx.restart(SAVE | EXIT_CONFIRMED, beforeItStartsAgain)`, as
  `restart(exitConfirmed = true)` does with no command; 409 while a modal dialog is open; one that exits already goes
  on exiting (`Application.isExitInProgress` is internal API, which the verifier refuses). Rider may still ask on the
  way, as whether to end running processes.
- **`beforeItStartsAgain`,** a program and its arguments, for a deploy through the hub's restart of the IDEs (Magnus,
  2026-11-20: "I greenlight, you install and restart"; agreed with the tooling owner the same day). Run as the
  platform's updater runs its patch, between the IDE's exit and its start (`RestartRunningACommand`): the IDE starts a
  helper of its own, `RunsACommandBetweenTheIdesExitAndItsStart`, plain Java on the IDE's runtime, from a copy of its
  class in the IDE's system folder, outside the plugin whose files the command may replace; then it exits. The helper
  waits for the IDE's process to end, five minutes at the most, else runs and starts nothing; runs the command, waits
  for it, and starts the IDE's executable again with no arguments, in the IDE's environment, as the platform's restart
  does; the IDE reopens its projects. Its log is `claude-sessions-restarts.log` in the IDE's log folder. Not the
  platform's own restarter, which could run the command (`ApplicationEx.restart(flags, beforeRestart)`, `Restarter`):
  that's internal API, which the Plugin Verifier refuses. A specification has a command wait three seconds and record
  that the old process had gone, and finds the IDE started after it ended.
  The new announcement comes once the first project has opened. Rider restarts its launcher without the arguments it
  started with (`Restarter.restartOnWindows`), and reopens every solution it had open, each in its window, as "Reopen
  projects on startup" is on by default: a specification checks it with three.
- **`POST /files/open`,** for a click on a link to code in Cloyd's chat (`C:/Dev/Cloyt/dev_docs/cloyd/cloyd-as-a-dotnet-application.md`,
  "Clickable file paths and C# symbols"), agreed with Magnus's plan of 2026-11-26: `{"project", "file", "line",
  "column"}`, the line and column from 1 and either left out, with the token. It opens the file in an editor of that
  project's window, `OpenFileDescriptor(...).navigate(true)`, and answers 200 with `{"window": <its HWND>}`, which Cloyd
  brings forward itself: Cloyd is in front at the click, and the IDE may not take the foreground from it. 404 with
  `{"error"}` when no window of the IDE shows the project, or no file is at the path. A file outside the project, such
  as a worktree's, opens as a file outside it. `"focus": false` opens it with no focus asked, as a Ctrl+click in
  Cloyd's picker does. Specified in the sandbox (`When_a_tool_asks_the_ide_to_open_a_file`), the observation channel's
  `GET /state` telling each project's selected editor and its caret.
- **`GET /files/opened?project=<the project's folder>`,** for Cloyd's picker of where a link leads, which marks the
  files open in the IDE as the symbol linker's picker does: the full paths of the files open in that project window's
  editors, `{"files": [...]}`, with no token, as it changes nothing; 404 when no window shows the project.
- **Each project window goes back to its virtual desktop after every restart** (Magnus: "Every restart please :)"):
  `RecordTheWindowsDesktopsAsTheIdeExits` records each one's desktop as the IDE exits, and
  `PutTheWindowBackOnItsDesktop` moves it back once its project has opened and its window shows
  (`DesktopsThroughARestart`). Through Windows' documented `IVirtualDesktopManager` (`VirtualDesktops`), over JNA's COM,
  on a thread of its own in the multithreaded apartment: it moves only the calling process's own windows, which the
  IDE's are, so the plugin does it rather than the hub. A desktop gone since is skipped.
- **Rider keeps each window's place through a restart itself,** so Claude Sessions keeps only its desktop. Checked in
  the sandbox on 2026-11-24, when Magnus asked for snapped, maximized and stretched windows to come back as they were:
  maximized came back maximized, and stretched to full height came back at the stretched rectangle, not the one from
  before. Rider records the frame's actual rectangle, and whether it's maximized (`FrameInfoHelper`, in
  `recentSolutions.xml`), and Magnus's own file has half-screen snaps recorded the same way. What it can't give back
  is Windows' snap itself: the window comes back as an ordinary one at the snapped rectangle, so dragging it off the
  edge keeps that size. The sandbox's window was stretched by posting it `WM_NCLBUTTONDBLCLK` on `HTTOP`, as a
  double-click on its top edge sends, with no keyboard, mouse or focus; Windows has no message for a half-screen snap.
- **A token, and the `Host`:** a request that changes something, as `POST /restart` does, carries the announcement's
  token, `Authorization: Bearer <token>`, new at each start of the IDE: 401 without it. What only reads needs none. Every request must name `127.0.0.1:<port>` or `localhost:<port>` as its `Host`, else 403: a web
  page can't reach the API through a name of its own that resolves to the loopback address.
- **A file left by a crash** costs the tooling up to its one-second timeout: on Windows, a connection to a loopback
  port nothing listens on takes about two seconds to be refused.
