# Changelog

All notable changes to this project are documented here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and the project aims to follow
[Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [0.2.13]

### Removed
- **`everyday deploy` installs Claude Sessions alone.** An uninstalled Terminal Symbol Linker stays uninstalled in Rider.
- **The development tools no longer restart IDEs to deploy plugins.** `everyday deploy` reports which IDEs need a manual restart.

### Added
- **Code a source generator wrote opens.** A click on a type or member that only generated code declares opens the
  file the generator wrote, as Rider's own Ctrl+click does, with the caret on its name: `Ruler.g.cs` for a `Ruler` a
  generator writes, or the generated part of a partial class for a member declared there. A click on a namespace lists
  the generated types too, by the generated file's name, such as `Ruler.g.cs:4`. Before, a click on such a name said
  that nothing was found, and the namespace's picker left them out. In the first seconds after a solution opens,
  before Rider has run the generator, the click says so, and the next one opens it. This needs the .NET
  Analysis&Refactoring MCP's release after 0.15.1; with earlier ones, such a name opens nothing, as before.

### Fixed
- **Symbols link in a solution that shares its folder with others,** as Compze's twenty solutions do. The plugin now
  names its solution to the .NET Analysis&Refactoring MCP by its solution file. Before, it took the first solution the
  MCP listed in the project's folder, which could be another than the one Rider has open.
- **A project with no solution, such as Rider's home project, makes no calls to the MCP.** Before, it asked for its
  symbols every 8 seconds for several minutes, and logged a warning each time.

## [0.2.12]

### Added
- **Qualified names link as one symbol.** Words joined by dots link as one as far as they are the end of a type's or
  member's qualified name: `Geometry.Shapes.Circle.Area`, `Shapes.Circle` and `Circle.Area` each link as one, and a
  click opens what all of it names, so `Layout.Bounds` opens the `Bounds` in `Layout`, where `Bounds` alone shows a
  picker. Words before it that are no part of the name, as `Foo.Bar` in `Foo.Bar.Circle.Area`, are left out of the
  link. Before, only a type's name and its member's linked as one, and the other words each on its own, so a click on
  a namespace's last word showed every type of that name.
- **Namespaces link.** Two words or more that are a namespace's name, or the end of it, link as the namespace, such as
  `Geometry.Shapes`; one word alone doesn't, as it is a word of prose more often than a namespace. A click shows a
  picker of the types in it and in the namespaces under it, its own first, nested types included, with a note above
  them that a namespace was clicked.

### Changed
- **Names of two letters link,** such as `Id`. Before, a name linked on its own from three letters. A single letter
  links only after its type's name, as in `Point.X`.
- **A picker opens where the link was clicked,** for symbols and files alike. Before, it opened centred in the window,
  far from the link.
- **A click on a method with overloads lists every overload,** in the order they're declared, to choose which to
  open, as a click on any other ambiguous name does. Before, it opened one of them, whichever ReSharper listed first.
  This comes with the .NET Analysis&Refactoring MCP's release after 0.15.1; with earlier ones a click still opens one.

## [0.2.11]

### Changed
- **Requires the .NET Analysis&Refactoring MCP 0.15.0 or later.** The plugin now reads that MCP's answers in their
  JSON form, which its earlier versions don't have: with them, no symbols link. The Marketplace updates it with this
  plugin.
- **A click on a symbol puts the caret on its name,** not at the start of its line.

### Fixed
- **Properties declared in C# 14 extension blocks link,** such as `Diameter` in `extension(Circle circle)`. Before,
  only the block's methods did.
- **Members of nested types link.** Before, a nested type's name linked, but not its members' names.
- **The progress bar shows how far loading .NET symbols has come.** While the plugin loads the types and members of
  the solution's namespaces, its progress bar in the status bar now fills up, instead of running with no end in sight.
  Before, Rider also logged a warning with a stack trace about the bar each time a solution opened.

## [0.2.10]

### Changed
- **Requires Rider 2026.3 or later.** The .NET Analysis&Refactoring MCP this plugin depends on supports only
  Rider 2026.3 and later from its version 0.14.0 on, so this plugin does the same. On Rider 2026.1 and 2026.2
  the Marketplace keeps offering 0.2.9, which works there with the MCP's 0.13.0.

## [0.2.9]

### Changed
- **Symbols now come from the .NET Analysis&Refactoring MCP instead of the ReSharper MCP.** The plugin
  requires `dev.magnus.dotnet-analysis-and-refactoring-mcp`, a fork of the ReSharper MCP
  (`com.j-light.resharper-mcp`) that works on Rider 2026.3, and talks to it on its port, 23751, or on the
  port its `DOTNET_ANALYSIS_AND_REFACTORING_MCP_PORT` variable sets. The Marketplace prompts you to install
  the new plugin alongside this one. The ReSharper MCP is no longer needed, and may stay installed beside it.
- **The disambiguation picker no longer labels every type "static".** A class shows as `class`, a static
  class as `static class`, as declared.

## [0.2.8]

### Fixed
- **Works in Rider 2026.3, and no longer switches off on Rider updates.** After updating Rider to 2026.3 the
  plugin was disabled as incompatible, so no symbols or files in the terminal were linked. It now runs on
  Rider 2026.1 and every later version, so a Rider update no longer disables it until a new plugin version
  is released.

## [0.2.7]

### Fixed
- **Extension methods no longer link to a duplicated picker.** Clicking a C# extension method (the C# 14
  `extension(...)` block form) used to open a disambiguation picker with two identical-looking rows that both
  navigated to the very same line — ReSharper reports such a member twice, once under a synthetic `$extension`
  grouping and once flattened. The two are now collapsed into one, so a lone extension method jumps straight to
  its source with no picker at all. When the same name is an extension on several types, the picker still
  appears — and each row now carries its `$extension`-qualified path, which doubles as a clear marker that the
  target is an extension member. The synthetic `$extension` entry is also no longer indexed as a phantom symbol.

