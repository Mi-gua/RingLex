using System;
using System.Linq;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
namespace Ring {
 internal class LiveTest {
  [STAThread] static void Main(){
   Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);System.Net.ServicePointManager.SecurityProtocol=System.Net.SecurityProtocolType.Tls12;
   Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
   Store.Folder=Path.Combine(Environment.CurrentDirectory,"smoke-data");
   using(var ui=new Reader()){ui.Visible=false;ui.Live();Application.Run();}
  }
 }
 internal partial class Reader {
  static IntPtr XY(Point p){return new IntPtr((p.Y<<16)|(p.X&65535));}
  [StructLayout(LayoutKind.Explicit,Size=40)] struct KeyStroke{
    [FieldOffset(0)]public uint type;
    [FieldOffset(8)]public ushort vk;
    [FieldOffset(12)]public uint flags;
  }
  [DllImport("user32.dll")]static extern uint SendInput(uint n,KeyStroke[] keys,int sz);
  [DllImport("user32.dll")]static extern IntPtr WindowFromPoint(Point p);
  [DllImport("user32.dll")]static extern void mouse_event(uint flags,uint x,uint y,uint data,UIntPtr extra);
  static async Task ClickTestWindow(Form form){
   var saved=Cursor.Position;var p=form.PointToScreen(new Point(22,12));
   await Task.Delay(200);
   Console.WriteLine("guard: stable="+(saved==Cursor.Position)+" own sample="+(WindowFromPoint(p)==form.Handle)+" idle="+(Control.MouseButtons==MouseButtons.None&&Control.ModifierKeys==Keys.None));
   if(saved!=Cursor.Position||WindowFromPoint(p)!=form.Handle||Control.MouseButtons!=MouseButtons.None||Control.ModifierKeys!=Keys.None)return;
   try{
     Cursor.Position=p;
     Console.WriteLine("pointer on test window="+(Cursor.Position==p&&WindowFromPoint(p)==form.Handle));
     if(Cursor.Position!=p||WindowFromPoint(p)!=form.Handle)return;
     mouse_event(2|4,0,0,0,UIntPtr.Zero);
     await Task.Delay(100);
   } finally{if(Cursor.Position==p)Cursor.Position=saved;}
  }
  static KeyStroke KS(Keys key,bool release){return new KeyStroke{type=1,vk=(ushort)key,flags=release?2u:0u};}
  static void Test(bool pass,string n){Console.WriteLine(n+" "+pass);if(!pass)throw new Exception(n);}
  internal async void Live(){
   try{
    opt.Active="Offline";opt.AutoRead=false;opt.UseAudio=false;opt.Gesture=false;
    if(!Environment.GetCommandLineArgs().Contains("--default"))opt.Keys=new[]{"Alt+F7","Alt+F8","Alt+F9"};
    Start(true);EnsureUI();Test(failed=="","keys "+string.Join(" ",opt.Keys));
    Opacity=0.01;
    await Task.Delay(200);
    var screens=Screen.AllScreens.OrderByDescending(s=>s.Primary).ToArray();
    bool physical=Environment.GetCommandLineArgs().Contains("--foreground");
    foreach(var mon in screens){
     Console.WriteLine("Screen "+mon.Bounds+" / virtual "+SystemInformation.VirtualScreen);
     var area=mon.WorkingArea;
     using(var sample=new Form{FormBorderStyle=FormBorderStyle.None,StartPosition=FormStartPosition.Manual,AutoScaleMode=AutoScaleMode.None,ShowInTaskbar=false,TopMost=true,BackColor=Color.White,Location=new Point(area.Left+area.Width/2-164,area.Top+area.Height/2-47),Size=new Size(328,94)}){
      string sampleText="hypothesis";
      sample.Paint+=(s,e)=>{
       e.Graphics.Clear(Color.White);
       using(var f=new Font("Arial",sampleText.Length>11?23:32,FontStyle.Regular,GraphicsUnit.Pixel))e.Graphics.DrawString(sampleText,f,Brushes.Black,24,22);
      };
      sample.Text="RingLex Sample "+System.Diagnostics.Process.GetCurrentProcess().Id;
      sample.Show();sample.BringToFront();sample.Activate();sample.Update();Native.SetForegroundWindow(sample.Handle);
      await Task.Delay(350);
      look.Placed=true;look.X=sample.Left+120;look.Y=sample.Top+45;look.Floating=true;ShowRing();
      await Task.Delay(200);
      Test(ring.Visible&&ring.Width==(int)Math.Round(76*Native.ScaleAt(ring.Center)),"floating scale "+ring.Width);
      Test(WindowFromPoint(ring.Center)==sample.Handle,"click through to sample");
      if(!physical){
      var solid=Point.Empty;
      for(int y=0;y<ring.Height&&solid.IsEmpty;y++)for(int x=0;x<ring.Width;x++){
        var p=new Point(x,y);if(WindowFromPoint(ring.PointToScreen(p))==ring.Handle){solid=p;break;}
      }
      Test(!solid.IsEmpty,"ring band receives hits");
      var pos=ring.Center;
      Native.SendMessage(ring.Handle,0x201,(IntPtr)1,XY(solid));
      Native.SendMessage(ring.Handle,0x200,(IntPtr)1,XY(new Point(solid.X+23,solid.Y)));
      Native.SendMessage(ring.Handle,0x202,IntPtr.Zero,XY(solid));
      await Task.Delay(100);
      Test(ring.Center.X==pos.X+23&&Store.Load<Look>("look.dat").X==ring.Center.X,"drag & remember");
      Native.SendMessage(ring.Handle,0x201,(IntPtr)1,XY(solid));
      Native.SendMessage(ring.Handle,0x202,IntPtr.Zero,XY(solid));
      await Task.Delay(150);
      Test(Visible&&!ring.Visible,"expand from ring");
      fold.PerformClick();await Task.Delay(150);
      Test(!Visible&&ring.Visible,"collapse to ring");
      sample.Activate();Native.SetForegroundWindow(sample.Handle);
      }
      for(int round=physical?0:-1;round<4;round++){
       if(round==3){
        sampleText="The model is accurate.";sample.Refresh();await Task.Delay(130);
        opt.Active="MyMemory";RefreshHelp();
       }else{opt.Active="Offline";RefreshHelp();}
       var oldBounds=Bounds;
       bool cancel=round==1||round==-1;
       string mode=cancel?"cancel":(round==0?"hotkey":"screenshot button");
       var zone=sample.RectangleToScreen(sample.ClientRectangle);zone.Inflate(-9,-9);
       Console.WriteLine(mode+" sample "+zone);
       bool checkedArea=false;
       var timer=new System.Windows.Forms.Timer{Interval=110};int ticks=0;
       timer.Tick+=(o,e)=>{
        if(++ticks>38){timer.Stop();return;}
        var snip=Application.OpenForms.OfType<Snip>().FirstOrDefault();
        if(snip==null||!snip.Visible)return;
        timer.Stop();
        var at=snip.RectangleToScreen(snip.ClientRectangle);
        checkedArea=at.Contains(zone)&&!ring.Visible;Console.WriteLine("overlay "+at+" contains sample "+checkedArea);
        if(cancel||!checkedArea){
          if(mon.Primary)Native.PostMessage(snip.Handle,0x204,new IntPtr(2),IntPtr.Zero);
          else Native.PostMessage(snip.Handle,0x100,new IntPtr(27),IntPtr.Zero);
          return;
        }
        var a=snip.PointToClient(zone.Location);
        var b=snip.PointToClient(new Point(zone.Right,zone.Bottom));
        if(round==2){var p=a;a=b;b=p;}
        Native.PostMessage(snip.Handle,0x201,new IntPtr(1),XY(a));
        Native.PostMessage(snip.Handle,0x200,new IntPtr(1),XY(b));
        Native.PostMessage(snip.Handle,0x202,IntPtr.Zero,XY(b));
       };
       timer.Start();
       if(round==0||round==3){
         if(physical&&Native.GetForegroundWindow()!=sample.Handle)await ClickTestWindow(sample);
         if(Native.GetForegroundWindow()!=sample.Handle){
          try{Microsoft.VisualBasic.Interaction.AppActivate(sample.Text);}catch(ArgumentException){}
          sample.Activate();Native.SetForegroundWindow(sample.Handle);await Task.Delay(80);
         }
         bool front=Native.GetForegroundWindow()==sample.Handle;
         if(physical)Test(front,"sample keyboard focus");
        if(front&&!Native.Down(Keys.Menu)&&!Native.Down(Keys.ControlKey)&&!Native.Down(Keys.ShiftKey)){
           Keys key=opt.Keys[1]=="Alt+W"?Keys.W:Keys.F8;
           var keys=new[]{KS(Keys.Menu,false),KS(key,false),KS(key,true),KS(Keys.Menu,true)};
           Console.WriteLine("physical keyboard path events="+SendInput(4,keys,40));
         }else{Console.WriteLine("test foreground not available, dispatch only");Native.PostMessage(Handle,0x312,new IntPtr(102),IntPtr.Zero);}
       }else if(cancel)Native.PostMessage(Handle,0x312,new IntPtr(102),IntPtr.Zero);
       else{var button=body.Controls.OfType<Leaf>().First(b=>b.Text=="框选截图");button.PerformClick();}
       await Task.Delay(180);
       for(int k=0;k<200&&(dialog||timer.Enabled||submit!=null&&submit.Text=="取 消");k++)await Task.Delay(75);
       timer.Dispose();
       Test(checkedArea&&!dialog,"overlay completed");
       if(round==-1){Test(!Visible&&ring.Visible,"cancel restored pendant");continue;}
       Test(Visible&&!ring.Visible,"reader visible");
       if(cancel)Test(Bounds==oldBounds,"cancel restored original bounds");
       if(round==3){
         Console.WriteLine("matched="+(input.Text==sampleText)+" length="+input.Text.Length+" "+status.Text);
         if(input.Text==sampleText)Console.WriteLine("sample translation: "+content.Text);
         if(input.Text!=sampleText&&input.Text.StartsWith("The model")) Console.WriteLine("OCR of template "+input.Text.Substring(0,Math.Min(25,input.Text.Length)));
         Test(!compact&&last.Length>0&&!TextTools.IsEnglish(last)&&TextTools.Clean(input.Text,true)==sampleText,"English OCR into Chinese sentence");
       }
       else Test(word=="hypothesis"&&last.Length>0&&compact,mode+" valid dictionary card");
       Test(mon.WorkingArea.Contains(Bounds),"result placed on selected screen "+Bounds);
       if(round==0){
        using(var rendered=new Bitmap(Width,Height)){
         DrawToBitmap(rendered,ClientRectangle);
         rendered.Save("live-"+Width+".png",System.Drawing.Imaging.ImageFormat.Png);
        }
       }
       await Task.Delay(90);
       if(physical){Console.WriteLine("foreground sample complete");return;}
      }
      Dismiss();ring.Hide();
     }
    }
    Console.WriteLine("live smoke passed");
   }catch(Exception e){Console.WriteLine(e.ToString());Environment.ExitCode=1;}
   finally{if(tray!=null)ExitApp();else Application.ExitThread();}
  }
 }
}
