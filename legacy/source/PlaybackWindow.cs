using System;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Drawing = System.Drawing;
using Imaging = System.Drawing.Imaging;

namespace CodexStartup {
    public sealed class PlaybackWindow : Window {
        readonly LauncherSettings settings;
        readonly bool preview;
        readonly DispatcherTimer timer = new DispatcherTimer();
        readonly Stopwatch clock = new Stopwatch();
        readonly string engineWindowName = "CodexStartup-" + Guid.NewGuid().ToString("N");
        AssetInfo asset;
        SplashVisual splash;
        Image image;
        TextBlock message;
        Drawing.Image gif;
        int frameCount, gifIndex;
        int[] frameDelays;
        double nextFrame, startedAt = -1, commandAt = -1, sendAfter, failAt = -1;
        IntPtr engineWindow;
        bool done, commandSent, cleaned;

        public PlaybackWindow(LauncherSettings value, bool isPreview) {
            settings=value; preview=isPreview;
            Title="Codex 启动动画"; WindowStyle=WindowStyle.None; ResizeMode=ResizeMode.NoResize;
            if(String.IsNullOrEmpty(settings.AssetPath) && !settings.Fullscreen) { AllowsTransparency=true; }
            ShowInTaskbar=false; WindowStartupLocation=WindowStartupLocation.CenterScreen;
            Background=AllowsTransparency?Brushes.Transparent:new SolidColorBrush(Color.FromRgb(16,21,30));
            Width=620; Height=380; Topmost=true;
            if (!String.IsNullOrEmpty(settings.AssetPath)) {
                Width=Math.Min(960,SystemParameters.WorkArea.Width); Height=Math.Min(600,SystemParameters.WorkArea.Height);
            }
            if (settings.Fullscreen) {
                WindowStartupLocation=WindowStartupLocation.Manual; Left=0;Top=0;
                Width=SystemParameters.PrimaryScreenWidth;Height=SystemParameters.PrimaryScreenHeight;
            }
            Loaded+=OnLoaded; Closed+=delegate { Cleanup(); };
            PreviewKeyDown+=delegate(object sender,KeyEventArgs e) { if(e.Key==Key.Escape) { e.Handled=true; Finish(); } };
            timer.Interval=TimeSpan.FromMilliseconds(16);timer.Tick+=Tick;
        }

        void OnLoaded(object sender,RoutedEventArgs e) {
            clock.Start(); timer.Start();
            try {
                if (String.IsNullOrEmpty(settings.AssetPath)) {
                    splash=new SplashVisual { ReducedMotion=!SystemParameters.ClientAreaAnimation };
                    Content=new Viewbox { Child=splash, Stretch=Stretch.Uniform };
                    startedAt=0;
                    return;
                }
                asset=AssetImporter.Import(settings.AssetPath);
                if (asset.Kind=="gif" || asset.Kind=="image") {
                    image=new Image { Stretch=Stretch.UniformToFill };
                    Grid grid=new Grid { ClipToBounds=true };grid.Children.Add(image);
                    Border footer=new Border { Background=new SolidColorBrush(Color.FromArgb(145,8,12,18)), VerticalAlignment=VerticalAlignment.Bottom, Padding=new Thickness(20,12,20,12) };
                    footer.Child=new TextBlock { Text="Codex   /   Esc 跳过", Foreground=Brushes.White,FontSize=13, HorizontalAlignment=HorizontalAlignment.Right };
                    grid.Children.Add(footer);Content=grid;
                    if(asset.Kind=="gif") OpenGif(asset.ContentPath);
                    else { image.Source=LoadBitmap(asset.ContentPath); }
                    startedAt=clock.Elapsed.TotalSeconds;
                } else {
                    ShowStatus("正在打开壁纸", asset.Title + "\nEsc 跳过");
                    if(String.IsNullOrEmpty(settings.EnginePath)) settings.EnginePath=WallpaperDiscovery.FindEngineExecutable();
                    if(String.IsNullOrEmpty(settings.EnginePath)) throw new InvalidOperationException("没有找到 Wallpaper Engine。请在动画设置中定位它。");
                    bool running=Process.GetProcessesByName(Path.GetFileNameWithoutExtension(settings.EnginePath)).Length>0;
                    if(!running) { Native.Engine(settings.EnginePath,"");sendAfter=1.8; }
                    else sendAfter=0.1;
                }
            } catch(Exception ex) { Fail(ex); }
        }

        void ShowStatus(string heading,string detail) {
            Background=new SolidColorBrush(Color.FromRgb(16,21,30));
            StackPanel text=new StackPanel { VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center,MaxWidth=560 };
            text.Children.Add(new TextBlock { Text=heading, FontSize=30, Foreground=Brushes.White, Margin=new Thickness(0,0,0,16),TextAlignment=TextAlignment.Center });
            message=new TextBlock { Text=detail, Foreground=new SolidColorBrush(Color.FromRgb(177,191,211)), FontSize=15, TextWrapping=TextWrapping.Wrap, TextAlignment=TextAlignment.Center };
            text.Children.Add(message);Content=text;
        }

