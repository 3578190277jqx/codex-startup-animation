using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace CodexStartup {
 internal sealed class OriginalWindowWatcher:IDisposable {
  delegate void WinEvent(IntPtr hook,uint type,IntPtr window,int objectId,int childId,uint thread,uint time);
  delegate bool EnumWindow(IntPtr window,IntPtr data);
  [DllImport("user32.dll")]static extern IntPtr SetWinEventHook(uint first,uint last,IntPtr module,WinEvent callback,uint process,uint thread,uint flags);
  [DllImport("user32.dll")]static extern bool UnhookWinEvent(IntPtr hook);
  [DllImport("user32.dll")]static extern bool EnumWindows(EnumWindow callback,IntPtr data);
  [DllImport("user32.dll")]static extern IntPtr GetAncestor(IntPtr window,uint flags);
  [DllImport("user32.dll")]static extern IntPtr GetWindow(IntPtr window,uint command);
  [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr window);
  [DllImport("user32.dll")]static extern bool IsWindow(IntPtr window);
  [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr window,out uint process);
  [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetClassName(IntPtr window,StringBuilder text,int size);
  readonly HashSet<IntPtr> seen=new HashSet<IntPtr>();readonly HashSet<IntPtr> pending=new HashSet<IntPtr>();
  readonly Func<IntPtr,bool> matches;readonly Action<IntPtr> attach;readonly Timer timer=new Timer{Interval=120};readonly WinEvent callback;
  IntPtr hook;
  internal static bool IsOriginal(IntPtr window){
   if(window==IntPtr.Zero||GetAncestor(window,2)!=window||GetWindow(window,4)!=IntPtr.Zero)return false;
   var cls=new StringBuilder(128);GetClassName(window,cls,128);if(cls.ToString()!="Chrome_WidgetWin_1")return false;
   uint pid;GetWindowThreadProcessId(window,out pid);try{using(var process=Process.GetProcessById((int)pid))return process.MainModule.FileName.IndexOf("\\WindowsApps\\OpenAI.Codex_",StringComparison.OrdinalIgnoreCase)>=0;}catch{return false;}
  }
  internal OriginalWindowWatcher(Func<IntPtr,bool> predicate,Action<IntPtr> action){
   matches=predicate;attach=action;
   EnumWindows(delegate(IntPtr h,IntPtr data){if(matches(h))seen.Add(h);return true;},IntPtr.Zero);
   callback=delegate(IntPtr h,uint type,IntPtr window,int objectId,int childId,uint thread,uint time){if(objectId==0&&childId==0&&window!=IntPtr.Zero&&!seen.Contains(window)&&GetAncestor(window,2)==window)pending.Add(window);};
   hook=SetWinEventHook(0x8002,0x8002,IntPtr.Zero,callback,0,0,0);if(hook==IntPtr.Zero)throw new InvalidOperationException("无法监听 Codex 窗口。");
   timer.Tick+=delegate{
    foreach(var window in new List<IntPtr>(pending)){if(!IsWindow(window)){pending.Remove(window);continue;}if(!IsWindowVisible(window))continue;pending.Remove(window);if(seen.Contains(window)||!matches(window))continue;seen.Add(window);attach(window);}
    seen.RemoveWhere(delegate(IntPtr h){return !IsWindow(h);});
   };timer.Start();
  }
  public void Dispose(){timer.Stop();timer.Dispose();if(hook!=IntPtr.Zero){UnhookWinEvent(hook);hook=IntPtr.Zero;}}
 }
}
