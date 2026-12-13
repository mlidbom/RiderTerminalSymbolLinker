using System.Text.Json.Nodes;
using RiderTerminalSymbolLinker.DevelopmentTools.Riders;

namespace RiderTerminalSymbolLinker.Specifications;

/// <summary>
///   The sandbox Rider running this working tree's build of the plugin, with the fixture solution
///   (<c>tests/RiderTerminalSymbolLinker.FixtureSolution</c>) open and the plugin's indexes of it ready. Every
///   specification asks the plugin there, through its development observation channel.
/// </summary>
/// <remarks>
///   Set up once for the whole run. The working tree's build is put in the sandbox first: a running sandbox reloads it,
///   in seconds; otherwise the sandbox starts with it, with a fresh copy of the fixture solution, in about half a
///   minute.<br/>
///   A sandbox the run started is stopped when the run ends: it holds about 4.6 GB, which Magnus's machine needs
///   (Magnus, 2026-11-17: "keep it off when you are not working with it"). One that was running before the run, because
///   <c>sandbox start</c> started it for a stretch of work, is left running, and each run then takes seconds.<br/>
///   The run holds the machine's <see cref="SandboxTurn"/> from before it installs the build until its sandbox has
///   stopped, so it waits while another suite of sandbox Riders runs, such as the .NET Analysis&amp;Refactoring MCP's.
/// </remarks>
public sealed class TheSandboxWithTheFixtureSolution : IDisposable
{
   static readonly TimeSpan HowLongIndexingMayTake = TimeSpan.FromMinutes(2);

   readonly SandboxRider _sandbox = new(RiderInstallation.OfThisUser());
   readonly SandboxTurn _turn;
   readonly bool _theRunStartedTheSandbox;

   public TheSandboxWithTheFixtureSolution()
   {
      _turn = _sandbox.TakeTheTurn("the specifications");
      _theRunStartedTheSandbox = !_sandbox.IsRunning;
      try
      {
         _sandbox.Install(TheMcpBuildToRun());
         if(!_sandbox.IsRunning) _sandbox.Start();
         WaitUntilTheSolutionIsReady();
      }
      catch(Exception failure) // xUnit doesn't dispose a fixture whose constructor failed, so the sandbox is stopped here, and the failure reported.
      {
         StopTheSandboxAfter(failure);
         throw;
      }
   }

   /// <summary>
   ///   The MCP build the run checks the plugin against: the one Magnus's Riders run, unless the environment variable
   ///   <c>SANDBOX_MCP_BUILD</c> names another <see cref="McpBuild"/>, such as <c>Marketplace</c> before a release.
   /// </summary>
   static McpBuild TheMcpBuildToRun() =>
      Environment.GetEnvironmentVariable("SANDBOX_MCP_BUILD") is {} build ? Enum.Parse<McpBuild>(build, ignoreCase: true) : McpBuild.Everyday;

   /// <summary>
   ///   Stops the sandbox after <paramref name="failure"/> to start it. If stopping also fails, the exception
   ///   includes both failures so each specification reports the startup error.
   /// </summary>
   void StopTheSandboxAfter(Exception failure)
   {
      try
      {
         Dispose();
      }
      catch(Exception stopping)
      {
         throw new AggregateException("The sandbox failed to start, and then to stop.", failure, stopping);
      }
   }

   public void Dispose()
   {
      try
      {
         if(_theRunStartedTheSandbox) _sandbox.Stop();
      }
      finally
      {
         _turn.Dispose();
      }
   }

   /// <summary>
   ///   Clicks the link whose text is <paramref name="link"/> in <paramref name="line"/> of terminal output, with no editor
   ///   open, so that the click opens its file afresh, as for a file the user hasn't opened. It waits first until the solution
   ///   is ready, as the run's start does. For a symbol in <paramref name="generatedFile"/>, it waits for Royder to
   ///   locate the declaration and for the terminal to offer that link.
   /// </summary>
   public ClickOutcome Click(string line, string link, string? generatedFile = null)
   {
      WaitUntilTheSolutionIsReady();
      if(generatedFile is not null) WaitForGeneratedSymbolLink(line, link, generatedFile);
      _sandbox.SymbolLinkerObservation.CloseEveryEditor();
      var answer = _sandbox.SymbolLinkerObservation.Click(line, link);
      if(generatedFile is not null && answer["editor"] is null)
         throw new InvalidOperationException($"Clicking {link} in {generatedFile} yielded no editor: {answer}");
      return ClickOutcome.From(answer, FixtureFolder);
   }

