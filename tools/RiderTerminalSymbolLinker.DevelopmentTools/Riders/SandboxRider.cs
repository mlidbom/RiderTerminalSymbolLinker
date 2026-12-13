using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using RiderTerminalSymbolLinker.DevelopmentTools.Plugin;
using RiderTerminalSymbolLinker.DevelopmentTools.Screen;

namespace RiderTerminalSymbolLinker.DevelopmentTools.Riders;

/// <summary>
///   A second Rider, with settings, caches, plugins and logs of its own, that runs this working tree's builds of
///   <see cref="OurPlugin.All"/>, and the .NET Analysis&amp;Refactoring MCP's server on a port of its own,
///   <see cref="McpPort"/>, from the <see cref="McpBuild"/> it's given. Claude starts it, verifies the plugins in it and
///   stops it, without touching the Riders Magnus works in.
/// </summary>
/// <remarks>
///   Its folders are under <c>%LOCALAPPDATA%\RiderTerminalSymbolLinkerSandbox</c>, outside the repository, so the IDE
///   that has the repository open doesn't watch its caches change. Rider's launcher reads the folders from the
///   properties file that the <c>RIDER_PROPERTIES</c> environment variable names, and its JVM options from a file of
///   its own too, the <see cref="JvmOptionsFile"/>.<br/>
///   The properties file also sets <c>idea.auto.reload.plugins</c>, so that a running sandbox reloads the plugin when
///   <see cref="Install"/> puts a new build in its plugins folder, without a restart.<br/>
///   It runs on a desktop nobody sees, <see cref="Desktop"/>, so that its windows neither cover Magnus's nor take the
///   foreground from him.<br/>
///   Claude Sessions runs in any JetBrains IDE, and is verified in this Rider too: what it uses is the platform's,
///   which every IDE has alike.
/// </remarks>
public sealed class SandboxRider
{
   /// <summary>
   ///   The port the .NET Analysis&amp;Refactoring MCP's server listens on in this sandbox, which the plugin calls too.
   ///   Everyday Riders use 23751, and that plugin's own sandbox 23841.
   /// </summary>
   public const int McpPort = 23861;

   /// <summary>
   ///   The port the symbol linker's development observation channel listens on in this sandbox, and nowhere else. Not
   ///   <see cref="McpPort"/> + 1: Rider's lightweight backend process loads the MCP plugin too, and its server takes
   ///   the next free port.
   /// </summary>
   public const int SymbolLinkerObservationPort = 23871;

   /// <summary>The port Claude Sessions' development observation channel listens on in this sandbox, and nowhere else.</summary>
   public const int ClaudeSessionsObservationPort = 23872;

   /// <summary>The symbol linker's development observation channel in this sandbox.</summary>
   public SymbolLinkerObservationChannel SymbolLinkerObservation { get; } = new(SymbolLinkerObservationPort);

   /// <summary>Claude Sessions' development observation channel in this sandbox.</summary>
   public ClaudeSessionsObservationChannel ClaudeSessionsObservation { get; } = new(ClaudeSessionsObservationPort);

   ObservationChannel ObservationOf(OurPlugin plugin) =>
      plugin == OurPlugin.SymbolLinker ? SymbolLinkerObservation : ClaudeSessionsObservation;

   static readonly TimeSpan HowLongStartingMayTake = TimeSpan.FromMinutes(5);
   static readonly TimeSpan HowLongStoppingMayTake = TimeSpan.FromMinutes(2);

   static readonly HttpClient McpServerClient = new() { Timeout = Timeout.InfiniteTimeSpan };

   readonly RiderInstallation _rider;
   readonly GradleSandbox _plugins;
   readonly EverydayRider _everyday;
   readonly string _root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RiderTerminalSymbolLinkerSandbox");

   /// <summary>
   ///   The tools builds the sandbox's MCP plugin serves the newest of, before those its plugin ships with: the
   ///   <see cref="EverydayRider"/>'s, or none.
   /// </summary>
   readonly McpToolsBuilds _mcpTools;

   public SandboxRider(RiderInstallation rider)
   {
      _rider = rider;
      _plugins = new GradleSandbox();
      _everyday = new EverydayRider(rider);
      _mcpTools = new McpToolsBuilds(Path.Combine(_root, "mcp-tools"));
      CloytUiCommand = new StandInForCloytUi(Path.Combine(_root, "stand-in-for-cloyt-ui"));
   }

   public StandInForCloytUi CloytUiCommand { get; }

   /// <summary>
   ///   The desktop the sandbox Rider runs on, and its windows show on, which nobody sees. <c>ClaudeTooling.exe window
   ///   capture --desktop</c> with its name pictures them.
   /// </summary>
   static DesktopNobodySees Desktop => DesktopNobodySees.OfTheWindowsLookedAt;

