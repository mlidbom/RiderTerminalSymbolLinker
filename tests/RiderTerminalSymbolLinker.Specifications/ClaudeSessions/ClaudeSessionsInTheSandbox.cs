using System.Diagnostics;
using System.Net.Http.Headers;
using System.Text.Json.Nodes;
using RiderTerminalSymbolLinker.DevelopmentTools.Riders;

namespace RiderTerminalSymbolLinker.Specifications.ClaudeSessions;

/// <summary>
///   Claude Sessions in the sandbox Rider, as the specifications see and drive it: the local API through which other
///   tools open files, see the IDE's windows and restart it. Each story starts with the fixture solution open.
/// </summary>
public sealed class ClaudeSessionsInTheSandbox
{
   static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(10) };

   readonly SandboxRider _sandbox = new(RiderInstallation.OfThisUser());

   /// <summary>The fixture solution's folder in the sandbox: its project's folder, as the IDE and Cloyt name it.</summary>
   public string ProjectFolder => Path.GetDirectoryName(_sandbox.FixtureSolution)!;

   /// <summary>The process the sandbox Rider runs as.</summary>
   public int SandboxProcessId => _sandbox.ProcessId;

   JsonNode FixtureProject => _sandbox.ClaudeSessionsObservation.State()["projects"]!.AsArray()
                                      .Single(it => Path.GetFullPath(it!["basePath"]!.GetValue<string>()) == ProjectFolder)!;

   /// <summary>Saves a desktop for the fixture solution in the format earlier builds consumed when its window opened.</summary>
   public string SaveAPreviousDesktop(Guid desktop)
   {
      var folder = Directory.CreateDirectory(Path.Combine(_sandbox.SystemFolder, "claude-sessions", "desktops"));
      var locationHash = FixtureProject["locationHash"]!.GetValue<string>();
      var file = Path.Combine(folder.FullName, $"{locationHash}.json");
      File.WriteAllText(file, new JsonObject { ["desktop"] = desktop.ToString() }.ToJsonString());
      return file;
   }

   /// <summary>
   ///   The file the fixture solution's selected editor shows, by its path within the solution's folder, such as
   ///   <c>Geometry/Shapes/Circle.cs</c>, and the line and column of its caret, from 1: null when it has no editor open.
   /// </summary>
   public (string File, int CaretLine, int CaretColumn)? SelectedEditor
   {
      get
      {
         return FixtureProject["selectedEditor"] is {} editor
                   ? (Path.GetRelativePath(ProjectFolder, editor["file"]!.GetValue<string>()).Replace('\\', '/'), editor["caretLine"]!.GetValue<int>(), editor["caretColumn"]!.GetValue<int>())
                   : null;
      }
   }

   /// <summary>Performs Tools &gt; Show the Project in Cloyt, as the user would in the open project.</summary>
   public void AskToShowTheProjectInCloyt() =>
      _sandbox.ClaudeSessionsObservation.Perform(ClaudeSessionsObservationChannel.ShowTheProjectInCloyt);

   /// <summary>Captures subsequent invocations, including a project reopening while Rider restarts.</summary>
   public RecordedCloytUiCommands RecordCloytUiCommands() => new(_sandbox.CloytUiCommand.RecordedArgumentsFolder);

   /// <summary>
   ///   The file in which the sandbox Rider's Claude Sessions announces its local API to other tools on the machine:
   ///   <c>&lt;its process id&gt;.json</c> in the sandbox's folder of announcements, or null while there is none.
   /// </summary>
   JsonNode? LocalApiAnnouncement
   {
      get
      {
         var file = Path.Combine(_sandbox.LocalApiAnnouncementsFolder, $"{_sandbox.ProcessId}.json");
         return File.Exists(file) ? JsonNode.Parse(File.ReadAllText(file)) : null;
      }
   }

   /// <summary>
   ///   Asks Claude Sessions' local API <paramref name="method"/> <paramref name="path"/>, with <paramref name="body"/> as
   ///   JSON if any, and the announcement's token when <paramref name="withTheToken"/>, naming <paramref name="host"/> as
   ///   its <c>Host</c>, or else the API's own address, and returns the answer: its status code and its body.
   /// </summary>
   public (int Status, JsonNode? Body) AskTheLocalApi(string method, string path, object? body = null, bool withTheToken = false, string? host = null)
   {
      var announcement = LocalApiAnnouncement!;
      var port = announcement["port"]!.GetValue<int>();
      using var request = new HttpRequestMessage(new HttpMethod(method), $"http://127.0.0.1:{port}{path}");
      if(body is not null) request.Content = JsonContent.Create(body);
      if(withTheToken) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", announcement["token"]!.GetValue<string>());
      if(host is not null) request.Headers.Host = host;
      using var answer = Http.Send(request);
      var text = answer.Content.ReadAsStringAsync().Result;
      return ((int)answer.StatusCode, text.Length > 0 ? JsonNode.Parse(text) : null);
   }

   /// <summary>
   ///   Follows the sandbox Rider through a restart it makes itself, as <c>POST /restart</c> has it do, from the process
   ///   <paramref name="before"/> it ran as, and returns once it runs again with the fixture solution open.
   /// </summary>
   public void FollowTheIdesRestart(int before)
   {
      _sandbox.FollowItsRestart(before, _sandbox.FixtureSolution);
   }

   /// <summary>
   ///   Waits until the sandbox Rider runs no background tasks that it would ask to confirm a restart for, as it does
   ///   while it opens a solution: asked then, its 'Confirm Exit' question stays until it is answered, which nobody can on
   ///   its desktop.
   /// </summary>
   public void WaitUntilItWouldRestartWithoutAsking() => _sandbox.WaitUntilItWouldExitWithoutAsking();

   /// <summary>
   ///   Has the sandbox Rider restart itself through Claude Sessions' local API, as the tool for restarting Rider does, and
   ///   returns once it runs again with the fixture solution open: its other solutions may still be opening.
   /// </summary>
   public void RestartTheIdeThroughItsLocalApi()
   {
      var before = SandboxProcessId;
      WaitUntilItWouldRestartWithoutAsking();
      var asked = AskTheLocalApi("POST", "/restart", new { why = "A specification restarts it", askedBy = "the specifications" }, withTheToken: true);
      if(asked.Status != 202) throw new InvalidOperationException($"The IDE refused to restart: {asked.Status} {asked.Body}");
      FollowTheIdesRestart(before);
   }

   /// <summary>The folders of the projects whose windows the sandbox Rider shows, as Claude Sessions' <c>GET /windows</c> tells of them, in order.</summary>
   public IReadOnlyList<string> ProjectWindows =>
      [.. AskTheLocalApi("GET", "/windows").Body!["windows"]!.AsArray().Select(it => Path.GetFullPath(it!["project"]!.GetValue<string>())).Order(StringComparer.OrdinalIgnoreCase)];

   /// <summary>
   ///   Opens a fresh copy of the fixture solution, in a folder of its own named <paramref name="name"/>, in a window of
   ///   its own, and returns its folder. <see cref="CloseTheCopiesOfTheFixtureSolution"/> closes it, for the next story.
   /// </summary>
   public string OpenAnotherCopyOfTheFixtureSolution(string name)
   {
      var solution = _sandbox.AnotherCopyOfTheFixtureSolution(name);
      _sandbox.OpenAlso(solution);
      return Path.GetDirectoryName(solution)!;
   }

   /// <summary>
   ///   Ends the launchers that handed the copies of the fixture solution to the sandbox Rider, once their windows show:
   ///   one that stayed was there as Rider restarted, and held the solutions folder.
   /// </summary>
   public void EndTheLaunchersOfTheCopies() => _sandbox.EndTheLaunchersOfOtherSolutions();

   /// <summary>
   ///   Closes the copies of the fixture solution <see cref="OpenAnotherCopyOfTheFixtureSolution"/> opened as
   ///   <paramref name="names"/>: ends the sandbox Rider, deletes the copies, so that Rider doesn't open them again, and starts it again with the fixture solution alone.
   ///   Killed, not stopped: closed one window after the other, Rider showed its Rider Home window in place of the last,
   ///   and didn't exit (2026-11-19).
   /// </summary>
   public void CloseTheCopiesOfTheFixtureSolution(params string[] names)
   {
      _sandbox.Kill();
      foreach(var name in names) _sandbox.DeleteTheCopyOfTheFixtureSolution(name);
      _sandbox.Start(_sandbox.FixtureSolution);
   }

   /// <summary>Waits until <paramref name="condition"/> holds, for as long as <paramref name="itMayTake"/>.</summary>
   public static void WaitUntil(Func<bool> condition, string whatItWaitsFor, TimeSpan itMayTake)
   {
      var stopwatch = Stopwatch.StartNew();
      while(!condition())
      {
         if(stopwatch.Elapsed > itMayTake) throw new TimeoutException($"Gave up after {itMayTake} waiting for {whatItWaitsFor}.");
         Thread.Sleep(250);
      }
   }
}
