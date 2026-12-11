using System.Text.Json.Nodes;
using Compze.Must;
using Compze.xUnitBDD;
using Xunit;

// ReSharper disable InconsistentNaming

namespace RiderTerminalSymbolLinker.Specifications.ClaudeSessions;

// Claude Sessions' local API, as the tool for restarting Rider uses it (C:/Dev/Cloyt/dev_docs/restarting-the-ides.md): the
// windows of the IDE's projects, and the IDE restarting itself when asked.

public class When_a_tool_asks_the_ide_to_restart(When_a_tool_asks_the_ide_to_restart.Story story) : IClassFixture<When_a_tool_asks_the_ide_to_restart.Story>
{
   /// <summary>
   ///   Why the facts of the windows' virtual desktops are skipped: Windows' virtual desktops are all on the desktop Magnus
   ///   sees, and the sandbox Rider runs on a desktop nobody sees, so that its windows stay off his (2026-12-11). They hold
   ///   only for a sandbox started on his desktop.
   /// </summary>
   const string NoVirtualDesktopsWhereTheSandboxRuns = "The sandbox Rider runs on a desktop nobody sees, which has no virtual desktops: those are on the desktop Magnus sees.";

   public sealed class Story
   {
      public readonly string ProjectFolder;
      public readonly int ProcessBefore;
      public readonly JsonNode WindowBefore;
      public readonly int FromAnotherHost;
      public readonly int WithoutTheToken;
      public readonly (int Status, JsonNode? Body) Asked;
      public readonly int ProcessAfter;
      public readonly JsonNode WindowAfter;
      public readonly IReadOnlyList<JsonNode> WindowsPutBackOnTheirDesktops;
      public readonly CommandThatRecordsWhetherTheIdeRuns Command;
      public readonly RecordedCloytUiCommands CloytUiCommands;

      public Story()
      {
         var ide = new ClaudeSessionsInTheSandbox();
         ProjectFolder = ide.ProjectFolder;
         ProcessBefore = ide.SandboxProcessId;
         WindowBefore = ide.AskTheLocalApi("GET", "/windows").Body!["windows"]!.AsArray().Single()!;
         FromAnotherHost = ide.AskTheLocalApi("GET", "/windows", host: "claude-sessions.example").Status;
         Command = new CommandThatRecordsWhetherTheIdeRuns(ProcessBefore);
         var restart = new { why = "A specification restarts it", askedBy = "the specifications", beforeItStartsAgain = Command.Argv };
         WithoutTheToken = ide.AskTheLocalApi("POST", "/restart", restart).Status;
         CloytUiCommands = ide.RecordCloytUiCommands();
         ide.WaitUntilItWouldRestartWithoutAsking();
         Asked = ide.AskTheLocalApi("POST", "/restart", restart, withTheToken: true);
         ide.FollowTheIdesRestart(ProcessBefore);
         ProcessAfter = ide.SandboxProcessId;
         WindowAfter = ide.AskTheLocalApi("GET", "/windows").Body!["windows"]!.AsArray().Single()!;
         WindowsPutBackOnTheirDesktops = ide.WindowsPutBackOnTheirDesktops;
      }
   }

   [XF] public void the_ides_windows_name_each_ones_project_by_its_folder() => Path.GetFullPath(story.WindowBefore["project"]!.GetValue<string>()).Must().Be(story.ProjectFolder);
   [XF] public void and_its_native_handle() => story.WindowBefore["window"]!.GetValue<long>().Must().Satisfy(it => it != 0);
   [XF(Skip = NoVirtualDesktopsWhereTheSandboxRuns)] public void and_the_virtual_desktop_its_on() => story.WindowBefore["desktop"]!.GetValue<string>().Must().Satisfy(it => Guid.TryParse(it, out _));
   [XF] public void a_request_that_names_another_host_is_refused() => story.FromAnotherHost.Must().Be(403);
   [XF] public void a_restart_without_the_announcements_token_is_refused() => story.WithoutTheToken.Must().Be(401);
   [XF] public void with_it_the_restart_is_on_its_way() => story.Asked.Status.Must().Be(202);
   [XF] public void the_ide_restarts_as_another_process() => story.ProcessAfter.Must().Satisfy(it => it != story.ProcessBefore);
   [XF] public void with_its_projects_window_back() => story.WindowAfter["project"]!.GetValue<string>().Must().Be(story.WindowBefore["project"]!.GetValue<string>());
   [XF(Skip = NoVirtualDesktopsWhereTheSandboxRuns)] public void on_the_virtual_desktop_it_was_on() => story.WindowAfter["desktop"]!.GetValue<string>().Must().Be(story.WindowBefore["desktop"]!.GetValue<string>());

