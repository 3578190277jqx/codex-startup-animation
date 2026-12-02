using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using CodexStartup;
class WindowWatcherTests {
 [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
 static void Pump(int ms){var t=Stopwatch.StartNew();while(t.ElapsedMilliseconds<ms){Application.DoEvents();System.Threading.Thread.Sleep(10);}}
 [STAThread]static int Main(string[] args){if(args.Length==1){Console.WriteLine("Original window predicate="+OriginalWindowWatcher.IsOriginal(new IntPtr(Int64.Parse(args[0]))));return 0;}int count=0;using(var existing=new Form()){existing.Show();Pump(150);
  using(var observer=new OriginalWindowWatcher(delegate(IntPtr h){uint pid;GetWindowThreadProcessId(h,out pid);return pid==Process.GetCurrentProcess().Id;},delegate{count++;})){
   Pump(300);if(count!=0)throw new Exception("Existing window must be skipped");
   using(var fresh=new Form()){fresh.Show();Pump(400);if(count!=1)throw new Exception("New window must attach once; count="+count);fresh.Hide();fresh.Show();Pump(300);if(count!=1)throw new Exception("Repeated show must not attach again");fresh.Close();}
   using(var next=new Form()){next.Show();Pump(400);if(count!=2)throw new Exception("Next window must attach");next.Close();}
  }existing.Close();}Console.WriteLine("PASS original-entry observation: existing skipped, new detected, no duplicate");return 0;
 }
}
