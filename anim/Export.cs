using System;
using System.Collections.Generic;
using System.IO;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
class ExportStartupAuthor {
 [STAThread]static int Main(string[] args){
  if(args.Length!=2)return 2;string author=Path.GetFullPath(args[0]),output=Path.GetFullPath(args[1]);Directory.CreateDirectory(output);
  int result=1;bool started=false;var json=new JavaScriptSerializer{MaxJsonLength=32*1024*1024};
  using(var form=new Form{Text="Codex · deterministic 183-frame export",Width=980,Height=620})
  using(var view=new WebView2{Dock=DockStyle.Fill})using(var timeout=new Timer{Interval=120000}){
   form.Controls.Add(view);timeout.Tick+=delegate{Console.Error.WriteLine("Author export timed out.");form.Close();};timeout.Start();
   form.Shown+=async delegate{try{
    var env=await CoreWebView2Environment.CreateAsync(null,Path.Combine(Path.GetTempPath(),"codex-deterministic-author-software-profile"),new CoreWebView2EnvironmentOptions("--disable-accelerated-video-decode"));await view.EnsureCoreWebView2Async(env);
    var core=view.CoreWebView2;core.Settings.AreDevToolsEnabled=false;core.Settings.AreDefaultContextMenusEnabled=false;
    core.SetVirtualHostNameToFolderMapping("codex-author.local",author,CoreWebView2HostResourceAccessKind.DenyCors);
    core.NavigationStarting+=delegate(object sender,CoreWebView2NavigationStartingEventArgs e){if(!e.Uri.StartsWith("https://codex-author.local/",StringComparison.OrdinalIgnoreCase))e.Cancel=true;};
    core.WebMessageReceived+=async delegate(object sender,CoreWebView2WebMessageReceivedEventArgs e){try{
     var value=json.Deserialize<Dictionary<string,string>>(e.TryGetWebMessageAsString());string name=value["name"],data=value["data"];
     if(name=="ready"&&!started){started=true;await core.ExecuteScriptAsync("Author.exportAll().catch(e=>chrome.webview.postMessage(JSON.stringify({name:'error',data:e.stack||e.message})))");return;}
     if(name=="error"){Console.Error.WriteLine(data);form.Close();return;}
     if(name=="done"){Console.WriteLine("Exported 183 VP9 frames: "+data+" bytes");result=0;form.Close();return;}
     if(name=="diagnostic"){Console.WriteLine(data);return;}
     if(name!=Path.GetFileName(name)||name.IndexOfAny(Path.GetInvalidFileNameChars())>=0)throw new IOException("Unsafe author output name");
     string path=Path.Combine(output,name);
     if(data.StartsWith("data:"))File.WriteAllBytes(path,Convert.FromBase64String(data.Substring(data.IndexOf(',')+1)));
     else File.WriteAllText(path,data,new System.Text.UTF8Encoding(false));
    }catch(Exception failure){Console.Error.WriteLine(failure);form.Close();}};
    core.Navigate("https://codex-author.local/author.html");
   }catch(Exception failure){Console.Error.WriteLine(failure);form.Close();}};
   Application.Run(form);return result;
  }
 }
}
