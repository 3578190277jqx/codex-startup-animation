using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace CodexStartup {
 public static class NativeWindowTheme {
  [DllImport("dwmapi.dll")]static extern int DwmSetWindowAttribute(IntPtr h,int attribute,ref int value,int size);
  public static void Apply(Window window){try{int dark=1;DwmSetWindowAttribute(new WindowInteropHelper(window).Handle,20,ref dark,4);}catch(DllNotFoundException){} }
 }
 public sealed class NativePreviewWindow:Window {
  [StructLayout(LayoutKind.Sequential)]struct NativePoint{public int X,Y;}
  [DllImport("user32.dll")]static extern bool ScreenToClient(IntPtr h,ref NativePoint p);
  readonly LauncherSettings settings;
  readonly Border stage=new Border{Background=new SolidColorBrush(Color.FromRgb(24,24,24))};
  readonly TextBlock status=new TextBlock{Foreground=new SolidColorBrush(Color.FromRgb(175,175,169)),VerticalAlignment=VerticalAlignment.Center};
  readonly DispatcherTimer tick=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(50)};
  readonly Stopwatch lifetime=new Stopwatch(),playback=new Stopwatch();
  Process host;bool done,canClose;string error,rendererError;
  public NativePreviewWindow(LauncherSettings value){
   settings=value;Title="Codex · 启动效果预览";Width=1040;Height=700;MinWidth=680;MinHeight=460;WindowStartupLocation=WindowStartupLocation.CenterOwner;
   Background=new SolidColorBrush(Color.FromRgb(24,24,24));Foreground=Brushes.White;FontFamily=new FontFamily("Segoe UI Variable, Microsoft YaHei UI");
   if(settings.Fullscreen){WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;WindowState=WindowState.Maximized;}
   var root=new Grid();root.RowDefinitions.Add(new RowDefinition{Height=new GridLength(1,GridUnitType.Star)});root.RowDefinitions.Add(new RowDefinition{Height=new GridLength(54)});Content=root;
   root.Children.Add(stage);var footer=new DockPanel{Margin=new Thickness(20,0,16,0)};Grid.SetRow(footer,1);root.Children.Add(footer);
   var close=new Button{Content="返回设置",Padding=new Thickness(16,6,16,6),Foreground=Brushes.White,Background=new SolidColorBrush(Color.FromRgb(48,48,48)),BorderThickness=new Thickness(0),VerticalAlignment=VerticalAlignment.Center};close.Click+=delegate{Finish();};DockPanel.SetDock(close,Dock.Right);footer.Children.Add(close);footer.Children.Add(status);
   Loaded+=OnLoaded;SourceInitialized+=delegate{NativeWindowTheme.Apply(this);};SizeChanged+=delegate{SendBounds();};LocationChanged+=delegate{SendBounds();};
   PreviewKeyDown+=delegate(object sender,KeyEventArgs e){if(e.Key==Key.Escape){e.Handled=true;Finish();}};
   Closing+=delegate(object sender,CancelEventArgs e){if(!canClose){e.Cancel=true;Finish();}};
   tick.Tick+=delegate{
    SendBounds();if(done)return;
    if(host!=null&&host.HasExited){error=host.ExitCode==0?null:(rendererError??"动画无法播放，请检查素材；场景壁纸还需要 Wallpaper Engine。");Finish();return;}
    if(lifetime.Elapsed.TotalSeconds>15&&!playback.IsRunning){error="播放器准备超时，请检查素材及 Wallpaper Engine。";Finish();return;}
    double left=Math.Max(0,settings.DurationSeconds-playback.Elapsed.TotalSeconds);
    status.Text=playback.IsRunning?"启动效果预览   /   "+left.ToString("0.0")+" 秒   /   Esc 返回":"正在准备壁纸…   /   Esc 返回";
    if(playback.IsRunning&&left<=0)Finish();
   };
  }
  static string Quote(string value){if(value.IndexOfAny(new char[]{'"','\r','\n'})>=0)throw new ArgumentException("文件路径无效。");return "\""+value+"\"";}
  void OnLoaded(object sender,RoutedEventArgs e){
   try{
    var start=new ProcessStartInfo(Path.Combine(Path.GetDirectoryName(typeof(NativePreviewWindow).Assembly.Location),"CodexEmbeddedHost.exe"),new WindowInteropHelper(this).Handle.ToInt64()+" "+Quote(String.IsNullOrEmpty(settings.AssetPath)?"--builtin":settings.AssetPath)+" "+Quote(settings.EnginePath??"")+" "+(settings.Muted?"mute":"sound")){UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden,RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true};
    host=Process.Start(start);host.ErrorDataReceived+=delegate(object s,DataReceivedEventArgs output){if(output.Data!=null){rendererError=output.Data;StartupLog.Write("preview-error",output.Data);}};host.OutputDataReceived+=delegate(object s,DataReceivedEventArgs output){if(output.Data=="surface-ready")Dispatcher.BeginInvoke(new Action(delegate{if(!done)playback.Start();}));};host.BeginOutputReadLine();host.BeginErrorReadLine();lifetime.Start();SendBounds();tick.Start();
   }catch(Exception ex){error=ex.Message;Finish();}
  }
  void SendBounds(){
   if(done||host==null||host.HasExited||stage.ActualWidth<=0)return;
   try{
    var p=stage.PointToScreen(new Point(0,0));NativePoint point=new NativePoint{X=(int)p.X,Y=(int)p.Y};ScreenToClient(new WindowInteropHelper(this).Handle,ref point);
    var dpi=PresentationSource.FromVisual(this).CompositionTarget.TransformToDevice;
    host.StandardInput.WriteLine(point.X+","+point.Y+","+(int)(stage.ActualWidth*dpi.M11)+","+(int)(stage.ActualHeight*dpi.M22));host.StandardInput.Flush();
   }catch(IOException){}catch(InvalidOperationException){}
  }
  async void Finish(){
   if(done)return;done=true;tick.Stop();status.Text="正在返回设置…";
   if(host!=null){var process=host;await Task.Run(delegate{
    try{if(!process.HasExited){process.StandardInput.WriteLine("stop");process.StandardInput.Close();if(!process.WaitForExit(3000)){process.Kill();process.WaitForExit(1000);}}}catch(InvalidOperationException){}catch(IOException){}finally{process.Dispose();}
   });}
   canClose=true;Close();if(error!=null)MessageBox.Show(Owner,error,"启动效果预览",MessageBoxButton.OK,MessageBoxImage.Information);
  }
 }
}
