using System;
using System.IO;
using System.Diagnostics;
namespace CodexStartup {
 internal static class StartupLog {
  internal static void Write(string component,string message){try{string folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"CodexStartup");Directory.CreateDirectory(folder);string file=Path.Combine(folder,"player.log");if(File.Exists(file)&&new FileInfo(file).Length>524288)File.WriteAllText(file,"");File.AppendAllText(file,DateTime.Now.ToString("s")+" pid="+Process.GetCurrentProcess().Id+" "+component+" "+message+Environment.NewLine);}catch(IOException){}catch(UnauthorizedAccessException){} }
 }
}
