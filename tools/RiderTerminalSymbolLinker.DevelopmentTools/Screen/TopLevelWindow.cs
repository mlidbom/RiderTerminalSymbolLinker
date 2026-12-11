using Vanara.PInvoke;
using static Vanara.PInvoke.User32;

namespace RiderTerminalSymbolLinker.DevelopmentTools.Screen;

/// <summary>A window on a desktop, not inside another: a Rider frame, or one of its dialogs, which the frame owns.</summary>
sealed class TopLevelWindow
{
   readonly HWND _handle;

   TopLevelWindow(HWND handle, string title, int processId)
   {
      _handle = handle;
      Title = title;
      ProcessId = processId;
   }

   /// <summary>
   ///   Every visible top-level window of the calling thread's desktop, such as a <see cref="DesktopNobodySees"/>, in its
   ///   z-order, topmost first.
   /// </summary>
   /// <remarks>
   ///   The title and process are read as the windows are listed. A window that closes meanwhile, as Rider's splash
   ///   screen does, is left out instead of failing a later read.
   /// </remarks>
   public static IReadOnlyList<TopLevelWindow> AllVisible()
   {
      var windows = new List<TopLevelWindow>();
      EnumWindows((handle, _) =>
                  {
                     if(IsWindowVisible(handle) && GetWindowThreadProcessId(handle, out var processId) != 0)
                        windows.Add(new TopLevelWindow(handle, TitleOf(handle), (int)processId));
                     return true;
                  },
                  IntPtr.Zero);
      return windows;
   }

   /// <summary>The title the window had when it was listed.</summary>
   public string Title { get; }

   public int ProcessId { get; }

   /// <summary>Whether another window owns this one, as a Rider frame owns its dialogs.</summary>
   public bool IsOwnedByAnotherWindow => !GetWindow(_handle, GetWindowCmd.GW_OWNER).IsNull;

   /// <summary>Where the window is, in physical pixels of the virtual screen.</summary>
   public RECT Bounds
   {
      get
      {
         GetWindowRect(_handle, out var bounds);
         return bounds;
      }
   }

   /// <summary>The window's title and place, as the tools report them.</summary>
   public string Description
   {
      get
      {
         var bounds = Bounds;
         return $"'{Title}' at ({bounds.left}, {bounds.top}), {bounds.Width}x{bounds.Height}";
      }
   }

   /// <summary>Restores the window if it's minimized or maximized, and gives it <paramref name="bounds"/>, in physical pixels.</summary>
   public void MoveTo(RECT bounds)
   {
      ShowWindow(_handle, ShowWindowCommand.SW_RESTORE);
      SetWindowPos(_handle,
                   HWND.NULL,
                   bounds.left,
                   bounds.top,
                   bounds.Width,
                   bounds.Height,
                   SetWindowPosFlags.SWP_NOZORDER | SetWindowPosFlags.SWP_NOACTIVATE);
   }

   /// <summary>Asks the window to close, as its close button does. The application decides what that means.</summary>
   public void AskToClose() => PostMessage(_handle, (uint)WindowMessage.WM_CLOSE);

   static string TitleOf(HWND handle)
   {
      var title = new System.Text.StringBuilder(GetWindowTextLength(handle) + 1);
      var length = GetWindowText(handle, title, title.Capacity);
      return title.ToString(0, length);
   }
}
