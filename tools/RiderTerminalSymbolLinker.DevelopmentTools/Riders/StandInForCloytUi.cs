namespace RiderTerminalSymbolLinker.DevelopmentTools.Riders;

/// <summary>The stand-in for Cloyt's UI that the sandbox Rider runs as <c>cloyt-ui.exe</c>. It writes one argument record per invocation.</summary>
public sealed class StandInForCloytUi(string folder)
{
   /// <summary>
   ///   The variable of the IDE's environment that names the folder of the program the plugin runs in place of Cloyt's
   ///   UI's, <c>cloyt-ui.exe</c>: Claude Sessions' <c>CloytUisProgram</c> reads it.
   /// </summary>
   public const string VariableNamingItsFolder = "CLOYT_UI_PROGRAM_FOLDER";

   /// <summary>The folder <see cref="VariableNamingItsFolder"/> names, inherited by Rider and by the plugin’s cloyt-ui.exe.</summary>
   public string Folder { get; } = folder;
   public string RecordedArgumentsFolder => Path.Combine(Folder, "requests");

   string Executable => Path.Combine(Folder, "cloyt-ui.exe");
   static string Build => Path.Combine(AppContext.BaseDirectory, "StandInForCloytUi.exe");

   internal bool HasThisBuild => File.Exists(Executable) && File.GetLastWriteTimeUtc(Executable) == File.GetLastWriteTimeUtc(Build);

   /// <summary>Starts a fresh record of commands before launching the sandbox Rider.</summary>
   internal void InstallForStartup()
   {
      Directory.CreateDirectory(Folder);
      File.Copy(Build, Executable, overwrite: true);
      foreach(var previous in Directory.CreateDirectory(RecordedArgumentsFolder).GetFiles()) previous.Delete();
   }
}
