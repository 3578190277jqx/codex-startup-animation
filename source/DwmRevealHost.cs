using System;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace CodexStartup {
    public static class RevealTimeline {
        static bool Finite(double n) { return !Double.IsNaN(n) && !Double.IsInfinity(n); }
        public static bool IsEnabled(LauncherSettings s) {
            if (s == null || !s.RevealWaitSeconds.HasValue || !s.RevealStartSeconds.HasValue || !s.RevealEndSeconds.HasValue) return false;
            double wait=s.RevealWaitSeconds.Value, start=s.RevealStartSeconds.Value, end=s.RevealEndSeconds.Value;
            if (!Finite(wait)||!Finite(start)||!Finite(end)||wait<0||start<wait||end<=start||end>60) return false;
            if(s.RevealContentStartSeconds.HasValue&&(!Finite(s.RevealContentStartSeconds.Value)||s.RevealContentStartSeconds.Value<wait||s.RevealContentStartSeconds.Value>end))return false;
            if (s.ScreenKeyframes==null||s.ScreenKeyframes.Count<1||s.ScreenKeyframes.Count>1000) return false;
            double last=-1;
            foreach (var k in s.ScreenKeyframes) {
                if (k==null||!Finite(k.t)||k.t<0||k.t<=last||k.t>end||k.rect==null||k.rect.Length!=4) return false;
                foreach(double n in k.rect) if(!Finite(n)||Math.Abs(n)>65536) return false;
                if(k.rect[2]<=0||k.rect[3]<=0) return false;
                last=k.t;
            }
            return true;
        }
        public static double Ease(double x) { return Ease(x,"expo"); }
        public static double Ease(double x,string kind) {
            x=Math.Max(0,Math.Min(1,x));
            if(String.Equals(kind,"cubic",StringComparison.OrdinalIgnoreCase))return x<.5?4*x*x*x:1-Math.Pow(-2*x+2,3)/2;
            return x>=1?1:1-Math.Pow(2,-10*x);
        }
        public static Rectangle Frame(LauncherSettings s,double time,int videoWidth,int videoHeight,Rectangle screen) {
            if(!IsEnabled(s)||videoWidth<=0||videoHeight<=0) throw new ArgumentException("Invalid reveal timeline or media size.");
            double trackingTime=Math.Min(time,s.RevealStartSeconds.Value);
            var keys=s.ScreenKeyframes;var a=keys[0];var b=a;
            foreach(var key in keys){if(key.t<=trackingTime)a=key;else{b=key;break;}b=a;}
            double f=b.t>a.t?Math.Max(0,Math.Min(1,(trackingTime-a.t)/(b.t-a.t))):0;
            double x=a.rect[0]+(b.rect[0]-a.rect[0])*f, y=a.rect[1]+(b.rect[1]-a.rect[1])*f;
            double w=a.rect[2]+(b.rect[2]-a.rect[2])*f, h=a.rect[3]+(b.rect[3]-a.rect[3])*f;
            // The final expansion is guaranteed even if only the screen-tracking keyframes were supplied.
            if(time>=s.RevealStartSeconds.Value){
                double expand=Ease((time-s.RevealStartSeconds.Value)/(s.RevealEndSeconds.Value-s.RevealStartSeconds.Value),s.RevealEasing);
                // Authored full-frame hold markers keep the final frames exactly full screen.
                foreach(var k in keys)if(k.t>=s.RevealStartSeconds.Value&&k.t<=time+.000001&&k.rect[0]==0&&k.rect[1]==0&&k.rect[2]==videoWidth&&k.rect[3]==videoHeight)expand=1;
                x*=1-expand;y*=1-expand;w+=(videoWidth-w)*expand;h+=(videoHeight-h)*expand;
            }
            return new Rectangle(screen.X+(int)Math.Round(x*screen.Width/videoWidth),screen.Y+(int)Math.Round(y*screen.Height/videoHeight),
                Math.Max(1,(int)Math.Round(w*screen.Width/videoWidth)),Math.Max(1,(int)Math.Round(h*screen.Height/videoHeight)));
        }
    }

    // Owns the DWM relationship and its ordinary (never layered) top-level destination.
    // All methods run on one STA UI thread. Complete/Abort are safe to call repeatedly.
    public sealed class DwmRevealHost : IDisposable {
        [StructLayout(LayoutKind.Sequential)] internal struct RECT { public int Left,Top,Right,Bottom; }
        [StructLayout(LayoutKind.Sequential)] struct POINT { public int X,Y; }
        [StructLayout(LayoutKind.Sequential)] struct PLACEMENT { public int Length,Flags,Show; public POINT Min,Max; public RECT Normal; }
        [StructLayout(LayoutKind.Sequential)] struct SIZE { public int Width,Height; }
        [StructLayout(LayoutKind.Sequential)] struct PROPERTIES {
            public uint Flags; public RECT Destination,Source; public byte Opacity;
            [MarshalAs(UnmanagedType.Bool)] public bool Visible;
            [MarshalAs(UnmanagedType.Bool)] public bool ClientOnly;
        }
        const uint RECTDESTINATION=0x1, RECTSOURCE=0x2, OPACITY=0x4, VISIBLE=0x8, SOURCECLIENTAREAONLY=0x10;
        [DllImport("dwmapi.dll")] static extern int DwmRegisterThumbnail(IntPtr destination,IntPtr source,out IntPtr thumbnail);
        [DllImport("dwmapi.dll")] static extern int DwmUpdateThumbnailProperties(IntPtr thumbnail,ref PROPERTIES properties);
        [DllImport("dwmapi.dll")] static extern int DwmUnregisterThumbnail(IntPtr thumbnail);
        [DllImport("dwmapi.dll")] static extern int DwmQueryThumbnailSourceSize(IntPtr thumbnail,out SIZE size);
        [DllImport("gdi32.dll")] static extern IntPtr CreateRoundRectRgn(int l,int t,int r,int b,int w,int h);
        [DllImport("gdi32.dll")] static extern IntPtr CreateRectRgn(int l,int t,int r,int b);
        [DllImport("gdi32.dll")] static extern int CombineRgn(IntPtr destination,IntPtr a,IntPtr b,int mode);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr obj);
        [DllImport("user32.dll")] static extern int SetWindowRgn(IntPtr hwnd,IntPtr region,bool redraw);
        [DllImport("user32.dll")] internal static extern bool IsWindow(IntPtr hwnd);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr hwnd);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr hwnd);
        [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr hwnd,uint command);
        [DllImport("user32.dll")] internal static extern int GetWindowLong(IntPtr hwnd,int index);
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr hwnd,out RECT rect);
        [DllImport("user32.dll",SetLastError=true)] static extern bool GetWindowPlacement(IntPtr hwnd,ref PLACEMENT placement);
        [DllImport("user32.dll",SetLastError=true)] static extern bool SetWindowPlacement(IntPtr hwnd,ref PLACEMENT placement);
        [DllImport("user32.dll")] internal static extern bool SetWindowPos(IntPtr hwnd,IntPtr after,int x,int y,int w,int h,uint flags);
        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr hwnd,int command);
        [DllImport("user32.dll")] static extern bool GetWindowDisplayAffinity(IntPtr hwnd,out uint affinity);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr hwnd,StringBuilder value,int count);
        [DllImport("user32.dll")] internal static extern uint GetWindowThreadProcessId(IntPtr hwnd,out uint pid);
        [DllImport("user32.dll")] static extern bool EnumWindows(WindowCallback callback,IntPtr data);
        delegate bool WindowCallback(IntPtr hwnd,IntPtr data);
        [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr hwnd);
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
        [DllImport("user32.dll")] static extern bool AttachThreadInput(uint a,uint b,bool attach);

        sealed class ThumbWindow : Form {
            internal ThumbWindow(){Text="CodexRevealThumbnail";FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;StartPosition=FormStartPosition.Manual;BackColor=Color.FromArgb(24,24,24);AutoScaleMode=AutoScaleMode.None;}
            protected override bool ShowWithoutActivation { get { return true; } }
            protected override CreateParams CreateParams { get {var p=base.CreateParams;p.ExStyle=(p.ExStyle|0x80|0x8|0x08000000)&~0x80000;return p;} }
        }
        readonly bool offscreen;
        public DwmRevealHost() : this(false) { }
        public DwmRevealHost(bool parkOffscreen) { offscreen=parkOffscreen; }
        ThumbWindow window,cornerMatte; IntPtr thumbnail,source; PLACEMENT placement; RECT originalRect;
        public Color CornerColor {get;set;}
        bool parked,visible=true; Size roundedSize; int roundedRadius=-1;
        public IntPtr DestinationHandle {get{return window==null?IntPtr.Zero:window.Handle;}}
        public bool Active {get{return thumbnail!=IntPtr.Zero;}}
        public string Failure {get;private set;}

        public static IntPtr FindSource(uint pid,IntPtr preferred) {
            if(pid==0)return IntPtr.Zero;
            if(preferred!=IntPtr.Zero)return Eligible(preferred,pid)?preferred:IntPtr.Zero;
            IntPtr found=IntPtr.Zero;
            EnumWindows(delegate(IntPtr h,IntPtr p){if(!Eligible(h,pid))return true;found=h;return false;},IntPtr.Zero);
            return found;
        }
        static bool Eligible(IntPtr h,uint pid) {
            uint actual;RECT r;
            if(h==IntPtr.Zero||!IsWindow(h)||GetWindowThreadProcessId(h,out actual)==0||actual!=pid||!IsWindowVisible(h)||IsIconic(h))return false;
            if((GetWindowLong(h,-20)&0x80)!=0||GetWindow(h,4)!=IntPtr.Zero||!GetWindowRect(h,out r)||r.Right<=r.Left||r.Bottom<=r.Top)return false;
            var cls=new StringBuilder(256);GetClassName(h,cls,cls.Capacity);
            return cls.Length>0&&cls.ToString()!="tooltips_class32"&&cls.ToString()!="IME"&&cls.ToString()!="#32768";
        }
        public bool PrepareSource(IntPtr hwnd) {
            if(parked)return source==hwnd;
            uint affinity;
            if(!IsWindow(hwnd))return Fail("Source window disappeared.");
            if(GetWindowDisplayAffinity(hwnd,out affinity)&&affinity!=0)return Fail("Source capture excluded: display affinity=0x"+affinity.ToString("X")+" (WDA_EXCLUDEFROMCAPTURE / WDA_MONITOR).");
            placement=new PLACEMENT();placement.Length=Marshal.SizeOf(typeof(PLACEMENT));
            if(!GetWindowPlacement(hwnd,ref placement)||!GetWindowRect(hwnd,out originalRect))return Fail("Cannot save source window placement.");
            source=hwnd;parked=true;
            // SW_SHOWNOACTIVATE restores a maximized window on this OS. Already visible
            // sources must be left as-is to preserve their viewport and maximized state.
            if(!IsWindowVisible(source))ShowWindow(source,4);
            if(offscreen&&!SetWindowPos(source,IntPtr.Zero,-32000,-32000,0,0,0x1|0x4|0x10)){Restore(false);return Fail("Cannot park source window.");}
            StartupLog.Write("reveal",(offscreen?"source parked offscreen ":"source retained behind tool-window splash ")+source.ToInt64());return true;
        }
        bool Fail(string text){Failure=text;StartupLog.Write("reveal",text);return false;}
        public bool Start(IntPtr hwnd,Rectangle rect) { return Start(hwnd,rect,true); }
        public bool Start(IntPtr hwnd,Rectangle rect,bool show) {
            if(Active)throw new InvalidOperationException("Thumbnail is already registered.");
            visible=show;
            if(!PrepareSource(hwnd))return false;
            try {
                window=new ThumbWindow();window.Bounds=rect;
                int hr=DwmRegisterThumbnail(window.Handle,source,out thumbnail);
                if(hr<0){Fail("DwmRegisterThumbnail HRESULT=0x"+hr.ToString("X8"));CloseThumbnail();return false;}
                SIZE size;hr=DwmQueryThumbnailSourceSize(thumbnail,out size);
                if(hr<0||size.Width<=0||size.Height<=0){Fail("DwmQueryThumbnailSourceSize HRESULT=0x"+hr.ToString("X8"));CloseThumbnail();return false;}
                UpdateFrame(rect);if(visible)window.Show();if(cornerMatte!=null)SetWindowPos(cornerMatte.Handle,new IntPtr(-1),rect.X,rect.Y,rect.Width,rect.Height,0x10|(visible?0x40u:0x80u));
                StartupLog.Write("reveal","thumbnail registered source="+source.ToInt64()+" destination="+window.Handle.ToInt64()+" size="+size.Width+"x"+size.Height);
                return true;
            }catch(Exception e){Fail(e.Message);CloseThumbnail();return false;}
        }
        public void UpdateFrame(Rectangle rect) { UpdateFrame(rect,16); }
        public void SetVisible(bool value){if(visible==value)return;visible=value;if(window!=null){if(value)window.Show();else window.Hide();}if(cornerMatte!=null&&!value)cornerMatte.Hide();}
        public void UpdateFrame(Rectangle rect,int radius) {
            if(!Active)return;
            if(rect.Width<1||rect.Height<1||rect.Width>32767||rect.Height>32767)throw new ArgumentOutOfRangeException("rect");
            IntPtr h=window.Handle;
            if(!SetWindowPos(h,new IntPtr(-1),rect.X,rect.Y,rect.Width,rect.Height,0x10))throw new InvalidOperationException("Cannot position thumbnail.");
            radius=Math.Max(0,Math.Min(radius,Math.Min(rect.Width,rect.Height)));
            if(roundedSize!=rect.Size||roundedRadius!=radius){
                IntPtr region=CreateRoundRectRgn(0,0,rect.Width+1,rect.Height+1,radius,radius);
                if(region==IntPtr.Zero)throw new InvalidOperationException("Cannot create thumbnail region.");
                // Windows owns a successful SetWindowRgn region, including retiring the previous region.
                if(SetWindowRgn(h,region,true)==0){DeleteObject(region);throw new InvalidOperationException("Cannot set thumbnail region.");}
                roundedSize=rect.Size;roundedRadius=radius;
                // DWM's thumbnail plane can ignore the destination HRGN on current Windows.
                // A normal, region-clipped matte paints only the four corners over that plane.
                // The matte is the screen bezel color; no source screenshots or layered windows.
                if(cornerMatte==null){cornerMatte=new ThumbWindow();cornerMatte.Text="CodexRevealCornerMatte";cornerMatte.BackColor=CornerColor.IsEmpty?Color.FromArgb(24,24,24):CornerColor;}
                IntPtr outer=CreateRectRgn(0,0,rect.Width,rect.Height),inner=CreateRoundRectRgn(0,0,rect.Width+1,rect.Height+1,radius,radius);
                try{
                    if(outer==IntPtr.Zero||inner==IntPtr.Zero||CombineRgn(outer,outer,inner,4)==0)throw new InvalidOperationException("Cannot create corner matte region.");
                    if(SetWindowRgn(cornerMatte.Handle,outer,true)==0)throw new InvalidOperationException("Cannot clip corner matte.");
                    outer=IntPtr.Zero; // Window manager owns it now.
                }finally{if(outer!=IntPtr.Zero)DeleteObject(outer);if(inner!=IntPtr.Zero)DeleteObject(inner);}
            }
            if(cornerMatte!=null)SetWindowPos(cornerMatte.Handle,new IntPtr(-1),rect.X,rect.Y,rect.Width,rect.Height,0x10|(visible?0x40u:0x80u));
            var props=new PROPERTIES{Flags=RECTDESTINATION|OPACITY|VISIBLE|SOURCECLIENTAREAONLY,
                Destination=new RECT{Right=rect.Width,Bottom=rect.Height},Opacity=255,Visible=visible,ClientOnly=true};
            int hr=DwmUpdateThumbnailProperties(thumbnail,ref props);
            if(hr<0)throw new InvalidOperationException("DwmUpdateThumbnailProperties HRESULT=0x"+hr.ToString("X8"));
        }
        void CloseThumbnail(){
            try{if(thumbnail!=IntPtr.Zero){int hr=DwmUnregisterThumbnail(thumbnail);StartupLog.Write("reveal","thumbnail unregistered HRESULT=0x"+hr.ToString("X8"));}}
            finally{thumbnail=IntPtr.Zero;if(cornerMatte!=null){cornerMatte.Dispose();cornerMatte=null;}if(window!=null){window.Dispose();window=null;}roundedRadius=-1;roundedSize=Size.Empty;}
        }
        void Restore(bool focus){
            if(!parked)return;
            if(IsWindow(source)){
                ShowWindow(source,9); // SW_RESTORE first, then restore saved normal/maximized placement.
                bool restored=SetWindowPlacement(source,ref placement);
                if(!restored)SetWindowPos(source,IntPtr.Zero,originalRect.Left,originalRect.Top,originalRect.Right-originalRect.Left,originalRect.Bottom-originalRect.Top,0x4|0x10);
                StartupLog.Write("reveal","source restored "+source.ToInt64()+" placement="+restored);
                if(focus)Focus(source);
            }
            parked=false;
        }
        internal static void Focus(IntPtr hwnd){
            if(SetForegroundWindow(hwnd)){StartupLog.Write("reveal","foreground acquired");return;}
            uint pid;uint target=GetWindowThreadProcessId(hwnd,out pid), current=GetCurrentThreadId();
            uint foreground=GetWindowThreadProcessId(GetForegroundWindow(),out pid);
            bool targetAttached=false, foregroundAttached=false;
            try{
                if(target!=0&&target!=current)targetAttached=AttachThreadInput(current,target,true);
                if(foreground!=0&&foreground!=current&&foreground!=target)foregroundAttached=AttachThreadInput(current,foreground,true);
                StartupLog.Write("reveal","foreground acquired="+SetForegroundWindow(hwnd));
            }finally{
                if(foregroundAttached)AttachThreadInput(current,foreground,false);
                if(targetAttached)AttachThreadInput(current,target,false);
            }
        }
        public void Complete(){try{CloseThumbnail();}finally{Restore(true);}}
        public void Abort(){Complete();}
        public void Dispose(){Complete();}
    }

    // Reuses CodexEmbeddedHost for video only. Legacy scenes and embedded startup stay untouched.
    internal sealed class RevealStartupWindow : Form {
        // Layered effects are separate from the never-layered DWM destination.
        sealed class EffectWindow:Form {
            internal EffectWindow(Color color,double opacity){FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;StartPosition=FormStartPosition.Manual;AutoScaleMode=AutoScaleMode.None;BackColor=color;Opacity=opacity;}
            protected override bool ShowWithoutActivation{get{return true;}}
            protected override CreateParams CreateParams{get{var p=base.CreateParams;p.ExStyle|=0x080000a0;return p;}}
            internal void Place(Rectangle bounds){Bounds=bounds;if(!Visible)Show();DwmRevealHost.SetWindowPos(Handle,new IntPtr(-1),bounds.X,bounds.Y,bounds.Width,bounds.Height,0x10);}
        }
        readonly LauncherSettings settings;readonly uint pid;readonly IntPtr preferred;readonly string folder;readonly Action missingWindow;
        readonly DwmRevealHost reveal=new DwmRevealHost();readonly Stopwatch wall=Stopwatch.StartNew();
        readonly object sync=new object();readonly Timer timer=new Timer{Interval=16};
        Process media,ready;IntPtr source;bool found,attempted,readyEnded,editorReady,finishing,finished;
        bool escapeHeld,mediaEnded,playbackStarted;volatile bool prepared;double time=-1,duration,lastProgressWall,searchAt=-1,fadeAt;int videoWidth,videoHeight;
        string reason="timeout",mediaError;Rectangle screen; bool preparationFailed,resourcesDisposed;EffectWindow flash,sweep;double playbackAt,flashAt=-1;
        internal RevealStartupWindow(LauncherSettings s,uint process,IntPtr hwnd,string root,Action fallback){
            settings=s;pid=process;preferred=hwnd;folder=root;missingWindow=fallback;Text="CodexRevealSplash";
            FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;BackColor=Color.FromArgb(24,24,24);
            AutoScaleMode=AutoScaleMode.None;StartPosition=FormStartPosition.Manual;
            screen=(hwnd!=IntPtr.Zero?Screen.FromHandle(hwnd):Screen.FromPoint(Cursor.Position)).Bounds;Bounds=screen;
            escapeHeld=EscapeDown();timer.Tick+=Tick;
        }
        protected override bool ShowWithoutActivation{get{return true;}}
        protected override CreateParams CreateParams{get{var p=base.CreateParams;p.ExStyle|=0x80|0x08000000;return p;}}
        [DllImport("user32.dll")]static extern short GetAsyncKeyState(int key);
        static bool EscapeDown(){return (GetAsyncKeyState(27)&0x8000)!=0;}
        static string Quote(string value){if(value.IndexOfAny(new[]{'"','\r','\n'})>=0)throw new ArgumentException("Invalid media path.");return "\""+value+"\"";}
        void PreparePlayer(){try{
            var info=new ProcessStartInfo(Path.Combine(folder,"CodexEmbeddedHost.exe"),Handle.ToInt64()+" "+Quote(settings.AssetPath)+" "+Quote(settings.EnginePath??"")+" "+(settings.Muted?"mute":"sound")+" --reveal"){
                UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden,RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true};
            media=Process.Start(info);
            media.OutputDataReceived+=delegate(object sender,DataReceivedEventArgs args){
                if(args.Data==null)return;
                if(args.Data=="surface-ready")prepared=true;
                if(args.Data.StartsWith("media-time:")){
                    string[] parts=args.Data.Substring(11).Split(',');double t;int w,h;
                    if(parts.Length==3&&Double.TryParse(parts[0],NumberStyles.Float,CultureInfo.InvariantCulture,out t)&&t>=0&&!Double.IsInfinity(t)&&
                        Int32.TryParse(parts[1],out w)&&Int32.TryParse(parts[2],out h)&&w>0&&h>0){
                        lock(sync){if(t>time){time=t;lastProgressWall=wall.Elapsed.TotalSeconds;}videoWidth=w;videoHeight=h;}
                    }
                }else if(args.Data.StartsWith("media-duration:")){
                    double length;if(Double.TryParse(args.Data.Substring(15),NumberStyles.Float,CultureInfo.InvariantCulture,out length))lock(sync)duration=length;
                }else if(args.Data=="media-ended"){lock(sync)mediaEnded=true;}
                else StartupLog.Write("reveal-player",args.Data);
            };
            media.ErrorDataReceived+=delegate(object sender,DataReceivedEventArgs args){if(args.Data!=null){lock(sync)mediaError=args.Data;StartupLog.Write("reveal-player",args.Data);}};
            media.BeginOutputReadLine();media.BeginErrorReadLine();SendBounds();Discover(wall.Elapsed.TotalSeconds);timer.Start();
            StartupLog.Write("reveal","started pid="+pid);
        }catch(Exception error){StartupLog.Write("reveal",error.Message);Finish("renderer ended");}}
        void SendBounds(){media.StandardInput.WriteLine("0,0,"+ClientSize.Width+","+ClientSize.Height);media.StandardInput.Flush();}
        void Discover(double now){
            if(found||now<0)return;
            source=DwmRevealHost.FindSource(pid,preferred);
            if(source==IntPtr.Zero)return;
            found=true;
            Rectangle monitor=Screen.FromHandle(source).Bounds;
            if(monitor!=screen){screen=monitor;Bounds=monitor;SendBounds();}
            // Keep the original readiness detector for the original, on-screen source.
            ready=Process.Start(new ProcessStartInfo(Path.Combine(folder,"CodexBridge.exe"),"watch-ready "+source.ToInt64()){
                UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true});
            if(!reveal.PrepareSource(source))preparationFailed=true;
        }
        double nextDiscovery;
        void Tick(object sender,EventArgs e){try{
            double now=wall.Elapsed.TotalSeconds;
            if(finishing){double fade=settings.RevealFadeOutSeconds??0;if(fade<=0){finished=true;Close();return;}Opacity=Math.Max(0,1-(now-fadeAt)/fade);if(now-fadeAt>=fade){finished=true;Close();}return;}
            if(preferred!=IntPtr.Zero&&!DwmRevealHost.IsWindow(preferred)){Finish("source closed");return;}
            bool escape=EscapeDown();if(escape&&!escapeHeld){Finish("user skipped");return;}escapeHeld=escape;
            double t,last,length;int w,h;string error;bool ended;
            lock(sync){t=time;w=videoWidth;h=videoHeight;last=lastProgressWall;error=mediaError;length=duration;ended=mediaEnded;}
            if(media==null||media.HasExited||error!=null){Finish("renderer ended");return;}
            if(prepared&&!playbackStarted){
                Show();playbackStarted=true;playbackAt=now;media.StandardInput.WriteLine("play");media.StandardInput.Flush();
                StartupLog.Write("reveal","frame zero shown; playback released");
            }
            if(length>0&&!Double.IsInfinity(length)&&length+.05<settings.RevealEndSeconds.Value){StartupLog.Write("reveal","Media duration "+length+"s is shorter than RevealEndSeconds; direct handoff.");Finish("invalid media timeline");return;}
            if(t<0){if(now>15)Finish("timeout");return;}
            // Discover early; keep the visible source behind this tool-window splash to avoid frozen thumbnails.
            // DWM registration itself starts at RevealWaitSeconds, with a bounded five-second search.
            if(now>=nextDiscovery){nextDiscovery=now+.1;if(!found&&!attempted)Discover(now);}
            if(ready!=null&&!readyEnded&&ready.HasExited){readyEnded=true;editorReady=ready.ExitCode==0&&ready.StandardOutput.ReadToEnd().Trim()=="1";StartupLog.Write("reveal","editor ready="+editorReady);}
            if(found&&!DwmRevealHost.IsWindow(source)){Finish("source closed");return;}
            if(t>=settings.RevealWaitSeconds.Value&&searchAt<0)searchAt=now;
            if(!attempted&&searchAt>=0){
                if(found){attempted=true;if(!preparationFailed)reveal.Start(source,RevealTimeline.Frame(settings,t,w,h,screen),t>=(settings.RevealContentStartSeconds??settings.RevealWaitSeconds.Value));}
                else if(now-searchAt>=5){attempted=true;StartupLog.Write("reveal","No application window found; original app left running.");}
            }
            if(reveal.Active){
                reveal.SetVisible(t>=(settings.RevealContentStartSeconds??settings.RevealWaitSeconds.Value));
                double expand=RevealTimeline.Ease((t-settings.RevealStartSeconds.Value)/(settings.RevealEndSeconds.Value-settings.RevealStartSeconds.Value),settings.RevealEasing);
                reveal.UpdateFrame(RevealTimeline.Frame(settings,t,w,h,screen),(int)Math.Round(16*(1-expand)));
                UpdateEffects(t,w,h);
            }
            if(ended&&t+.05<settings.RevealEndSeconds.Value){StartupLog.Write("reveal","Media ended before reveal timeline; direct handoff.");Finish("invalid media timeline");return;}
            // Ended events may be delayed while DWM fully covers the video. Once an authored
            // full-frame hold has actually been presented, the configured playback deadline
            // can cut without waiting for that event or adding extra still frames.
            bool heldFull=false;
            foreach(var k in settings.ScreenKeyframes)if(k.t>=settings.RevealStartSeconds.Value&&k.t<=t+.000001&&k.rect[0]==0&&k.rect[1]==0&&k.rect[2]==w&&k.rect[3]==h)heldFull=true;
            if(t+.001>=settings.RevealEndSeconds.Value||(playbackStarted&&heldFull&&now-playbackAt>=settings.RevealEndSeconds.Value)){
                Finish(editorReady?"editor ready":"timeline complete");
            }else if((!ended&&now-last>3)||now>settings.RevealEndSeconds.Value+20)Finish("timeout");
        }catch(Exception error){StartupLog.Write("reveal",error.GetType().Name+": "+error.Message);Finish("renderer ended");}}
        void Finish(string why){
            if(finishing)return;finishing=true;reason=why;
            StartupLog.Write("reveal","handoff media="+time.ToString("0.000000",CultureInfo.InvariantCulture)+" playbackMs="+((wall.Elapsed.TotalSeconds-playbackAt)*1000).ToString("0",CultureInfo.InvariantCulture)+" fade="+(settings.RevealFadeOutSeconds??0));
            try{reveal.Complete();
                if(preparationFailed&&DwmRevealHost.IsWindow(source))DwmRevealHost.Focus(source);
                if(!found||!DwmRevealHost.IsWindow(source)){
                    StartupLog.Write("reveal","No application window found; original app left running.");
                    if(missingWindow!=null)missingWindow();
                }
            }finally{
                fadeAt=wall.Elapsed.TotalSeconds;
                if((settings.RevealFadeOutSeconds??0)<=0){finished=true;Close();}else timer.Start();
            }
        }
        protected override void OnFormClosing(FormClosingEventArgs e){
            if(!finished&&!finishing){e.Cancel=true;Finish("user skipped");return;}
            base.OnFormClosing(e);
        }
        protected override void Dispose(bool disposing){if(disposing&&!resourcesDisposed){
            resourcesDisposed=true;
            timer.Stop();timer.Dispose();
            if(flash!=null)flash.Dispose();if(sweep!=null)sweep.Dispose();
            try{reveal.Abort();}finally{
                if(ready!=null){try{if(!ready.HasExited)ready.Kill();}catch{}ready.Dispose();ready=null;}
                if(media!=null){try{if(!media.HasExited){media.StandardInput.WriteLine("stop");media.StandardInput.Close();if(!media.WaitForExit(1500)){media.Kill();media.WaitForExit(1000);}}}catch{}media.Dispose();media=null;}
                StartupLog.Write("reveal","Embedded animation stopped: "+reason+".");
            }
        }base.Dispose(disposing);}
        void UpdateEffects(double t,int w,int h){
            double showAt=settings.RevealContentStartSeconds??settings.RevealWaitSeconds.Value;
            Rectangle rect=RevealTimeline.Frame(settings,t,w,h,screen);
            // If the decoder skips the exact switch frame, flash on the actual visibility
            // transition rather than silently omitting it. No delayed flash is replayed.
            if(flashAt<0&&t+.000001>=showAt)flashAt=wall.Elapsed.TotalSeconds;
            bool pulse=flashAt>=0&&wall.Elapsed.TotalSeconds-flashAt<(settings.RevealFlashSeconds??0);
            if(pulse){if(flash==null)flash=new EffectWindow(Color.White,.25){Text="CodexRevealFlash"};flash.Place(rect);StartupLog.Write("reveal","flash visible="+flash.Visible+" media="+t.ToString("0.000000",CultureInfo.InvariantCulture)+" duration="+settings.RevealFlashSeconds);}
            else if(flash!=null)flash.Hide();
            if(settings.RevealSweepStartSeconds.HasValue&&settings.RevealSweepEndSeconds.HasValue&&t>=settings.RevealSweepStartSeconds.Value&&t<settings.RevealSweepEndSeconds.Value&&settings.RevealSweepEndSeconds>settings.RevealSweepStartSeconds){
                if(sweep==null)sweep=new EffectWindow(Color.FromArgb(151,181,204),.055){Text="CodexRevealSweep"};
                double p=(t-settings.RevealSweepStartSeconds.Value)/(settings.RevealSweepEndSeconds.Value-settings.RevealSweepStartSeconds.Value);
                double sx=-rect.Width+p*rect.Width*3;
                float unit=(float)screen.Width/1280;
                using(var path=new System.Drawing.Drawing2D.GraphicsPath()){
                    path.AddPolygon(new[]{new PointF((float)sx,-rect.Y+screen.Y),new PointF((float)sx+70*unit,-rect.Y+screen.Y),new PointF((float)sx-180*unit,screen.Height-rect.Y+screen.Y),new PointF((float)sx-250*unit,screen.Height-rect.Y+screen.Y)});
                    var previous=sweep.Region;sweep.Region=new Region(path);if(previous!=null)previous.Dispose();
                }
                sweep.Place(rect);
            }else if(sweep!=null)sweep.Hide();
        }
        internal static bool Supports(LauncherSettings s){
            if(!RevealTimeline.IsEnabled(s))return false;
            try{return AssetImporter.Import(s.AssetPath).Kind=="video";}catch(Exception e){StartupLog.Write("reveal","disabled: "+e.Message);return false;}
        }
        internal static string Run(LauncherSettings settings,uint pid,IntPtr preferred,string folder,Action missingWindow){
            using(var splash=new RevealStartupWindow(settings,pid,preferred,folder,missingWindow)){
                // Application.Run(mainForm) tears down every WinForms window on this thread
                // when mainForm closes, including the preview's live source. Pump this bounded
                // session without owning the caller's WPF/WinForms application context.
                try{splash.PreparePlayer();while(!splash.IsDisposed){Application.DoEvents();System.Threading.Thread.Sleep(8);}}
                finally{splash.reveal.Abort();}
                return splash.reason;
            }
        }
        internal static void Preview(LauncherSettings settings,string folder){
            using(var bodyFont=new Font("Segoe UI",16))using(var inputFont=new Font("Microsoft YaHei UI",12))
            using(var demo=new Form{Text="Codex · 实时揭示预览（演示窗口）",Width=1100,Height=740,StartPosition=FormStartPosition.CenterScreen,BackColor=Color.FromArgb(24,24,24)})
            using(var list=new ListBox{Dock=DockStyle.Fill,BackColor=Color.FromArgb(24,24,24),ForeColor=Color.Gainsboro,BorderStyle=BorderStyle.None,Font=bodyFont})
            using(var edit=new TextBox{Dock=DockStyle.Bottom,Text="交接后可直接输入 · 这是演示窗口",Font=inputFont})
            using(var pulse=new Timer{Interval=250}){
                demo.Controls.Add(list);demo.Controls.Add(edit);
                list.Items.Add("CODEX  /  实时窗口预览");
                for(int i=0;i<80;i++)list.Items.Add("演示项目  "+(i+1).ToString("00"));
                pulse.Tick+=delegate{list.Items[0]="CODEX  /  "+DateTime.Now.ToString("HH:mm:ss.fff");list.TopIndex=(list.TopIndex+1)%60;};
                demo.Shown+=delegate{edit.Focus();};demo.Show();pulse.Start();
                string outcome=Run(settings,(uint)Process.GetCurrentProcess().Id,demo.Handle,folder,null);
                if(outcome=="editor ready"){
                    demo.Text="Codex · 实时揭示预览（Esc 返回设置）";demo.KeyPreview=true;
                    demo.KeyDown+=delegate(object sender,KeyEventArgs e){if(e.KeyCode==Keys.Escape){e.Handled=true;demo.Close();}};
                    Application.Run(demo);
                }
            }
        }
    }
}
