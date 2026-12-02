using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Drawing=System.Drawing;
using CodexStartup;
class EmbeddedEngineHost {
 [DllImport("user32.dll")]static extern IntPtr SetParent(IntPtr child,IntPtr parent);
 [DllImport("user32.dll")]static extern IntPtr GetParent(IntPtr child);
 [DllImport("user32.dll")]static extern bool IsWindow(IntPtr h);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr FindWindow(string cls,string name);
 [DllImport("user32.dll")]static extern int GetWindowLong(IntPtr h,int index);
 [DllImport("user32.dll")]static extern int SetWindowLong(IntPtr h,int index,int value);
 [DllImport("user32.dll")]static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int w,int height,uint flags);
 [DllImport("user32.dll")]static extern bool ShowWindow(IntPtr h,int command);
 [DllImport("user32.dll")]static extern bool PostMessage(IntPtr h,uint msg,IntPtr a,IntPtr b);
 [DllImport("user32.dll")]static extern IntPtr SetThreadDpiAwarenessContext(IntPtr context);
 [DllImport("user32.dll")]static extern bool SystemParametersInfo(uint action,uint param,out bool value,uint flags);
 static readonly string Name="CodexStartup-"+Guid.NewGuid().ToString("N");
 static readonly object Gate=new object();
 static int[] rectangle=new[]{0,40,960,560};static volatile bool stopped,playRequested;
 static string engine;static IntPtr parent,child;static bool sent;
 static readonly Stopwatch Clock=new Stopwatch();
 static void Command(string args){using(var p=Process.Start(new ProcessStartInfo(engine,args){WorkingDirectory=Path.GetDirectoryName(engine),UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden})){} }
 static void Cleanup(){if(!sent)return;sent=false;try{Command(EngineCommands.Close(Name));}catch{if(child!=IntPtr.Zero)PostMessage(child,0x0010,IntPtr.Zero,IntPtr.Zero);}}
 static void ReadBounds(){
  try{string line;while((line=Console.ReadLine())!=null){if(line=="stop")break;if(line=="play"){playRequested=true;continue;}string[] parts=line.Split(',');var bounds=new int[4];if(parts.Length!=4)continue;bool valid=true;for(int i=0;i<4;i++)if(!Int32.TryParse(parts[i],out bounds[i]))valid=false;
   if(valid&&bounds[0]>=0&&bounds[1]>=0&&bounds[2]>0&&bounds[3]>0&&bounds[2]<32768&&bounds[3]<32768)lock(Gate)rectangle=bounds;
  }}finally{stopped=true;}
 }
 static void Position(IntPtr window,int[] r){SetWindowPos(window,IntPtr.Zero,r[0],r[1],r[2],r[3],0x0010);}
 [STAThread]static int Main(string[] args){
  Console.OutputEncoding=new System.Text.UTF8Encoding(false);
  if(args.Length<2)return 2;Drawing.Image image=null;EmbeddedSurface surface=null,cover=null;EventHandler animated=null;
  try{
   parent=new IntPtr(Int64.Parse(args[0]));if(!IsWindow(parent))return 3;
   try{SetThreadDpiAwarenessContext(new IntPtr(-4));}catch(EntryPointNotFoundException){}
   bool motion=true;SystemParametersInfo(0x1042,0,out motion,0);bool reduced=!motion;
   bool builtin=args[1]=="--builtin";AssetInfo asset=builtin?null:AssetImporter.Import(args[1]);
   bool video=!builtin&&asset.Kind=="video";bool revealMode=args.Length>4&&args[4]=="--reveal",released=false;
   bool local=builtin||video||asset.Kind=="gif"||asset.Kind=="image";
   VideoSurface media=null;
   new Thread(ReadBounds){IsBackground=true}.Start();Clock.Start();
   if(local){
    if(!builtin&&!video)image=Drawing.Image.FromFile(asset.ContentPath);
    if(video){media=new VideoSurface(parent,asset.ContentPath,args.Length<4||args[3]!="sound",args.Length>4&&args[4]=="--reveal");surface=media;}else surface=new EmbeddedSurface(parent);child=surface.Handle;
    if(video){}
    else if(builtin)surface.Draw=delegate(Drawing.Graphics g,Drawing.Rectangle r){StartupArtwork.Paint(g,r,Clock.Elapsed.TotalSeconds,reduced);};
    else{
     surface.Draw=delegate(Drawing.Graphics g,Drawing.Rectangle r){g.Clear(EmbeddedSurface.Canvas);Drawing.ImageAnimator.UpdateFrames(image);double scale=Math.Max((double)r.Width/image.Width,(double)r.Height/image.Height);int w=(int)Math.Ceiling(image.Width*scale),h=(int)Math.Ceiling(image.Height*scale);g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;g.DrawImage(image,(r.Width-w)/2,(r.Height-h)/2,w,h);};
     if(Drawing.ImageAnimator.CanAnimate(image)){animated=delegate{};Drawing.ImageAnimator.Animate(image,animated);}
    }
   }else{
    engine=args.Length>2&&File.Exists(args[2])?args[2]:WallpaperDiscovery.FindEngineExecutable();if(String.IsNullOrEmpty(engine))return 4;
    string exe=Path.GetFileName(engine);if(!exe.Equals("wallpaper64.exe",StringComparison.OrdinalIgnoreCase)&&!exe.Equals("wallpaper32.exe",StringComparison.OrdinalIgnoreCase))return 5;
   }
   cover=new EmbeddedSurface(parent);cover.Draw=delegate(Drawing.Graphics g,Drawing.Rectangle r){StartupArtwork.Paint(g,r,Clock.Elapsed.TotalSeconds,reduced);};
   double sendAfter=0;bool announced=false,mediaStarted=false;double readyAt=local&&!video?0:-1,closingAt=-1,uncoverAt=-1;
   if(!local&&Process.GetProcessesByName(Path.GetFileNameWithoutExtension(engine)).Length==0){Command("");sendAfter=1.5;}
   int result=0;
   using(var tick=new System.Windows.Forms.Timer()){
    tick.Interval=reduced&&builtin?100:16;
    tick.Tick+=delegate{
     try{
     double now=Clock.Elapsed.TotalSeconds;
     if(!IsWindow(parent)){Application.ExitThread();return;}
     int[] r;lock(Gate)r=(int[])rectangle.Clone();
     Position(cover.Handle,r);
     if(!local&&!sent&&!stopped&&now>=sendAfter){Command(EngineCommands.Open(asset.SourcePath,Name,-32000,-32000,r[2],r[3]));sent=true;}
     if(!local&&sent&&child==IntPtr.Zero){
      var found=FindWindow(null,Name);if(found!=IntPtr.Zero){child=found;SetWindowLong(child,-16,(GetWindowLong(child,-16)&~unchecked((int)0x80C40000))|0x40000000);SetParent(child,parent);
       if(GetParent(child)!=parent){Application.ExitThread();return;}readyAt=now+.22;
      }
     }
     if(child!=IntPtr.Zero&&uncoverAt<0){Position(child,r);if(local){if(!surface.Visible)surface.Show();surface.Invalidate();}else ShowWindow(child,4);}
     if(media!=null){if(!mediaStarted){mediaStarted=true;media.Prepare();}if(media.Error!=null){result=8;Console.Error.WriteLine(media.Error);Application.ExitThread();return;}if(media.HasFrame&&readyAt<0)readyAt=now;}
     if(revealMode&&media!=null&&playRequested&&!released){released=true;media.Play();}
     bool failed=!local&&sent&&child==IntPtr.Zero&&now>sendAfter+10;if(failed)result=7;
     bool finish=stopped||now>65||failed;
     if(finish&&closingAt<0){closingAt=now;if(reduced){Application.ExitThread();return;}}
     double openness=readyAt<0?0:(revealMode?1:StartupArtwork.Ease((now-readyAt)/.42));
     if(readyAt>=0&&now>=readyAt&&!announced){announced=true;Console.WriteLine("surface-ready");Console.Out.Flush();}
     if(closingAt>=0){
      if(uncoverAt<0){openness=1-StartupArtwork.Ease((now-closingAt)/.17);if(now-closingAt>=.17){if(child!=IntPtr.Zero)ShowWindow(child,0);Cleanup();uncoverAt=now;}}
      if(uncoverAt>=0){openness=StartupArtwork.Ease((now-uncoverAt)/.24);if(now-uncoverAt>=.24){Application.ExitThread();return;}}
     }
     cover.Mask(openness);if(openness>=1){if(cover.Visible)cover.Hide();}else{if(!cover.Visible)cover.Show();Position(cover.Handle,r);cover.Invalidate();}
     }catch(Exception error){result=1;Console.Error.WriteLine(error.Message);Application.ExitThread();}
    };
    tick.Start();Application.Run();
   }
   return result;
  }catch(Exception error){Console.Error.WriteLine(error.Message);return 1;}
  finally{
   Cleanup();if(cover!=null)cover.Dispose();if(surface!=null)surface.Dispose();if(image!=null){if(animated!=null)Drawing.ImageAnimator.StopAnimate(image,animated);image.Dispose();}
  }
 }
}
