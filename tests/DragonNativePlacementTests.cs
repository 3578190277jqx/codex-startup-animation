using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Web.Script.Serialization;
using DragonCodexBoot;
class DragonNativePlacementTests {
 [STAThread]static int Main(){Process source=null;try{
  string root=AppDomain.CurrentDomain.BaseDirectory;
  source=Process.Start(new ProcessStartInfo(Path.Combine(root,"CodexDragonPreview.exe")){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true});
  IntPtr hwnd=new IntPtr(Int64.Parse(source.StandardOutput.ReadLine()));
  var cfg=new JavaScriptSerializer().Deserialize<Config>(File.ReadAllText(Path.Combine(root,"dragon","reference.json")));
  cfg.PreviewOnly=true;cfg.PreviewTarget=hwnd.ToInt64();DragonPlayerViewport.Fit(cfg);
  var app=new System.Windows.Application();var boot=new BootWindow(cfg,Path.GetTempPath());
  var desired=(Bounds)typeof(BootWindow).GetField("initialBounds",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(boot);
  if(desired.Left!=cfg.PlayerLeft||desired.Top!=cfg.PlayerTop)throw new Exception("Player ignored fitted work-area origin");
  if(!Native.AlignClient(hwnd,desired))throw new Exception("Actual source client alignment is inexact");
  var client=Native.ClientBounds(hwnd);Bounds outer;Native.GetWindowRect(hwnd,out outer);var area=System.Windows.Forms.Screen.FromHandle(hwnd).WorkingArea;
  if(client.Left!=desired.Left||client.Top!=desired.Top||client.Width!=desired.Width||client.Height!=desired.Height)throw new Exception("Source/client pixel mismatch");
  if(outer.Left<area.Left||outer.Top<area.Top||outer.Right>area.Right||outer.Bottom>area.Bottom)throw new Exception("Framed source extends beneath taskbar");
  boot.Close();app.Shutdown();Console.WriteLine("PASS Dragon native placement 4; client="+client.Left+","+client.Top+" "+client.Width+"x"+client.Height+"; outer inside work area");return 0;
 }catch(Exception e){Console.Error.WriteLine("FAIL "+e.GetBaseException());return 1;}
 finally{if(source!=null){if(!source.HasExited){source.CloseMainWindow();if(!source.WaitForExit(1500)){source.Kill();source.WaitForExit();}}source.Dispose();}}}
}