   /// <summary>
   ///   Where the sandbox's Claude Sessions announces its local API to other tools, and finds other IDEs' announcements:
   ///   a folder of its own, so that the user's tools and IDEs don't take the sandbox for one of theirs.
   /// </summary>
   public string LocalApiAnnouncementsFolder => Path.Combine(_root, "local-api-announcements");

   /// <summary>Where the sandbox IDE keeps its caches and other local data.</summary>
   public string SystemFolder => Path.Combine(_root, "system");

   /// <summary>Where solutions to open in the sandbox go. The sandbox trusts everything under it.</summary>
   public string SolutionsFolder => Path.Combine(_root, "solutions");

   /// <summary>The copy of the fixture solution that the sandbox opens unless it's given another.</summary>
   public string FixtureSolution => Path.Combine(SolutionsFolder, RepositoryRoot.FixtureSolutionName, RepositoryRoot.FixtureSolutionName + ".slnx");

   string ProcessFile => Path.Combine(_root, "running-process.txt");
   string PluginsFolder => Path.Combine(_root, "plugins");
   string McpPluginFolder => Path.Combine(PluginsFolder, GradleSandbox.McpPluginFolderName);
   bool RunsThisStandIn => RecordedCloytUiFolder == CloytUiCommand.Folder && CloytUiCommand.HasThisBuild;

   bool HasEveryPlugin => OurPlugin.All.All(it => Directory.Exists(Path.Combine(PluginsFolder, it.Name))) && Directory.Exists(McpPluginFolder);

   public bool IsRunning => RunningProcess() is not null;

   /// <summary>
   ///   Takes the machine's <see cref="SandboxTurn"/> for <paramref name="whatFor"/> in this repository, such as the
   ///   specifications, and waits for it while another suite of sandbox Riders runs.
   /// </summary>
   public SandboxTurn TakeTheTurn(string whatFor) => SandboxTurn.Take($"{whatFor} in {RepositoryRoot.Folder}");

   /// <summary>The process the running sandbox Rider runs as.</summary>
   public int ProcessId => (RunningProcess() ?? throw new InvalidOperationException("The sandbox Rider isn't running.")).Id;

   /// <summary>
   ///   Builds this working tree's plugins with Gradle and puts them in the sandbox's plugins folder, with the
   ///   <paramref name="mcp"/> build of the .NET Analysis&amp;Refactoring MCP. A running sandbox reloads the
   ///   plugins that changed. Returns once their new builds answer.
   /// </summary>
   /// <remarks>
   ///   The MCP comes in two parts. Its plugin is held open by a running Rider, which can't reload it, so a running
   ///   sandbox is stopped first when the plugin is to change, and started again afterwards. Its
   ///   <see cref="McpToolsBuilds"/> it swaps to at its next call.<br/>
   ///   A running sandbox is restarted too when the fixture solution changed since it copied it, so that it opens a
   ///   fresh copy.
   /// </remarks>
   public string Install(McpBuild mcp = McpBuild.Everyday)
   {
      _plugins.Fill();
      var mcpPlugin = TheMcpPlugin(mcp);
      var whyItRestarts = IsRunning ? WhyTheRunningSandboxMustRestart(mcpPlugin) : null;
      if(whyItRestarts is not null) Stop();

      var mcpToolsChanged = mcp == McpBuild.Everyday ? _mcpTools.TakeTheBuildsOf(_everyday.McpToolsBuilds) : _mcpTools.Clear();
      var startedBefore = OurPlugin.All.ToDictionary(it => it, it => IsRunning ? ObservationOf(it).StartedAt() : null);
      var mirror = new FolderMirror(Path.Combine(_root, "replaced-plugin-files"));
      var changed = new List<OurPlugin>();
      var registrationsChanged = false;
      foreach(var plugin in OurPlugin.All)
      {
         var pluginFolder = Path.Combine(PluginsFolder, plugin.Name);
         var registeredBefore = PluginRegistrations.InPluginFolder(pluginFolder);
         if(mirror.Mirror(_plugins.BuildOf(plugin), pluginFolder)) changed.Add(plugin);
         registrationsChanged |= PluginRegistrations.InPluginFolder(pluginFolder) != registeredBefore;
      }

      if(IsRunning)
      {
         var mcpTools = mcpToolsChanged ? $"Its MCP swapped to the {mcp} tools build {WaitUntilTheMcpServesItsNewestToolsBuild()}. " : "";
         if(changed.Count == 0) return mcpTools + "The sandbox has these builds of the plugins already.";
         if(!mirror.AddedOrRemovedAFile && !registrationsChanged)
         {
            ObservationOf(changed[0]).RefreshThePluginsFolder();
            var reloads = changed.Select(it => $"{it} in {ObservationOf(it).WaitUntilReloaded(startedBefore[it], TimeSpan.FromMinutes(1)).TotalSeconds:0.0}s").ToList();
            return mcpTools + $"Put the new builds in the running sandbox Rider, which reloaded {string.Join(" and ", reloads)}.";
         }

         Stop();
         Start();
         return mcpTools + $"Put the new builds of {string.Join(" and ", changed)} in the sandbox and restarted it: a build adds or removes a file of a plugin's, or changes what its plugin.xml registers, which a reload doesn't take.";
      }

      mirror.Mirror(mcpPlugin, McpPluginFolder);
      if(whyItRestarts is null) return $"Put the builds in the sandbox, with the {mcp} build of the MCP: the sandbox Rider loads them when it starts.";

      Start();
      return $"Put the builds in the sandbox with the {mcp} build of the MCP, and restarted it: {whyItRestarts}.";
   }

