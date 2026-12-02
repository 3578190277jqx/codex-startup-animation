using System;
using System.Drawing;
using System.IO;
using System.Web.Script.Serialization;
using CodexStartup;
class AuthorGeometryTests{
 public class Manifest:LauncherSettings{public double[][] rects{get;set;}public long[] pts{get;set;}}
 static int Main(){try{
  string path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"anim","out","manifest.json");
  var s=new JavaScriptSerializer{MaxJsonLength=1024*1024}.Deserialize<Manifest>(File.ReadAllText(path));
  double max=0;
  for(int i=38;i<183;i++){
   var actual=RevealTimeline.Frame(s,s.pts[i]/1000000.0,1280,720,new Rectangle(0,0,1280,720));
   int[] values={actual.X,actual.Y,actual.Width,actual.Height};
   for(int j=0;j<4;j++)max=Math.Max(max,Math.Abs(values[j]-Math.Round(s.rects[i][j])));
   if(i>=179&&actual!=new Rectangle(0,0,1280,720))throw new Exception("Final four runtime frames not full screen");
  }
  if(max>1)throw new Exception("Runtime/export geometry drift: "+max);
  Console.WriteLine("PASS all 145 registered author/runtime frames: max rounded drift="+max+"px");return 0;
 }catch(Exception e){Console.Error.WriteLine("FAIL "+e);return 1;}}
}
