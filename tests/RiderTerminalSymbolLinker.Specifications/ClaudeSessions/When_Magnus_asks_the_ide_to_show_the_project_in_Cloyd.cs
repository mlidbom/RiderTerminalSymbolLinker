using Compze.xUnitBDD;

namespace RiderTerminalSymbolLinker.Specifications.ClaudeSessions;

public class When_Magnus_asks_the_ide_to_show_the_project_in_Cloyd
{
   [XF] public void the_plugin_runs_cloyd_with_the_project_folder_and_the_reason()
   {
      var ide = new ClaudeSessionsInTheSandbox();
      var commands = ide.RecordCloydCommands();
      ide.AskToShowTheProjectInCloyd();
      commands.MustInclude("--project", ide.ProjectFolder, "--because", "magnusAsked");
   }
}
