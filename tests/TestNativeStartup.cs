using System;
using System.IO;
using System.Diagnostics;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
class TestNativeStartup {
 delegate bool Callback(IntPtr h,IntPtr p);
 [DllImport("user32.dll")]static extern bool EnumChildWindows(IntPtr h,Callback c,IntPtr p);
 [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetClassName(IntPtr h,StringBuilder text,int size);
 static bool rendererFound,currentVideo;static string currentAsset;
 static int ForeignChildren(IntPtr root){int count=0,forms=0;bool engine=false,browser=false;EnumChildWindows(root,delegate(IntPtr h,IntPtr p){uint pid;GetWindowThreadProcessId(h,out pid);if(pid!=Process.GetCurrentProcess().Id){count++;var cls=new StringBuilder(256);GetClassName(h,cls,256);if(cls.ToString().StartsWith("WPE"))engine=true;if(cls.ToString().StartsWith("Chrome_WidgetWin"))browser=true;if(cls.ToString().StartsWith("WindowsForms10.Window"))forms++;}return true;},IntPtr.Zero);bool local=currentAsset=="--builtin"||currentAsset.EndsWith(".gif",StringComparison.OrdinalIgnoreCase)||currentAsset.EndsWith(".png",StringComparison.OrdinalIgnoreCase);if(currentVideo?(forms>=2&&browser):(local?forms>=2:engine))rendererFound=true;return count;}
 static string Run(string exe,string args){using(var p=Process.Start(new ProcessStartInfo(exe,args){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true})){if(!p.WaitForExit(3000))throw new Exception("bridge timeout");return p.StandardOutput.ReadToEnd().Trim();}}
 [STAThread]static int Main(string[] args){
  string folder=Environment.GetEnvironmentVariable("CODEX_INPLACE_TEST_FOLDER")??Path.GetFullPath("outputs/Codex-InPlace");int failures=0;
  foreach(string asset in args){rendererFound=false;currentAsset=asset;currentVideo=asset.EndsWith(".mp4",StringComparison.OrdinalIgnoreCase)||asset.EndsWith(".webm",StringComparison.OrdinalIgnoreCase)||(asset.EndsWith(".json",StringComparison.OrdinalIgnoreCase)&&Regex.IsMatch(File.ReadAllText(asset),"\"type\"\\s*:\\s*\"video\"",RegexOptions.IgnoreCase));
   using(var form=new Form())using(var edit=new TextBox()){
    form.Text="Startup integration fixture";form.Width=800;form.Height=520;form.StartPosition=FormStartPosition.Manual;form.Left=30;form.Top=30;
    edit.SetBounds(250,400,400,30);edit.Visible=false;form.Controls.Add(edit);form.Show();Application.DoEvents();
    string before=Run(Path.Combine(folder,"CodexBridge.exe"),"ready "+form.Handle.ToInt64());
    var launcher=Process.Start(new ProcessStartInfo(Path.Combine(folder,"CodexInPlace.exe"),"--test-parent "+form.Handle.ToInt64()+" \""+asset+"\""){UseShellExecute=false,CreateNoWindow=true});
    var watch=Stopwatch.StartNew();bool attached=false;
    while(watch.ElapsedMilliseconds<14000){Application.DoEvents();if(watch.ElapsedMilliseconds<4500&&ForeignChildren(form.Handle)>0)attached=true;if(watch.ElapsedMilliseconds>=4500)edit.Visible=true;if(launcher.HasExited&&watch.ElapsedMilliseconds>=5000)break;System.Threading.Thread.Sleep(25);}
    string after=Run(Path.Combine(folder,"CodexBridge.exe"),"ready "+form.Handle.ToInt64());
    string log=File.ReadAllText(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"CodexStartup","inplace.log"));
    int remaining=ForeignChildren(form.Handle);bool pass=before=="0"&&after=="1"&&attached&&rendererFound&&launcher.HasExited&&launcher.ExitCode==0&&remaining==0&&log.TrimEnd().EndsWith("editor ready.");
    Console.WriteLine((pass?"PASS ":"FAIL ")+Path.GetFileName(asset)+" loading="+before+" ready="+after+" embedded="+attached+" remaining="+remaining+" elapsed="+watch.ElapsedMilliseconds);
    if(!pass){failures++;if(!launcher.HasExited)launcher.Kill();}launcher.Dispose();form.Close();
   }
  }
  return failures==0?0:1;
 }
}
