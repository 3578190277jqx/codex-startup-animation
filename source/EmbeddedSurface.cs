using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace CodexStartup {
 internal class EmbeddedSurface:Form {
  [DllImport("user32.dll")]static extern IntPtr SetParent(IntPtr c,IntPtr p);
  [DllImport("user32.dll")]static extern IntPtr GetParent(IntPtr c);
  [DllImport("user32.dll")]static extern int GetWindowLong(IntPtr h,int index);
  [DllImport("user32.dll")]static extern int SetWindowLong(IntPtr h,int index,int value);
  internal static readonly Color Canvas=Color.FromArgb(24,24,24);
  internal Action<Graphics,Rectangle> Draw;
  protected override bool ShowWithoutActivation{get{return true;}}
  protected override CreateParams CreateParams{get{var p=base.CreateParams;p.ExStyle|=0x08000000|0x00000020;return p;}}
  public EmbeddedSurface(IntPtr parent){
   Text="CodexEmbeddedSurface";FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;BackColor=Canvas;
   StartPosition=FormStartPosition.Manual;Location=new Point(-32000,-32000);SetStyle(ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint|ControlStyles.UserPaint,true);
   var h=Handle;SetWindowLong(h,-16,(GetWindowLong(h,-16)&~unchecked((int)0x80C40000))|0x40000000);SetParent(h,parent);
   if(GetParent(h)!=parent)throw new InvalidOperationException("无法将动画嵌入目标窗口。");
  }
  protected override void OnPaint(PaintEventArgs e){if(Draw!=null)Draw(e.Graphics,ClientRectangle);else e.Graphics.Clear(Canvas);}
  public void Mask(double openness){
   int bar=(int)Math.Ceiling(Height*.5*(1-openness));
   using(var next=new Region()){
    next.MakeEmpty();if(bar>0){next.Union(new Rectangle(0,0,Width,bar));next.Union(new Rectangle(0,Height-bar,Width,bar));}
    var previous=Region;Region=next.Clone();if(previous!=null)previous.Dispose();
   }
  }
 }
}
