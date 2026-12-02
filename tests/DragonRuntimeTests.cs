using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Threading;
using DragonCodexBoot;
class DragonRuntimeTests {
 [DllImport("user32.dll")]static extern bool PostMessage(IntPtr h,uint m,IntPtr w,IntPtr l);
 [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")]static extern void keybd_event(byte key,byte scan,uint flags,UIntPtr extra);
 static object Field(object o,string name){return o.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(o);}
 static int checks;
 static void Check(bool ok,string message){if(!ok)throw new Exception(message);checks++;}
 [STAThread]static int Main(string[] args){
  string mode=args[0],root=AppDomain.CurrentDomain.BaseDirectory;bool fast=args.Length>2&&args[2]=="--fast";
  string report=Path.GetFullPath(args[1]);Directory.CreateDirectory(report);
  Process source=null;IntPtr hwnd=IntPtr.Zero;
  try{
   var config=new JavaScriptSerializer().Deserialize<Config>(File.ReadAllText(Path.Combine(root,"dragon","reference.json")));
   config.AutoReplaceEntrypoints=false;config.ScanAllLocalDrives=false;config.PreviewOnly=true;config.Volume=0;
   config.Video=Path.Combine(root,"dragon","startup.mp4");
   if(mode!="wait"){
    source=Process.Start(new ProcessStartInfo(Path.Combine(root,"CodexDragonPreview.exe")){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true});
    hwnd=new IntPtr(Int64.Parse(source.StandardOutput.ReadLine()));config.PreviewTarget=hwnd.ToInt64();
   }else{config.HoldAt=.5;config.TransitionStart=1;config.TransitionEnd=2;}
   if(mode=="bad-media"){config.Video=Path.Combine(report,"invalid.mp4");File.WriteAllText(config.Video,"invalid");}
   DragonPlayerViewport.Fit(config);
   var app=new Application();var boot=new BootWindow(config,report);bool connected=false,shot=false,held=false;
   var wall=Stopwatch.StartNew();Exception failure=null;double lastMedia=0,naturalDuration=0;
   var monitor=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(20)};
   monitor.Tick+=delegate{try{
    var media=(MediaElement)Field(boot,"media");double t=media.Position.TotalSeconds;
    lastMedia=t;if(media.NaturalDuration.HasTimeSpan)naturalDuration=media.NaturalDuration.TimeSpan.TotalSeconds;
    connected|=(IntPtr)Field(boot,"thumbnail")!=IntPtr.Zero;
    if(mode=="complete"&&t>13.2&&!shot){
     var b=Native.ClientBounds(new WindowInteropHelper(boot).Handle);
     using(var image=new Bitmap(b.Width,b.Height)){using(var g=Graphics.FromImage(image))g.CopyFromScreen(b.Left,b.Top,0,0,new System.Drawing.Size(b.Width,b.Height));image.Save(Path.Combine(report,"live-handoff.png"));}shot=true;
    }
    if(mode=="escape"&&t>2){
     Check(GetForegroundWindow()==new WindowInteropHelper(boot).Handle,"Esc target is not our player");
     keybd_event(27,0,0,UIntPtr.Zero);keybd_event(27,0,2,UIntPtr.Zero);
    }
    if(mode=="wait"&&wall.Elapsed.TotalSeconds>2){held=(bool)Field(boot,"holding");Check(held&&Math.Abs(t-.5)<.08,"Wait node did not pause");boot.Close();}
    if(wall.Elapsed.TotalSeconds>24){failure=new Exception("Playback exceeded bound");boot.Close();}
   }catch(Exception e){failure=e;boot.Close();}};
   boot.Loaded+=delegate{if(fast&&mode=="complete")((MediaElement)Field(boot,"media")).SpeedRatio=4;monitor.Start();};boot.Closed+=delegate{monitor.Stop();};
   app.Run(boot);Console.WriteLine("TRACE "+mode+" lastMedia="+lastMedia+" naturalDuration="+naturalDuration+" wall="+wall.Elapsed.TotalSeconds);if(failure!=null)throw failure;
   Check((IntPtr)Field(boot,"thumbnail")==IntPtr.Zero,"DWM resource remains");
   string log=File.ReadAllText(Path.Combine(report,"logs","launcher.log"));
   if(mode=="complete"){
    Check(connected&&shot&&log.Contains("live-window-connected"),"Live DWM handoff missing");
    Check(log.Contains("real-window-aligned-to-fixed-player"),"Real client was not aligned");
    var client=Native.ClientBounds(hwnd);var host=(Bounds)Field(boot,"initialBounds");
    Check(Math.Abs(client.Left-host.Left)<=2&&Math.Abs(client.Top-host.Top)<=2&&Math.Abs(client.Width-host.Width)<=2&&Math.Abs(client.Height-host.Height)<=2,"Final source differs from last video viewport");
    Bounds outer;Check(Native.GetWindowRect(hwnd,out outer),"Cannot inspect final source frame");
    var workArea=System.Windows.Forms.Screen.FromHandle(hwnd).WorkingArea;
    Check(outer.Left>=workArea.Left&&outer.Top>=workArea.Top&&outer.Right<=workArea.Right&&outer.Bottom<=workArea.Bottom,"Final framed source overlaps taskbar work area");
    Check(GetForegroundWindow()==hwnd,"Handoff focus missing");
    System.Windows.Forms.SendKeys.SendWait("dragoncheck");System.Threading.Thread.Sleep(150);
    var automation=System.Windows.Automation.AutomationElement.FromHandle(hwnd);
    var editor=automation.FindFirst(System.Windows.Automation.TreeScope.Descendants,new System.Windows.Automation.PropertyCondition(System.Windows.Automation.AutomationElement.ControlTypeProperty,System.Windows.Automation.ControlType.Edit));
    var value=(System.Windows.Automation.ValuePattern)editor.GetCurrentPattern(System.Windows.Automation.ValuePattern.Pattern);
    Check(value.Current.Value.Contains("dragoncheck"),"Typing after handoff required a click");
    Check(wall.Elapsed.TotalSeconds>13.65/(fast?4:1)&&wall.Elapsed.TotalSeconds<20&&naturalDuration>=14&&log.Contains("media-ended"),"Original clip did not reach its natural end");
    Check(!log.Contains("dwm-unavailable")&&!log.Contains("media-failed"),"Fallback was used instead of live playback");
   }
   if(mode=="escape")Check(wall.Elapsed.TotalSeconds<6&&log.Contains("handed-off-to-real-window"),"Escape did not hand off");
   if(mode=="wait")Check(held&&!log.Contains("app-launch-requested"),"Safe preview tried to launch Codex");
   if(mode=="bad-media")Check(log.Contains("media-failed")&&wall.Elapsed.TotalSeconds<8,"Bad media did not safely exit");
   Console.WriteLine("PASS Dragon runtime "+mode+(fast?" accelerated-regression":"")+" checks="+checks+" durationMs="+wall.ElapsedMilliseconds);return 0;
  }catch(Exception e){Console.Error.WriteLine("FAIL "+e.GetBaseException());return 1;}
  finally{if(source!=null){if(!source.HasExited){PostMessage(hwnd,0x10,IntPtr.Zero,IntPtr.Zero);if(!source.WaitForExit(2000)){source.Kill();source.WaitForExit();}}source.Dispose();}}
 }
}
