using System.Text.Json.Nodes;

namespace RiderTerminalSymbolLinker.DevelopmentTools.Riders;

/// <summary>
///   Claude Sessions' <see cref="ObservationChannel"/>, <c>dev.magnus.claudesessions.observation.ObservationChannel</c>:
///   the projects open, the IDE actions the specifications invoke, and the reloading of the plugin.
/// </summary>
/// <remarks><see cref="ObservationChannel.State"/> is the projects open, each with its name and its folder, <c>basePath</c>.</remarks>
public sealed class ClaudeSessionsObservationChannel(int port) : ObservationChannel(port)
{
   /// <summary>The id of Tools &gt; Show the Project in Cloyt, as Claude Sessions' plugin.xml registers it.</summary>
   public const string ShowTheProjectInCloyt = "dev.magnus.claudesessions.ShowTheProjectInCloyt";

   /// <summary>
   ///   Performs the IDE's action <paramref name="actionId"/> in the project open, as the user would from a menu or by its
   ///   shortcut: returns once it has been performed, while what it starts in the background may go on.
   /// </summary>
   public JsonNode Perform(string actionId) => Post("actions/perform", null, new { }, "id=" + Uri.EscapeDataString(actionId));

   /// <summary>
   ///   Whether background tasks run that the IDE asks to confirm an exit for: asked to exit or restart then, it shows its
   ///   'Confirm Exit' question, which on 2026-12-11 stayed until it was answered, on a desktop nobody sees too. A build of
   ///   Claude Sessions from before then doesn't tell, and runs none, as far as this knows.
   /// </summary>
   public bool RunsTasksThatHoldOffAnExit() => State()["tasksThatHoldOffAnExit"]?.GetValue<bool>() ?? false;
}
