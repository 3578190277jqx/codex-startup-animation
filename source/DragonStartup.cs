using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;
namespace CodexStartup {
 public static class DragonStartup {
  static string Root {get{return AppDomain.CurrentDomain.BaseDirectory;}}
  public static bool IsReferenceAsset(string path){
   if(String.IsNullOrWhiteSpace(path))return false;
   try{return String.Equals(Path.GetFullPath(path),Path.Combine(Root,"dragon","startup.mp4"),StringComparison.OrdinalIgnoreCase);}catch(ArgumentException){return false;}
  }
  public static bool Supports(LauncherSettings s){return s!=null&&s.StartupRenderer=="dragon";}
  public static Dictionary<string,object> CreateConfig(LauncherSettings s,int screenWidth,int screenHeight,long previewTarget){
   var config=new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(File.ReadAllText(Path.Combine(Root,"dragon","reference.json")));
   config["AutoReplaceEntrypoints"]=false;config["ScanAllLocalDrives"]=false;
   config["Video"]=Path.GetFullPath(s.AssetPath);config["Volume"]=s.Muted?0.0:1.0;
   double fit=Math.Min(1,Math.Min(screenWidth/1920.0,screenHeight/1080.0));
   config["PlayerWidth"]=(int)Math.Floor(1920*fit);config["PlayerHeight"]=(int)Math.Floor(1080*fit);
   config["PreviewTarget"]=previewTarget;config["PreviewOnly"]=previewTarget!=0;
   config["DisplayName"]="Codex · 龙娘启动动画";
   return config;
  }
  public static void Run(LauncherSettings s,bool preview,IntPtr attachTarget=default(IntPtr),uint attachProcessId=0,bool activationRequested=false){
   string renderer=Path.Combine(Root,"CodexDragonRenderer.exe");
   if(!File.Exists(renderer)||!File.Exists(s.AssetPath))throw new FileNotFoundException("龙娘动画或播放器缺失，请保留完整程序目录。");
   var screen=Screen.FromPoint(Cursor.Position).Bounds;
   var config=CreateConfig(s,screen.Width,screen.Height,0);
   config["ActivationAlreadyRequested"]=activationRequested;
   if(attachTarget!=IntPtr.Zero){
    config["AttachTarget"]=attachTarget.ToInt64();
    config["AttachProcessId"]=attachProcessId;
   }
   string data=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"CodexStartup","Dragon");Directory.CreateDirectory(data);
   string session=Path.Combine(data,"session-"+Guid.NewGuid().ToString("N")+".json");
   File.WriteAllText(session,new JavaScriptSerializer().Serialize(config));
   try{
    using(var process=Process.Start(new ProcessStartInfo(renderer,"--session \""+session+"\""+(preview?" --preview":"")){
     UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=Root})){
     while(!process.HasExited){Application.DoEvents();Thread.Sleep(15);}
     if(process.ExitCode!=0)throw new InvalidOperationException("龙娘播放器未完成，请检查 CodexStartup/Dragon/logs/launcher.log。");
    }
   }finally{if(File.Exists(session))File.Delete(session);}
  }
 }
}
