using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using System.Web.Script.Serialization;
using CodexStartup;
class RevealFlowTests {
 delegate bool Callback(IntPtr h,IntPtr p);
 [DllImport("user32.dll")]static extern bool EnumWindows(Callback callback,IntPtr p);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetWindowText(IntPtr h,StringBuilder text,int count);
 [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
 [DllImport("user32.dll")]static extern bool SetForegroundWindow(IntPtr h);
 [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr h);
 delegate void WinEventCallback(IntPtr hook,uint type,IntPtr hwnd,int objectId,int childId,uint thread,uint time);
 [DllImport("user32.dll")]static extern IntPtr SetWinEventHook(uint first,uint last,IntPtr module,WinEventCallback callback,uint process,uint thread,uint flags);
 [DllImport("user32.dll")]static extern bool UnhookWinEvent(IntPtr hook);
 [DllImport("user32.dll")]static extern bool GetLayeredWindowAttributes(IntPtr h,out uint color,out byte alpha,out uint flags);
 [DllImport("user32.dll")]static extern bool PostMessage(IntPtr h,uint m,IntPtr w,IntPtr l);
 [DllImport("user32.dll")]static extern void keybd_event(byte key,byte scan,uint flags,UIntPtr extra);
 [DllImport("user32.dll")]static extern IntPtr SetThreadDpiAwarenessContext(IntPtr c);
 [StructLayout(LayoutKind.Sequential)]struct Rect{public int L,T,R,B;}
 [DllImport("user32.dll")]static extern bool GetWindowRect(IntPtr h,out Rect r);
 static int checks;
 static void Check(bool ok,string text){if(!ok)throw new Exception(text);checks++;}
 static void Pump(int ms){var w=Stopwatch.StartNew();while(w.ElapsedMilliseconds<ms){Application.DoEvents();Thread.Sleep(10);}}
 static IntPtr OwnWindow(string title){IntPtr result=IntPtr.Zero;EnumWindows(delegate(IntPtr h,IntPtr p){uint pid;GetWindowThreadProcessId(h,out pid);if(pid!=(uint)Process.GetCurrentProcess().Id)return true;var s=new StringBuilder(256);GetWindowText(h,s,s.Capacity);if(s.ToString()==title){result=h;return false;}return true;},IntPtr.Zero);return result;}
 [STAThread]static int Main(string[] args){
  SetThreadDpiAwarenessContext(new IntPtr(-4));
  if(args.Length>0&&args[0]=="--source"){
   var f=new System.Windows.Window{Title="Reveal flow source",Left=90,Top=100,Width=800,Height=600};
   var dock=new System.Windows.Controls.DockPanel();f.Content=dock;
   var edit=new System.Windows.Controls.TextBox{Height=36,Text="Live source editor"};System.Windows.Controls.DockPanel.SetDock(edit,System.Windows.Controls.Dock.Bottom);dock.Children.Add(edit);
   var content=new System.Windows.Controls.TextBlock{FontSize=30,Text="Live scrolling fixture",Foreground=System.Windows.Media.Brushes.White};dock.Children.Add(content);
   var timer=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(100)};int count=0;
   timer.Tick+=delegate{count++;f.Background=count%2==0?System.Windows.Media.Brushes.DarkBlue:System.Windows.Media.Brushes.DarkRed;content.Text="Live frame "+count;};
   f.ContentRendered+=delegate{edit.Focus();Console.WriteLine(new System.Windows.Interop.WindowInteropHelper(f).Handle.ToInt64());Console.Out.Flush();timer.Start();};
   new System.Windows.Application().Run(f);return 0;
  }
  string folder=AppDomain.CurrentDomain.BaseDirectory;
  bool preset=args.Length>0&&args[0]=="--impact-preset";
  string media=Path.Combine(folder,"media","reveal-demo.webm");
  string log=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"CodexStartup","player.log");
  Type type=typeof(DwmRevealHost).Assembly.GetType("CodexStartup.RevealStartupWindow");
  var run=type.GetMethod("Run",BindingFlags.NonPublic|BindingFlags.Static);
  try{
   foreach(string mode in new[]{"complete","escape","missing","short","bad-media","rollback","preview"}){
    int fallback=0;Process sourceProcess=null;IntPtr source=IntPtr.Zero;
    bool thumbSeen=false,grew=false,escapeInjected=false,previewHandoff=false,registeredHidden=false,flashSeen=false,sweepSeen=false,fadeSeen=false;int maxWidth=0,minWidth=Int32.MaxValue;
    var settings=new LauncherSettings{AssetPath=media,Muted=true,RevealWaitSeconds=.35,RevealStartSeconds=2,RevealEndSeconds=3.2,
     ScreenKeyframes=new System.Collections.Generic.List<ScreenKeyframe>{new ScreenKeyframe{t=0,rect=new double[]{192,108,896,504}}}};
    if(preset){settings=new JavaScriptSerializer{MaxJsonLength=1024*1024}.Deserialize<LauncherSettings>(File.ReadAllText(Path.Combine(folder,"anim","out","manifest.json")));settings.AssetPath=Path.Combine(folder,"anim","out","startup.webm");settings.Muted=true;}
    if(mode=="rollback"){settings=new LauncherSettings{AssetPath=media,Muted=true,RevealWaitSeconds=.35,RevealStartSeconds=2,RevealEndSeconds=3.2,RevealEasing="cubic",RevealFadeOutSeconds=.25,
      ScreenKeyframes=new System.Collections.Generic.List<ScreenKeyframe>{new ScreenKeyframe{t=0,rect=new double[]{192,108,896,504}}}};}
    if(mode=="short")settings.RevealEndSeconds=8;
    if(mode=="bad-media"){settings.AssetPath=Path.Combine(Path.GetTempPath(),"codex-invalid-media.webm");File.WriteAllText(settings.AssetPath,"invalid media");}
    int logStart=File.Exists(log)?File.ReadAllText(log).Length:0;
    try{
     Rect before=new Rect();
     if(mode!="missing"&&mode!="preview"){
      sourceProcess=Process.Start(new ProcessStartInfo(typeof(RevealFlowTests).Assembly.Location,"--source"){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true});
      source=new IntPtr(Int64.Parse(sourceProcess.StandardOutput.ReadLine()));Pump(200);GetWindowRect(source,out before);
     }
     var watch=Stopwatch.StartNew();
     // Record queued native SHOW events: a 33 ms pulse may be gone before the
     // UI timer samples it. Cross-thread GetWindowText can itself block on UI.
     bool observedFlash=false,observedSweep=false;
     WinEventCallback onShow=delegate(IntPtr hook,uint typeId,IntPtr hwnd,int objectId,int childId,uint thread,uint at){
      if(objectId!=0||childId!=0)return;
      var title=new StringBuilder(256);GetWindowText(hwnd,title,title.Capacity);
      if(title.ToString()=="CodexRevealFlash")observedFlash=true;
      if(title.ToString()=="CodexRevealSweep")observedSweep=true;
     };
     IntPtr showHook=SetWinEventHook(0x8002,0x8002,IntPtr.Zero,onShow,(uint)Process.GetCurrentProcess().Id,0,0);
     Check(showHook!=IntPtr.Zero,"native SHOW event hook failed");
     try{
     using(var monitor=new System.Windows.Forms.Timer{Interval=20}){
      monitor.Tick+=delegate{
       IntPtr thumb=OwnWindow("CodexRevealThumbnail");
       if(thumb!=IntPtr.Zero){thumbSeen=true;registeredHidden|=!IsWindowVisible(thumb);Rect r;GetWindowRect(thumb,out r);minWidth=Math.Min(minWidth,r.R-r.L);if(r.R-r.L>minWidth+40)grew=true;maxWidth=Math.Max(maxWidth,r.R-r.L);}
       flashSeen|=IsWindowVisible(OwnWindow("CodexRevealFlash"));sweepSeen|=IsWindowVisible(OwnWindow("CodexRevealSweep"));
       uint key,flags;byte alpha;if(GetLayeredWindowAttributes(OwnWindow("CodexRevealSplash"),out key,out alpha,out flags)&&alpha<255)fadeSeen=true;
       if(mode=="escape"&&thumbSeen&&!escapeInjected){
        Check(SetForegroundWindow(source)||GetForegroundWindow()==source,"cannot safely focus test source for Esc");
        Check(GetForegroundWindow()==source,"test source lost foreground before Esc");escapeInjected=true;
        keybd_event(27,0,0,UIntPtr.Zero);
       }else if(escapeInjected)keybd_event(27,0,2,UIntPtr.Zero);
       if(mode=="preview"&&thumbSeen&&OwnWindow("CodexRevealSplash")==IntPtr.Zero){
        IntPtr demo=OwnWindow("Codex · 实时揭示预览（Esc 返回设置）");
        if(demo!=IntPtr.Zero){previewHandoff=true;PostMessage(demo,0x10,IntPtr.Zero,IntPtr.Zero);}
       }
       if(watch.ElapsedMilliseconds>20000){IntPtr splash=OwnWindow("CodexRevealSplash");if(splash!=IntPtr.Zero)PostMessage(splash,0x10,IntPtr.Zero,IntPtr.Zero);}
      };
      monitor.Start();
      if(mode=="preview"){
       var app=new System.Windows.Application();var settingsContext=new System.Windows.Window{Title="WPF settings context fixture",Width=400,Height=240};
       settingsContext.Loaded+=delegate{settingsContext.Dispatcher.BeginInvoke(new Action(delegate{
        try{type.GetMethod("Preview",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{settings,folder});}finally{settingsContext.Close();}
       }));};
       app.Run(settingsContext);
      }
      else run.Invoke(null,new object[]{settings,sourceProcess==null?UInt32.MaxValue:(uint)sourceProcess.Id,source,folder,new Action(delegate{fallback++;})});
     }
     }finally{UnhookWinEvent(showHook);GC.KeepAlive(onShow);}
     flashSeen|=observedFlash;sweepSeen|=observedSweep;
     if(escapeInjected)keybd_event(27,0,2,UIntPtr.Zero);
     string all=File.ReadAllText(log);string recent=all.Length>logStart?all.Substring((int)logStart):all;
     Check(OwnWindow("CodexRevealThumbnail")==IntPtr.Zero&&OwnWindow("CodexRevealSplash")==IntPtr.Zero,"residual reveal windows");
     if(sourceProcess!=null){Rect after;GetWindowRect(source,out after);Check(before.L==after.L&&before.T==after.T&&before.R==after.R&&before.B==after.B,"source placement changed");Check(!sourceProcess.HasExited,"source terminated");}
     if(mode=="complete"){
      Check(thumbSeen&&grew,"reveal never displayed/expanded");Check(recent.Contains("stopped: editor ready."),"ready state was lost");Check(maxWidth>=Screen.PrimaryScreen.Bounds.Width-2,"did not expand to full monitor");
      Check(GetForegroundWindow()==source,"handoff did not focus the real source");
      SendKeys.SendWait("revealtest");Pump(200);
      var root=System.Windows.Automation.AutomationElement.FromHandle(source);
      var editor=root.FindFirst(System.Windows.Automation.TreeScope.Descendants,new System.Windows.Automation.PropertyCondition(System.Windows.Automation.AutomationElement.ControlTypeProperty,System.Windows.Automation.ControlType.Edit));
      var value=(System.Windows.Automation.ValuePattern)editor.GetCurrentPattern(System.Windows.Automation.ValuePattern.Pattern);
      Check(value.Current.Value.Contains("revealtest"),"typing after handoff required another click");
      if(preset){Check(registeredHidden,"DWM was not registered before content cut");Check(flashSeen&&sweepSeen,"live DWM effects did not show: flash="+flashSeen+" sweep="+sweepSeen);Check(recent.Contains("fade=0"),"hard cut was not selected");}
      Check(!fadeSeen,"hard-cut splash changed opacity");
     }
     if(mode=="escape")Check(escapeInjected&&recent.Contains("stopped: user skipped."),"Esc not handled");
     if(mode=="missing")Check(fallback==1&&recent.Contains("No application window found; original app left running."),"missing-window fallback not invoked exactly once");
     if(mode=="short")Check(recent.Contains("ended before reveal timeline")||recent.Contains("shorter than RevealEndSeconds"),"short video was not diagnosed");
     if(mode=="bad-media")Check(recent.Contains("stopped: renderer ended."),"decode failure not recovered");
     if(mode=="rollback")Check(fadeSeen&&recent.Contains("fade=0.25"),"explicit cubic/.25 fade rollback was not observed");
     if(mode=="preview")Check(thumbSeen&&grew&&previewHandoff&&recent.Contains("stopped: editor ready."),"safe preview did not exercise reveal / retain handoff window");
     Check(watch.ElapsedMilliseconds<18000,"unbounded reveal flow");
     Console.WriteLine("PASS reveal flow "+(preset?"impact ":"")+mode+" thumb="+thumbSeen+" grew="+grew+" elapsedMs="+watch.ElapsedMilliseconds);
    }finally{
     if(sourceProcess!=null){if(!sourceProcess.HasExited){sourceProcess.Kill();sourceProcess.WaitForExit(2000);}sourceProcess.Dispose();}
     if(mode=="bad-media"&&File.Exists(settings.AssetPath))File.Delete(settings.AssetPath);
    }
   }
   Console.WriteLine("PASS reveal flows "+checks);return 0;
  }catch(Exception e){Console.Error.WriteLine("FAIL "+e.GetBaseException());return 1;}
 }
}
