# The development environment

What the plugins are built, checked and deployed with: the symbol linker, and Claude Sessions
([how it works](claude-sessions.md)), with Cloyt's UI, which Claude Sessions runs and which is developed in Cloyt's repository,
`C:\Dev\Cloyt`, since 2026-11-23 (`C:/Dev/Cloyt/dev_docs/ui/developing-the-ui.md`).
The commands are in `dotnet run --project tools/RiderTerminalSymbolLinker.DevelopmentTools`, which lists them.

## Building

- **JDK 21, kept in the repository** under `.tooling/jdk` (gitignored): the machine's only other Java is Rider's JBR 25,
  which the build's toolchain won't use. `build.ps1` points `JAVA_HOME` at it for one Gradle run, and so do the
  development tools. Look there before concluding that no JDK is installed. Why 21 and not 25 is at `jvmToolchain(21)`
  in `build.gradle.kts`.
- **`localIdePath`** in the user's `~/.gradle/gradle.properties` makes local builds use the installed Rider. Without
  it, Gradle downloads `platformVersion`, which CI does.
- **IDEA, with this project open,** gives inspections, builds and lookups into Rider's classes through its MCP server
  (`idea` in `.mcp.json`).

## The sandbox Rider

A second Rider with folders of its own under `%LOCALAPPDATA%\RiderTerminalSymbolLinkerSandbox`, started through
`RIDER_PROPERTIES`, which runs the working tree's builds of both plugins on a copy of
`tests/RiderTerminalSymbolLinker.FixtureSolution`, the fixture solution. Claude Sessions runs in any JetBrains IDE, and
is checked in this Rider too: what it uses is the JetBrains platform’s APIs, shared by those IDEs.

- **On a desktop nobody sees** (`DesktopNobodySees`, since 2026-12-11): Windows' desktop `DesktopEnvironments.WindowsLookedAt`
  beside Magnus's, the one Cloyt shows the windows of its specifications and trials on
  (`C:/Dev/Cloyt/dev_docs/desktops-nobody-sees.md`), so its windows neither cover his nor take the foreground (Magnus,
  2026-12-11: "please stop opening windows on my desktop"). What it starts, a restart of itself included, starts there
  too. `ClaudeTooling.exe window capture --desktop DesktopEnvironments.WindowsLookedAt` pictures its windows; the tools
  list them, place them and close them from a thread put on that desktop, as Windows lists a desktop's windows only to
  its own threads. That desktop has none of Windows' virtual desktops, so the facts of Claude Sessions putting each
  window back on its virtual desktop after a restart are skipped, saying so.
- **Asked to exit or restart only when it wouldn't ask to confirm it:** while background tasks run, as while it opens a
  solution, Rider answers with its 'Confirm Exit' question, which on 2026-12-11 stayed until someone answered it, and on
  a desktop nobody sees nobody can. So the tools and the specifications wait until Claude Sessions' observation channel
  says none run (`tasksThatHoldOffAnExit`), and `sandbox stop` ends a Rider that still hasn't exited after 2 minutes, as
  a crash would. What may have kept it is in a `bug:` comment in `SolutionFileIndexLoader`.

- **Plugins of its own:** `sandbox install` builds with Gradle's `prepareSandbox`, which every project has, and copies
  our plugins into the sandbox's plugins folder. Loading it straight from Gradle's folder kept Gradle from building while the sandbox ran:
  its .NET backend holds the MCP plugin's DLL open.