   /// <summary>Why the running sandbox can't take this install without a restart, or null when it can.</summary>
   string? WhyTheRunningSandboxMustRestart(string mcpPlugin) =>
      !RunsThisStandIn ? "the running sandbox uses a different stand-in for Cloyt's UI"
    : !FolderMirror.HoldTheSame(mcpPlugin, McpPluginFolder) ? "a running Rider can't reload the MCP's plugin"
    : File.Exists(FixtureCopiedFromFile) && File.ReadAllText(FixtureCopiedFromFile) != TheFixtureSolutionsFingerprint() ? "the fixture solution changed, and a fresh copy of it opens when the sandbox starts"
    : null;

   /// <summary>Where the <paramref name="build"/> of the .NET Analysis&amp;Refactoring MCP's plugin is.</summary>
   string TheMcpPlugin(McpBuild build)
   {
      var folder = build switch
      {
         McpBuild.Everyday    => _everyday.McpPlugin,
         McpBuild.Marketplace => _plugins.McpPlugin,
         _                    => throw new ArgumentOutOfRangeException(nameof(build), build, null)
      };
      return Directory.Exists(folder) ? folder : throw new InvalidOperationException($"There is no {build} build of the MCP's plugin at {folder}.");
   }

   /// <summary>
   ///   Waits until the running sandbox's MCP serves the newest of <see cref="_mcpTools"/> built against its host, which
   ///   it notices within 2 seconds, and returns the build's name.
   /// </summary>
   string WaitUntilTheMcpServesItsNewestToolsBuild()
   {
      var served = "";
      WaitUntil(() =>
                {
                   if(TheMcpServersHealth() is not {} health) return false;
                   using var document = JsonDocument.Parse(health);
                   var solutions = document.RootElement.GetProperty("solutions").EnumerateArray().ToList();
                   if(solutions.Count == 0) return false; //A server that has no solution open yet serves no tools build yet.
                   var tools = solutions[0].GetProperty("tools");
                   served = tools.GetProperty("build").GetString()!;
                   return served == (_mcpTools.NewestBuiltAgainst(tools.GetProperty("host").GetString()!) ?? served);
                },
                TimeSpan.FromSeconds(30),
                $"the MCP server on port {McpPort} to serve the newest tools build in {_mcpTools.Folder}");
      return served;
   }

   /// <summary>
   ///   Starts the sandbox unless it's running, and places its windows. It opens <paramref name="solution"/>, or a fresh
   ///   copy of the fixture solution when it starts without one, and returns once the MCP server on
   ///   <see cref="McpPort"/> answers with the solution loaded and indexed.
   /// </summary>
   public void Start(string? solution = null)
   {
      if(IsRunning && !RunsThisStandIn) Stop();
      if(!IsRunning)
      {
         if(!HasEveryPlugin) Install();
         CloytUiCommand.InstallForStartup();
         if(solution is null)
         {
            CopyTheFixtureSolution();
            solution = FixtureSolution;
         }

         new SandboxRiderSettings(Path.Combine(_root, "config")).Write(SolutionsFolder);
         WriteTheFoldersFile();
         WriteTheJvmOptionsFile();
         var process = Launch(solution);
         Record(process, CloytUiCommand.Folder);
      } else if(solution is not null)
      {
         Launch(solution); // A second launch hands the solution to the running sandbox and exits.
      }

      var running = RunningProcess() ?? throw new InvalidOperationException("The sandbox Rider exited while starting. See its logs in " + Path.Combine(_root, "log"));
      WaitUntil(() => ShowsAWindow(running), HowLongStartingMayTake, "the sandbox Rider to show a window");
      PlaceWindows();
      if(solution is null) return;

      WaitUntil(() => TheMcpServerHasIndexed(solution), HowLongStartingMayTake, $"the MCP server on port {McpPort} to answer with {solution} loaded and indexed");
      PlaceWindows(); // The solution's own window has replaced Rider Home by now.
   }

