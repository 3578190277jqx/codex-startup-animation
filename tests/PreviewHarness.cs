using System;
using System.IO;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
class PreviewHarness {
 delegate bool Callback(IntPtr h,IntPtr p);
 [DllImport("user32.dll")]static extern bool EnumChildWindows(IntPtr p,Callback c,IntPtr data);
 [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetClassName(IntPtr h,StringBuilder text,int size);
 [STAThread]static int Main(string[] args){
  new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};string folder=Environment.GetEnvironmentVariable("CODEX_INPLACE_TEST_FOLDER")??Path.GetFullPath("outputs/Codex-InPlace");var assembly=Assembly.LoadFrom(Path.Combine(folder,"CodexSettings.exe"));int failures=0;
  foreach(string asset in args){
   bool video=asset.EndsWith(".mp4",StringComparison.OrdinalIgnoreCase)||asset.EndsWith(".webm",StringComparison.OrdinalIgnoreCase)||(asset.EndsWith(".json",StringComparison.OrdinalIgnoreCase)&&Regex.IsMatch(File.ReadAllText(asset),"\"type\"\\s*:\\s*\"video\"",RegexOptions.IgnoreCase));
   var type=assembly.GetType("CodexStartup.LauncherSettings");var settings=Activator.CreateInstance(type);type.GetProperty("AssetPath").SetValue(settings,asset=="--builtin"?"":asset,null);type.GetProperty("EnginePath").SetValue(settings,@"D:\steam\steamapps\common\wallpaper_engine\wallpaper64.exe",null);type.GetProperty("DurationSeconds").SetValue(settings,10d,null);type.GetProperty("Fullscreen").SetValue(settings,false,null);
   Window window=(Window)Activator.CreateInstance(assembly.GetType("CodexStartup.NativePreviewWindow"),new[]{settings});bool embedded=false;int rendererPid=0;
   var timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(2)};int ticks=0;
   window.Loaded+=delegate{rendererPid=((Process)window.GetType().GetField("host",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(window)).Id;File.WriteAllText(Path.Combine(Path.GetTempPath(),"codex-preview-handle.txt"),new WindowInteropHelper(window).Handle.ToInt64().ToString());timer.Start();};
   timer.Tick+=delegate{ticks++;int forms=0;bool engine=false,browser=false;EnumChildWindows(new WindowInteropHelper(window).Handle,delegate(IntPtr h,IntPtr p){uint pid;GetWindowThreadProcessId(h,out pid);if(pid!=Process.GetCurrentProcess().Id){var cls=new StringBuilder(256);GetClassName(h,cls,256);if(cls.ToString().StartsWith("WPE"))engine=true;if(cls.ToString().StartsWith("Chrome_WidgetWin"))browser=true;if(cls.ToString().StartsWith("WindowsForms10.Window"))forms++;}return true;},IntPtr.Zero);bool local=asset=="--builtin"||asset.EndsWith(".gif",StringComparison.OrdinalIgnoreCase);if(video?(forms>=2&&browser):(local?forms>=2:engine))embedded=true;if(ticks==2){window.Width=850;window.Height=580;}int hold;Int32.TryParse(Environment.GetEnvironmentVariable("CODEX_PREVIEW_HOLD_SECONDS"),out hold);if(ticks>=Math.Max(3,hold/2)){timer.Stop();window.Close();}};
   window.ShowDialog();timer.Stop();string logFile=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"CodexStartup","player.log");bool decoded=!video||(File.Exists(logFile)&&File.ReadAllText(logFile).Contains("pid="+rendererPid+" video decoded-frames:2"));bool cleaned=Process.GetProcessesByName("CodexEmbeddedHost").Length==0;bool pass=decoded&&embedded&&cleaned;Console.WriteLine((pass?"PASS ":"FAIL ")+"preview "+Path.GetFileName(asset)+" decoded="+decoded+" embedded="+embedded+" cleaned="+cleaned);if(!pass)failures++;
  }
  return failures==0?0:1;
 }
}
