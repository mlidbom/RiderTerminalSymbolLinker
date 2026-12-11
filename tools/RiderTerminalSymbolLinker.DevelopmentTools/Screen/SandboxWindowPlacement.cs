using Vanara.PInvoke;

namespace RiderTerminalSymbolLinker.DevelopmentTools.Screen;

/// <summary>
///   Where the <see cref="Riders.SandboxRider"/>'s windows go on its <see cref="DesktopNobodySees"/>: 1400 by 900
///   physical pixels, in the bottom-left corner of the leftmost monitor's work area.
/// </summary>
/// <remarks>
///   The same place in every run, so that what the specifications see of the windows doesn't depend on where Rider last
///   left them. Until 2026-12-11 the windows were on Magnus's desktop, beside the IDEA the plugins are developed in,
///   small and on the monitor that IDEA wasn't on.
/// </remarks>
static class SandboxWindowPlacement
{
   const int Width = 1400;
   const int Height = 900;

   /// <summary>Places <paramref name="sandboxWindows"/>. Called on a thread on their desktop, which alone may move them.</summary>
   public static void Apply(IEnumerable<TopLevelWindow> sandboxWindows)
   {
      var workArea = Monitor.All()[0].WorkArea;
      var bounds = new RECT(workArea.left, workArea.bottom - Height, workArea.left + Width, workArea.bottom);
      foreach(var window in sandboxWindows) window.MoveTo(bounds);
   }
}
