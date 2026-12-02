using System;
using System.Collections.Generic;
using System.Reflection;
using CodexStartup;
class DragonBridgeTests {
 static int count;
 static void Check(bool ok,string message){if(!ok)throw new Exception(message);count++;}
 static int Main(){try{
  var assembly=typeof(LauncherSettings).Assembly;
  var bridge=assembly.GetType("CodexStartup.DragonStartup");
  Check(bridge!=null,"Dragon bridge missing");
  var property=typeof(LauncherSettings).GetProperty("StartupRenderer");
  Check(property!=null,"Renderer selection cannot roundtrip");
  var s=new LauncherSettings{AssetPath="C:\\video with spaces\\startup.mp4",Muted=true};property.SetValue(s,"dragon",null);
  var create=bridge.GetMethod("CreateConfig");
  var cfg=(Dictionary<string,object>)create.Invoke(null,new object[]{s,1366,768,123L});
  Check((bool)cfg["AutoReplaceEntrypoints"]==false&&(bool)cfg["ScanAllLocalDrives"]==false,"Shortcut integration must stay off");
  Check((string)cfg["Video"]==s.AssetPath,"Video path changed");
  Check(Convert.ToDouble(cfg["Volume"])==0,"Mute lost");
  Check(Convert.ToInt32(cfg["PlayerWidth"])<=1366&&Convert.ToInt32(cfg["PlayerHeight"])<=768,"Player exceeds monitor");
  Check(Convert.ToInt64(cfg["PreviewTarget"])==123,"Preview target missing");
  Check(Convert.ToDouble(cfg["HoldAt"])==11.3&&Convert.ToDouble(cfg["TransitionEnd"])==13.65,"Upstream timing changed");
  s.Muted=false;cfg=(Dictionary<string,object>)create.Invoke(null,new object[]{s,1920,1080,0L});
  Check(Convert.ToDouble(cfg["Volume"])==1,"Original audio unavailable");
  Check(Convert.ToInt32(cfg["PlayerWidth"])==1920&&Convert.ToInt32(cfg["PlayerHeight"])==1080,"Reference size changed");
  var normalize=typeof(SettingsStore).GetMethod("Normalize",BindingFlags.Static|BindingFlags.NonPublic);
  Check((string)property.GetValue(normalize.Invoke(null,new object[]{s}),null)=="dragon","Settings normalize lost preset");
  Check((bool)bridge.GetMethod("IsReferenceAsset").Invoke(null,new object[]{System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"dragon","startup.mp4")}),"Reference preset not recognized after reselect");
  Check(!(bool)bridge.GetMethod("IsReferenceAsset").Invoke(null,new object[]{"C:\\other\\startup.mp4"}),"Unrelated MP4 inherited reference timing");
  Console.WriteLine("PASS Dragon bridge "+count);return 0;
 }catch(Exception e){Console.Error.WriteLine("FAIL "+e.GetBaseException().Message);return 1;}}
}