   /// <summary>
   ///   That Claude Sessions put it there, not the tools, which place the sandbox's windows after a restart too: it recorded
   ///   no desktop from 2026-11-20 until then, as the IDE had hidden the windows by the time it asked.
   /// </summary>
   [XF(Skip = NoVirtualDesktopsWhereTheSandboxRuns)] public void as_claude_sessions_put_it_back_there() =>
      story.WindowsPutBackOnTheirDesktops.Select(it => (Path.GetFullPath(it["project"]!.GetValue<string>()), it["desktop"]!.GetValue<string>()))
           .Must().Satisfy(it => it.Contains((story.ProjectFolder, story.WindowBefore["desktop"]!.GetValue<string>())));
   [XF] public void reopening_the_project_runs_cloyt_ui_with_its_folder_and_the_reason() =>
      story.CloytUiCommands.MustInclude("--project", story.ProjectFolder, "--because", "ideOpenedTheProject");
   [XF] public void the_ides_restarter_ran_the_command_once_the_ide_had_exited() => story.Command.WhatItFound.Must().Be("gone");
   [XF] public void and_started_the_ide_again_once_the_command_had_ended() => CommandThatRecordsWhetherTheIdeRuns.StartOf(story.ProcessAfter).Must().Satisfy(it => it > story.Command.Ended);
}

/// <summary>
///   Whether Rider's own restart reopens every solution that was open, each in its window, which the tool for restarting
///   Rider relies on: Rider restarts without the command line it started with, and reopens the solutions it had open.
/// </summary>
public class When_the_ide_restarts_itself_with_three_solutions_open(When_the_ide_restarts_itself_with_three_solutions_open.Story story)
   : IClassFixture<When_the_ide_restarts_itself_with_three_solutions_open.Story>
{
   public sealed class Story
   {
      static readonly TimeSpan HowLongOpeningASolutionMayTake = TimeSpan.FromMinutes(2);

      public readonly IReadOnlyList<string> Open;
      public readonly IReadOnlyList<string> Before;
      public readonly IReadOnlyList<string> After;

      public Story()
      {
         var ide = new ClaudeSessionsInTheSandbox();
         string[] copies = ["Second", "Third"];
         Open = [.. new[] { ide.ProjectFolder }.Concat(copies.Select(ide.OpenAnotherCopyOfTheFixtureSolution)).Order(StringComparer.OrdinalIgnoreCase)];
         try
         {
            ClaudeSessionsInTheSandbox.WaitUntil(() => ide.ProjectWindows.Count == 3, "the three solutions' windows to show in the IDE", HowLongOpeningASolutionMayTake);
            ide.EndTheLaunchersOfTheCopies();
            Before = ide.ProjectWindows;
            ide.RestartTheIdeThroughItsLocalApi();
            ClaudeSessionsInTheSandbox.WaitUntil(() => ide.ProjectWindows.Count == 3, "the three solutions' windows to show again", HowLongOpeningASolutionMayTake);
            After = ide.ProjectWindows;
         }
         catch(Exception)
         {
            ide.CloseTheCopiesOfTheFixtureSolution(copies); // Before the failure is reported: the next story needs the sandbox as it was.
            throw;
         }
         ide.CloseTheCopiesOfTheFixtureSolution(copies);
      }
   }

   [XF] public void before_the_restart_each_solution_has_its_window() => story.Before.Must().SequenceEqual(story.Open);
   [XF] public void after_it_each_has_its_window_again() => story.After.Must().SequenceEqual(story.Before);
}
