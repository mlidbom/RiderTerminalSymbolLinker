using System;
using System.IO;

namespace StandInForCloytUi
{
   /// <summary>
   ///   Records one invocation of the sandbox Rider’s cloyt-ui.exe for the plugin specifications, in <c>requests</c>
   ///   beside it.
   /// </summary>
   static class Program
   {
      static void Main(string[] arguments)
      {
         var folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "requests");
         var record = Path.Combine(folder, Guid.NewGuid().ToString("N"));
         File.WriteAllLines(record + ".tmp", arguments);
         File.Move(record + ".tmp", record + ".args");
      }
   }
}
