# Check both plugins in the sandbox and deploy Claude Sessions to Magnus's IDEs

- **Specify it:** add a specification of the change to `tests/RiderTerminalSymbolLinker.Specifications`, and run
  them all: `dotnet test tests/RiderTerminalSymbolLinker.Specifications`, which reloads the working tree's build in
  the sandbox Rider first. Every one passes, or is skipped with the known bug it names.
- **Stop the sandbox if you started it** with `sandbox start`: it holds about 4.6 GB, and Magnus wants it off when
  it isn't in use. A specification run stops one it started itself.
- **Record it in the changelog,** as [the changelog rule](changelog.md) says.
- **In a checkout other than the main one,** commit the change with its specifications passing. The delegator handles
  any Claude Sessions deployment from the main checkout.
- **For a Claude Sessions change,** run `dotnet run --project tools/RiderTerminalSymbolLinker.DevelopmentTools -- everyday deploy`
  and tell Magnus whether each IDE reloads the plugin when he next switches to it or needs a restart.
- When a plugin update needs a restart, Magnus restarts the IDE himself.
- **A zip only when he asks for one:** `.\build.ps1`, which runs Gradle's `buildPlugin` with the repository's own JDK
  21, puts the symbol linker's at `build/distributions/RiderTerminalSymbolLinker-<pluginVersion>.zip`, and Claude
  Sessions' at `ClaudeSessions/build/distributions/ClaudeSessions-<version>.zip`.
