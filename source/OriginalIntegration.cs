using System;
using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace CodexStartup {
 internal static class OriginalIntegration {
  internal static string StartupLink{get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup),"Codex 启动画面接入.lnk");}}
  static string Entry{get{return Path.Combine(Path.GetDirectoryName(typeof(OriginalIntegration).Assembly.Location),"CodexInPlace.exe");}}
  internal static bool Enabled{get{return File.Exists(StartupLink);}}
  internal static void Enable(){
   dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));dynamic link=null;
   try{link=shell.CreateShortcut(StartupLink);if(File.Exists(StartupLink)&&!String.Equals((string)link.TargetPath,Entry,StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("启动目录已存在同名的其他快捷方式。");link.TargetPath=Entry;link.Arguments="--watch";link.WorkingDirectory=Path.GetDirectoryName(Entry);link.Description="仅监听原版 Codex 新窗口并接入启动动画；可在 Codex 动画设置中关闭。";link.WindowStyle=7;link.Save();}
   finally{if(link!=null)Marshal.FinalReleaseComObject(link);Marshal.FinalReleaseComObject(shell);}
   Process.Start(new ProcessStartInfo(Entry,"--watch"){UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden});
  }
  internal static void Disable(){
   if(File.Exists(StartupLink)){
    dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));dynamic link=null;
    try{link=shell.CreateShortcut(StartupLink);if(String.Equals((string)link.TargetPath,Entry,StringComparison.OrdinalIgnoreCase)&&(string)link.Arguments=="--watch")File.Delete(StartupLink);}
    finally{if(link!=null)Marshal.FinalReleaseComObject(link);Marshal.FinalReleaseComObject(shell);}
   }
   try{using(var stop=EventWaitHandle.OpenExisting("Local\\CodexStartupWatcherStop"))stop.Set();}catch(WaitHandleCannotBeOpenedException){}
  }
  internal static void Run(){
   bool acquired;using(var mutex=new Mutex(true,"Local\\CodexStartupOriginalWatcher",out acquired)){
    if(!acquired)try{acquired=mutex.WaitOne(2000);}catch(AbandonedMutexException){acquired=true;}
    if(!acquired)return;
    try{if(!Enabled)return;using(var stop=new EventWaitHandle(false,EventResetMode.AutoReset,"Local\\CodexStartupWatcherStop"))
    using(var watcher=new OriginalWindowWatcher(OriginalWindowWatcher.IsOriginal,delegate(IntPtr window){StartupLog.Write("watcher","new original window "+window.ToInt64());Process.Start(new ProcessStartInfo(Entry,"--attach "+window.ToInt64()){UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden});}))
    using(var timer=new System.Windows.Forms.Timer{Interval=500}){
     timer.Tick+=delegate{if(stop.WaitOne(0))Application.ExitThread();};timer.Start();StartupLog.Write("watcher","started; existing windows skipped");Application.Run();StartupLog.Write("watcher","stopped");
    }}finally{mutex.ReleaseMutex();}
   }
  }
 }
}