   /// <summary>
   ///   Waits for Royder to see <paramref name="symbol"/> in <see cref="FixtureSolution"/>, in
   ///   <paramref name="generatedFile"/> when given. Every probe shares the deadline for the declaration to appear.
   /// </summary>
   public void WaitUntilItsMcpDeclares(string symbol, string? generatedFile = null)
   {
      var timeout = TimeSpan.FromSeconds(30);
      using var deadline = new CancellationTokenSource(timeout);
      try
      {
         while(!TheMcpServerDeclares(symbol, generatedFile, deadline.Token))
            Task.Delay(TimeSpan.FromMilliseconds(500), deadline.Token).GetAwaiter().GetResult();
      }
      catch(OperationCanceledException error) when(deadline.IsCancellationRequested)
      {
         throw new TimeoutException($"Royder did not report {symbol} in {FixtureSolution} within {timeout}.", error);
      }
   }

   /// <summary>
   ///   Has the running sandbox reload <paramref name="plugin"/> as it is, as it does a new build, and returns once the
   ///   reloaded plugin answers.
   /// </summary>
   public void ReloadThePlugin(OurPlugin plugin)
   {
      var observation = ObservationOf(plugin);
      var startedBefore = observation.StartedAt();
      plugin.MakeItLookChangedIn(PluginsFolder);
      observation.RefreshThePluginsFolder();
      observation.WaitUntilReloaded(startedBefore, TimeSpan.FromMinutes(1));
   }

   /// <summary>
   ///   Closes the sandbox’s windows and waits for Rider to exit. When it hasn't within <see cref="HowLongStoppingMayTake"/>,
   ///   it is ended as <see cref="Kill"/> ends it, and the console says so.
   /// </summary>
   /// <remarks>
   ///   It asks once Rider would exit without asking to confirm it (<see cref="WaitUntilItWouldExitWithoutAsking"/>). Its
   ///   'Confirm Exit' question, asked while background tasks run, stayed at the end of every whole run of the
   ///   specifications on 2026-12-11, asked as the restarted sandbox had just opened its solution, until it was answered
   ///   by hand: on the desktop nobody sees, nobody can.
   /// </remarks>
   public void Stop()
   {
      var running = RunningProcess();
      if(running is null) return;
      WaitUntilItWouldExitWithoutAsking();
      if(!ExitsAsAsked(running))
      {
         Console.WriteLine($"The sandbox Rider, process {running.Id}, didn't exit within {HowLongStoppingMayTake} of being asked to, as when its 'Confirm Exit' question stays: it is ended as a crash would end it.");
         Kill();
         return;
      }

      File.Delete(ProcessFile);
   }

   /// <summary>
   ///   Waits until the running sandbox runs no background tasks that it would ask to confirm an exit or a restart for, as
   ///   it does while it opens a solution, for <see cref="HowLongStoppingMayTake"/> at most: asked then, it shows its
   ///   'Confirm Exit' question, which stayed until it was answered (2026-12-11).
   /// </summary>
   /// <remarks>Waited out without failing: <see cref="Stop"/> ends a Rider that doesn't exit, and a restart that doesn't come fails on its own.</remarks>
   public void WaitUntilItWouldExitWithoutAsking()
   {
      var waiting = Stopwatch.StartNew();
      while(RunsTasksThatHoldOffAnExit() && waiting.Elapsed < HowLongStoppingMayTake) Thread.Sleep(500);

      bool RunsTasksThatHoldOffAnExit()
      {
         try
         {
            return ClaudeSessionsObservation.RunsTasksThatHoldOffAnExit();
         }
         catch(HttpRequestException exception) when(exception.HttpRequestError == HttpRequestError.ConnectionError)
         {
            return false; // Its Claude Sessions doesn't listen, as while it starts or reloads, and can't tell.
         }
      }
   }

   /// <summary>
   ///   Asks the frames of <paramref name="running"/> to close until it has exited, for <see cref="HowLongStoppingMayTake"/>
   ///   at most, and returns whether it did.
   /// </summary>
   /// <remarks>
   ///   Only its frames: closing a dialog cancels it. Closing the 'Confirm Exit' question cancelled the exit, every time it
   ///   was asked again.
   /// </remarks>
   bool ExitsAsAsked(Process running)
   {
      var asking = Stopwatch.StartNew();
      while(!running.HasExited && asking.Elapsed < HowLongStoppingMayTake)
      {
         Desktop.Run(() =>
         {
            foreach(var frame in FramesOf(running).Where(it => !it.IsOwnedByAnotherWindow)) frame.AskToClose();
         });
         running.WaitForExit(TimeSpan.FromSeconds(5));
      }

      return running.HasExited;
   }

