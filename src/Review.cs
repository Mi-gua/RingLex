using System;
using System.Text;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using System.IO;
using System.Windows.Forms;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
namespace Ring {
 internal class Review {
  [STAThread]static void Main(){
   Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
   Store.Folder=Path.Combine(Path.GetTempPath(),"RingTest-"+Guid.NewGuid().ToString("N").Substring(0,10));
   Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
   using(var r=new Reader()){r.ReviewRun();Application.Run();}
  }
 }
 internal partial class Reader {
  void VerifyButtons(Control parent){
   foreach(Control c in parent.Controls){
    if(!c.Visible)continue;
    var key=c as Leaf;
    if(key==null){VerifyButtons(c);continue;}
    var mask=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
    var paint=typeof(Leaf).GetMethod("OnPaint",mask);
    var hover=typeof(Leaf).GetMethod("OnMouseEnter",mask);
    var normal=typeof(Leaf).GetMethod("OnMouseLeave",mask);
    using(var before=new Bitmap(c.Width,c.Height))
    using(var after=new Bitmap(c.Width,c.Height))
    using(var a=Graphics.FromImage(before))
    using(var b=Graphics.FromImage(after)){
     a.Clear(Color.Magenta);b.Clear(Color.Lime);
     var shape=new PaintEventArgs(a,key.ClientRectangle);
     var second=new PaintEventArgs(b,key.ClientRectangle);
     normal.Invoke(key,new object[]{EventArgs.Empty});paint.Invoke(key,new object[]{shape});
     for(int i=0;i<3;i++){
       hover.Invoke(key,new object[]{EventArgs.Empty});paint.Invoke(key,new object[]{second});
       normal.Invoke(key,new object[]{EventArgs.Empty});paint.Invoke(key,new object[]{second});
     }
     for(int y=0;y<c.Height;y++)for(int x=0;x<c.Width;x++)
      if(before.GetPixel(x,y)!=after.GetPixel(x,y))throw new Exception("uncleared pixels in "+key.Text+" at "+x+","+y+" "+before.GetPixel(x,y)+" vs "+after.GetPixel(x,y));
     verified++;
    }
   }
  }
  int verified;
  [System.Runtime.InteropServices.DllImport("winmm.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode)]
  static extern int mciSendString(string c,StringBuilder result,int len,IntPtr window);
  void Shot(string name){
   Update();using(var img=new Bitmap(Width,Height)){
    DrawToBitmap(img,ClientRectangle);
    img.Save(name+(Pal.Scale==2f?"-hd":"")+".png",ImageFormat.Png);
   }
  }
  void AssertOk(bool cond,string name){Console.WriteLine(name+" "+cond);if(!cond)throw new Exception(name);}
  public void ReviewRun(){
   if(Environment.GetCommandLineArgs().Contains("--hd")){Pal.Scale=2f;ClientSize=new Size(Pal.D(W),Pal.D(H));}
   var scaled=Environment.GetCommandLineArgs().FirstOrDefault(arg=>arg.StartsWith("--layout="));
   if(scaled!=null){Pal.Scale=Int32.Parse(scaled.Substring(9))/100f;ClientSize=new Size(Pal.D(W),Pal.D(H));}
   EnsureUI();
   ShowInTaskbar=false;Location=new Point(-30000,-30000);Opacity=0;
   Shown+=async delegate{
    try{
     if(scaled!=null){
      string suffix=scaled.Substring(9);
      await Task.Delay(80);Query("hypothesis");
      var house=bottom.Controls.OfType<Leaf>().Single(x=>x.AccessibleName=="返回主页");
      for(int phase=0;phase<2;phase++){
       if(phase==1)EditOriginal();
       foreach(var b in new[]{playUK,playUS,playSlow}){
        AssertOk(heading.Bottom<b.Top&&subtitle.Bottom<b.Top&&b.Bottom<content.Top&&b.Left>pronounce.Right,"clear bounds "+suffix+" "+b.Text);
       }
       AssertOk(house.Visible&&house.Right<status.Left&&house.Bottom<=bottom.Height,"home footer "+suffix);
       VerifyButtons(this);Shot((phase==0?"card-":"expanded-")+suffix);
      }
      house.PerformClick();AssertOk(home.Visible&&!output.Visible&&input.TextLength==0,"home from word");
      Present("Sample","","","测试译文","Test");house.PerformClick();
      AssertOk(home.Visible&&!output.Visible&&content.TextLength==0,"home from translation");
      ShowBook();Shot("book-"+suffix);Back();
      Settings();Shot("settings-"+suffix);Back();
      return;
     }
     await Task.Delay(100);Shot("home");Console.WriteLine("Scale "+Pal.Scale);VerifyButtons(this);
     string shortText="The experiment measures accuracy across a range of conditions and sample sizes.";
     input.Text=shortText;Shot("two-lines");
     AssertOk(input.ScrollBars==ScrollBars.None&&!input.Rail.Visible,"short input has no rail");
     string longText=String.Join("\r\n",Enumerable.Repeat(shortText,8));
     input.Text=longText;input.SelectionStart=0;input.ScrollToCaret();Shot("long-text");
     AssertOk(input.Rail.Visible,"overflow rail");
     Native.SendMessage(input.Handle,0x20a,new IntPtr(-120<<16),IntPtr.Zero);
     AssertOk(input.Rail.First>0,"wheel scroll");
     Native.SendMessage(input.Rail.Handle,0x201,(IntPtr)1,(IntPtr)(3<<16));
     Native.SendMessage(input.Rail.Handle,0x200,(IntPtr)1,(IntPtr)(input.Height<<16));
     Native.SendMessage(input.Rail.Handle,0x202,IntPtr.Zero,(IntPtr)(input.Height<<16));
     AssertOk(input.Rail.First>=14,"drag to end "+input.Rail.First);
     input.Rail.ScrollTo(0);AssertOk(input.Rail.First==0&&input.Text==longText,"scroll preserves text");
     input.Text=shortText;Present(shortText,"","",String.Join("\r\n",Enumerable.Repeat("实验测量不同条件和样本量下的准确率。",12)),"小牛翻译");
     Shot("reading");AssertOk(!input.Rail.Visible&&content.Rail.Visible&&content.ScrollBars==ScrollBars.None,"translation rail only");
     content.Rail.ScrollTo(5);AssertOk(content.Rail.First==5,"read-only scrolling");
     ClearText();
     opt.Active="NiuTrans";Settings();Shot("niutrans");Back();opt.Active="MyMemory";RefreshHelp();ResetView();
     CycleScene();Shot("mordor");VerifyButtons(this);
     AssertOk(Store.Load<Look>("look.dat").Scene==1&&top.Scene=="ashland.jpg","persistent landscape");
     CycleScene();CycleScene();
     using(var surface=Pendant.Surface(152,false)){
       surface.Save("pendant.png",ImageFormat.Png);
       AssertOk(surface.GetPixel(76,76).A==0,"pendant cutout");
     }
     if(Environment.GetCommandLineArgs().Contains("--hd")){
       Query("dawn");ToggleSave();EditOriginal();Query("whisper");ToggleSave();EditOriginal();Query("starlight");ToggleSave();EditOriginal();Query("hypothesis");Shot("hypothesis");ToggleSave();EditOriginal();ShowBook();Shot("study");Back();return;
     }
     AssertOk(!Preferences.Ids.Contains("Auto")&&new Preferences().Fallback(),"default fallback without menu item");
     int calls=0;
     var keyTest=new Config{Provider="NiuTrans",Key="test-secret"};
     try{
      Providers.TestTransport=(url,body)=>{
       calls++;
       if(url.StartsWith("https://api.mymemory."))return "{\"responseStatus\":429}";
       if(url.StartsWith("https://translate.googleapis.com/")&&!url.Contains("email")&&!url.Contains("secret"))return "[[[\"回退成功\"]]]";
       throw new Exception("unexpected route");
      };
      var fallback=new Config{Provider="MyMemory",AppId="email@example.org"};
      AssertOk(await Providers.Translate("test","en","zh-CN",fallback,CancellationToken.None)=="回退成功"&&calls==2,"fallback and isolation");
      fallback.OnlyPrimary=true;
      try{await Providers.Translate("test","en","zh-CN",fallback,CancellationToken.None);throw new Exception("fallback not disabled");}
      catch(InvalidOperationException){AssertOk(calls==3,"fallback disabled");}
      Providers.TestTransport=(url,body)=>{
       var json=new System.Web.Script.Serialization.JavaScriptSerializer().Deserialize<dynamic>(body);
       string q=(string)json["src_text"]["content"];
       bool en=q=="A & B?";
       if(url!="https://api.niutrans.com/NiuTransServer/translationJson"||json["apikey"]!="test-secret"||json["from"]!=(en?"en":"zh")||json["to"]!=(en?"zh":"en"))throw new Exception("NiuTrans request");
       return en?"{\"tgt_text\":{\"content\":\"甲与乙？\"}}":"{\"tgt_text\":{\"content\":\"Hello\"}}";
      };
      AssertOk(await Providers.Translate("A & B?","en","zh-CN",keyTest,CancellationToken.None)=="甲与乙？","NiuTrans en-zh");
      AssertOk(await Providers.Translate("你好","zh-CN","en",keyTest,CancellationToken.None)=="Hello","NiuTrans zh-en");
      Providers.TestTransport=(url,body)=>"{\"error_code\":\"10001\",\"error_msg\":\"test-secret\"}";
      try{await Providers.Translate("test","en","zh-CN",keyTest,CancellationToken.None);throw new Exception("missing API error");}
      catch(InvalidOperationException e){AssertOk(e.Message.Contains("10001")&&!e.Message.Contains("secret"),"safe NiuTrans error");}
      keyTest.Key="";
      try{await TextTools.Translate("empty key",keyTest,CancellationToken.None);throw new Exception("missing key allowed");}
      catch(InvalidOperationException e){AssertOk(e.Message.Contains("密钥")&&Store.Count("NiuTrans")==0,"empty key rejected");}
     }finally{Providers.TestTransport=null;}
     foreach(var example in samples.SelectMany(x=>x))AssertOk(Lexicon.Lookup(example)!=null,example);
     AssertOk(opt.Keys.All(s=>new KeysConverter().ConvertFromInvariantString(s)!=null),"hotkeys");
     bool oldRunning=System.Diagnostics.Process.GetProcessesByName("RingLex").Length!=0;
     for(int i=0;i<3;i++){
       var key=oldRunning?("Ctrl+Shift+"+new[]{"F7","F8","F9"}[i]):opt.Keys[i];
       Console.WriteLine("Hotkey "+key+" registered "+Native.Add(Handle,i,key));
       Native.UnregisterHotKey(Handle,101+i);
     }
     AssertOk(Native.SetDrag(true,h=>{}),"Alt drag hook");Native.SetDrag(false,null);
     var test=opt.Clone();test.Get("OpenAI").Key="dummy";Store.Save("settings.dat",test);
     AssertOk(Store.Load<Preferences>("settings.dat").Get("OpenAI").Key=="dummy","protected profile");
     opt.Active="OpenAI";Settings();Shot("advanced");Back();opt.Active="MyMemory";RefreshHelp();
     AssertOk(TextTools.Clean("mathe-\nmatical\nmodel",true)=="mathematical model","PDF cleanup");
     Query("hypotheses");await Task.Delay(100);Shot("result");
     Console.WriteLine(last+" "+word);
     AssertOk(word=="hypothesis"&&last.Length>0,"morphology");
     VerifyButtons(this);ToggleSave();ShowBook();Shot("book");VerifyButtons(this);Back();Settings();Shot("preferences");VerifyButtons(this);Back();
     Console.WriteLine("All button background & hover cycles passed "+verified);
     AssertOk(Store.Load<System.Collections.Generic.List<Saved>>("book.dat").Count==1,"DPAPI book");
     Query("robust");Shot("robust");
     Query("abstract");Shot("abstract");
     Query("gradient descent");AssertOk(word!=""&&last.Length>0,"terms");
     AssertOk(TextTools.IsEnglish("A friendly sentence.")&&!TextTools.IsEnglish("今天天气很好"),"language");
     var cfg=opt.Get("MyMemory");cfg.Cap=3;
     try{await TextTools.Translate("Hello world",cfg,CancellationToken.None);throw new Exception("cap bypassed");}catch(InvalidOperationException){Console.WriteLine("cap OK");}
     cfg.Cap=0;
     Query("The proposed method improves the accuracy of the model.");
     for(int i=0;submit.Text=="取 消"&&i<200;i++)await Task.Delay(100);
     Shot("translation");Console.WriteLine("Translation output "+content.Text);AssertOk(last!="","API");
     var offline=opt.Get("Offline");
     try{await TextTools.Translate("Test",offline,CancellationToken.None);throw new Exception("online in offline mode");}catch(InvalidOperationException){Console.WriteLine("offline OK");}
     var bmp=new Bitmap(400,100);
     using(var g=Graphics.FromImage(bmp)){g.Clear(Color.White);g.DrawString("hypothesis",new Font("Arial",26),Brushes.Black,18,23);}
     using(bmp)using(var snip=new Snip(bmp)){
      snip.Location=new Point(-30000,-30000);snip.Opacity=0;
      snip.Shown+=(o,e)=>snip.BeginInvoke((Action)(()=>{
        Native.SendMessage(snip.Handle,0x201,new IntPtr(1),new IntPtr((86<<16)+300));
        Native.SendMessage(snip.Handle,0x200,new IntPtr(1),new IntPtr((8<<16)+4));
        Native.SendMessage(snip.Handle,0x202,IntPtr.Zero,new IntPtr((8<<16)+4));
      }));
      snip.ShowDialog();
      using(var region=snip.Crop){
       AssertOk(region!=null&&region.Width==296&&region.Height==78,"reverse drag crop");
       string t=await Ocr.Read(region);Console.WriteLine("OCR "+t);AssertOk(t.Trim()=="hypothesis","OCR");
      }
     }
     foreach(string w in new[]{"robust","hypothesis"}) {
      string accent=w=="robust"?"uk":"us";
      var file=await Voice.Audio(w,accent,cfg,CancellationToken.None);
      AssertOk(file!=null&&File.Exists(file),"Audio "+w+" "+accent);
      int ret=mciSendString("open \""+file+"\" type "+(file.EndsWith(".wav")?"waveaudio":"mpegvideo")+" alias rec",null,0,IntPtr.Zero);
      var length=new StringBuilder(40);
      var code=mciSendString("status rec length",length,40,IntPtr.Zero);
      mciSendString("close rec",null,0,IntPtr.Zero);
      Console.WriteLine("MCI "+ret+" length "+length);
      AssertOk(ret==0&&code==0&&length.Length>0,"recording decode");
      AssertOk(file==await Voice.Audio(w,accent,offline,CancellationToken.None),"offline audio");
     }
    }catch(Exception e){Console.WriteLine(e.ToString());Environment.ExitCode=1;}
    finally{Application.ExitThread();}
   };
   Show();
  }
 }
}
