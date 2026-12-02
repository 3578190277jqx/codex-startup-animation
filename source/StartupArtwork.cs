using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace CodexStartup {
 public static class StartupArtwork {
  static readonly PointF[] Mark={new PointF(-52,-30),new PointF(-18,0),new PointF(-52,30),new PointF(6,30),new PointF(44,30)};
  static double Clamp(double x){return Math.Max(0,Math.Min(1,x));}
  public static double Ease(double x){x=Clamp(x);return 1-Math.Pow(1-x,3);}
  static PointF Target(int i){int segment=i%3;float p=(i/3)/25f;return segment==0?Lerp(Mark[0],Mark[1],p):segment==1?Lerp(Mark[1],Mark[2],p):Lerp(Mark[3],Mark[4],p);}
  static PointF Lerp(PointF a,PointF b,float t){return new PointF(a.X+(b.X-a.X)*t,a.Y+(b.Y-a.Y)*t);}
  public static void Paint(Graphics g,Rectangle area,double seconds,bool reduced){
   if(area.Width<=0||area.Height<=0)return;
   var state=g.Save();g.Clear(Color.FromArgb(24,24,24));g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
   float scale=Math.Max(.35f,Math.Min(area.Width/960f,area.Height/600f));
   g.TranslateTransform(area.Left+area.Width/2f,area.Top+area.Height/2f-24*scale);g.ScaleTransform(scale,scale);
   double t=reduced?3:seconds;
   using(var ellipse=new GraphicsPath()){
    ellipse.AddEllipse(-360,-265,720,530);using(var wash=new PathGradientBrush(ellipse)){wash.CenterColor=Color.FromArgb(30,37,32);wash.SurroundColors=new[]{Color.FromArgb(24,24,24)};g.FillPath(wash,ellipse);}
   }
   for(int y=-11;y<=10;y++)for(int x=-17;x<=17;x++){
    double distance=Math.Sqrt(x*x+y*y);int alpha=(int)(Math.Max(0,17-distance)*1.4);if(alpha<1)continue;
    using(var ink=new SolidBrush(Color.FromArgb(alpha,155,175,161)))g.FillEllipse(ink,x*24-.6f,y*24-.6f,1.2f,1.2f);
   }
   if(!reduced&&t<2)for(int i=0;i<312;i++){
    double delay=(i%13)*.022;double p=Ease((t-delay)/1.5);PointF end=Target(i%78);double angle=i*2.3999632297;double radius=235+(i%11)*18;
    double bend=Math.Sin(p*Math.PI)*.15;double a=angle+bend;
    float x=(float)(Math.Cos(a)*radius*(1-p)+end.X*p);float y=(float)(Math.Sin(a)*radius*.63*(1-p)+end.Y*p);
    int alpha=(int)((1-Clamp((t-1.35)/.6))*(125+(i%4)*35)*Math.Min(1,t*6));
    if(alpha>0){
     float size=i%7==0?3.2f:1.7f;
     using(var halo=new SolidBrush(Color.FromArgb(alpha/8,190,229,209)))g.FillEllipse(halo,x-size*2,y-size*2,size*4,size*4);
     using(var dot=new SolidBrush(Color.FromArgb(alpha,215,238,225)))g.FillEllipse(dot,x-size/2,y-size/2,size,size);
     if(p>.06&&p<.92){float trail=(float)(13*(1-p));using(var pen=new Pen(Color.FromArgb(alpha/3,190,229,209),.8f))g.DrawLine(pen,x,y,x+(float)Math.Cos(a)*trail,y+(float)Math.Sin(a)*trail*.63f);}
    }
   }
   double reveal=Ease((t-.32)/1.05);int opacity=(int)(255*reveal);
   if(opacity>0){
    using(var glow=RoundPen(Color.FromArgb((int)(15*reveal),190,229,209),13))DrawMark(g,glow,reveal);
    using(var pen=RoundPen(Color.FromArgb(opacity,242,245,239),4.5f))DrawMark(g,pen,reveal);
   }
   double label=Ease((t-.84)/.64);
   using(var font=new Font("Segoe UI Variable Display",32,FontStyle.Regular,GraphicsUnit.Pixel))
   using(var caption=new Font("Microsoft YaHei UI",12,FontStyle.Regular,GraphicsUnit.Pixel))
   using(var text=new SolidBrush(Color.FromArgb((int)(245*label),245,245,241)))
   using(var muted=new SolidBrush(Color.FromArgb((int)(170*label),170,170,166)))
   using(var center=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center}){
    g.DrawString("Codex",font,text,new PointF(0,(float)(82+8*(1-label))),center);
    g.DrawString("正在打开你的工作空间",caption,muted,new PointF(0,119),center);
   }
   if(t>1.25)for(int i=0;i<3;i++){
    double wave=reduced?.55:.4+.6*(.5+.5*Math.Sin(t*2.6-i*.7));
    using(var dot=new SolidBrush(Color.FromArgb((int)(150*wave),190,229,209)))g.FillEllipse(dot,-9+i*9,151,3,3);
   }
   g.Restore(state);
  }
  static Pen RoundPen(Color c,float width){return new Pen(c,width){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round};}
  static void DrawMark(Graphics g,Pen pen,double progress){
   float available=(float)(progress*106);for(int i=0;i<2;i++){PointF a=Mark[i],b=Mark[i+1];float len=(float)Math.Sqrt((b.X-a.X)*(b.X-a.X)+(b.Y-a.Y)*(b.Y-a.Y));if(available>0)g.DrawLine(pen,a,Lerp(a,b,Math.Min(1,available/len)));available-=len;}
   float cursor=(float)Clamp((progress-.62)/.38);if(cursor>0){pen.Color=Color.FromArgb(pen.Color.A,190,229,209);g.DrawLine(pen,Mark[3],Lerp(Mark[3],Mark[4],cursor));}
  }
 }
}