   /// <summary>
   ///   Follows the sandbox Rider through a restart it makes itself, as Claude Sessions' <c>POST /restart</c> has it do,
   ///   from the process <paramref name="before"/> it ran as, which has just been asked to restart: waits until that one
   ///   has exited, and the Rider it restarted as has announced Claude Sessions' local API, as it does once a project has
   ///   opened, takes that one as the sandbox's, and returns once the MCP server answers with <paramref name="solution"/>
   ///   loaded and indexed, as <see cref="Start"/> does.
   /// </summary>
   public void FollowItsRestart(int before, string solution)
   {
      // The Rider it restarts as starts once this one has exited, which takes seconds.
      var askedAbout = DateTime.Now.AddSeconds(-1);
      WaitUntil(() => Process.GetProcesses().All(it => it.Id != before), HowLongStoppingMayTake, $"the sandbox Rider, process {before}, to exit as it restarts");
      Process? restarted = null;
      WaitUntil(() => (restarted = TheRiderThatAnnouncedClaudeSessionsLocalApi(startedAfter: askedAbout)) is not null, HowLongStartingMayTake, "the restarted sandbox Rider to announce Claude Sessions' local API");
      var announced = restarted!;
      Record(announced, RecordedCloytUiFolder);
      WaitUntil(() => ShowsAWindow(announced), HowLongStartingMayTake, "the restarted sandbox Rider to show a window");
      WaitUntil(() => TheMcpServerHasIndexed(solution), HowLongStartingMayTake, $"the MCP server on port {McpPort} to answer with {solution} loaded and indexed");
      PlaceWindows();
   }

   /// <summary>
   ///   The Rider started after <paramref name="startedAfter"/> whose Claude Sessions announced its local API in the
   ///   sandbox, or null while none has: an announcement a killed Rider left names a process that has exited, or, as
   ///   Windows reuses process ids, another one.
   /// </summary>
   Process? TheRiderThatAnnouncedClaudeSessionsLocalApi(DateTime startedAfter) =>
      !Directory.Exists(LocalApiAnnouncementsFolder)
         ? null
         : Directory.GetFiles(LocalApiAnnouncementsFolder, "*.json")
                    .Select(TheRunningRiderThatWrote)
                    .FirstOrDefault(it => it is not null && it.StartTime > startedAfter);

   /// <summary>
   ///   The running Rider that wrote <paramref name="announcement"/>, which names it by its process id, or null: when
   ///   that process has exited, or is another, which started after the announcement was written, as Windows reuses
   ///   process ids. Such another could be one of Magnus's Riders, which the tools must never take for the sandbox's.
   /// </summary>
   static Process? TheRunningRiderThatWrote(string announcement) =>
      int.TryParse(Path.GetFileNameWithoutExtension(announcement), out var id)
   && Process.GetProcesses().FirstOrDefault(it => it.Id == id) is { HasExited: false } process
   && process.ProcessName.StartsWith("rider", StringComparison.OrdinalIgnoreCase)
   && process.StartTime <= File.GetLastWriteTime(announcement)
         ? process
         : null;

   /// <summary>Ends the sandbox Rider as a crash would, without saving its open windows.</summary>
   public void Kill()
   {
      var running = RunningProcess();
      if(running is null) return;
      running.Kill(entireProcessTree: true);
      running.WaitForExit();
      EndTheLaunchersOfOtherSolutions();
      File.Delete(ProcessFile);
      // Withdrawn as Claude Sessions would have withdrawn it: Windows reuses the process id it names.
      File.Delete(Path.Combine(LocalApiAnnouncementsFolder, $"{running.Id}.json"));
   }

   /// <summary>
   ///   Whether the sandbox runs, where its windows are on its <see cref="Desktop"/>, and what the MCP server's health
   ///   endpoint answers.
   /// </summary>
   public IReadOnlyList<string> Status()
   {
      if(RunningProcess() is not {} running) return ["The sandbox Rider isn't running."];

      return
      [
         $"The sandbox Rider runs as process {running.Id}, on the desktop nobody sees {Desktop.Name}.",
         .. Desktop.Run(() => FramesOf(running).Select(it => "  sandbox window: " + it.Description).ToList()),
         "  MCP health: " + (TheMcpServersHealth() ?? "nothing listens on port " + McpPort)
      ];
   }

   /// <summary>Places the sandbox’s windows where <see cref="SandboxWindowPlacement"/> says, on its <see cref="Desktop"/>.</summary>
   public void PlaceWindows()
   {
      var running = RunningProcess() ?? throw new InvalidOperationException("The sandbox Rider isn't running.");
      Desktop.Run(() => SandboxWindowPlacement.Apply(FramesOf(running)));
   }

   /// <summary>
   ///   Where the copy of the fixture solution records <see cref="TheFixtureSolutionsFingerprint"/> as it was copied.
   /// </summary>
   string FixtureCopiedFromFile => Path.Combine(_root, "fixture-solution-copied-from.txt");

   /// <summary>
   ///   The copy replaces the last one, so no run sees what an earlier one changed. That includes a git repository a
   ///   specification made of it and didn't remove, as when it failed: git makes its objects read-only, which Windows
   ///   won't delete as they are.
   /// </summary>
   void CopyTheFixtureSolution()
   {
      CopyTheFixtureSolutionTo(Path.GetDirectoryName(FixtureSolution)!);
      File.WriteAllText(FixtureCopiedFromFile, TheFixtureSolutionsFingerprint());
   }

