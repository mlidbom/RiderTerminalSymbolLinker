using RiderTerminalSymbolLinker.DevelopmentTools.Processes;

namespace RiderTerminalSymbolLinker.DevelopmentTools.Riders;

/// <summary>
///   The Claude tooling's command line, <c>ClaudeTooling.exe</c> in <c>~/.claude/bin</c>, which Magnus's aigents and
///   tools ask the tooling through. Its <c>ides</c> commands are in <c>~/.claude/dev_docs/restarting-the-ides.md</c>.
/// </summary>
/// <remarks>review-naming: ClaudeToolingsCommandLine, for what HubsLocalApi was to this repository.</remarks>
static class ClaudeToolingsCommandLine
{
   static string Executable => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".claude", "bin", "ClaudeTooling.exe");

   /// <summary>
   ///   Has the Claude tooling restart <paramref name="ides"/>, as Magnus asks himself, so with no prompt of his
   ///   (<c>ides restart --magnus-asked</c>), and waits until each is back, its steps and its outcome printed on this
   ///   process's console. Each IDE's restarter runs <paramref name="beforeItStartsAgain"/>, a program and its
   ///   arguments, once the IDE has exited, before it starts it again. A restart under way is joined. Throws when the
   ///   restart didn't end with the IDEs back.
   /// </summary>
   /// <remarks>review-naming: RestartTheIdesAsMagnusAsks.</remarks>
   public static void RestartTheIdesAsMagnusAsks(string why, string askedBy, IReadOnlyList<EverydayIde> ides, IReadOnlyList<string> beforeItStartsAgain) =>
      ExternalCommand.Run(Executable,
                          ["ides", "restart", "--why", why, "--asked-by", askedBy, "--magnus-asked",
                           .. ides.SelectMany(ide => new[] { "--ide", ide.NameAtTheHub }),
                           "--before-it-starts-again", .. beforeItStartsAgain],
                          Environment.CurrentDirectory);
}
