using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using static Vanara.PInvoke.User32;

namespace RiderTerminalSymbolLinker.DevelopmentTools.Screen;

/// <summary>
///   A desktop of Windows' window station beside the one Magnus works on: the windows of what is started on it, and of
///   all that it starts, show there, so they neither cover his windows nor take the foreground from him. The
///   <see cref="Riders.SandboxRider"/> runs on <see cref="OfTheWindowsLookedAt"/>.
/// </summary>
/// <remarks>
///   Magnus, 2026-12-11, of the sandbox Rider's windows: "please stop opening windows on my desktop". Cloyt shows the
///   windows of its specifications and trials on such desktops already: <c>C:/Dev/Cloyt/dev_docs/desktops-nobody-sees.md</c>.
/// </remarks>
/// <remarks>
///   Not one of Windows' virtual desktops, which are all on the desktop Magnus sees: a window here is on none of them.<br/>
///   Windows lists a desktop's windows, and lets messages be posted to them, only from its own threads, so what looks at
///   the windows here does it on a thread put on it (<see cref="Run{T}"/>).<br/>
///   Each desktop Windows creates leaks what the Desktop Window Manager composes until it restarts, so this opens one that
///   stays, under the name Cloyt's desktops nobody sees use, which Magnus's hub holds open, and holds it open itself
///   until this process exits.
/// </remarks>
sealed class DesktopNobodySees
{
   /// <summary><c>GENERIC_ALL</c>: what this process may do with the desktop, all of it.</summary>
   const uint EverythingIsAllowed = 0x10000000;

   /// <summary><c>CREATE_SUSPENDED</c>: the process's first thread waits until it's resumed.</summary>
   const uint Suspended = 0x00000004;

   static readonly Lazy<DesktopNobodySees> WindowsLookedAt = new(() => Named("DesktopEnvironments.WindowsLookedAt"));

   readonly IntPtr _desktop;

   DesktopNobodySees(string name, IntPtr desktop)
   {
      Name = name;
      _desktop = desktop;
   }

   /// <summary>
   ///   The desktop where what is started so that its windows can be looked at shows them: Cloyt's
   ///   <c>DesktopsThatStay.OfTheWindowsLookedAt</c>, whose name this spells as Cloyt does.
   /// </summary>
   public static DesktopNobodySees OfTheWindowsLookedAt => WindowsLookedAt.Value;

   /// <summary>Its name in the window station, as <c>ClaudeTooling.exe window capture --desktop</c> takes it.</summary>
   public string Name { get; }

   /// <summary>The desktop named <paramref name="name"/>, opened, or created unless it exists, and held open until this process exits.</summary>
   static DesktopNobodySees Named(string name)
   {
      var desktop = OpenDesktopW(name, 0, false, EverythingIsAllowed);
      if(desktop == IntPtr.Zero) desktop = CreateDesktopW(name, IntPtr.Zero, IntPtr.Zero, 0, EverythingIsAllowed, IntPtr.Zero);
      return desktop != IntPtr.Zero
                ? new DesktopNobodySees(name, desktop)
                : throw new Win32Exception(Marshal.GetLastWin32Error(), $"Could not open or create the desktop {name}.");
   }

   /// <summary>
   ///   Starts <paramref name="program"/> with <paramref name="arguments"/> on this desktop, with this process's
   ///   environment, and none of its handles: so a program that outlives this process, as Rider does, holds none of its
   ///   console's or pipes'. It runs in the program's own folder, so that it holds no checkout as its current folder.
   /// </summary>
   public Process Start(string program, IEnumerable<string> arguments)
   {
      var commandLine = new StringBuilder(string.Join(' ', arguments.Prepend(program).Select(Quoted)));
      var startup = new StartupInformation { Size = Marshal.SizeOf<StartupInformation>(), Desktop = $@"WinSta0\{Name}" };
      if(!CreateProcessW(null, commandLine, IntPtr.Zero, IntPtr.Zero, false, Suspended, IntPtr.Zero, Path.GetDirectoryName(program), ref startup, out var started))
         throw new Win32Exception(Marshal.GetLastWin32Error(), $"Could not start {commandLine} on the desktop {Name}.");
      try
      {
         // Taken while its first thread waits, so it can't have exited before it's known by its process.
         var process = Process.GetProcessById(started.ProcessId);
         ResumeThread(started.Thread);
         return process;
      }
      finally
      {
         CloseHandle(started.Thread);
         CloseHandle(started.Process);
      }
   }

