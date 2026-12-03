using System;
using System.IO;

namespace StandInForCloyd
{
   /// <summary>Records one invocation of the sandbox Rider’s Cloyd.exe for the plugin specifications.</summary>
   static class Program
   {
      static void Main(string[] arguments)
      {
         var folder = Path.Combine(Environment.GetEnvironmentVariable("CLOYD_FOLDER"), "requests");
         var record = Path.Combine(folder, Guid.NewGuid().ToString("N"));
         File.WriteAllLines(record + ".tmp", arguments);
         File.Move(record + ".tmp", record + ".args");
      }
   }
}
