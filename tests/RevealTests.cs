using System;
using System.Collections;
using System.Drawing;
using System.Reflection;
using System.Web.Script.Serialization;
using CodexStartup;

class RevealTests {
 static int checks;
 static void Check(bool ok,string name){if(!ok)throw new Exception(name);checks++;}
 static int Main(){try{
  var serializer=new JavaScriptSerializer();
  var settings=serializer.Deserialize<LauncherSettings>("{\"RevealWaitSeconds\":11.3,\"RevealStartSeconds\":12.7,\"RevealEndSeconds\":13.65,\"ScreenKeyframes\":[{\"t\":0,\"rect\":[100,200,400,300]},{\"t\":12.7,\"rect\":[100,200,400,300]},{\"t\":13.65,\"rect\":[0,0,1920,1080]}]}");
  // Missing members must fail as a feature gap, rather than fail test compilation.
  Type timeline=typeof(LauncherSettings).Assembly.GetType("CodexStartup.RevealTimeline");
  Check(timeline!=null,"Reveal timeline/config support is missing");
  MethodInfo valid=timeline.GetMethod("IsEnabled");
  Check((bool)valid.Invoke(null,new object[]{settings}),"valid opt-in config disabled");
  Check(!(bool)valid.Invoke(null,new object[]{new LauncherSettings()}),"legacy settings enabled reveal");
  var invalid=serializer.Deserialize<LauncherSettings>(serializer.Serialize(settings).Replace("13.65","10"));
  Check(!(bool)valid.Invoke(null,new object[]{invalid}),"reversed time accepted");
  var noFields=serializer.Deserialize<LauncherSettings>("{\"ScreenKeyframes\":[{\"t\":0,\"rect\":[0,0,1,1]}]}");
  Check(!(bool)valid.Invoke(null,new object[]{noFields}),"removing Reveal fields must disable feature");
  MethodInfo frame=timeline.GetMethod("Frame");
  var screen=new Rectangle(-1920,0,2400,1350);
  Rectangle start=(Rectangle)frame.Invoke(null,new object[]{settings,12.7,1920,1080,screen});
  Check(start==new Rectangle(-1795,250,500,375),"125% physical mapping / negative monitor origin");
  settings.RevealEasing="cubic"; // Explicit rollback retains the old midpoint fixture.
  Rectangle mid=(Rectangle)frame.Invoke(null,new object[]{settings,13.175,1920,1080,screen});
  Check(Math.Abs(mid.X+1858)<=1&&mid.Y==125&&mid.Width==1450,"cubic midpoint mapping");
  Rectangle end=(Rectangle)frame.Invoke(null,new object[]{settings,99.0,1920,1080,new Rectangle(0,0,2880,1620)});
  Check(end==new Rectangle(0,0,2880,1620),"150% final rectangle");
  var badRect=serializer.Deserialize<LauncherSettings>(serializer.Serialize(settings).Replace("400,300","-4,300"));
  Check(!(bool)valid.Invoke(null,new object[]{badRect}),"negative frame dimensions accepted");
  Check((bool)valid.Invoke(null,new object[]{serializer.Deserialize<LauncherSettings>(serializer.Serialize(settings))}),"settings roundtrip lost opt-in");
  var normalize=typeof(SettingsStore).GetMethod("Normalize",BindingFlags.NonPublic|BindingFlags.Static);
  var normalized=(LauncherSettings)normalize.Invoke(null,new object[]{settings});
  Check((bool)valid.Invoke(null,new object[]{normalized}),"saving unrelated settings drops reveal fields");
  Console.WriteLine("PASS reveal config/geometry "+checks);return 0;
 }catch(Exception e){Console.Error.WriteLine("FAIL "+e.GetBaseException().Message);return 1;}}
}