        void Tick(object sender,EventArgs e) {
            if(done)return;
            try {
                double now=clock.Elapsed.TotalSeconds;
                IntPtr foreground=Native.GetForegroundWindow();
                if((foreground==new WindowInteropHelper(this).Handle || (engineWindow!=IntPtr.Zero && foreground==engineWindow)) && (Native.GetAsyncKeyState(0x1B)&0x8000)!=0) { Finish();return; }
                if(failAt>=0) { if(now-failAt>1.6)Finish();return; }
                if(splash!=null) splash.TimeSeconds=(now-startedAt)/settings.DurationSeconds*2.4;
                if(gif!=null && now>=nextFrame) { gifIndex=(gifIndex+1)%frameCount;DrawGif();nextFrame=now+frameDelays[gifIndex]/1000.0; }
                if(asset!=null && asset.Kind!="gif" && asset.Kind!="image") {
                    if(!commandSent && now>=sendAfter) {
                        Point origin=PointToScreen(new Point(0,0));
                        Matrix matrix=PresentationSource.FromVisual(this).CompositionTarget.TransformToDevice;
                        string args=EngineCommands.Open(asset.SourcePath,engineWindowName,(int)origin.X,(int)origin.Y,(int)(ActualWidth*matrix.M11),(int)(ActualHeight*matrix.M22));
                        Native.Engine(settings.EnginePath,args);commandSent=true;commandAt=now;
                    }
                    if(commandSent && engineWindow==IntPtr.Zero) {
                        IntPtr found=Native.FindWindow(null,engineWindowName);
                        if(found!=IntPtr.Zero && Native.IsWindowVisible(found)) {
                            engineWindow=found;startedAt=now;
                            Native.SetWindowPos(engineWindow,new IntPtr(-1),0,0,0,0,0x0001|0x0002|0x0010);
                            Topmost=false;Opacity=0;
                        } else if(now-commandAt>12) { throw new InvalidOperationException("Wallpaper Engine 没有打开动画窗口。请确认它已启动且壁纸可以正常播放。"); }
                    }
                    if(engineWindow!=IntPtr.Zero && !Native.IsWindow(engineWindow)) { Finish();return; }
                }
                if(startedAt>=0 && now-startedAt>=settings.DurationSeconds) Finish();
            } catch(Exception ex) { Fail(ex); }
        }

        void Fail(Exception ex) {
            failAt=clock.Elapsed.TotalSeconds;
            Opacity=1;Topmost=true;
            ShowStatus("动画暂时无法播放",ex.Message + (preview ? "\n即将返回设置。" : "\n即将继续打开 Codex。"));
            try { string dir=Path.GetDirectoryName(SettingsStore.FilePath); Directory.CreateDirectory(dir);File.WriteAllText(Path.Combine(dir,"last-error.txt"),DateTime.Now+"\r\n"+ex); } catch { }
        }

        void Finish() {
            if(done)return;done=true;Cleanup();
            try { if(!preview) Native.ActivateCodex(); }
            catch(Exception ex) { MessageBox.Show("无法激活 Codex。请确认桌面应用仍已安装。\n\n"+ex.Message,"Codex 启动器",MessageBoxButton.OK,MessageBoxImage.Error); }
            Close();
        }

        void Cleanup() {
            if(cleaned)return;cleaned=true;timer.Stop();
            if(commandSent) {
                try { Native.Engine(settings.EnginePath,EngineCommands.Close(engineWindowName)); }
                catch { if(engineWindow!=IntPtr.Zero) Native.PostMessage(engineWindow,0x0010,IntPtr.Zero,IntPtr.Zero); }
            }
            if(gif!=null) { gif.Dispose();gif=null; }
        }

        void OpenGif(string path) {
            gif=Drawing.Image.FromFile(path);frameCount=gif.GetFrameCount(Imaging.FrameDimension.Time);frameDelays=new int[frameCount];
            byte[] delay=null;try {delay=gif.GetPropertyItem(0x5100).Value;} catch(ArgumentException) { }
            for(int i=0;i<frameCount;i++)frameDelays[i]=(delay!=null && delay.Length>=(i+1)*4)?Math.Max(20,BitConverter.ToInt32(delay,i*4)*10):100;
            DrawGif();nextFrame=clock.Elapsed.TotalSeconds+frameDelays[0]/1000.0;
        }

        void DrawGif() {
            gif.SelectActiveFrame(Imaging.FrameDimension.Time,gifIndex);
            using(MemoryStream data=new MemoryStream()) {
                gif.Save(data,Imaging.ImageFormat.Png);data.Position=0;
                BitmapImage bitmap=new BitmapImage();bitmap.BeginInit();bitmap.CacheOption=BitmapCacheOption.OnLoad;bitmap.StreamSource=data;bitmap.EndInit();bitmap.Freeze();image.Source=bitmap;
            }
        }

        internal static BitmapImage LoadBitmap(string path) {
            BitmapImage bitmap=new BitmapImage();bitmap.BeginInit();bitmap.CacheOption=BitmapCacheOption.OnLoad;bitmap.UriSource=new Uri(path);bitmap.EndInit();bitmap.Freeze();return bitmap;
        }
    }
}
