# Project orientation

Two JetBrains plugins, in Kotlin, each a Gradle project of its own:

- **The .NET Terminal Symbol Linker,** the root project, under `src/main/kotlin/dev/magnus/csl`: a Rider plugin that
  makes .NET symbol names and file paths in Rider's terminal output clickable. It gets C# symbols from the .NET
  Analysis&Refactoring MCP, the plugin it depends on (`C:\Dev\resharper-mcp`, whose session is extend-mcp).
- **Claude Sessions**, in `ClaudeSessions/`, exposes the IDE’s open windows and files to Cloyt and opens code in an editor.
  Keep its Kotlin implementation in `src/main/kotlin/dev/magnus/claudesessions` under that folder.

IntelliJ IDEA holds the plugins' Gradle projects, for `idea`.

Cloyt’s UI and its IDE client are in `C:\Dev\Cloyt\src\Surfaces\Ui`.

The documents:

- **`dev_docs/architecture.md`:** how the symbol linker links and resolves, where the symbols come from, and the MCP
  tools' and plugin.xml's traps. Read it before changing the symbol linker's code.
- **`dev_docs/claude-sessions.md`:** the IDE’s local API for opening code and locating windows.
- **`C:/Dev/Cloyt/dev_docs/ui/the-ui-as-a-dotnet-application.md`:** Magnus's direction since 2026-11-20, Cloyt's UI as a .NET
  application beside the IDEs with the plugin shrunk to what needs the IDE, and the UI as it's built. Read it before new
  work on Claude Sessions.
- **`dev_docs/development-environment.md`:** building, the sandbox Rider, the observation channels, the specifications,
  deploying Claude Sessions to Magnus's IDEs, and the Codex helpers in checkouts of their own.
- **`dev_docs/releasing.md`:** the symbol linker's versions, which Riders it supports, CI and the Marketplace.
- **`dev_docs/backlog.md`:** work Magnus deferred, and what waits for a time or an event to be passed on to another
  repository, such as a recommendation for Compze: look at it when what an entry waits for comes about.
- **The rest:** `src/test` holds the symbol linker's Kotlin unit tests, `tools/` the C# development tools, and `tests/` the fixture solution and both plugins' sandbox specifications.
