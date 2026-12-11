using System.Diagnostics;
using Compze.Must;

namespace RiderTerminalSymbolLinker.Specifications.ClaudeSessions;

/// <summary>Invocations of the stand-in for Cloyt's UI that arrive after a specification starts observing.</summary>
public sealed class RecordedCloytUiCommands(string folder)
{
   readonly HashSet<string> _before = Directory.GetFiles(folder, "*.args").ToHashSet();

   /// <summary>Waits for the command issued by the IDE activity or menu action, both of which run in the background.</summary>
   public void MustInclude(params string[] expected)
   {
      var clock = Stopwatch.StartNew();
      string[][] commands;
      do
      {
         commands = Directory.GetFiles(folder, "*.args").Except(_before).Select(File.ReadAllLines).ToArray();
         if(commands.Any(it => it.SequenceEqual(expected))) return;
         Thread.Sleep(100);
      } while(clock.Elapsed < TimeSpan.FromSeconds(15));

      commands.Must().Satisfy(it => it.Any(command => command.SequenceEqual(expected)));
   }
}
