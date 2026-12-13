using System.Text.Json.Nodes;
using Compze.Must;
using Compze.xUnitBDD;
using Xunit;

namespace RiderTerminalSymbolLinker.Specifications.ClaudeSessions;

public class When_the_fixture_solution_opens_in_the_ide(When_the_fixture_solution_opens_in_the_ide.Story story) : IClassFixture<When_the_fixture_solution_opens_in_the_ide.Story>
{
   public sealed class Story
   {
      public readonly string Project;
      public readonly JsonNode Window;
      public readonly int StatusForAnotherHost;
      public readonly Guid PreviousDesktop = Guid.NewGuid();
      public readonly string? DesktopLeftOnRecord;

      public Story()
      {
         var ide = new ClaudeSessionsInTheSandbox();
         Project = ide.ProjectFolder;
         var record = ide.SaveAPreviousDesktop(PreviousDesktop);
         try
         {
            ide.ReopenTheFixtureSolution();
            Window = ide.AskTheLocalApi("GET", "/windows").Body!["windows"]!.AsArray().Single()!;
            StatusForAnotherHost = ide.AskTheLocalApi("GET", "/windows", host: "claude-sessions.example").Status;
            if(File.Exists(record)) DesktopLeftOnRecord = JsonNode.Parse(File.ReadAllText(record))!["desktop"]!.GetValue<string>();
         }
         finally { File.Delete(record); }
      }
   }

   [XF] public void the_window_lists_the_project_folder() => Path.GetFullPath(story.Window["project"]!.GetValue<string>()).Must().Be(story.Project);
   [XF] public void the_window_has_a_native_handle() => story.Window["window"]!.GetValue<long>().Must().Satisfy(it => it != 0);
   [XF(Skip = "The sandbox desktop has no Windows virtual desktops.")] public void the_window_lists_its_virtual_desktop() =>
      story.Window["desktop"]!.GetValue<string>().Must().Satisfy(it => Guid.TryParse(it, out _));

   [XF] public void a_request_naming_another_host_is_refused() => story.StatusForAnotherHost.Must().Be(403);
   [XF] public void reopening_the_project_leaves_its_previous_desktop_record_untouched() => story.DesktopLeftOnRecord.Must().Be(story.PreviousDesktop.ToString());
}
