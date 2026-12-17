using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Drawing;
using System.Windows.Forms;
using System.Diagnostics;
using System.Collections.Generic;
using System.Runtime.InteropServices;
namespace Ring {
 internal partial class Reader:Form {
  Preferences opt=Store.Load<Preferences>("settings.dat");
  List<Saved> saved=Store.Load<List<Saved>>("book.dat");
  readonly Voice voice=new Voice();
  CancellationTokenSource run;
  NotifyIcon tray;ContextMenuStrip menu;ToolTip tips;
  bool pinned,dialog,alive,editing,transient,exiting,compact;
  Panel body,view,home,output,editor,bottom;
  Label direction,status,source,pronounce,heading,subtitle;
  Leaf gear,pin,book,submit,collect,playUK,playUS,playSlow,plain,copy,clear;
  HintBox input,content;
  string word="",last="",raw="";
  string failed="";
  int generation=0;
  const int W=500,Banner=158,H=406+Banner;
  public Reader(){
   using(var g=Graphics.FromHwnd(IntPtr.Zero))Pal.Scale=Math.Min(g.DpiX/96f,Math.Min(Screen.PrimaryScreen.WorkingArea.Height/(H+28f),Screen.PrimaryScreen.WorkingArea.Width/518f));
   AutoScaleMode=AutoScaleMode.None;FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;StartPosition=FormStartPosition.Manual;Text="戒语 · RingLex";
   Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);DoubleBuffered=true;KeyPreview=true;BackColor=Pal.Base;
   ClientSize=new Size(Pal.D(W),Pal.D(H));Font=Pal.F(13);
   Deactivate+=(o,e)=>{if(alive&&transient&&!pinned&&!dialog&&view==null&&Visible&&!exiting)Dismiss();};
   FormClosing+=(o,e)=>{if(e.CloseReason==CloseReason.UserClosing&&!exiting){e.Cancel=true;Dismiss();}};
  }
  void EnsureUI(){
   if(body!=null)return;
   tips=new ToolTip{InitialDelay=400,ReshowDelay=200};
   top=new Head{Scene=Scene};Pal.Place(this,top,0,0,W,Banner);
   scenery=IconButton(top,"\uE91B","切换风景 · 幽谷 / 魔多 / 书房",301,CycleScene);
   fold=IconButton(top,"\uECCA","收起为悬浮魔戒",429,()=>FloatMode(true));
   pin=IconButton(top,"\uE718","固定窗口",333,()=>{pinned=!pinned;TopMost=pinned;pin.Picked=pinned;pin.Invalidate();});
   book=IconButton(top,"\uE8F1","生词本",365,()=>{if(view==null)ShowBook();else Back();});
   gear=IconButton(top,"\uE713","设置与翻译源",397,()=>{if(view==null)Settings();else Back();});
   IconButton(top,"\uE711","收起到托盘",461,()=>{if(view!=null)Back();else FloatMode(false);});
   body=Pal.Panel(this,0,Banner,W,H-Banner,Pal.Base);
   BuildUI();
  }
  Leaf IconButton(Control p,string glyph,string hint,int x,Action act){
   var b=Pal.Button(p,glyph,x,8,30,30,act,5,15);b.Font=Pal.F(15,false,"Segoe MDL2 Assets");tips.SetToolTip(b,hint);b.AccessibleName=hint;return b;
  }
  internal void Start(bool background){
   menu=new ContextMenuStrip{Renderer=new DarkRenderer(),ShowImageMargin=false,Font=Pal.F(13)};
   menu.Items.Add("打开戒语",null,(s,e)=>Manual());
   menu.Items.Add("框选截图",null,(s,e)=>TakeShot());
   menu.Items.Add("生词本",null,(s,e)=>{Manual();ShowBook();});
   menu.Items.Add("设置",null,(s,e)=>{Manual();Settings();});
   floating=menu.Items.Add("显示悬浮魔戒",null,(s,e)=>FloatMode(ring==null||!ring.Visible));
   menu.Opening+=(s,e)=>{floating.Text=ring!=null&&ring.Visible?"隐藏悬浮魔戒":"显示悬浮魔戒";floating.Enabled=view==null&&!dialog;};
   menu.Items.Add("退出戒语",null,(s,e)=>ExitApp());
   tray=new NotifyIcon{Icon=Icon,Text="戒语 · RingLex",ContextMenuStrip=menu,Visible=true};
   tray.MouseClick+=(s,e)=>{if(e.Button==MouseButtons.Left)Manual();};
   alive=true;SetupKeys();
   if(!background||failed!="")Manual();else if(Environment.GetCommandLineArgs().Contains("--ring"))FloatMode(true);
  }
  protected override void OnHandleCreated(EventArgs e){
   base.OnHandleCreated(e);int corner=2;Native.DwmSetWindowAttribute(Handle,33,ref corner,4);
   int color=0x304056;Native.DwmSetWindowAttribute(Handle,34,ref color,4);
  }
  void QueueSelection(IntPtr source){
   if(IsDisposed||source==IntPtr.Zero||source==Handle)return;
   BeginInvoke((Action)(()=>{
    if(!exiting&&view==null&&!dialog&&Native.GetForegroundWindow()==source)CaptureText(source);
   }));
  }
  void SetupKeys(){
   for(int i=0;i<3;i++)Native.UnregisterHotKey(Handle,101+i);
   var taken=new List<string>();
   for(int i=0;i<3;i++)if(!Native.Add(Handle,i,opt.Keys[i]))taken.Add(opt.Keys[i]);
   if(!Native.SetDrag(opt.Gesture,QueueSelection))taken.Add("Alt 划词");
   failed=taken.Count==0?"":"不可用 · "+String.Join("、",taken)+"，请在设置中更换";
   if(body!=null){RefreshHelp();if(failed!="")Message(failed);}
  }
  protected override void WndProc(ref Message m){
   if(alive&&!dialog&&!exiting){
    if(m.Msg==Native.Wake){Manual();return;}
    if(m.Msg==0x312){
     var target=Native.GetForegroundWindow();int id=m.WParam.ToInt32();
     if(view!=null&&id!=103)return;
     if(id==101){
      if(target==Handle){string sel=input.SelectedText.Length>0?input.SelectedText:content.SelectedText;if(sel.Length>0)Query(sel);else Query(input.Text);}
      else CaptureText(target);
     }
     if(id==102)TakeShot();
     if(id==103)Manual();
     return;
    }
   }
   base.WndProc(ref m);
  }
  bool scaling;
  void SetDisplayScale(Point p, Rectangle area){
    float target=Math.Min(Native.ScaleAt(p),Math.Min(area.Height/(H+28f),area.Width/(W+18f)));
    if(scaling||Math.Abs(target-Pal.Scale)<0.001f||view!=null)return;
    scaling=true;SuspendLayout();
    try{
     float prior=Pal.Scale;Pal.Scale=target;
     if(body!=null)ResizeChildren(this,prior);
     Font=Pal.F(13);if(menu!=null)menu.Font=Pal.F(13);
     ClientSize=new Size(Pal.D(W),Pal.D(compact?H-125:H));
     if(body!=null){
      body.Height=Pal.D(H-Banner-(compact?125:0));output.Top=Pal.D(compact?36:161);
      bottom.Top=Pal.D(compact?243:368);
      if(word!="")LayoutResultAtScale(true);
      else LayoutResultAtScale(false);
     }
    }finally{ResumeLayout();scaling=false;}
  }
  void ResizeChildren(Control root,float prior){
    foreach(Control c in root.Controls){
     c.SuspendLayout();ResizeChildren(c,prior);
     var font=c.Font;
     if(c is Label||c is Leaf||c is TextBox)c.Font=Pal.F((float)Math.Round(font.Size/prior,2),font.Bold,font.Name);
     if(c.Tag is Rectangle){
       var bounds=(Rectangle)c.Tag;c.SetBounds(Pal.D(bounds.X),Pal.D(bounds.Y),Pal.D(bounds.Width),Pal.D(bounds.Height));
     }
     c.ResumeLayout();c.Invalidate();
    }
  }
  protected override void OnResizeEnd(EventArgs e){
    base.OnResizeEnd(e);if(!Visible||scaling||view!=null)return;
    var p=new Point(Left+Width/2,Top+Height/2);var area=Screen.FromPoint(p).WorkingArea;
    SetDisplayScale(p,area);
    Location=new Point(Math.Max(area.Left,Math.Min(Left,area.Right-Width)),Math.Max(area.Top,Math.Min(Top,area.Bottom-Height)));
  }
  void ShowHere(bool near,Point? origin=null){
    if(ring!=null)ring.Hide();
    var p=origin??Cursor.Position;
    if(pinned&&Visible)p=new Point(Left+Width/2,Top+Height/2);
    var r=Screen.FromPoint(p).WorkingArea;
    SetDisplayScale(p,r);EnsureUI();
    if(!Visible||!pinned){
     int x=near?p.X+16:r.Left+(r.Width-Width)/2,y=near?p.Y+20:r.Top+(r.Height-Height)/2;
     if(near&&x+Width>r.Right)x=p.X-Width-14;
     if(near&&y+Height>r.Bottom)y=p.Y-Height-16;
     Location=new Point(Math.Max(r.Left,Math.Min(r.Right-Width,x)),Math.Max(r.Top,Math.Min(r.Bottom-Height,y)));
    }
    transient=near;
    if(!Visible)Show();
    TopMost=true;Activate();Native.SetForegroundWindow(Handle);TopMost=pinned;
  }
  void GoHome(){
   transient=false;
   Back();
   ClearText();
   content.Clear();
   heading.Text=pronounce.Text=subtitle.Text="";
  }
  void Manual(){
   if(dialog)return;
   EnsureUI();
   Back();Compact(false);ShowHere(false);input.Focus();input.SelectAll();
   if(failed!="")Message(failed);
  }
  void Dismiss(){
   Cancel();transient=false;Hide();if(view!=null)Back();ShowRing();
  }
  void ExitApp(){exiting=true;alive=false;Cancel();tray.Visible=false;Application.Exit();}
  protected override void Dispose(bool disposing){
   if(disposing&&!IsDisposed){
    if(ring!=null)ring.Dispose();
    Cancel();voice.Dispose();if(tips!=null)tips.Dispose();
    if(tray!=null){Native.SetDrag(false,null);if(IsHandleCreated)for(int i=0;i<3;i++)Native.UnregisterHotKey(Handle,101+i);
      tray.Dispose();menu.Dispose();}
   }
   base.Dispose(disposing);
  }
  void Cancel(){
   ++generation;Selection.CancelPending();
   if(run!=null){run.Cancel();run.Dispose();run=null;}
   voice.Stop();
   if(submit!=null&&!submit.IsDisposed)submit.Text="翻 译  ↵";
  }
  async void CaptureText(IntPtr target){
   Cancel();int id=generation;
   try{
    string text=await Selection.Read(target);
    if(id!=generation||dialog||view!=null)return;
    if(String.IsNullOrWhiteSpace(text))throw new InvalidOperationException("未取到选区，请框选截图或手动粘贴。");
    ShowHere(true); Query(text);
   }catch(Exception e){
    if(id!=generation||exiting||dialog||view!=null||Native.GetForegroundWindow()!=target)return;
    if(e is InvalidOperationException&&e.Message==Selection.Changed)return;
    // A failed lookup must not steal focus or erase an earlier result.
    string reason=e is InvalidOperationException?e.Message:"读取失败，请重新划词或使用截图翻译。";
    if(Visible&&status!=null)Message(reason);
    else if(tray!=null)tray.ShowBalloonTip(2300,"戒语 · 未能取词",reason,ToolTipIcon.Info);
   }
  }
  async void TakeShot(){
   if(dialog||view!=null)return;
   var savedBounds=Bounds;bool wasTransient=transient;
   Cancel();int id=generation;bool was=Visible,fromRing=ring!=null&&ring.Visible;dialog=true;Hide();if(fromRing)ring.Hide();
   try{
    await Task.Delay(110);Native.DwmFlush();
    if(id!=generation)return;
    using(var snip=new Snip()){
     snip.ShowDialog();
     if(snip.Crop==null){
      if(was){Bounds=savedBounds;transient=wasTransient;Show();Activate();Native.SetForegroundWindow(Handle);}
      return;
     }
     using(var image=snip.Crop){
      ShowHere(true,snip.PickPoint);ClearText();id=generation;Message("正在本机识别文字…");
      string text=await Ocr.Read(image);
      if(id==generation&&Visible){
       if(String.IsNullOrWhiteSpace(text))Message("未识别到文字，请放大后重新框选");
       else Query(text);
      }
     }
    }
   }catch(Exception ex){if(id==generation&&!exiting){ShowHere(false);Message(ex is InvalidOperationException?ex.Message:"没有识别到文字，请放大后重试");}}
   finally {dialog=false;if(!Visible&&(fromRing||was||id!=generation))ShowRing();}
  }
  protected override void OnKeyDown(KeyEventArgs e){
   if(view==null&&!input.Focused&&e.KeyData==Keys.Space&&word!=""){
     e.SuppressKeyPress=true;Speak("us",false);return;
   }
   base.OnKeyDown(e);
  }
  protected override bool ProcessCmdKey(ref Message m,Keys k){
    if(k==(Keys.Alt|Keys.Home)){GoHome();return true;}
    if(k==Keys.Escape){if(view!=null)Back();else Dismiss();return true;}
    if(view==null){
     if(k==Keys.Enter&&input.Focused){Query(input.Text);return true;}
     if(k==Keys.Space&&!input.Focused&&word!=""){Speak("us",false);return true;}
     if(k==(Keys.Control|Keys.L)){EditOriginal();return true;}
     if(k==(Keys.Control|Keys.D)&&last!=""){ToggleSave();return true;}
    }
    return base.ProcessCmdKey(ref m,k);
  }
  void Message(string s){status.Text=s;tips.SetToolTip(status,s);}
  void Edit(string s){editing=true;input.Text=TextTools.Lines(s);input.SelectionStart=0;input.ScrollToCaret();editing=false;UpdateDirection();}
  void ClearText(){Cancel();Edit("");ResetView();input.Focus();}
  void ResetView(){
   Compact(false);last=word=raw="";home.Visible=true;output.Visible=false;Message(failed==""?DefaultStatus():failed);
  }
  string DefaultStatus(){return opt.Active=="Offline"?"仅离线词典":opt.Fallback()?"优先 MyMemory，失败时转 Google  ·  截图本地识别":"段落将发往 "+Preferences.Label(opt.Active)+"  ·  截图仅本地识别";}
  void UpdateDirection(){direction.Text=TextTools.IsEnglish(input.Text)?"英语    →    简体中文":"简体中文    →    英语";}
  internal async void Query(string text,bool force=false){
    Cancel();int id=generation;
    var q=TextTools.Clean(text,opt.Merge);Edit(q);ResetView();
    if(q.Length==0){input.Focus();return;}
    submit.Focus();
    var cfg=opt.Get(opt.Active);
    run=new CancellationTokenSource();var ct=run.Token;
    if(!force&&q.Length<=128&&TextTools.IsEnglish(q)){
      Entry item=Lexicon.Lookup(q);
      if(item!=null){Present(q,item.Word,item.Phonetic,item.Meaning,"本地词典");return;}
    }
    Message("正在请求 "+Preferences.Label(opt.Active)+"…");submit.Text="取 消";
    try{
     string answer=await TextTools.Translate(q,cfg,ct);
     if(id==generation)Present(q,!force&&TextTools.Single(q)?q.TrimEnd('.',',','!','?',':',';'):"","",answer,opt.Fallback()?"免 Key 翻译":Preferences.Label(opt.Active));
    } catch(OperationCanceledException){}catch(Exception e){
     if(id==generation){
      home.Visible=false;output.Visible=true;LayoutResult(false);
      heading.Text="翻译未完成";content.Text=TextTools.Lines(e is InvalidOperationException?e.Message:"连接失败，请检查当前翻译源与网络设置。");
      copy.Visible=collect.Visible=playUS.Visible=plain.Visible=false;
      Message("可在右上角设置中切换来源，或点翻译重试");
     }
    }finally{if(id==generation)submit.Text="翻 译  ↵";}
  }
  void Present(string q,string lemma,string ipa,string meaning,string provider){
   raw=q;word=lemma;last=meaning;
   home.Visible=false;output.Visible=true;
   bool isWord=word.Length>0;LayoutResult(isWord);
   heading.Text=isWord?word:"译文";
   pronounce.Text=ipa==""?"":"/"+ipa.Trim('/')+"/";
   subtitle.Text=(isWord&&q.Trim().ToLowerInvariant()!=word.ToLowerInvariant()?"原形  ·  ":"")+(provider=="本地词典"?"离线释义":provider);
   content.Text=TextTools.Lines(meaning);content.SelectionStart=0;content.ScrollToCaret();
   Mark();Compact(isWord);
   Message(isWord?"空格重播  ·  Ctrl+D 收藏  ·  Ctrl+L 输入":"双击译文中的英文单词可查词");
   if(isWord&&opt.AutoRead)Speak("us",false);
  }
  async void Speak(string accent,bool slow){
    string s=word==""?raw:word;
    if(s.Length>0)await voice.Say(s,accent,slow,opt.UseAudio&&word.Length>0,opt.Get(opt.Active),Message);
  }
  void Mark(){collect.Text=saved.Any(a=>a.Q==raw)?"★  已收藏":"☆  收藏";collect.Picked=collect.Text.StartsWith("★");collect.Invalidate();}
  void ToggleSave(){
   if(last=="")return;
   var prev=saved.Find(a=>a.Q==raw);bool add=prev==null;
   if(add)saved.Insert(0,new Saved{Q=raw,Word=word,IPA=pronounce.Text,A=last});else saved.Remove(prev);
   try{Store.Save("book.dat",saved);Message(add?"已加入本地生词本":"已移出本地生词本");}
   catch{if(add)saved.RemoveAt(0);else saved.Insert(0,prev);Message("保存未成功，请检查目录写入权限");}
   Mark();
  }
 }
 internal class Saved {public string Q,Word,IPA,A;}
}
