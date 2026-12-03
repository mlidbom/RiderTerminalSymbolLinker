namespace RiderTerminalSymbolLinker.DevelopmentTools.Riders;

/// <summary>The Cloyd command that the sandbox Rider runs. It writes one argument record per invocation.</summary>
public sealed class StandInForCloyd(string folder)
{
   /// <summary>The CLOYD_FOLDER inherited by Rider and by the plugin’s Cloyd.exe.</summary>
   public string Folder { get; } = folder;
   public string RecordedArgumentsFolder => Path.Combine(Folder, "requests");

   string Executable => Path.Combine(Folder, "bin", "Cloyd.exe");
   static string Build => Path.Combine(AppContext.BaseDirectory, "StandInForCloyd.exe");

   internal bool HasThisBuild => File.Exists(Executable) && File.GetLastWriteTimeUtc(Executable) == File.GetLastWriteTimeUtc(Build);

   /// <summary>Starts a fresh record of commands before launching the sandbox Rider.</summary>
   internal void InstallForStartup()
   {
      Directory.CreateDirectory(Path.GetDirectoryName(Executable)!);
      File.Copy(Build, Executable, overwrite: true);
      foreach(var previous in Directory.CreateDirectory(RecordedArgumentsFolder).GetFiles()) previous.Delete();
   }
}
