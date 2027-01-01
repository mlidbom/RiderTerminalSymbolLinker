using RiderTerminalSymbolLinker.DevelopmentTools.Processes;
using RiderTerminalSymbolLinker.DevelopmentTools.Riders;

namespace RiderTerminalSymbolLinker.DevelopmentTools.Plugin;

/// <summary>
///   The plugins folders that the Gradle build's <c>prepareSandbox</c> task fills, one for each of
///   <see cref="OurPlugin.All"/>: this working tree's build of the plugin, and the plugins it depends on, as the
///   Marketplace has them, such as Royder, which the symbol linker depends on. The <see cref="SandboxRider"/> installs
///   our plugins from here, and Royder's when it's to run the <see cref="McpBuild.Marketplace"/> build.
/// </summary>
/// <remarks>
///   The Gradle build names each folder after its project, and the Rider it builds against, the installed one, as
///   <c>localIdePath</c> in the user's Gradle properties says, by its own reading of that Rider's version: Rider
///   2026.3.0.1's folder is <c>RD-2026.3</c>, while the earlier 2026.1.2's was <c>RD-2026.1.2</c>. So the folder is
///   found as the one that holds the plugin's newest build, not named here.<br/>
///   The sandbox Rider doesn't load its plugins from here: a running Rider holds the DLL of Royder's plugin open, and
///   <c>prepareSandbox</c> copies every file again, so Gradle couldn't build while it runs.
/// </remarks>
sealed class GradleSandbox
{
   /// <summary>Builds only <see cref="OurPlugin.ClaudeSessions"/> and returns its plugin folder for deployment.</summary>
   public string BuildClaudeSessions()
   {
      RunGradle($":{OurPlugin.ClaudeSessions.Name}:prepareSandbox");
      return BuildOf(OurPlugin.ClaudeSessions);
   }

   /// <summary>The name of Royder's folder in a plugins folder, since 2027-01-01.</summary>
   public const string McpPluginFolderName = "Royder";

   /// <summary>The name that folder had before, which it has in the Marketplace's builds before 0.16.0.</summary>
   /// <remarks>
   ///   todo: Remove it once <c>build.gradle.kts</c> depends on Royder 0.16.0 or later, and have <see cref="McpPlugin"/> use
   ///   <see cref="McpPluginFolderName"/>.
   /// </remarks>
   public const string McpPluginFolderNameBefore0160 = "DotNetAnalysisAndRefactoringMcp";

   /// <summary>The plugins folder that holds the newest build of <paramref name="plugin"/>: the one <see cref="Fill"/> fills.</summary>
   static string PluginsFolderOf(OurPlugin plugin) =>
      Directory.GetDirectories(Path.Combine(RepositoryRoot.Folder, ".intellijPlatform", "sandbox", plugin.Name), "RD-*")
               .Select(it => Path.Combine(it, "plugins"))
               .Where(it => Directory.Exists(Path.Combine(it, plugin.Name)))
               .MaxBy(it => Directory.GetFiles(Path.Combine(it, plugin.Name), "*", SearchOption.AllDirectories).Max(File.GetLastWriteTimeUtc))
   ?? throw new InvalidOperationException($"Gradle's prepareSandbox hasn't built {plugin} yet.");

   /// <summary>This working tree's build of <paramref name="plugin"/>, once <see cref="Fill"/> has run.</summary>
   public string BuildOf(OurPlugin plugin) => Path.Combine(PluginsFolderOf(plugin), plugin.Name);

   /// <summary>Royder's plugin, as the Marketplace has the version the symbol linker depends on.</summary>
   public string McpPlugin => Path.Combine(PluginsFolderOf(OurPlugin.SymbolLinker), McpPluginFolderNameBefore0160);

   /// <summary>Builds this working tree's plugins into their folders, with Gradle's <c>prepareSandbox</c>, which every project has.</summary>
   public void Fill() => RunGradle("prepareSandbox");

   static void RunGradle(string task) =>
      ExternalCommand.Run(Path.Combine(RepositoryRoot.Folder, "gradlew.bat"),
                          [task, "--console=plain", "--quiet"],
                          RepositoryRoot.Folder,
                          new Dictionary<string, string> { ["JAVA_HOME"] = TheRepositorysJdk() });

   /// <summary>
   ///   The JDK 21 the build needs, which the main checkout keeps under <c>.tooling/jdk</c>, outside git: a worktree, such
   ///   as a Codex helper's, has none of its own, so the tools there use the main checkout's.
   /// </summary>
   static string TheRepositorysJdk() =>
      Directory.GetDirectories(Path.Combine(RepositoryRoot.MainCheckoutFolder, ".tooling", "jdk"), "jdk-21*").SingleOrDefault()
   ?? throw new InvalidOperationException($"No JDK 21 under {Path.Combine(RepositoryRoot.MainCheckoutFolder, ".tooling", "jdk")}: the build needs one there.");
}