## [0.2.6]

### Fixed
- **Identical solution name collision.** When one had two solutions with identical names open, the file from the 
wrong solution would sometimes open when clicking a link.

## [0.2.5]

### Fixed
- **Symbols joined by slashes now link.** A run of symbol names written with separators between them — e.g.
  `IsSupported/CanName/CanSetPerDesktopWallpaper`, as often appears in notes, doc comments and commit
  messages — was mistaken in its entirety for a file path and skipped, so none of the names became links.
  The path-detection that guards against overwriting real file links now requires an actual path signal (a
  file extension, an absolute/relative path anchor like a drive letter or leading slash, or a URL scheme); a
  bare list of identifiers separated by `/` or `\` is no longer treated as a path, so each known symbol in it
  links again. Genuine paths (`src/main/Program.cs`, `C:\Dev\Vantage`, `https://…`) are still left to Rider's
  native file links exactly as before.

## [0.2.4]

### Added
- **A visible first-run notice while the symbol index builds.** The first time you open a solution with no
  cached symbols, terminal links can't work until the symbol index finishes building — which, for a large
  solution, can take a few minutes of waiting on ReSharper. Previously the only sign of this was an easily
  missed status-bar progress bar with generic text, so the terminal just looked like the plugin did nothing.
  Now a sticky notification appears up front explaining that the .NET symbol index is loading and that symbol
  names won't be clickable until it finishes. It clears itself the moment the build completes — replaced by a
  brief "terminal links are active — N symbols indexed" confirmation, or a warning if the index couldn't be
  loaded. Opening a solution whose symbols are already cached stays silent, since links work immediately.

### Changed
- **The background symbol-loading progress now names the plugin.** The status-bar task and its text identify
  it as loading .NET symbols for terminal links — including while it waits for ReSharper to finish loading a
  large solution — instead of generic wording that gave no hint which plugin it belonged to.

## [0.2.3]

### Changed
- **Renamed to ".NET Terminal Symbol Linker."** for clarity and to avoid confusion with potential future forks for JVM, python etc.