   /// <summary>
   ///   Makes a fresh copy of the fixture solution in a folder of its own, <paramref name="name"/>, beside the one the
   ///   sandbox opens, for a story that has more than one solution open, and returns its solution file. Stop the sandbox
   ///   before deleting it with <see cref="DeleteTheCopyOfTheFixtureSolution"/>.
   /// </summary>
   public string AnotherCopyOfTheFixtureSolution(string name)
   {
      var copy = Path.Combine(SolutionsFolder, name);
      CopyTheFixtureSolutionTo(copy);
      return Path.Combine(copy, RepositoryRoot.FixtureSolutionName + ".slnx");
   }

   /// <summary>Deletes the copy of the fixture solution <see cref="AnotherCopyOfTheFixtureSolution"/> made as <paramref name="name"/>.</summary>
   public void DeleteTheCopyOfTheFixtureSolution(string name) => DeleteWithItsReadOnlyFiles(Path.Combine(SolutionsFolder, name));

   /// <summary>
   ///   Opens <paramref name="solution"/> in the running sandbox, in a window of its own. The launcher hands it to the
   ///   running Rider, and should exit then; one for a third solution stayed, and held the solutions folder
   ///   (2026-11-19): end it with <see cref="EndTheLaunchersOfOtherSolutions"/> once the solution's window shows, and
   ///   <see cref="Kill"/> ends those still running.
   /// </summary>
   public void OpenAlso(string solution) => _launchersOfOtherSolutions.Add(Launch(solution));

   /// <summary>Ends the launchers <see cref="OpenAlso"/> started that still run, as they have handed their solutions on.</summary>
   public void EndTheLaunchersOfOtherSolutions()
   {
      foreach(var launcher in _launchersOfOtherSolutions.Where(it => !it.HasExited)) launcher.Kill(entireProcessTree: true);
      _launchersOfOtherSolutions.Clear();
   }

   /// <summary>The launchers <see cref="OpenAlso"/> started, which may still run.</summary>
   readonly List<Process> _launchersOfOtherSolutions = [];

   /// <summary>
   ///   Copies the fixture solution to <paramref name="copy"/>, replacing what is there, with its source generator's DLL
   ///   in the copy's <c>SourceGenerators</c> folder, which its Geometry project names as an analyzer.
   /// </summary>
   static void CopyTheFixtureSolutionTo(string copy)
   {
      if(Directory.Exists(copy)) DeleteWithItsReadOnlyFiles(copy);
      CopyFolder(RepositoryRoot.FixtureSolutionFolder, copy);
      var generators = Directory.CreateDirectory(Path.Combine(copy, "SourceGenerators")).FullName;
      File.Copy(TheFixtureSourceGenerator, Path.Combine(generators, Path.GetFileName(TheFixtureSourceGenerator)));
   }

   /// <summary>The fixture solution's source generator, built with these tools, which reference it for this.</summary>
   static string TheFixtureSourceGenerator => Path.Combine(AppContext.BaseDirectory, "RiderTerminalSymbolLinker.FixtureSourceGenerator.dll");