   /// <summary>
   ///   What <paramref name="work"/> returns, done on a thread of its own put on this desktop, where it can list the
   ///   desktop's windows and post messages to them, aware of each monitor's DPI, so that window positions are physical
   ///   pixels on every monitor. Its exception is thrown here.
   /// </summary>
   /// <remarks>
   ///   A thread of its own, as Windows moves only a thread that has no window or hook on its desktop yet. In the
   ///   multithreaded apartment, as COM's single-threaded one makes a window on the desktop the thread starts on.
   /// </remarks>
   public T Run<T>(Func<T> work)
   {
      var outcome = new TaskCompletionSource<T>();
      var thread = new Thread(() =>
      {
         try
         {
            if(!SetThreadDesktop(_desktop)) throw new Win32Exception(Marshal.GetLastWin32Error(), $"Could not put a thread on the desktop {Name}.");
            SetThreadDpiAwarenessContext(DPI_AWARENESS_CONTEXT.DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2);
            outcome.SetResult(work());
         }
         catch(Exception exception) // The thread's entry point: handed to the calling thread, which rethrows it below.
         {
            outcome.SetException(exception);
         }
      }) { Name = $"On the desktop {Name}" };
      thread.SetApartmentState(ApartmentState.MTA);
      thread.Start();
      thread.Join();
      return outcome.Task.GetAwaiter().GetResult();
   }

   /// <summary>Does <paramref name="work"/> on a thread of its own put on this desktop, as <see cref="Run{T}"/> does.</summary>
   public void Run(Action work) => Run(() =>
   {
      work();
      return true;
   });

   public override string ToString() => Name;

   /// <summary><paramref name="argument"/> as Windows' command line takes it: quoted when it has a space or a quote, as a path may.</summary>
   static string Quoted(string argument)
   {
      if(argument.Length > 0 && !argument.Any(it => it is ' ' or '\t' or '"')) return argument;
      var quoted = new StringBuilder("\"");
      var backslashes = 0;
      foreach(var character in argument)
      {
         if(character == '\\')
         {
            backslashes++;
            continue;
         }

         quoted.Append('\\', character == '"' ? backslashes * 2 + 1 : backslashes).Append(character);
         backslashes = 0;
      }

      return quoted.Append('\\', backslashes * 2).Append('"').ToString();
   }

   /// <summary>Windows' <c>STARTUPINFOW</c>, of which only its size and the desktop to start on are given.</summary>
   [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
   struct StartupInformation
   {
      public int Size;
      public string? Reserved;
      public string? Desktop;
      public string? Title;
      public int X, Y, Width, Height, WidthInCharacters, HeightInCharacters, FillAttribute, Flags;
      public short ShowWindow, Reserved2Size;
      public IntPtr Reserved2, StandardInput, StandardOutput, StandardError;
   }

   /// <summary>Windows' <c>PROCESS_INFORMATION</c>: the started process and its first thread.</summary>
   [StructLayout(LayoutKind.Sequential)]
   struct StartedProcess
   {
      public IntPtr Process, Thread;
      public int ProcessId, ThreadId;
   }

   [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
   static extern IntPtr OpenDesktopW(string name, uint flags, bool inherit, uint access);

   [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
   static extern IntPtr CreateDesktopW(string name, IntPtr device, IntPtr deviceMode, uint flags, uint access, IntPtr security);

   [DllImport("user32.dll", SetLastError = true)]
   static extern bool SetThreadDesktop(IntPtr desktop);

   [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
   static extern bool CreateProcessW(string? applicationName, StringBuilder commandLine, IntPtr processSecurity, IntPtr threadSecurity, bool inheritHandles,
                                     uint creationFlags, IntPtr environment, string? currentDirectory, ref StartupInformation startup, out StartedProcess started);

   [DllImport("kernel32.dll", SetLastError = true)]
   static extern uint ResumeThread(IntPtr thread);

   [DllImport("kernel32.dll", SetLastError = true)]
   static extern bool CloseHandle(IntPtr handle);
}
