namespace RiderTerminalSymbolLinker.DevelopmentTools.Riders;

/// <summary>
///   Which build of Royder the <see cref="SandboxRider"/> runs: its plugin, and the <see cref="McpToolsBuilds"/> that
///   plugin serves.
/// </summary>
public enum McpBuild
{
   /// <summary>
   ///   The build the <see cref="EverydayRider"/> runs: Royder's own session deploys its working tree's builds there,
   ///   ahead of the Marketplace, so this is what Magnus runs, and what Royder releases next.
   /// </summary>
   Everyday,

   /// <summary>
   ///   The Marketplace's build of the version the plugin's Gradle build depends on, with the tools builds it ships with:
   ///   what the plugin's users run.
   /// </summary>
   Marketplace
}
