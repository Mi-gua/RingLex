using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using System.Threading.Tasks;
using System.Linq;
namespace Ring {
 internal class SelectionTest {
  [STAThread] static void Main(){
   Application.EnableVisualStyles();
   Application.SetCompatibleTextRenderingDefault(false);
   Store.Folder=Path.Combine(Path.GetTempPath(),"RingTest-"+Guid.NewGuid().ToString("N"));
   using(var reader=new Reader()){reader.RunSelectionCases();Application.Run();}
  }
 }
 internal partial class Reader {
  void CheckCase(bool ok,string test){
   Console.WriteLine("{0} {1}",ok?"PASS":"FAIL",test);
   if(!ok)Environment.ExitCode=1;
  }
  internal void RunSelectionCases(){
   opt.Active="Offline";opt.AutoRead=false;opt.UseAudio=false;
   EnsureUI();Opacity=0;Location=new Point(-30000,-30000);
   Shown+=async delegate {
    try{
     Query("hypothesis");EditOriginal();
     var overlap=Rectangle.Intersect(heading.Bounds,playUK.Bounds);
     CheckCase(overlap.IsEmpty,"heading and UK button; overlap "+overlap);
     var house=bottom.Controls.OfType<Leaf>().Single(b=>b.AccessibleName=="返回主页");
     CheckCase(house.Visible,"home button");
     house.PerformClick();
     CheckCase(home.Visible&&!compact&&!output.Visible&&input.TextLength==0&&last=="","home from expanded word");
     Query("hypothesis");ShowBook();((Leaf)view.Controls.Find("HomeButton",true).Single()).PerformClick();
     CheckCase(view==null&&home.Visible&&!compact&&input.TextLength==0,"home from book");
     Settings();((Leaf)view.Controls.Find("HomeButton",true).Single()).PerformClick();
     CheckCase(view==null&&home.Visible&&input.TextLength==0,"home from settings");
     using(var sample=new Form{FormBorderStyle=FormBorderStyle.None,StartPosition=FormStartPosition.Manual,Location=new Point(-30000,-30000),Opacity=0,ShowInTaskbar=false})
     using(var edit=new RichTextBox{Text="The hypothesis was robust.",Dock=DockStyle.Fill,HideSelection=false}){
      var other=new TextBox{Dock=DockStyle.Bottom};
      sample.Controls.Add(other);sample.Controls.Add(edit);sample.Show();edit.Focus();
      Selection.TestSource=sample.Handle;Selection.TestEdit=edit.Handle;
      using(var cold=new Reader()){
       cold.Opacity=0;cold.opt.Active="Offline";cold.opt.UseAudio=false;
       var hwnd=cold.Handle;
       Native.SetDrag(true,cold.QueueSelection);
       edit.Select(0,0);Native.ReplayDrag();await Task.Delay(40);
       Selection.HoldingAlt=false;await Task.Delay(150);edit.Select(4,10);
       for(int i=0;i<60&&cold.last.Length==0;i++)await Task.Delay(20);
       CheckCase(cold.Visible&&cold.compact&&cold.input.Text=="hypothesis"&&cold.last.Length>0,"first Alt drag from hidden reader");
       cold.Hide();sample.Activate();edit.Focus();edit.Select(0,0);
       Native.ReplayDrag();Selection.HoldingAlt=false;await Task.Delay(750);
       CheckCase(!cold.Visible,"no empty popup when nothing selected");
       Native.SetDrag(false,null);
      }
      foreach(int delay in new[]{0,120,180,120}){
       ClearText();sample.Activate();edit.Focus();edit.Select(0,0);
       if(delay==0)edit.Select(4,10);
       CaptureText(sample.Handle);
       if(delay>0){await Task.Delay(delay);edit.Select(4,10);}
       for(int n=0;n<35&&last.Length==0;n++)await Task.Delay(25);
       Console.WriteLine("input length={0}, dictionary={1}, status={2}",input.TextLength,word=="hypothesis",status.Text);
       CheckCase(input.Text=="hypothesis"&&word=="hypothesis"&&last.Length>0,"selected word after "+delay+"ms");
      }
      ClearText();sample.Activate();edit.Focus();edit.Select(4,10);
      Selection.Stall=240;int before=Selection.Probes;
      CaptureText(sample.Handle);
      for(int i=0;i<50&&Selection.Probes==before;i++)await Task.Delay(10);
      edit.Select(19,6);CaptureText(sample.Handle);
      await Task.Delay(700);
      CheckCase(word=="robust"&&input.Text=="robust"&&last.Length>0,"latest of overlapping selections");
      ClearText();sample.Activate();other.Focus();
      Selection.HoldingAlt=true;CaptureText(sample.Handle);
      await Task.Delay(55);edit.Focus();edit.Select(4,10);Selection.HoldingAlt=false;
      await Task.Delay(500);
      CheckCase(word=="hypothesis"&&last.Length>0,"text control gains focus before Alt release");
      sample.Activate();edit.Focus();edit.Select(0,0);CaptureText(sample.Handle);
      await Task.Delay(650);
      CheckCase(word=="hypothesis"&&last.Length>0,"empty selection preserves prior card");
      ClearText();sample.Activate();edit.Focus();edit.Select(0,0);CaptureText(sample.Handle);
      await Task.Delay(90);house.PerformClick();edit.Select(4,10);await Task.Delay(450);
      CheckCase(home.Visible&&input.TextLength==0&&word=="","home cancels pending read");
      sample.Activate();edit.Focus();edit.Select(4,10);CaptureText(sample.Handle);
      Selection.TestSource=IntPtr.Zero;await Task.Delay(200);
      CheckCase(home.Visible&&input.TextLength==0,"foreground change aborts");
      Selection.TestSource=sample.Handle;ClearText();sample.Activate();edit.Focus();edit.Select(4,10);
      using(var child=new Button{Text="fixture",Width=24,Height=20}){
       edit.Controls.Add(child);Selection.TestEdit=child.Handle;
       Native.SetDrag(true,QueueSelection);
       Native.ReplayDrag();Selection.HoldingAlt=false;
       for(int n=0;n<48&&last.Length==0;n++)await Task.Delay(25);
       CheckCase(input.Text=="hypothesis"&&word=="hypothesis"&&last.Length>0,"selected word on ancestor document");
       Native.SetDrag(false,null);
      }
      Selection.TestSource=sample.Handle;other.PasswordChar='*';other.Text="sample";other.Focus();other.SelectAll();
      Selection.TestEdit=other.Handle;
      bool refused=false;
      try{await Selection.Read(sample.Handle);}catch(InvalidOperationException ex){refused=ex.Message.Contains("密码");}
      CheckCase(refused,"protected input refused");
     }
    }catch(Exception ex){Console.WriteLine(ex);Environment.ExitCode=1;}
    finally{Application.ExitThread();}
   };
   Show();
  }
 }
}
