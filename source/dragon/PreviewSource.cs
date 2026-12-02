using System;
using System.Drawing;
using System.Windows.Forms;
class CodexDragonPreview {
 [STAThread]static void Main(){
  Application.EnableVisualStyles();
  using(var window=new Form{Text="Codex · 龙娘交接演示（Esc 关闭并返回设置）",Width=1100,Height=740,BackColor=Color.FromArgb(24,24,24),KeyPreview=true})
  using(var input=new TextBox{Dock=DockStyle.Bottom,Font=new Font("Microsoft YaHei UI",14),Text="动画结束后可直接输入；Esc 返回设置"})
  using(var list=new ListBox{Dock=DockStyle.Fill,BackColor=Color.FromArgb(24,24,24),ForeColor=Color.Gainsboro,BorderStyle=BorderStyle.None,Font=new Font("Microsoft YaHei UI",16)})
  using(var timer=new Timer{Interval=200}){
   window.Controls.Add(list);window.Controls.Add(input);
   list.Items.Add("CODEX / 实时交接演示");for(int i=1;i<60;i++)list.Items.Add("演示项目 "+i.ToString("00"));
   timer.Tick+=delegate{list.Items[0]="CODEX / "+DateTime.Now.ToString("HH:mm:ss.fff");};
   window.Shown+=delegate{input.Focus();Console.WriteLine(window.Handle.ToInt64());Console.Out.Flush();timer.Start();};
   window.KeyDown+=delegate(object sender,KeyEventArgs e){if(e.KeyCode==Keys.Escape){e.Handled=true;window.Close();}};
   Application.Run(window);
  }
 }
}