## [0.2.2]

### Added
- **GitHub-style `#L` line anchors on file references now link.** A file reference written with a
  `#L<line>` or `#L<start>-<end>` anchor — the form Rider's *add file to chat* injects, e.g.
  `@Vantage\Domain\Desktops\Desktop.cs#L136-138` — now underlines across the whole path **and** anchor,
  and the click navigates to that line (a `#L<start>-<end>` range **selects** those lines in the opened
  editor), matching the existing `:line` / `:start-end` colon suffix. A leading `@` stays outside the
  link, and a bare `#` not followed by `L<digit>` is still a span boundary, so `#Vantage/…` keeps linking
  just its path portion as before.

## [0.2.1]

### Added
- **Qualified `Type.Member` references link as a single symbol.** A dotted access like
  `ApplicationWindow.ForceToFront` now underlines as one link spanning the whole qualified name —
  instead of two adjacent links — whenever that member-of-type pair actually exists in the solution.
  The click resolves the exact member, so it lands precisely rather than offering every method that
  shares the name. A fully-qualified `Foo.Bar.ApplicationWindow.ForceToFront` links its real
  `ApplicationWindow.ForceToFront` tail; a dotted pair that isn't a real member of that type (e.g.
  `Logger.Info` where `Info` belongs to some other type) still links each known segment on its own,
  exactly as before.

## [0.2.0]

### Added
- **Clickable file references** in terminal output, alongside the existing symbol links. A path links when
  its whole path-shaped portion is a real file in the open solution — including bare names (`App.axaml.cs`),
  partial paths (`Shell\AppShell.cs`), absolute paths, either slash direction, and references touching
  surrounding punctuation (`Update(C:\…\AppShell.cs)`) that Rider's native path detection misses. A path
  with a segment that doesn't exist (`nonexisting/Vantage/Shell/AppShell.cs`) does **not** link, even when
  a file of that name exists elsewhere. Unlike Rider's native links, these are visible from the start, not
  only on Ctrl-hover.
- A `:line`, `:start-end` or `:line:col` suffix navigates to that line; a `:start-end` range **selects**
  those lines in the opened editor.
- File disambiguation matches symbols: a partial or absolute path that pins one file opens directly; a
  bare name shared by several files shows a searchable picker (Ctrl-click opens in the background and
  keeps it open).
- In both the symbol and file disambiguation pickers, entries whose file is already open in the IDE get
  a tinted background band and an "(open)" tag.

### Changed
- The terminal menu action is now **Refresh Terminal Links** and rebuilds both the symbol and file indexes.

## [0.1.7]

### Changed
- Improve plugin description

## [0.1.6]

### Changed
- Remove the word "Rider" from plugin.xml so that Jetbrains will allow publishing this.

## [0.1.5]

### Changed
- The plugin now declares a hard dependency on the **MCP Server for Code Intelligence** plugin
  (`com.j-light.resharper-mcp`) — the ReSharper MCP it uses to resolve C# symbols. The Marketplace
  now prompts you to install it alongside this plugin, instead of the plugin installing and silently
  doing nothing without it.

## [0.1.4]

### Fixed
- The plugin is now correctly marked **Rider-only**. It previously declared only platform-level
  dependencies, so the Marketplace would have offered it to every IntelliJ-based IDE (IntelliJ IDEA,
  PyCharm, …) where it can't work — it needs Rider's ReSharper backend. Added a dependency on
  `com.intellij.modules.rider` so it only appears for Rider.

## [0.1.3]

### Changed
- Dropped the PascalCase-only restriction on linkification. Any identifier that names a real solution
  symbol is now clickable — including underscore-prefixed fields (`_cache`), `ALL_CAPS` constants and
  camelCase members. The symbol index is the sole authority on what links; nothing is underlined by
  identifier shape. (A 3-character minimum still applies as a noise guard.)

## [0.1.2]

### Added
- Plugin icon, shown in the IDE plugin list and on the JetBrains Marketplace.

## [0.1.1]

