using System;
using System.IO;
using System.Diagnostics;
using System.Threading;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using CodexStartup;
class CodexInPlaceLauncher {
 [StructLayout(LayoutKind.Sequential)]struct Rect {public int Left,Top,Right,Bottom;}
 [DllImport("user32.dll")]static extern bool GetClientRect(IntPtr h,out Rect r);
 [DllImport("user32.dll")]static extern bool IsWindow(IntPtr h);
 [DllImport("user32.dll")]static extern short GetAsyncKeyState(int key);
 [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")]static extern IntPtr GetAncestor(IntPtr h,uint flags);
 [DllImport("user32.dll")]static extern uint GetDpiForWindow(IntPtr h);
 [DllImport("user32.dll")]static extern IntPtr SetThreadDpiAwarenessContext(IntPtr c);
 static string Folder=AppDomain.CurrentDomain.BaseDirectory;
 static bool Testing;
 static void Log(string value){try{string dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"CodexStartup");Directory.CreateDirectory(dir);string file=Path.Combine(dir,"inplace.log");if(File.Exists(file)&&new FileInfo(file).Length>262144)File.WriteAllText(file,"");File.AppendAllText(file,DateTime.Now.ToString("s")+" "+value+Environment.NewLine);}catch{}}
 static string Bridge(string args,int timeout){
  using(var p=Process.Start(new ProcessStartInfo(Path.Combine(Folder,"CodexBridge.exe"),args){UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden,RedirectStandardOutput=true,RedirectStandardError=true})){
   if(!p.WaitForExit(timeout)){try{p.Kill();}catch{}return "";}return p.ExitCode==0?p.StandardOutput.ReadToEnd().Trim():"";
  }
 }
 static string Quote(string value){if(value.IndexOfAny(new char[]{'"','\r','\n'})>=0)throw new ArgumentException("文件路径包含无效字符。");return "\""+value+"\"";}
 static void Embed(IntPtr parent,LauncherSettings settings){
  string asset=settings.AssetPath??"";if(String.IsNullOrWhiteSpace(asset))asset="--builtin";
  var info=new ProcessStartInfo(Path.Combine(Folder,"CodexEmbeddedHost.exe"),parent.ToInt64()+" "+Quote(asset)+" "+Quote(settings.EnginePath??"")+" "+(settings.Muted?"mute":"sound")){UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden,RedirectStandardInput=true,RedirectStandardError=true,RedirectStandardOutput=true};
  using(var ready=Process.Start(new ProcessStartInfo(Path.Combine(Folder,"CodexBridge.exe"),"watch-ready "+parent.ToInt64()){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true}))
  using(var host=Process.Start(info)){
   host.ErrorDataReceived+=delegate(object sender,DataReceivedEventArgs e){if(e.Data!=null)StartupLog.Write("renderer-error",e.Data);};host.OutputDataReceived+=delegate(object sender,DataReceivedEventArgs e){if(e.Data!=null)StartupLog.Write("renderer",e.Data);};host.BeginErrorReadLine();host.BeginOutputReadLine();
   var input=new StartupInputGate((GetAsyncKeyState(1)&0x8000)!=0,(GetAsyncKeyState(27)&0x8000)!=0);
   var watch=Stopwatch.StartNew();string reason="timeout";Log("Embedded animation started.");
   try{
    while(IsWindow(parent)&&!host.HasExited&&watch.ElapsedMilliseconds<12000){
     Rect r;if(GetClientRect(parent,out r)&&r.Right>0&&r.Bottom>0){uint dpi=96;try{dpi=GetDpiForWindow(parent);}catch(EntryPointNotFoundException){}int top=(int)(40*dpi/96);host.StandardInput.WriteLine("0,"+top+","+r.Right+","+Math.Max(1,r.Bottom-top));host.StandardInput.Flush();}
     if(!Testing&&input.ShouldSkip(GetAncestor(GetForegroundWindow(),2)==parent,(GetAsyncKeyState(1)&0x8000)!=0,(GetAsyncKeyState(27)&0x8000)!=0)){reason="user skipped";break;}
     if(ready.HasExited&&ready.ExitCode==0&&ready.StandardOutput.ReadToEnd().Trim()=="1"){reason="editor ready";break;}
     Thread.Sleep(80);
    }
   }catch(IOException){reason="renderer ended";}
   finally{try{if(!ready.HasExited)ready.Kill();}catch{}try{if(!host.HasExited){host.StandardInput.WriteLine("stop");host.StandardInput.Close();if(!host.WaitForExit(3500)){host.Kill();host.WaitForExit(1000);}}}catch{}Log("Embedded animation stopped: "+reason+".");}
  }
 }
 [STAThread]static int Main(string[] args){
  if(args.Length>0&&args[0].StartsWith("--watch",StringComparison.Ordinal)){
   try{if(args[0]=="--watch")OriginalIntegration.Run();else if(args[0]=="--watch-enable")OriginalIntegration.Enable();else if(args[0]=="--watch-disable")OriginalIntegration.Disable();else return 2;return 0;}catch(Exception e){StartupLog.Write("watcher",e.Message);return 1;}
  }
  if(args.Length>0&&args[0]=="--settings"){Process.Start(new ProcessStartInfo(Path.Combine(Folder,"CodexSettings.exe")){UseShellExecute=true});return 0;}
  bool acquired;using(Mutex mutex=new Mutex(true,"Local\\CodexInPlaceStartup",out acquired)){
   if(!acquired)return 0;
   try{
    try{SetThreadDpiAwarenessContext(new IntPtr(-4));}catch(EntryPointNotFoundException){}
    var settings=SettingsStore.Load();IntPtr parent=IntPtr.Zero;uint targetPid=0;
    bool attach=args.Length>0&&args[0]=="--attach";
    bool activationRequested=false;
    if(attach){
     long handle;
     if(args.Length!=2||!Int64.TryParse(args[1],out handle))return 2;
     parent=new IntPtr(handle);
     if(!OriginalWindowWatcher.IsOriginal(parent)||DwmRevealHost.GetWindowThreadProcessId(parent,out targetPid)==0)return 2;
    }
    else if(args.Length==3&&args[0]=="--test-parent"){
     Testing=true;parent=new IntPtr(Int64.Parse(args[1]));settings.AssetPath=args[2];
     // This legacy fixture must never discover or resize the user's real Codex.
     settings.StartupRenderer=null;settings.RevealWaitSeconds=null;
    }
    else{
     int existing;Int32.TryParse(Bridge("running",5000),out existing);
     string activated=Bridge("activate",10000);int pid;
     if(!Int32.TryParse(activated,out pid)||pid==0)throw new InvalidOperationException("未能打开已安装的 Codex，请先使用原入口打开一次。");
     activationRequested=true;
     if(existing!=0&&!DragonStartup.Supports(settings)){Log("Existing original app activated.");return 0;}
     targetPid=(uint)pid;
     if(!DragonStartup.Supports(settings)&&!RevealStartupWindow.Supports(settings)){
      var wait=Stopwatch.StartNew();while(wait.ElapsedMilliseconds<20000){long handle;if(Int64.TryParse(Bridge("parent "+pid,1500),out handle)&&handle!=0){parent=new IntPtr(handle);break;}Thread.Sleep(100);}
     }
    }
    if(DragonStartup.Supports(settings)){
     Log("Dragon reference animation started.");
     DragonStartup.Run(settings,false,attach?parent:IntPtr.Zero,attach?targetPid:0,activationRequested);
    }else if(RevealStartupWindow.Supports(settings)){
     if(parent!=IntPtr.Zero)DwmRevealHost.GetWindowThreadProcessId(parent,out targetPid);
     Log("Embedded animation started.");
     RevealStartupWindow.Run(settings,targetPid,parent,Folder,null);
    }else if(parent!=IntPtr.Zero&&IsWindow(parent))Embed(parent,settings);else Log("No application window found; original app left running.");return 0;
   }catch(Exception error){Log(error.GetType().Name+": "+error.Message);MessageBox.Show(error.Message,"Codex 原版内嵌启动",MessageBoxButtons.OK,MessageBoxIcon.Information);return 1;}
   finally{mutex.ReleaseMutex();}
  }
 }
}
