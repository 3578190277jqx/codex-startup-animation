using System;
using System.Reflection;
using DragonCodexBoot;
class DragonPlacementTests {
 static int checks;
 static void Check(bool ok,string text){if(!ok)throw new Exception(text);checks++;}
 static int Main(){try{
  var compute=typeof(DragonPlayerViewport).GetMethod("ComputeBounds");
  Check(compute!=null,"No placement calculation accounts for per-side frame margins");
  foreach(var area in new[]{new Bounds(0,0,1920,1032),new Bounds(0,40,1920,1040),new Bounds(-2560,0,2560,1392),new Bounds(1920,-1440,2560,1392),new Bounds(0,0,1366,728),new Bounds(0,0,3840,2112)})
  foreach(var frame in new[]{new[]{8,31,8,8},new[]{0,0,0,0},new[]{12,47,12,12}}){
   var b=(Bounds)compute.Invoke(null,new object[]{area,frame[0],frame[1],frame[2],frame[3]});
   int x=b.Left-frame[0],y=b.Top-frame[1],w=b.Width+frame[0]+frame[2],h=b.Height+frame[1]+frame[3];
   Check(x>=area.Left&&y>=area.Top&&x+w<=area.Right&&y+h<=area.Bottom,"Outer window falls outside taskbar work area");
   Check(Math.Abs((x*2+w)-(area.Left*2+area.Width))<=1&&Math.Abs((y*2+h)-(area.Top*2+area.Height))<=1,"Outer window is not centered in work area");
   Check(Math.Abs(b.Width-b.Height*16.0/9)<=1.8&&b.Width<=1920&&b.Height<=1080,"Video aspect/size changed");
  }
  Console.WriteLine("PASS Dragon placement "+checks);return 0;
 }catch(Exception e){Console.Error.WriteLine("FAIL "+e.GetBaseException().Message);return 1;}}
}