   void WaitForGeneratedSymbolLink(string line, string link, string generatedFile)
   {
      _sandbox.WaitUntilItsMcpDeclares(link, generatedFile);
      var terminal = _sandbox.SymbolLinkerObservation;
      if(OffersTheLink(terminal.Links(line))) return;
      terminal.RefreshSymbols();
      WaitForObservation(() => terminal.Links(line), OffersTheLink, $"a terminal link to {link} in {generatedFile}");

      bool OffersTheLink(JsonNode answer) =>
         answer["links"]!.AsArray().Any(it => (string?)it!["text"] == link && (string?)it["kind"] == "symbol");
   }

   /// <summary>Chooses a row of the picker the last click showed, as Enter does.</summary>
   public ClickOutcome ChoosePickerRow(int row) => ClickOutcome.From(_sandbox.SymbolLinkerObservation.ChoosePickerRow(row), FixtureFolder);

   /// <summary>Closes the picker the last click showed.</summary>
   public void ClosePicker() => _sandbox.SymbolLinkerObservation.ClosePicker();

   /// <summary>The texts of the links the plugin makes in <paramref name="line"/>, each with its kind: symbol or file.</summary>
   public IReadOnlyList<(string Text, string Kind)> LinksIn(string line)
   {
      WaitUntilTheSolutionIsReady();
      return [.. _sandbox.SymbolLinkerObservation.Links(line)["links"]!.AsArray().Select(it => (it!["text"]!.GetValue<string>(), it["kind"]!.GetValue<string>()))];
   }

   /// <summary>
   ///   Edits <paramref name="file"/>, a path in the fixture solution, in the sandbox's copy of it, as a user saving an edit
   ///   does: writes <paramref name="content"/> to it unless it holds that already, and returns once the MCP finds
   ///   <paramref name="symbolTheContentDeclares"/>, so the edit has been taken in. The copy keeps the edit while the
   ///   sandbox runs.
   /// </summary>
   public void Edit(string file, string content, string symbolTheContentDeclares)
   {
      var path = Path.Combine(FixtureFolder, file);
      if(File.ReadAllText(path) != content) File.WriteAllText(path, content);
      _sandbox.WaitUntilItsMcpDeclares(symbolTheContentDeclares);
   }

   string FixtureFolder => Path.GetDirectoryName(_sandbox.FixtureSolution)!;

   /// <summary>
   ///   Waits until the symbol linker has indexed the fixture solution, and Rider knows where each file the fixture's source
   ///   generator wrote is, which it learns seconds after the solution opens. Its observation channel may not listen yet
   ///   when the sandbox has started, which waits for the MCP server only: a refused connection is waited out too.
   /// </summary>
   void WaitUntilTheSolutionIsReady()
   {
      WaitForObservation(_sandbox.SymbolLinkerObservation.State, IsReady, $"the indexes of {FixtureFolder}");

      bool IsReady(JsonNode state) =>
         state["projects"]!.AsArray().OfType<JsonNode>().Any(it =>
            (string?)it["basePath"] is {} folder && string.Equals(Path.GetFullPath(folder), FixtureFolder, StringComparison.OrdinalIgnoreCase)
            && it["symbolIndex"]!["ready"]!.GetValue<bool>() && it["fileIndex"]!["ready"]!.GetValue<bool>() && EveryGeneratedFileIsLocated(it));

      // GeometrySourceGenerator writes Ruler.g.cs and Swatch.g.cs. Rider can report just one while loading the second.
      static bool EveryGeneratedFileIsLocated(JsonNode project) =>
         project["generatedFiles"]!["listed"]!.GetValue<int>() == 2 && project["generatedFiles"]!["located"]!.GetValue<int>() == 2;
   }

   static void WaitForObservation(Func<JsonNode> observe, Func<JsonNode, bool> isReady, string expected)
   {
      var clock = System.Diagnostics.Stopwatch.StartNew();
      JsonNode? observed;
      do
      {
         try { observed = observe(); }
         catch(HttpRequestException error) when(error.HttpRequestError == HttpRequestError.ConnectionError) { observed = null; }
         if(observed is not null && isReady(observed)) return;
         Thread.Sleep(500);
      } while(clock.Elapsed < HowLongIndexingMayTake);
      throw new TimeoutException($"Waited {HowLongIndexingMayTake} for {expected}. Last observation: {observed?.ToJsonString() ?? "the channel did not listen"}");
   }
}
