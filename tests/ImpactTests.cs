using System;
using System.Drawing;
using System.Reflection;
using System.Web.Script.Serialization;
using CodexStartup;
class ImpactTests{
 static int checks;static void Check(bool ok,string name){if(!ok)throw new Exception(name);checks++;}
 static void Set(LauncherSettings s,string name,object value){var p=s.GetType().GetProperty(name);Check(p!=null,"Missing "+name);p.SetValue(s,value,null);}
 static double Ease(double t,string kind){var m=typeof(RevealTimeline).GetMethod("Ease",new[]{typeof(double),typeof(string)});Check(m!=null,"Configurable easing is missing");return (double)m.Invoke(null,new object[]{t,kind});}
 static int Main(){try{
  var s=new LauncherSettings{RevealWaitSeconds=.62,RevealStartSeconds=2,RevealEndSeconds=3.05,
   ScreenKeyframes=new System.Collections.Generic.List<ScreenKeyframe>{new ScreenKeyframe{t=0,rect=new double[]{0,0,1280,720}},new ScreenKeyframe{t=1,rect=new double[]{320,180,640,360}},new ScreenKeyframe{t=2,rect=new double[]{256,144,768,432}}}};
  var quarter=RevealTimeline.Frame(s,.25,1280,720,new Rectangle(0,0,1280,720));
  Check(quarter==new Rectangle(80,45,1120,630),"Tracking applies a second easing instead of linear interpolation");
  Check(Math.Abs(Ease(.4,"expo")-.9375)<.000001,"Expo displacement incorrect");
  Check(Ease(0,"expo")==0&&Ease(1,"expo")==1,"Expo endpoints incorrect");
  Check(Math.Abs(Ease(.25,"cubic")-.0625)<.000001,"Cubic rollback missing");
  Check(Math.Abs(RevealTimeline.Ease(.4)-.9375)<.000001,"Default is not expo");
  Set(s,"RevealEasing","cubic");Set(s,"RevealFadeOutSeconds",.25);
  var normalized=(LauncherSettings)typeof(SettingsStore).GetMethod("Normalize",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{s});
  Check((string)normalized.GetType().GetProperty("RevealEasing").GetValue(normalized,null)=="cubic","Save lost easing");
  Check(Convert.ToDouble(normalized.GetType().GetProperty("RevealFadeOutSeconds").GetValue(normalized,null))==.25,"Save lost fade");
  var json=new JavaScriptSerializer().Serialize(normalized);Check(json.Contains("RevealEasing"),"JSON roundtrip lost fields");
  Console.WriteLine("PASS impact easing/tracking/config "+checks);return 0;
 }catch(Exception e){Console.Error.WriteLine("FAIL "+e.GetBaseException().Message);return 1;}}
}
