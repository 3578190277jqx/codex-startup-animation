using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using System.Windows.Automation;
class CodexBridge {
 [ComImport,Guid("45BA127D-10A8-46EA-8AB7-56EA9078943C")] class Manager{}
 [ComImport,Guid("2E941141-7F97-4756-BA1D-9DECDE894A3D"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface Activation {
  [PreserveSig]int ActivateApplication([MarshalAs(UnmanagedType.LPWStr)]string app,[MarshalAs(UnmanagedType.LPWStr)]string args,uint flags,out uint pid);
  [PreserveSig]int ActivateForFile([MarshalAs(UnmanagedType.LPWStr)]string app,IntPtr items,[MarshalAs(UnmanagedType.LPWStr)]string verb,out uint pid);
  [PreserveSig]int ActivateForProtocol([MarshalAs(UnmanagedType.LPWStr)]string app,IntPtr items,out uint pid);
 }
 delegate bool Callback(IntPtr handle,IntPtr parameter);
 [DllImport("user32.dll")]static extern bool EnumWindows(Callback callback,IntPtr parameter);
 [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr handle,out uint process);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetClassName(IntPtr handle,StringBuilder text,int count);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetWindowText(IntPtr handle,StringBuilder text,int count);
 [DllImport("user32.dll")]static extern bool EnumChildWindows(IntPtr parent,Callback callback,IntPtr parameter);
 class ChildInfo {public long Handle;public long Parent;public string Class;}
 [DllImport("user32.dll")]static extern IntPtr GetParent(IntPtr handle);
 static long Parent(int pid){
  long selected=0;
  EnumWindows(delegate(IntPtr handle,IntPtr p){uint process;GetWindowThreadProcessId(handle,out process);if(process!=pid)return true;
   var cls=new StringBuilder(256);GetClassName(handle,cls,256);if(cls.ToString()!="Chrome_WidgetWin_1")return true;
   var title=new StringBuilder(256);GetWindowText(handle,title,256);if(title.Length>0){selected=handle.ToInt64();return false;}return true;
  },IntPtr.Zero);return selected;
 }
 static bool IsReady(IntPtr handle,bool offscreen){
  var root=AutomationElement.FromHandle(handle);
  var edits=root.FindAll(TreeScope.Descendants,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Edit));
  var area=root.Current.BoundingRectangle;
  foreach(AutomationElement edit in edits){try{var p=edit.Current;var r=p.BoundingRectangle;
   if(p.ProcessId==root.Current.ProcessId&&(offscreen||!p.IsOffscreen)&&p.IsEnabled&&r.Width>=20&&r.Height>=12&&r.Top>=area.Top+area.Height*0.45&&r.Left>=area.Left&&r.Right<=area.Right+2)return true;
  }catch(ElementNotAvailableException){}}
  return false;
 }
 [STAThread]static int Main(string[] args){
  try{
   string command=args.Length>0?args[0]:"running";
   if(command=="watch-ready"){
    for(int attempt=0;attempt<48;attempt++){if(IsReady(new IntPtr(Int64.Parse(args[1])),args.Length>2&&args[2]=="--offscreen")){Console.WriteLine(1);return 0;}System.Threading.Thread.Sleep(250);}Console.WriteLine(0);return 0;
   }
   if(command=="ready"){Console.WriteLine(IsReady(new IntPtr(Int64.Parse(args[1])),false)?1:0);return 0;}
   if(command=="parent"){Console.WriteLine(Parent(Int32.Parse(args[1])));return 0;}
   if(command=="children"){
    long parent=Parent(Int32.Parse(args[1]));List<ChildInfo> found=new List<ChildInfo>();
    EnumChildWindows(new IntPtr(parent),delegate(IntPtr handle,IntPtr parameter){var cls=new StringBuilder(256);var title=new StringBuilder(256);GetClassName(handle,cls,256);GetWindowText(handle,title,256);if(cls.ToString().StartsWith("WPE")||title.ToString()=="CodexEmbeddedSurface")found.Add(new ChildInfo{Handle=handle.ToInt64(),Parent=GetParent(handle).ToInt64(),Class=cls.ToString()});return true;},IntPtr.Zero);
    Console.WriteLine(new JavaScriptSerializer().Serialize(found));return 0;
   }
   if(command=="running"){
    foreach(Process process in Process.GetProcessesByName("ChatGPT"))using(process){try{
     string file=process.MainModule.FileName;
     if(file.IndexOf("\\WindowsApps\\OpenAI.Codex_",StringComparison.OrdinalIgnoreCase)>=0&&Parent(process.Id)!=0){Console.WriteLine(process.Id);return 0;}
    }catch{}}
    Console.WriteLine(0);return 0;
   }
   if(command!="activate")return 2;
   object instance=new Manager();try{uint pid;Marshal.ThrowExceptionForHR(((Activation)instance).ActivateApplication("OpenAI.Codex_2p2nqsd0c76g0!App",null,0,out pid));Console.WriteLine(pid);}finally{Marshal.ReleaseComObject(instance);}return 0;
  }catch(Exception error){Console.Error.WriteLine(error.Message);return 1;}
 }
}
