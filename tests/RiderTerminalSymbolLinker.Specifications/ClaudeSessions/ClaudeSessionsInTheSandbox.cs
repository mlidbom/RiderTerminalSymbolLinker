using System.Net.Http.Headers;
using System.Text.Json.Nodes;
using RiderTerminalSymbolLinker.DevelopmentTools.Riders;

namespace RiderTerminalSymbolLinker.Specifications.ClaudeSessions;

/// <summary>
///   Claude Sessions in the sandbox Rider, reached through its local API and development observation channel.
/// </summary>
public sealed class ClaudeSessionsInTheSandbox
{
   static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(10) };

   readonly SandboxRider _sandbox = new(RiderInstallation.OfThisUser());

   /// <summary>The fixture solution's folder in the sandbox: its project's folder, as the IDE and Cloyt name it.</summary>
   public string ProjectFolder => Path.GetDirectoryName(_sandbox.FixtureSolution)!;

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

   /// <summary>Closes the sandbox and opens the fixture solution again through the ordinary Rider launcher.</summary>
   public void ReopenTheFixtureSolution()
   {
      _sandbox.Stop();
      _sandbox.Start(_sandbox.FixtureSolution);
   }
}
