using System;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace CodexStartup {
    internal static class Program {
        [STAThread]
        static int Main(string[] args) {
            if(args.Length==2 && args[0]=="--export") { Export(args[1]);return 0; }
            bool preferences=Array.IndexOf(args,"--settings")>=0;
            bool preview=Array.IndexOf(args,"--preview")>=0;
            bool acquired;
            using(Mutex mutex=new Mutex(true,"Local\\CodexStartup-"+(preferences?"Settings":"Playback"),out acquired)) {
                if(!acquired)return 0;
                try {
                    LauncherSettings settings=SettingsStore.Load();
                    for(int i=0;i<args.Length;i++) {
                        if(args[i]=="--asset" && i+1<args.Length)settings.AssetPath=args[++i];
                        else if(args[i]=="--builtin")settings.AssetPath="";
                        else if(args[i]=="--duration" && i+1<args.Length) {
                            double seconds=Double.Parse(args[++i],CultureInfo.InvariantCulture);
                            settings.DurationSeconds=Double.IsNaN(seconds)||Double.IsInfinity(seconds)?3:Math.Max(1,Math.Min(20,seconds));
                        }
                        else if(args[i]=="--fullscreen")settings.Fullscreen=true;
                        else if(args[i]=="--windowed")settings.Fullscreen=false;
                    }
                    Application app=new Application();
                    app.Run(preferences?(Window)new SettingsWindow():new PlaybackWindow(settings,preview));
                    return 0;
                } catch(Exception ex) {
                    MessageBox.Show(ex.Message,"Codex 启动动画",MessageBoxButton.OK,MessageBoxImage.Error);return 1;
                } finally { mutex.ReleaseMutex(); }
            }
        }

        static void Export(string directory) {
            Directory.CreateDirectory(directory);
            for(int i=0;i<72;i++) {
                SplashVisual visual=new SplashVisual { TimeSeconds=i/30.0 };
                visual.Measure(new Size(620,380));visual.Arrange(new Rect(0,0,620,380));visual.UpdateLayout();
                RenderTargetBitmap target=new RenderTargetBitmap(620,380,96,96,PixelFormats.Pbgra32);target.Render(visual);
                PngBitmapEncoder encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(target));
                using(FileStream file=File.Create(Path.Combine(directory,"frame-"+i.ToString("D3")+".png"))) encoder.Save(file);
            }
        }
    }
}
