using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using CodexStartup;

class RevealNativeTests {
 sealed class Cover:Form{
  public Cover(){FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;StartPosition=FormStartPosition.Manual;Bounds=Screen.PrimaryScreen.Bounds;BackColor=Color.Lime;}
  protected override bool ShowWithoutActivation{get{return true;}}
  protected override CreateParams CreateParams{get{var p=base.CreateParams;p.ExStyle|=0x08000080;return p;}}
 }
 [StructLayout(LayoutKind.Sequential)]struct Rect{public int L,T,R,B;}
 [DllImport("user32.dll")]static extern bool GetWindowRect(IntPtr h,out Rect r);
 [DllImport("user32.dll")]static extern bool IsIconic(IntPtr h);
 [DllImport("user32.dll")]static extern bool IsZoomed(IntPtr h);
 [DllImport("user32.dll")]static extern IntPtr GetParent(IntPtr h);
 [DllImport("user32.dll")]static extern int GetWindowLong(IntPtr h,int index);
 [DllImport("user32.dll")]static extern bool SetWindowDisplayAffinity(IntPtr h,uint affinity);
 [DllImport("user32.dll")]static extern int GetGuiResources(IntPtr process,int flag);
 [DllImport("user32.dll")]static extern int GetWindowRgn(IntPtr h,IntPtr r);
 [DllImport("gdi32.dll")]static extern IntPtr CreateRectRgn(int l,int t,int r,int b);
 [DllImport("gdi32.dll")]static extern bool PtInRegion(IntPtr r,int x,int y);
 [DllImport("gdi32.dll")]static extern bool DeleteObject(IntPtr r);
 [DllImport("user32.dll")]static extern IntPtr SetThreadDpiAwarenessContext(IntPtr c);
 static int checks;
 static void Check(bool ok,string name){if(!ok)throw new Exception(name);checks++;}
 static void Pump(int ms){var watch=Stopwatch.StartNew();while(watch.ElapsedMilliseconds<ms){Application.DoEvents();Thread.Sleep(10);}}
 static Color Sample(Point at){using(var b=new Bitmap(1,1)){using(var g=Graphics.FromImage(b))g.CopyFromScreen(at,Point.Empty,new Size(1,1));return b.GetPixel(0,0);}}
 static Process Source(string mode,out IntPtr h){
  var p=Process.Start(new ProcessStartInfo(typeof(RevealNativeTests).Assembly.Location,"--source "+mode){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true});
  h=new IntPtr(Int64.Parse(p.StandardOutput.ReadLine()));return p;
 }
 [STAThread]static int Main(string[] args){
  SetThreadDpiAwarenessContext(new IntPtr(-4));
  if(args.Length>0&&args[0]=="--source"){
   var f=new System.Windows.Window{Title="DWM live source test",Left=80,Top=90,Width=640,Height=420};
   var timer=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(180)};
   bool blue=false;timer.Tick+=delegate{blue=!blue;f.Background=blue?System.Windows.Media.Brushes.Blue:System.Windows.Media.Brushes.Red;};
   if(args.Length>1&&args[1]=="max")f.WindowState=System.Windows.WindowState.Maximized;
   f.SourceInitialized+=delegate{var hwnd=new System.Windows.Interop.WindowInteropHelper(f).Handle;if(args.Length>1&&args[1]=="protected")SetWindowDisplayAffinity(hwnd,0x11);Console.WriteLine(hwnd.ToInt64());Console.Out.Flush();timer.Start();};
   new System.Windows.Application().Run(f);return 0;
  }
  try{
   foreach(string mode in new[]{"normal","max","protected"}){
    IntPtr source;using(var process=Source(mode,out source)){
     try{
      Pump(400);Rect original;GetWindowRect(source,out original);bool maximized=IsZoomed(source);
      var rect=new Rectangle(120,140,480,280);
      using(var cover=new Cover())using(var host=new DwmRevealHost{CornerColor=Color.Lime}){
       cover.Show();Pump(100);
       if(mode=="protected"){
        Check(!host.Start(source,rect),"capture excluded source accepted");Check(host.DestinationHandle==IntPtr.Zero,"excluded source left destination");
       }else{
        Check(DwmRevealHost.FindSource((uint)process.Id,source)==source,"PID-filtered discovery failed");
        Check(host.Start(source,rect),"DWM registration failed: "+host.Failure);
        IntPtr destination=host.DestinationHandle;
        Check(GetParent(destination)==IntPtr.Zero,"thumbnail destination is not top-level");
        int style=GetWindowLong(destination,-20);
        Check((style&0x80000)==0&&(style&0x08000088)==0x08000088,"destination layered or missing required styles");
        Rect parked;GetWindowRect(source,out parked);Check(parked.L==original.L&&!IsIconic(source),"live-source compatibility placement changed or minimized");
        bool red=false,blue=false;Color lastPixel=Color.Empty;
        for(int i=0;i<30&&(!red||!blue);i++){
         Pump(70);Color pixel=Sample(new Point(360,260));lastPixel=pixel;red|=pixel.R>180&&pixel.B<50;blue|=pixel.B>180&&pixel.R<50;
        }
        if(!red||!blue){using(var b=new Bitmap(rect.Width,rect.Height)){using(var g=Graphics.FromImage(b))g.CopyFromScreen(rect.Location,Point.Empty,rect.Size);b.Save(Path.Combine(Path.GetTempPath(),"codex-dwm-native-failure.png"));}}
        Check(red&&blue,"source is not live in DWM thumbnail (red="+red+", blue="+blue+", pixel="+lastPixel+")");
        Color corner=Sample(rect.Location);
        IntPtr region=CreateRectRgn(0,0,0,0);int regionType=GetWindowRgn(destination,region);bool containsCorner=PtInRegion(region,0,0);DeleteObject(region);
        Check(regionType==3&&!containsCorner,"thumbnail HRGN no longer clips rounded corners");
        if(!(corner.G>200&&corner.R<30&&corner.B<30))using(var b=new Bitmap(rect.Width+20,rect.Height+20)){using(var g=Graphics.FromImage(b))g.CopyFromScreen(new Point(rect.X-10,rect.Y-10),Point.Empty,b.Size);b.Save(Path.Combine(Path.GetTempPath(),"codex-dwm-corner.png"));}
        Check(corner.G>200&&corner.R<30&&corner.B<30,"rounded corner exposes a square source corner: "+corner);
        Console.WriteLine("PASS live DWM "+mode);
        int before=GetGuiResources(Process.GetCurrentProcess().Handle,0);
        int userBefore=GetGuiResources(Process.GetCurrentProcess().Handle,1);
        for(int round=0;round<10;round++){
         for(int i=0;i<60;i++)host.UpdateFrame(new Rectangle(120+i,140,480+i,280+i),16-i/4);
         host.Complete();host.Abort();Check(!host.Active&&host.DestinationHandle==IntPtr.Zero,"thumbnail cleanup failed");
         Rect restored;GetWindowRect(source,out restored);
         Check(restored.L==original.L&&restored.T==original.T&&restored.R==original.R&&restored.B==original.B&&IsZoomed(source)==maximized,"original placement changed");
         if(round<9)Check(host.Start(source,rect),"repeat start failed");
        }
        Pump(100);int after=GetGuiResources(Process.GetCurrentProcess().Handle,0);
        Check(after<=before+3,"GDI regions leak across ten cycles: "+before+" -> "+after);
        Check(GetGuiResources(Process.GetCurrentProcess().Handle,1)<=userBefore+3,"USER window handles leak across cycles");
        Console.WriteLine("PASS 10 cleanup cycles "+mode+" GDI="+before+"->"+after);
       }
      }
     }finally{if(!process.HasExited){process.Kill();process.WaitForExit(2000);}}
    }
   }
   using(var invalid=new DwmRevealHost())Check(!invalid.Start(new IntPtr(123),new Rectangle(0,0,100,100)),"invalid window accepted");
   using(var parent=new Form())using(var child=new TextBox())using(var invalidDwm=new DwmRevealHost()){
    parent.Controls.Add(child);parent.Show();Pump(100);
    Check(!invalidDwm.Start(child.Handle,new Rectangle(100,100,200,100)),"DWM accepted a non-top-level source");
    Check(invalidDwm.Failure!=null&&invalidDwm.Failure.Contains("HRESULT=0x"),"registration failure did not log HRESULT");
    Check(invalidDwm.DestinationHandle==IntPtr.Zero&&!invalidDwm.Active,"registration failure left a black destination window");
   }
   Console.WriteLine("PASS native reveal "+checks);return 0;
  }catch(Exception error){Console.Error.WriteLine("FAIL "+error);return 1;}
 }
}