- **The MCP Magnus runs, by default:** the .NET Analysis&Refactoring MCP comes in two parts, its plugin and its tools
  builds, which the plugin swaps to at its next call, without a restart (the MCP's `dev_docs/swappable-tools.md`).
  extend-mcp deploys both to the everyday Riders ahead of the Marketplace: the plugin to their plugins folder, the
  tools builds to `%LOCALAPPDATA%\DotNetAnalysisAndRefactoringMcp\tools`. `sandbox install` copies both, the tools
  builds into the sandbox's `mcp-tools`, which `DOTNET_ANALYSIS_AND_REFACTORING_MCP_TOOLS` names there. So the
  specifications check the plugin against what Magnus runs and what the MCP releases next. A running sandbox restarts
  when the MCP's plugin changes, and swaps to new tools builds at once. `sandbox install --mcp marketplace` runs the
  Marketplace's build instead, the one Gradle's `prepareSandbox` fetches: what the plugin's users run.
- **Reloading without a restart:** the sandbox runs with `idea.auto.reload.plugins`. Windows won't overwrite a jar a
  running Rider maps into memory, but lets it be moved, so the old jar is moved aside first and deleted by a later
  install. Rider notices changed plugin files only when it looks at its plugins folder, which nothing watches, so
  `install` asks it to look through the observation channel. It reloads a plugin only when one of its files' content
  changes, never when a file is created or deleted (`DynamicPluginVfsListener`, Rider 2026.3), so the plugin's jar is
  named without the version (`composedJar` in `build.gradle.kts`): a version bump would otherwise rename it, and take a
  restart. A reload takes about a second; the indexes come back, since the startup activities run again.
- **A reload reuses the plugin's descriptor as Rider first loaded it:** the plugin.xml, and the jar paths, it read at
  startup. So a changed plugin.xml, such as an extension added or removed, takes effect only at a restart, and a
  renamed jar breaks the reload: Magnus's Rider, started with 0.2.10's `RiderTerminalSymbolLinker-0.2.10.jar`, reloaded
  "0.2.10" from that missing jar at the first deploy of the unversioned one, and every extension failed with
  `ClassNotFoundException` until he restarted (2026-11-17). The descriptor still said 0.2.10, though the new jar's
  plugin.xml said 0.2.11. So `sandbox install` restarts the sandbox, and `everyday deploy` says Magnus must restart,
  when a build changes what its plugin.xml registers (`PluginRegistrations`: all of it but the version, change notes
  and description, which the changelog edits).
  Once, right after the sandbox started, a replaced jar wasn't noticed, nor any change after it, until a restart
  (2026-11-17): not seen since, and not understood.
- **The stand-in for Cloyt's UI:** `CLOYT_UI_PROGRAM_FOLDER` points at `stand-in-for-cloyt-ui` under the sandbox folder. Its
  `cloyt-ui.exe` records the arguments Claude Sessions passes when a project opens or Magnus asks to show it, in
  `requests` beside it.
- **JVM options of its own:** `rider64.exe.vmoptions` in the sandbox's folder, which `RIDER_VM_OPTIONS` names, holds
  `-Xmx2048m`, the installation's default heap. Without it, Rider's launcher reads the everyday Riders'
  `%APPDATA%\JetBrains\Rider2026.3\rider64.exe.vmoptions` wherever `idea.config.path` points, and the sandbox ran with
  Magnus's 16 GB heap and Toolbox's options (found 2026-11-18, while the machine's freezes were investigated). The
  launcher reads the installation's `bin\rider64.exe.vmoptions` first, so the file holds only what overrides it. It
  changed little in what the sandbox holds after a run, 4.5 GB of working set against 4.6 GB: it limits how far the
  frontend can grow.
- **Ports:** the MCP server listens on 23861 there. Rider 2026.3's second backend process,
  `Rider.LightweightBackend.exe`, loads that plugin too, and its server takes the next free port, empty: not intended,
  and on the MCP plugin's backlog. So the observation channels are on 23871 and 23872, well away.
- **Unattended startup and shutdown:** the sandbox trusts its solutions folder, opens each additional solution in a
  new window, and exits without asking for confirmation.

## The observation channels

An HTTP server inside each plugin, that listens only when a system property names its port, which only the sandbox
sets. Each request runs on a thread of its own: on the server's one thread, a request waiting for the EDT deadlocked a
reload of the plugin, whose unloading stops the server on the EDT.

- **The symbol linker's,** `dev.magnus.csl.observation.ObservationChannel` on 23871, tells the indexes' state, the links
  the plugin's filters make in a line, and what a click does: which file opened, where the caret and selection are, or
  which rows a picker shows. The links report what a click did through `LinkClickOutcomes`, which nothing listens to
  outside the sandbox. The `sandbox state|links|click|picker` commands call it.
- **Claude Sessions',** `dev.magnus.claudesessions.observation.ObservationChannel` on 23872, tells when its build
  started, which projects and files are open, where the editor caret is, and which windows the IDE put back on their
  desktops. It can ask the IDE to reload the plugins or perform Tools > Show the Project in Cloyt.

## The specifications

The specifications of Cloyt's UI, and where their time goes, are in `C:/Dev/Cloyt/dev_docs/ui/developing-the-ui.md`.

Run `dotnet test tests/RiderTerminalSymbolLinker.Specifications` to check the symbol linker's links and what a click
does in the fixture solution. The Claude Sessions specifications check the command line of Cloyt's UI, opening files through
the IDE’s local API, and restarting the IDE with its windows back. A run starts a stopped sandbox
and stops it at the end to release its memory. A
sandbox that `sandbox start` started is left running, and gets the working tree's build reloaded, so a run takes
seconds: start it so for a stretch of work, and `sandbox stop` it when the work is done. Every click starts with no
editor open.

**One suite of sandbox Riders at a time, machine-wide:** a run holds the machine's sandbox turn, `SandboxTurn`, from
before it installs the build until its sandbox has stopped, and `sandbox start`, `install` and `stop` hold it while they
run. The .NET Analysis&Refactoring MCP's specifications and tools take the same turn, so each waits while the other
runs, and says who holds it. Several suites at once, beside Magnus's IDEs, froze his machine (2026-11-17). The turn is
`%LOCALAPPDATA%\SandboxRiders\turn.lock` held open, which the operating system closes when its process dies: both
repositories' copies of `SandboxTurn` must open it the same way. A sandbox that `sandbox start` left running doesn't
hold it.

**Don't pipe a run's output into a command that reads to its end,** such as `| Select-Object -Last 5` or `| tail`. When
the run's Gradle build starts a new Gradle daemon, that daemon and the Kotlin compile daemon it starts inherit the run's
output handle, and the pipe stays open until they exit, hours later: on 2026-11-18 a run that passed in 66 seconds held
its pipe until both daemons were stopped. A build that finds a daemon running doesn't start one, which is why it
happens only sometimes. They don't yet cover the terminal itself: whether it applies the filters, and
re-highlights old output.

## The sandbox’s git and local API

- **`GIT_CEILING_DIRECTORIES` is the sandbox's folder:** the sandbox is in Magnus's home folder, a git repository, which
  git would otherwise take the fixture solution for part of. A story that needs git makes the solution a repository of
  its own, and deletes it after.
- **The sandbox's Claude Sessions announces its local API in a folder of its own,** which
  `dev.magnus.claudesessions.localApi.announcements` names in its `idea.properties`: so that Magnus's tools and IDEs
  recognize only their own IDEs.
- **A story can crash the sandbox Rider, or have it restart itself:** `SandboxRider.Kill` ends its process tree, as a
  crash would, and `SandboxRider.FollowItsRestart` follows a restart Rider makes itself, through Claude Sessions'
  `POST /restart`, to the process whose local API announces itself next.
- **A story can open more solutions:** `SandboxRider.AnotherCopyOfTheFixtureSolution` copies the fixture solution into
  a folder of its own, and `OpenAlso` hands it to the running sandbox, which opens it in a window of its own
  (`confirmOpenNewProject2` is "new window" in its settings). The story ends the sandbox before deleting the copies and reopens the fixture solution.

## Deploying to Magnus's IDEs

`everyday deploy` puts each plugin's working-tree build in the plugins folder of every installed IDE it runs in, such as
`%APPDATA%\JetBrains\Rider2026.3\plugins`, moving the mapped jar aside: the symbol linker in Rider, Claude Sessions in
Rider, IntelliJ IDEA and PyCharm. All three run with `-Didea.auto.reload.plugins=true`, in the `.vmoptions` in each
one's folder under `%APPDATA%\JetBrains` (Rider since 2026-11-17, IDEA and PyCharm from their restart after that), so
each reloads a plugin without a restart when it next looks at its plugins folder, expected when he switches to its
window. The deploy says for each IDE whether it does, or needs a restart: a plugin new to an IDE always does.

The build and installation of Cloyt’s UI are owned by `C:/Dev/Cloyt/src/publish.ps1`. Its development environment is described
in `C:/Dev/Cloyt/dev_docs/ui/developing-the-ui.md`.

**A build that needs a restart isn't put into a running IDE that reloads,** and the deploy says `DIDN'T DEPLOY`, and
`--dry-run` says `CLOSE <IDE> FIRST`. Such a build adds or removes a file, or changes what its plugin.xml registers, and
the IDE reloads it as it does any changed jar, at once, but keeps the registrations it read as it started. On 2026-11-19
a Claude Sessions build whose action had moved to another package went into Rider and IntelliJ IDEA so: both reloaded it
within seconds, didn't find the action's old class, and the tool window broke as it opened, with Magnus's sessions left
parked in the Terminal tool window. A build whose plugin.xml was again what they had read at their start fixed it, by a
reload. Whether an IDE runs is told by the process its system folder's `.pid` names, such as
`%LOCALAPPDATA%\JetBrains\Rider2026.3\.pid`, which the IDE leaves behind when it exits. `everyday deploy
--into-running-ides` puts such a build into a running IDE all the same, for when Magnus restarts it right after: the
plugin is broken in it until he does.

An agent runs in one of those IDEs, and ends with it, so it can't run such a deploy itself: `everyday deploy
--once-the-ides-close` says what the deploy would do, and has it run once Magnus has closed his IDEs
(`DeployOnceTheIdesClose`). It waits in a one-shot scheduled task, which closing them doesn't end, and which runs in his
desktop session: its console window says what it waits for, and a message, when it's done, to start them again. The
task runs a copy of the tools in `bin/deploy-once-the-ides-close`, so that building them meanwhile isn't refused, and
removes itself when done. It's set up only on Magnus's go-ahead, as any deploy that needs a restart: closing his IDEs
for another reason would deploy too.

**`everyday deploy --restarting-the-ides` has Cloyt restart the IDEs, the build going in while each is
down** (`DeployRestartingTheIdes`): Magnus, 2026-11-20, "I greenlight, you install and restart. My IDEs come back just
as they were on the same desktops." It builds, puts the builds aside with a `CopyOfTheTools` (`StagedPluginBuilds`,
under `%LOCALAPPDATA%\RiderTerminalSymbolLinkerDevelopment\staged-plugin-builds`), deploys at once into the IDEs that
don't run, and runs `ClaudeTooling.exe ides restart --magnus-asked` (`ClaudeToolingsCommandLine`) to restart those that
run and lack the build, as Magnus asks himself, so with no prompt of his. Each IDE's Claude Sessions runs the command
given after `--before-it-starts-again`, `everyday deploy --into-the-ides-that-closed`, once the IDE has exited, and
starts the IDE when it has ended (Claude Sessions' `RestartRunningACommand`): it deploys the staged builds into every
IDE that doesn't run, taking turns with the other IDEs' through a Compze `IMutex`, and logs to
`deploys-restarting-the-ides.log` beside them. `ides restart` waits until every IDE is back, printing each step and the
outcome, and fails when they aren't back; the deploy then prints the log's new lines. The agent that runs it survives
the restart, in its session host. A build that changes no registration still goes in by `everyday deploy`, a reload.
The running IDEs need a Claude Sessions that knows `beforeItStartsAgain`, which this deploy can't bring itself: an
older one restarts without the command, and the IDE comes back with the build it had. The command is in
`C:/Dev/Cloyt/dev_docs/restarting-the-ides.md`. The sandbox specifications send `beforeItStartsAgain` directly to
`POST /restart` and check that the command runs between the old and new processes. Cloyt's own
specifications run its side of a restart against IDEs held in memory.

**`everyday reload <plugin> [<IDE>]` reloads the build an IDE has,** to see in Magnus's own IDEs what a reload does,
such as whether what it shows comes through it. It gives the plugin's jars the time of now, as `sandbox reload` does in the
sandbox, which the IDE takes for a new build. On 2026-11-18 his Rider reloaded within 13 seconds, both times. The next
`everyday deploy` puts the build's own times back, and so reloads the plugin once more, even if the build is the same.

**A plugin installed from disk has no update source,** and IntelliJ IDEA 2026.3, at least, warns as it starts that it
can't tell where the plugin came from ("Cannot update plugin"). So the deploy names the Marketplace as its source in the IDE's
`options\pluginUpdateSources.xml` where none is named, as the IDE does for a plugin installed from there: it finds no
update there for an unpublished plugin, and finds the published ones. The IDE writes that file only when it changes a
source itself, so an entry written while it runs survives its exit (tried in the sandbox, 2026-11-17).

**Install Plugin from Disk always restarts Rider** when an earlier version is installed, whatever the plugin is: read
from the bytecode of `PluginInstaller.installFromDisk` in Rider 2026.3. Auto-reload and Marketplace updates are the
routes that reload a running plugin. Auto-reload reacts to every plugin's folder, the MCP plugin's included, which can't
be reloaded and asks for a restart.

## Haigents, in worktrees of their own

A haigent is started with Peers' `start_aigent`, which makes its worktree, `C:\Dev\ClaudeSymbolLinker.worktrees\<name>`,
on a branch of that name, and attaches the shared catalog: see `~/.claude/rules/cloyt/starting-a-haigent-in-cloyt.md`.
What briefing and reviewing one takes is in `C:/Dev/Cloyt/dev_docs/a-guide-for-coordinators-of-haigents.md`. The rule on
working in a checkout other than the main one says what a haigent's worktree can't do: deploy, or edit through Rider's
and ReSharper's tools, which see the main checkout. The specifications run from its worktree, also while another
checkout's run, since each sandbox is named by its run's process (`Sandbox`).
