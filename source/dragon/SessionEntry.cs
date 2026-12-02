using System;
using System.Diagnostics;
using System.IO;
using System.Web.Script.Serialization;
using System.Windows;
using DragonCodexBoot;
public static class DragonPlayerViewport {
 public static Bounds ComputeBounds(Bounds area,int left,int top,int right,int bottom){
  double fit=Math.Min(1,Math.Min((area.Width-left-right)/1920.0,(area.Height-top-bottom)/1080.0));
  int width=(int)Math.Floor(1920*fit),height=(int)Math.Floor(1080*fit);
  return new Bounds(area.Left+(area.Width-width-left-right)/2+left,
   area.Top+(area.Height-height-top-bottom)/2+top,width,height);
 }
 public static void Fit(Config cfg){
  var target=Native.FindApp(cfg);
  var screen=target!=IntPtr.Zero?System.Windows.Forms.Screen.FromHandle(target):System.Windows.Forms.Screen.FromPoint(System.Windows.Forms.Cursor.Position);
  int left=8,top=32,right=8,bottom=8;
  Bounds outer;var client=Native.ClientBounds(target);
  if(target!=IntPtr.Zero&&Native.GetWindowRect(target,out outer)&&client.Width>0){left=Math.Max(0,client.Left-outer.Left);top=Math.Max(0,client.Top-outer.Top);right=Math.Max(0,outer.Right-client.Right);bottom=Math.Max(0,outer.Bottom-client.Bottom);}
  var area=screen.WorkingArea;
  var fitted=ComputeBounds(new Bounds(area.Left,area.Top,area.Width,area.Height),left,top,right,bottom);
  cfg.PlayerWidth=fitted.Width;cfg.PlayerHeight=fitted.Height;
  cfg.PlayerLeft=fitted.Left;cfg.PlayerTop=fitted.Top;
 }
}
class CodexDragonEntry {
 [STAThread]static int Main(string[] args){
  Process preview=null;
  try{
   if(args.Length<2||args[0]!="--session")return 2;
   var cfg=new JavaScriptSerializer().Deserialize<Config>(File.ReadAllText(args[1]));
   // Never call upstream Entry.Main: no .lnk scan or replacement can execute here.
   cfg.AutoReplaceEntrypoints=false;cfg.ScanAllLocalDrives=false;
   bool demo=args.Length==3&&args[2]=="--preview";
   if(demo){
    preview=Process.Start(new ProcessStartInfo(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"CodexDragonPreview.exe")){
     UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true});
    string handle=preview.StandardOutput.ReadLine();
    cfg.PreviewTarget=Int64.Parse(handle);cfg.PreviewOnly=true;
   }
   Entry.ValidateConfig(cfg);
   if(!File.Exists(cfg.Video))throw new FileNotFoundException("Video missing",cfg.Video);
   DragonPlayerViewport.Fit(cfg);
   Entry.ValidateConfig(cfg);
   string data=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"CodexStartup","Dragon");
   var app=new Application();app.Run(new BootWindow(cfg,data));
   if(preview!=null){
    if(!preview.HasExited){preview.StandardOutput.ReadToEnd();preview.WaitForExit();}
   }
   return 0;
  }catch(Exception e){
   Console.Error.WriteLine(e.Message);
   try{string dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"CodexStartup","Dragon","logs");Directory.CreateDirectory(dir);File.AppendAllText(Path.Combine(dir,"launcher.log"),DateTime.Now.ToString("s")+" session-failed: "+e.Message+Environment.NewLine);}catch{}
   if(preview!=null&&!preview.HasExited)preview.Kill();return 1;
  }finally{if(preview!=null)preview.Dispose();}
 }
}
