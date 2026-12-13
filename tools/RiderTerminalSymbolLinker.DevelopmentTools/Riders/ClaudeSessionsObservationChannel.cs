namespace RiderTerminalSymbolLinker.DevelopmentTools.Riders;

/// <summary>
///   Claude Sessions' <see cref="ObservationChannel"/>, <c>dev.magnus.claudesessions.observation.ObservationChannel</c>:
///   the open projects and editors, plugin reloads, and background tasks that can delay an exit.
/// </summary>
/// <remarks><see cref="ObservationChannel.State"/> is the projects open, each with its name and its folder, <c>basePath</c>.</remarks>
public sealed class ClaudeSessionsObservationChannel(int port) : ObservationChannel(port)
{
   /// <summary>
   ///   Whether background tasks run that the IDE asks to confirm an exit for: asked to exit or restart then, it shows its
   ///   'Confirm Exit' question, which on 2026-12-11 stayed until it was answered, on a desktop nobody sees too. A build of
   ///   Claude Sessions from before then doesn't tell, and runs none, as far as this knows.
   /// </summary>
   public bool RunsTasksThatHoldOffAnExit() => State()["tasksThatHoldOffAnExit"]?.GetValue<bool>() ?? false;
}
