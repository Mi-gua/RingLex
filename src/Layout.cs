using System;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
namespace Ring {
 internal partial class Reader {
  KeyGuide guide;
  void EditOriginal(){Compact(false);input.Focus();input.SelectAll();}
  void Compact(bool on){
    if(on==compact)return;
    compact=on;
    SuspendLayout();body.SuspendLayout();
    int delta=on?125:0;
    if(view==null)ClientSize=new Size(Pal.D(W),Pal.D(H-delta));
    body.Height=Pal.D(H-Banner-delta);
    editor.Visible=!on;
    output.Top=Pal.D(161-delta);
    bottom.Top=Pal.D(368-delta);
    clear.Text=on?"编辑":"清空";
    if(on){
     direction.Text=raw.ToLowerInvariant()!=word.ToLowerInvariant()?"英汉词典    /    "+raw:"英汉词典";
     if(output.Visible)playUS.Focus();
    }else UpdateDirection();
    body.ResumeLayout();ResumeLayout();
    if(Visible&&!on&&Left>-10000){
     var r=Screen.FromControl(this).WorkingArea;
     if(Bottom>r.Bottom)Top=Math.Max(r.Top,r.Bottom-Height-8);
    }
  }
  readonly string[][] samples={
    new[]{"hypothesis","robust","gradient descent"},
    new[]{"whisper","dawn","starlight"},
    new[]{"evidence","model","significance"},
    new[]{"ancient","mist","fellowship"}};
  readonly Leaf[] sampleButtons=new Leaf[3];int sampleGroup=0;
  void NextExamples(){
   sampleGroup=(sampleGroup+1)%samples.Length;
   for(int i=0;i<3;i++)sampleButtons[i].Text=samples[sampleGroup][i];
  }
  void AddHomeButton(Control panel,int x,int y){
   var button=Pal.Button(panel,"\uE80F",x,y,30,28,GoHome,4,15);
   button.Font=Pal.F(15,false,"Segoe MDL2 Assets");
   button.Name="HomeButton";button.AccessibleName="返回主页";
   tips.SetToolTip(button,"返回主页  ·  Alt + Home");
  }
  void BuildUI(){
   direction=Pal.Label(body,"英语    →    简体中文",23,1,235,30,13,Pal.Gold,true);
   var camera=Pal.Button(body,"框选截图",302,0,111,30,TakeShot,0,13);
   camera.AccessibleName="截图翻译";
   clear=Pal.Button(body,"清空",419,0,60,30,()=>{if(compact)EditOriginal();else ClearText();},0);
   var pad=Pal.Box(body,20,36,460,116,Pal.Card);
   editor=(Panel)pad.Parent;
   input=Pal.Input(pad,"输入单词，或粘贴一段论文原文…",6,7,422,54,16);
   input.AttachRail();
   input.AccessibleName="可编辑原文";
   input.TextChanged+=(s,e)=>{
     if(editing)return;Cancel();ResetView();UpdateDirection();
   };
   input.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Enter&&e.Shift){e.SuppressKeyPress=true;input.SelectedText="\r\n";}};
   source=Pal.Label(pad,"MyMemory  ·  免 Key",6,67,302,34,12,Pal.Dim);
   source.Cursor=Cursors.Hand;source.Click+=(s,e)=>Settings();tips.SetToolTip(source,"修改来源与 API");
   submit=Pal.Button(pad,"翻 译  ↵",343,67,94,34,()=>{if(submit.Text=="取 消"){Cancel();Message("已取消请求");}else Query(input.Text);},2,14);
   home=Pal.Panel(body,20,163,460,197,Pal.Base);
   Pal.Label(home,"离线查词",3,4,166,27,14,Pal.Light,true);
   var random=Pal.Button(home,"换一组",374,4,84,27,()=>NextExamples(),0,12);
   tips.SetToolTip(random,"切换离线词条，包含论文常用词与中洲意象");
   int pos=2;
   var examples=samples[0];
   int[] widths={140,104,194};
   for(int i=0;i<examples.Length;i++){
    int slot=i;var b=sampleButtons[i]=Pal.Button(home,examples[i],pos,41,widths[i],39,()=>Query(sampleButtons[slot].Text),1,16);b.Font=Pal.F(16,false,"Segoe UI");pos+=widths[i]+9;
   }
   Pal.LineAt(home,4,101,452);
   guide=new KeyGuide{BackColor=Pal.Base};Pal.Place(home,guide,1,112,458,81);
   output=Pal.Panel(body,20,161,460,204,Pal.Base);
   heading=Pal.Label(output,"",0,0,287,39,28,Pal.Light,false,"Segoe UI Semibold");
   subtitle=Pal.Label(output,"",288,3,171,35,12,Pal.Green);
   subtitle.TextAlign=ContentAlignment.MiddleRight;
   pronounce=Pal.Label(output,"",1,41,210,30,16,Pal.Gold,false,"Segoe UI");
   playUK=Pal.Button(output,"英音",229,43,67,30,()=>Speak("uk",false),1);
   playUS=Pal.Button(output,"美音",305,43,67,30,()=>Speak("us",false),1);
   playSlow=Pal.Button(output,"慢速",381,43,76,30,()=>Speak("us",true),1);
   tips.SetToolTip(playSlow,"使用本机语音减速朗读");
   content=Pal.Input(output,"",4,83,440,76,16);content.ReadOnly=true;content.AccessibleName="译文与释义";
   content.DoubleClick+=(s,e)=>{var a=content.SelectedText.Trim();if(TextTools.Single(a))BeginInvoke((Action)(()=>Query(a)));};
   content.AttachRail();
   plain=Pal.Button(output,"在线翻译",0,166,88,32,()=>Query(raw,true),0);
   collect=Pal.Button(output,"☆  收藏",269,166,97,32,ToggleSave,0);
   copy=Pal.Button(output,"复制释义",373,166,86,32,()=>{
     try{Clipboard.SetText(TextTools.Lines(last));Message("已复制到剪贴板");}catch{Message("剪贴板忙，请稍后重试");}
   },4);
   bottom=Pal.Panel(body,0,368,W,38,Pal.Base);
   Pal.LineAt(bottom,20,4,460);
   AddHomeButton(bottom,17,7);
   status=Pal.Label(bottom,"",54,7,335,27,12f,Pal.Dim);
   Pal.Button(bottom,"生词本  ›",394,7,87,27,ShowBook,4);
   RefreshHelp();ResetView();
  }
  void RefreshHelp(){
    int idx=Preferences.Index(opt.Active);
    source.Text=idx<0?"选择翻译源":Preferences.Names[idx];
    guide.KeysText=opt.Keys;guide.Drag=opt.Gesture;guide.Invalidate();
  }
  void LayoutResult(bool isWord){
    subtitle.Text="";pronounce.Visible=playUK.Visible=playSlow.Visible=isWord;
    playUS.Visible=collect.Visible=copy.Visible=true;
    plain.Visible=isWord&&opt.Active!="Offline";playUS.Text=isWord?"美音":"朗读原文";
    LayoutResultAtScale(isWord);
  }
  void LayoutResultAtScale(bool isWord){
    heading.Font=isWord?Pal.F(27,false,"Segoe UI Semibold"):Pal.F(16,true);
    copy.Text=isWord?"复制释义":"复制译文";
    playUS.SetBounds(Pal.D(isWord?305:0),Pal.D(isWord?43:166),Pal.D(isWord?67:92),Pal.D(isWord?30:32));
    playUS.Style=isWord?1:0;
    var area=(Rectangle)content.Tag;area.Y=isWord?83:43;area.Height=isWord?76:116;
    content.Tag=area;content.Top=Pal.D(area.Y);content.Rail.Sync();
  }
  void Back(){
   if(view==null)return;
   var old=view;view=null;Controls.Remove(old);old.Dispose();
   ClientSize=new Size(Pal.D(W),Pal.D(compact?H-125:H));body.Visible=true;
   top.Scene=Scene;scenery.Visible=fold.Visible=true;
   pin.Left=Pal.D(333);book.Left=Pal.D(365);gear.Left=Pal.D(397);
   gear.Picked=book.Picked=false;gear.Enabled=book.Enabled=true;gear.Invalidate();book.Invalidate();
   RefreshHelp();
  }
  void Page(string title,bool prefs,int height){
   Cancel();transient=false;Back();body.Visible=false;
   scenery.Visible=fold.Visible=false;
   pin.Left=Pal.D(365);book.Left=Pal.D(397);gear.Left=Pal.D(429);
   if(!prefs)top.Scene="library.jpg";
   gear.Enabled=prefs;book.Enabled=!prefs;gear.Picked=prefs;book.Picked=!prefs;
   var rect=Screen.FromControl(this).WorkingArea;
   int target=Math.Min(Pal.D(height+Banner),rect.Height-8);
   ClientSize=new Size(Pal.D(W),target);if(Bottom>rect.Bottom)Top=rect.Bottom-Height;
   view=Pal.Panel(this,0,Banner,W,height,Pal.Base);view.Height=target-Pal.D(Banner);
   view.AutoScroll=true;view.AutoScrollMinSize=new Size(0,Pal.D(height));
   Pal.Label(view,title,20,0,330,36,19,Pal.Light,true);
   Pal.Button(view,"‹  返回",397,0,79,32,Back,0);
  }
  void ShowBook(){
    Page("生词本",false,H-Banner);
    var search=Pal.Input(Pal.Box(view,20,45,460,40,Pal.Card),"搜索英文、释义或翻译过的句子",5,4,430,25,14,false);
    var list=new ListBox{BorderStyle=BorderStyle.None,BackColor=Pal.Base,ForeColor=Pal.Light,IntegralHeight=false,ItemHeight=Pal.D(61),DrawMode=DrawMode.OwnerDrawFixed,Font=Pal.F(15)};
    Pal.Place(view,list,20,97,460,244);
    AddHomeButton(view,17,356);
    var footer=Pal.Label(view,"",54,355,265,33,12,Pal.Dim);
    var empty=Pal.Label(view,"点「☆ 收藏」，在这里重温词语和句子。",30,156,430,50,14,Pal.Dim);empty.TextAlign=ContentAlignment.MiddleCenter;
    var open=Pal.Button(view,"查看词条",373,353,104,34,()=>{
     var item=list.SelectedItem as Saved;if(item==null)return;Back();Edit(item.Q);Present(item.Q,item.Word,item.IPA,item.A,"本地收藏");submit.Focus();
    },2);
    list.DrawItem+=(o,e)=>{
      if(e.Index<0||e.Index>=list.Items.Count)return;
      var a=(Saved)list.Items[e.Index];
      var r=e.Bounds;
      using(var b=new SolidBrush((e.State&DrawItemState.Selected)>0?Pal.Raised:Pal.Base))e.Graphics.FillRectangle(b,r);
      var rr=new Rectangle(r.X+Pal.D(10),r.Y+Pal.D(5),r.Width-Pal.D(20),Pal.D(24));
      using(var pen=new Pen(Pal.Line))e.Graphics.DrawLine(pen,r.Left,r.Bottom-1,r.Right,r.Bottom-1);
      Pal.Write(e.Graphics,a.Q.Replace("\n"," "),Pal.F(15,true),rr,Pal.Gold,StringAlignment.Near);rr.Y+=Pal.D(25);
      Pal.Write(e.Graphics,a.A.Replace("\n"," "),Pal.F(13),rr,Pal.Light,StringAlignment.Near);
    };
    Action update=()=>{
      list.BeginUpdate();list.Items.Clear();string query=search.Text.Trim();
      foreach(var a in saved)if((a.Q+" "+a.A).IndexOf(query,StringComparison.OrdinalIgnoreCase)>=0)list.Items.Add(a);
      open.Enabled=list.Items.Count>0;if(open.Enabled)list.SelectedIndex=0;
      empty.Visible=!open.Enabled;list.Visible=open.Enabled;
      if(saved.Count>0)empty.Text="没有匹配的收藏";
      footer.Text=list.Items.Count+" 条收藏    ·    双击查看词条";list.EndUpdate();
    };
    search.TextChanged+=(o,e)=>update();list.DoubleClick+=(o,e)=>open.PerformClick();
    list.KeyDown+=(o,e)=>{if(e.KeyCode==Keys.Enter)open.PerformClick();};
    update();search.Focus();
  }
 }
}
