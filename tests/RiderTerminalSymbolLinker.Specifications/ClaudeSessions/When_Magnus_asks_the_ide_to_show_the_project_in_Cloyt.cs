using Compze.xUnitBDD;

namespace RiderTerminalSymbolLinker.Specifications.ClaudeSessions;

public class When_Magnus_asks_the_ide_to_show_the_project_in_Cloyt
{
   [XF] public void the_plugin_runs_cloyt_ui_with_the_project_folder_and_the_reason()
   {
      var ide = new ClaudeSessionsInTheSandbox();
      var commands = ide.RecordCloytUiCommands();
      ide.AskToShowTheProjectInCloyt();
      commands.MustInclude("--project", ide.ProjectFolder, "--because", "magnusAsked");
   }
}
