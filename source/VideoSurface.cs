using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Web.Script.Serialization;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace CodexStartup {
 internal sealed class VideoSurface:EmbeddedSurface {
  readonly WebView2 player=new WebView2();
  readonly string file;readonly bool muted,revealMode;
  internal bool HasFrame;internal string Error;
  internal async void Play(){try{if(player.CoreWebView2!=null)await player.CoreWebView2.ExecuteScriptAsync("document.getElementById('v').play().catch(e=>chrome.webview.postMessage('media-error:'+e.name))");}catch(Exception e){Error=e.Message;}}
  public VideoSurface(IntPtr parent,string path,bool silent,bool reveal=false):base(parent){
   file=path;muted=silent;revealMode=reveal;player.Dock=DockStyle.Fill;player.DefaultBackgroundColor=Color.FromArgb(24,24,24);player.AllowExternalDrop=false;Controls.Add(player);
  }
  internal async void Prepare(){
   try{
    StartupLog.Write("video","initializing");
    string profile=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"CodexStartup",revealMode?"RevealMediaProfile":"MediaProfile");
    // This host's hardware VP9 decoder fails on a valid WebCodecs stream. The isolated
    // reveal player uses software decode; the original app and legacy media profile do not change.
    string options="--autoplay-policy=no-user-gesture-required"+(revealMode?" --disable-accelerated-video-decode":"");
    var env=await CoreWebView2Environment.CreateAsync(null,profile,new CoreWebView2EnvironmentOptions(options));
    StartupLog.Write("video","environment ready");
    if(IsDisposed)return;
    await player.EnsureCoreWebView2Async(env);if(IsDisposed)return;
    StartupLog.Write("video","browser ready");
    var core=player.CoreWebView2;core.Settings.AreDefaultContextMenusEnabled=false;core.Settings.AreDevToolsEnabled=false;core.Settings.IsStatusBarEnabled=false;core.Settings.IsZoomControlEnabled=false;core.Settings.AreDefaultScriptDialogsEnabled=false;
    core.SetVirtualHostNameToFolderMapping("codex-media.local",Path.GetDirectoryName(file),CoreWebView2HostResourceAccessKind.DenyCors);
    core.NewWindowRequested+=delegate(object sender,CoreWebView2NewWindowRequestedEventArgs e){e.Handled=true;};
    core.NavigationStarting+=delegate(object sender,CoreWebView2NavigationStartingEventArgs e){StartupLog.Write("video","navigation "+e.Uri.Substring(0,Math.Min(65,e.Uri.Length)));if(!e.Uri.StartsWith("about:blank",StringComparison.OrdinalIgnoreCase)&&!e.Uri.StartsWith("data:text/html",StringComparison.OrdinalIgnoreCase))e.Cancel=true;};
    core.NavigationCompleted+=delegate(object sender,CoreWebView2NavigationCompletedEventArgs e){StartupLog.Write("video","navigation success="+e.IsSuccess+" status="+e.WebErrorStatus);};
    core.WebMessageReceived+=async delegate(object sender,CoreWebView2WebMessageReceivedEventArgs e){
     string message=e.TryGetWebMessageAsString();
     if(message.StartsWith("media-time:")||message.StartsWith("media-duration:")||message=="media-ended"){Console.WriteLine(message);Console.Out.Flush();return;}
     StartupLog.Write("video",message);
     if(message=="decoded-frame"){HasFrame=true;Console.WriteLine("media-frame:1");Console.Out.Flush();}
     if(message=="decoded-frames:2"){
      HasFrame=true;Console.WriteLine("media-frame:2");Console.Out.Flush();
      string capture=Environment.GetEnvironmentVariable("CODEX_STARTUP_CAPTURE_PATH");
      if(!String.IsNullOrEmpty(capture))try{using(var fileStream=File.Create(capture))await core.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,fileStream);}catch(Exception failure){StartupLog.Write("capture",failure.Message);}
     }
     else if(message.StartsWith("media-error:"))Error="视频解码失败（"+message.Substring(12)+"），请更换 MP4 或 WebM 文件。";
    };
    string url="https://codex-media.local/"+Uri.EscapeDataString(Path.GetFileName(file));
    string literal=new JavaScriptSerializer().Serialize(url);
    string timing=revealMode?"const stamp=t=>post('media-time:'+(typeof t==='number'?t:v.currentTime)+','+v.videoWidth+','+v.videoHeight);function tick(now,meta){stamp(meta.mediaTime);v.requestVideoFrameCallback(tick)}v.addEventListener('loadedmetadata',()=>post('media-duration:'+v.duration));v.addEventListener('loadeddata',()=>{stamp(0);if(v.requestVideoFrameCallback)v.requestVideoFrameCallback(tick);else setInterval(()=>stamp(),16)});v.addEventListener('ended',()=>{stamp();post('media-ended')});":"";
    core.NavigateToString("<!doctype html><meta charset='utf-8'><meta http-equiv='Content-Security-Policy' content=\"default-src 'none'; media-src https://codex-media.local; script-src 'unsafe-inline'; style-src 'unsafe-inline'\"><style>html,body{margin:0;width:100%;height:100%;overflow:hidden;background:#181818}video{width:100%;height:100%;object-fit:"+(revealMode?"fill":"cover")+";display:block;pointer-events:none}</style><video id='v' "+(revealMode?"preload='auto' ":"autoplay loop ")+"playsinline "+(muted?"muted":"")+"></video><script>const v=document.getElementById('v');const post=s=>chrome.webview.postMessage(s);let count=0,reported=false;function frame(){if(reported)return;if(++count>=2){reported=true;post('decoded-frames:2')}else v.requestVideoFrameCallback(frame)}v.addEventListener('loadeddata',()=>{try{const c=document.createElement('canvas');c.width=c.height=8;c.getContext('2d').drawImage(v,0,0,8,8);post('decoded-frame')}catch(e){post('media-error:'+e.name)}});v.addEventListener('playing',()=>{if(v.requestVideoFrameCallback)v.requestVideoFrameCallback(frame);else{let start=v.currentTime;const t=setInterval(()=>{if(v.currentTime>start+.05){clearInterval(t);post('decoded-frames:2')}},30)}});"+timing+"v.addEventListener('error',()=>post('media-error:'+(v.error?v.error.code:'unknown')));v.src="+literal+";"+(revealMode?"v.load();":"v.play().catch(e=>post('media-error:'+e.name));")+"</script>");
   }catch(Exception error){StartupLog.Write("video",error.GetType().Name+": "+error.Message);if(!IsDisposed)Error="无法初始化内置视频播放器："+error.Message;}
  }
  protected override void Dispose(bool disposing){if(disposing)player.Dispose();base.Dispose(disposing);}
 }
}