   static void DeleteWithItsReadOnlyFiles(string folder)
   {
      foreach(var file in new DirectoryInfo(folder).EnumerateFiles("*", new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = 0 }))
         file.Attributes &= ~FileAttributes.ReadOnly;
      Directory.Delete(folder, recursive: true);
   }

   static void CopyFolder(string source, string destination)
   {
      Directory.CreateDirectory(destination);
      foreach(var file in Directory.GetFiles(source)) File.Copy(file, Path.Combine(destination, Path.GetFileName(file)));
      foreach(var folder in Directory.GetDirectories(source).Where(it => Path.GetFileName(it) is not ("bin" or "obj")))
         CopyFolder(folder, Path.Combine(destination, Path.GetFileName(folder)));
   }

   /// <summary>
   ///   Each file of the fixture solution in the repository, with its size and time, apart from what builds put in
   ///   <c>bin</c> and <c>obj</c>, and its source generator's DLL: it changes when the fixture does.
   /// </summary>
   static string TheFixtureSolutionsFingerprint() =>
      string.Join(Environment.NewLine,
                  Directory.GetFiles(RepositoryRoot.FixtureSolutionFolder, "*", SearchOption.AllDirectories)
                           .Where(it => !Path.GetRelativePath(RepositoryRoot.FixtureSolutionFolder, it).Split(Path.DirectorySeparatorChar).Any(segment => segment is "bin" or "obj"))
                           .Order(StringComparer.OrdinalIgnoreCase)
                           .Append(TheFixtureSourceGenerator)
                           .Select(it => $"{Path.GetRelativePath(RepositoryRoot.FixtureSolutionFolder, it)} {new FileInfo(it).Length} {File.GetLastWriteTimeUtc(it).Ticks}"));

   /// <remarks>
   ///   On the sandbox's <see cref="Desktop"/>, and with none of this process's handles. Started with them, as .NET's
   ///   start gives them, Rider inherited the console handles: Rider's output came out in the tool's, and a pipe the
   ///   tool's output went into stayed open as long as Rider ran. The environment variables are set on this process,
   ///   whose environment the started one inherits: see <see cref="TakeTheSandboxsEnvironment"/>.
   /// </remarks>
   Process Launch(string solution)
   {
      TakeTheSandboxsEnvironment();
      return Desktop.Start(_rider.Launcher, [solution]);
   }

   /// <summary>Sets the paths inherited by the sandbox Rider and any additional solution launchers.</summary>
   void TakeTheSandboxsEnvironment()
   {
      Environment.SetEnvironmentVariable("CLAUDE_SESSIONS_LOCAL_API_FOLDER", LocalApiAnnouncementsFolder);
      Environment.SetEnvironmentVariable(StandInForCloytUi.VariableNamingItsFolder, CloytUiCommand.Folder);
      // The sandbox is in the user's home folder, which is a git repository: without a ceiling, git takes the solutions in
      // the sandbox for part of it.
      Environment.SetEnvironmentVariable("GIT_CEILING_DIRECTORIES", _root);
      Environment.SetEnvironmentVariable("RIDER_PROPERTIES", Path.Combine(_root, "idea.properties"));
      Environment.SetEnvironmentVariable("RIDER_VM_OPTIONS", JvmOptionsFile);
      Environment.SetEnvironmentVariable("DOTNET_ANALYSIS_AND_REFACTORING_MCP_PORT", McpPort.ToString());
      Environment.SetEnvironmentVariable("DOTNET_ANALYSIS_AND_REFACTORING_MCP_TOOLS", _mcpTools.Folder);
   }

   void WriteTheFoldersFile()
   {
      static string Forward(string path) => path.Replace('\\', '/');
      Directory.CreateDirectory(_root);
      File.WriteAllLines(Path.Combine(_root, "idea.properties"),
                         [
                            $"idea.config.path={Forward(_root)}/config",
                            $"idea.system.path={Forward(SystemFolder)}",
                            $"idea.plugins.path={Forward(PluginsFolder)}",
                            $"idea.log.path={Forward(_root)}/log",
                            "idea.auto.reload.plugins=true",
                            $"dev.magnus.csl.observation.port={SymbolLinkerObservationPort}",
                            $"dev.magnus.claudesessions.observation.port={ClaudeSessionsObservationPort}",
                            $"dev.magnus.claudesessions.localApi.announcements={Forward(LocalApiAnnouncementsFolder)}"
                         ]);
   }

   /// <summary>
   ///   The sandbox's own JVM options file, which <c>RIDER_VM_OPTIONS</c> names there. Rider's launcher reads it after
   ///   the installation's <c>bin\rider64.exe.vmoptions</c>, so it holds only what overrides that file.
   /// </summary>
   /// <remarks>
   ///   Without it, the launcher reads the everyday Riders' file, <c>%APPDATA%\JetBrains\Rider2026.3\rider64.exe.vmoptions</c>,
   ///   wherever <c>idea.config.path</c> points. The sandbox then ran with Magnus's 16 GB heap, and Toolbox's options.
   /// </remarks>
   string JvmOptionsFile => Path.Combine(_root, "rider64.exe.vmoptions");

   /// <summary>
   ///   Writes the <see cref="JvmOptionsFile"/>, with the installation's default heap of 2 GB, which the fixture solution
   ///   doesn't need more than.
   /// </summary>
   void WriteTheJvmOptionsFile() => File.WriteAllLines(JvmOptionsFile, ["-Xmx2048m"]);

   /// <summary>
   ///   The sandbox's frontend process, which owns its windows, unless it has exited: the one the tools recorded as they
   ///   started it or followed its restart, or else the Rider that announced Claude Sessions' local API in the sandbox,
   ///   which is then recorded.
   /// </summary>
   /// <remarks>
   ///   A restart the tools didn't follow, such as a <c>POST /restart</c> asked by hand, leaves the recorded process
   ///   gone and the sandbox running as another: <c>sandbox stop</c> then said it had stopped the sandbox, and left it
   ///   holding its 4.6 GB (2026-11-24).
   /// </remarks>
   Process? RunningProcess()
   {
      if(TheRecordedProcess() is {} recorded) return recorded;
      if(TheRiderThatAnnouncedClaudeSessionsLocalApi(startedAfter: DateTime.MinValue) is not {} announced) return null;
      Record(announced, RecordedCloytUiFolder);
      return announced;
   }

   /// <summary>The process <see cref="ProcessFile"/> names, unless it has exited.</summary>
   Process? TheRecordedProcess()
   {
      if(!File.Exists(ProcessFile)) return null;
      var recorded = File.ReadAllText(ProcessFile).Split(';');
      var process = Process.GetProcesses().FirstOrDefault(it => it.Id == int.Parse(recorded[0]));
      return process is not null && process.StartTime.Ticks == long.Parse(recorded[1]) ? process : null;
   }

   /// <summary>Records <paramref name="process"/> in <see cref="ProcessFile"/> as the sandbox's, by its id and its start, as Windows reuses ids.</summary>
   void Record(Process process, string? cloytUiFolder) => File.WriteAllText(ProcessFile, $"{process.Id};{process.StartTime.Ticks};{cloytUiFolder}");

   /// <summary>
   ///   A restart inherits <see cref="StandInForCloytUi.VariableNamingItsFolder"/>. Older sandbox launchers recorded only the
   ///   process id and start time.
   /// </summary>
   string? RecordedCloytUiFolder => File.Exists(ProcessFile) ? File.ReadAllText(ProcessFile).Split(';', 3).ElementAtOrDefault(2) : null;

   /// <summary>Whether <paramref name="process"/> shows a window on the sandbox's <see cref="Desktop"/>, apart from its splash screen.</summary>
   static bool ShowsAWindow(Process process) => Desktop.Run(() => FramesOf(process).Count > 0);

   /// <summary>
   ///   The sandbox's windows apart from its splash screen. Called on a thread on its <see cref="Desktop"/>, the only one
   ///   that lists them.
   /// </summary>
   static IReadOnlyList<TopLevelWindow> FramesOf(Process process) =>
      [.. TopLevelWindow.AllVisible().Where(it => it.ProcessId == process.Id && it.Title.Length > 0 && it.Title != "splash")];

   static bool TheMcpServerHasIndexed(string solution)
   {
      if(TheMcpServersHealth() is not {} health) return false;
      using var document = JsonDocument.Parse(health);
      return document.RootElement.GetProperty("solutions").EnumerateArray()
                     .Any(it => string.Equals(it.GetProperty("path").GetString(), solution, StringComparison.OrdinalIgnoreCase)
                             && it.TryGetProperty("indexing", out var indexing) && !indexing.GetBoolean());
   }

   /// <summary>What the MCP server's <c>/health</c> endpoint answers, or null while nothing listens on the port.</summary>
   /// <remarks>The server listens only while a solution is open.</remarks>
   static string? TheMcpServersHealth()
   {
      try
      {
         using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(5));
         return McpServerClient.GetStringAsync($"http://127.0.0.1:{McpPort}/health", deadline.Token).GetAwaiter().GetResult();
      }
      catch(HttpRequestException exception) when(exception.HttpRequestError == HttpRequestError.ConnectionError)
      {
         return null;
      }
   }

   bool TheMcpServerDeclares(string symbol, string? generatedFile, CancellationToken cancellation)
   {
      var request = new JsonObject
      {
         ["jsonrpc"] = "2.0",
         ["id"] = 1,
         ["method"] = "tools/call",
         ["params"] = new JsonObject
         {
            ["name"] = "go_to_definition",
            ["arguments"] = new JsonObject { ["solutionName"] = FixtureSolution, ["symbolName"] = symbol, ["format"] = "json" }
         }
      };
      using var content = new StringContent(request.ToJsonString(), Encoding.UTF8, "application/json");
      using var response = McpServerClient.PostAsync($"http://127.0.0.1:{McpPort}/", content, cancellation).GetAwaiter().GetResult();
      response.EnsureSuccessStatusCode();
      var envelope = JsonNode.Parse(response.Content.ReadAsStringAsync(cancellation).GetAwaiter().GetResult())!;
      var result = envelope["result"] ?? throw new InvalidOperationException($"Royder refused go_to_definition: {envelope}");
      var text = result["content"]![0]!["text"]!.GetValue<string>();
      if((bool?)result["isError"] == true) throw new InvalidOperationException($"Royder refused go_to_definition: {text}");
      var answer = JsonNode.Parse(text)!;
      if((string?)answer["error"] is {} error)
      {
         if(error.StartsWith("The solution is still loading or being indexed", StringComparison.Ordinal)) return false;
         throw new InvalidOperationException($"Royder could not look up {symbol}: {error}");
      }
      return answer["declarations"]!.AsArray().Any(it => generatedFile is null || (string?)it!["hintName"] == generatedFile);
   }

   static void WaitUntil(Func<bool> condition, TimeSpan timeout, string whatItWaitsFor)
   {
      var stopwatch = Stopwatch.StartNew();
      while(!condition())
      {
         if(stopwatch.Elapsed > timeout) throw new TimeoutException($"Gave up after {timeout} waiting for {whatItWaitsFor}.");
         Thread.Sleep(500);
      }
   }
}