### Fixed
- Large solutions no longer break the index. On restart the startup build could run before ReSharper
  finished loading the solution, get an empty result, and overwrite both the in-memory index and the
  disk cache with nothing. An empty enumeration is now treated as "not ready" (never cached or shown),
  and the startup build retries until ReSharper can answer.

## [0.1.0]

First public release.

### Added
- Clickable C# symbol names in Rider's reworked terminal — a click navigates to the declaration.
- Symbol resolution via the ReSharper MCP: one match jumps straight there, several show a
  searchable picker, none shows a brief notice, MCP down falls back to Search Everywhere.
- Underlining gated to real solution symbols, so prose isn't littered with false links.
- Positional-record properties (e.g. `record struct AnimationStyle(TimeSpan Duration, …)`) resolve
  to the declaring type's source line instead of dead-ending on `[no source]`.
- **Refresh C# Symbol Links** action in the terminal right-click menu: rebuilds the index and
  re-highlights output already on screen.
- Per-solution disk cache: the index is available instantly on solution open, then rebuilt fresh
  in the background.
- Multi-solution support: each call targets the correct open solution.

[0.2.13]: https://github.com/mlidbom/RiderTerminalSymbolLinker/compare/v0.2.12...HEAD
[0.2.12]: https://github.com/mlidbom/RiderTerminalSymbolLinker/compare/v0.2.11...v0.2.12
[0.2.11]: https://github.com/mlidbom/RiderTerminalSymbolLinker/compare/v0.2.10...v0.2.11
[0.2.10]: https://github.com/mlidbom/RiderTerminalSymbolLinker/compare/v0.2.9...v0.2.10
[0.2.9]: https://github.com/mlidbom/RiderTerminalSymbolLinker/compare/v0.2.8...v0.2.9
[0.2.8]: https://github.com/mlidbom/RiderTerminalSymbolLinker/compare/v0.2.7...v0.2.8
[0.2.7]: https://github.com/mlidbom/RiderTerminalSymbolLinker/compare/v0.2.6...v0.2.7
[0.2.6]: https://github.com/mlidbom/RiderTerminalSymbolLinker/compare/v0.2.5...v0.2.6
[0.2.5]: https://github.com/mlidbom/RiderTerminalSymbolLinker/compare/v0.2.4...v0.2.5
[0.2.4]: https://github.com/mlidbom/RiderTerminalSymbolLinker/compare/v0.2.3...v0.2.4
[0.2.3]: https://github.com/mlidbom/RiderTerminalSymbolLinker/compare/v0.2.2...v0.2.3
[0.2.2]: https://github.com/mlidbom/RiderTerminalSymbolLinker/compare/v0.2.1...v0.2.2
[0.2.1]: https://github.com/mlidbom/RiderTerminalSymbolLinker/compare/v0.2.0...v0.2.1
[0.2.0]: https://github.com/mlidbom/RiderTerminalSymbolLinker/compare/v0.1.7...v0.2.0
[0.1.7]: https://github.com/mlidbom/RiderTerminalSymbolLinker/compare/v0.1.6...v0.1.7
[0.1.6]: https://github.com/mlidbom/RiderTerminalSymbolLinker/compare/v0.1.5...v0.1.6
[0.1.5]: https://github.com/mlidbom/RiderTerminalSymbolLinker/compare/v0.1.4...v0.1.5
[0.1.4]: https://github.com/mlidbom/RiderTerminalSymbolLinker/compare/v0.1.3...v0.1.4
[0.1.3]: https://github.com/mlidbom/RiderTerminalSymbolLinker/compare/v0.1.2...v0.1.3
[0.1.2]: https://github.com/mlidbom/RiderTerminalSymbolLinker/compare/v0.1.1...v0.1.2
[0.1.1]: https://github.com/mlidbom/RiderTerminalSymbolLinker/compare/v0.1.0...v0.1.1
[0.1.0]: https://github.com/mlidbom/RiderTerminalSymbolLinker/releases/tag/v0.1.0
