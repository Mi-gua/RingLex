using System;
using System.Linq;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Collections.Generic;
namespace Ring {
 internal static class Pal {
  internal static Color Hex(string s){return ColorTranslator.FromHtml("#"+s);}
  public static Color Base=Hex("101312"),Card=Hex("1B211F"),Raised=Hex("343126"),Gold=Hex("EFCA8D"),Light=Hex("F4EEE1"),Dim=Hex("C0BBAF"),Green=Hex("C9AA7C"),Line=Hex("594B36"),Deep=Hex("191108"),Amber=Hex("FFE0AE");
  public static float Scale=1;
  static Dictionary<string,Font> fonts=new Dictionary<string,Font>();
  public static int D(float n){return (int)Math.Round(n*Scale);}
  public static Font F(float n,bool bold=false,string family="Microsoft YaHei UI"){
    string k=Scale.ToString()+"|"+n.ToString()+bold+family;Font f;
    if(!fonts.TryGetValue(k,out f))fonts[k]=f=new Font(family,n*Scale,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);
    return f;
  }
  public static Image ImageResource(string n){
    using(var stm=Assembly.GetExecutingAssembly().GetManifestResourceStream(n))using(var im=Image.FromStream(stm))return new Bitmap(im);
  }
  public static GraphicsPath Round(Rectangle r,int size){
    int d=Math.Min(Math.Min(r.Height,r.Width),D(size)*2);var p=new GraphicsPath();
    p.AddArc(r.Left,r.Top,d,d,180,90);p.AddArc(r.Right-d,r.Top,d,d,270,90);p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);p.AddArc(r.Left,r.Bottom-d,d,d,90,90);p.CloseFigure();return p;
  }
  public static void Tile(Graphics g,Rectangle rect,Color fill,Color outline,int radius){
    g.SmoothingMode=SmoothingMode.AntiAlias;
    using(var p=Round(new Rectangle(rect.X,rect.Y,rect.Width-1,rect.Height-1),radius))
    using(var b=new SolidBrush(fill))using(var pen=new Pen(outline)){g.FillPath(b,p);if(outline.A!=0)g.DrawPath(pen,p);}
  }
  public static void Place(Control root,Control c,int x,int y,int w,int h){
    c.Tag=new Rectangle(x,y,w,h);c.SetBounds(D(x),D(y),D(w),D(h));root.Controls.Add(c);
  }
  public static Label Label(Control root,string s,int x,int y,int w,int h,float size,Color color,bool bold=false,string family="Microsoft YaHei UI"){
    var c=new Ink{ForeColor=color,BackColor=root.BackColor,Text=s,Font=F(size,bold,family),TextAlign=ContentAlignment.MiddleLeft,UseMnemonic=false,AutoEllipsis=true,AutoSize=false};
    Place(root,c,x,y,w,h);return c;
  }
  public static Leaf Button(Control root,string s,int x,int y,int w,int h,Action act,int kind=0,float size=13){
    var b=new Leaf{Text=s,Style=kind,Font=F(size,kind==2)};
    b.Click+=(o,e)=>act();Place(root,b,x,y,w,h);return b;
  }
  public static HintBox Input(Control root,string s,int x,int y,int w,int h,float size=15,bool multiline=true) {
   var b=new HintBox{Multiline=multiline,BorderStyle=BorderStyle.None,Font=F(size),BackColor=root.BackColor,ForeColor=Light,Hint=s,AcceptsReturn=true,WordWrap=true,MaxLength=30000,ShortcutsEnabled=true};
   Place(root,b,x,y,w,h);return b;
  }
  public static Panel Panel(Control root,int x,int y,int w,int h,Color bg){
   var p=new BasePanel{BackColor=bg};Place(root,p,x,y,w,h);return p;
  }
  public static Panel Box(Control root,int x,int y,int w,int h,Color bg){
   var t=new Frame{Fill=bg,BackColor=root.BackColor};Place(root,t,x,y,w,h);
   return Panel(t,8,4,w-16,h-8,bg);
  }
  public static void LineAt(Control root,int x,int y,int w){
   var p=new BasePanel{BackColor=root.BackColor};Place(root,p,x,y-3,w,7);
   p.Paint+=(sender,e)=>{
    Graphics g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
    int mid=p.Width/2;float cy=(p.Height-1)/2f;
    using(var shade=new LinearGradientBrush(p.ClientRectangle,Line,Line,0f)){
     var stops=new ColorBlend(5);
     stops.Colors=new[]{Hex("352E26"),Hex("59442D"),Hex("B69054"),Hex("59442D"),Hex("352E26")};
     stops.Positions=new[]{0f,.4f,.5f,.6f,1f};shade.InterpolationColors=stops;
     using(var pen=new Pen(shade,1)){
      g.DrawLine(pen,0,cy,mid-D(7),cy);g.DrawLine(pen,mid+D(7),cy,p.Width,cy);
      g.DrawPolygon(pen,new[]{new PointF(mid-D(4),cy),new PointF(mid,cy-D(2)),new PointF(mid+D(4),cy),new PointF(mid,cy+D(2))});
     }
    }
   };
  }
  public static void Write(Graphics g,string text,Font font,RectangleF rect,Color ink,StringAlignment align){
   if(string.IsNullOrEmpty(text)||rect.Width<1||rect.Height<1)return;
   g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
   using(var brush=new SolidBrush(ink))
   using(var fmt=new StringFormat(StringFormatFlags.NoWrap)){
     fmt.Alignment=align;fmt.LineAlignment=StringAlignment.Center;fmt.Trimming=StringTrimming.EllipsisCharacter;
     if(font.Size<31&&font.Name!="Segoe MDL2 Assets"){
       // A high-resolution alpha mask avoids embedded monochrome CJK bitmaps.
       int w=(int)Math.Ceiling(rect.Width),h=(int)Math.Ceiling(rect.Height);
       using(var im=new Bitmap(w*3,h*3,PixelFormat.Format32bppPArgb))
       using(var glyph=Graphics.FromImage(im)){
        glyph.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        glyph.DrawString(text,F(font.Size*3/Scale,font.Bold,font.Name),brush,new RectangleF(0,0,w*3,h*3),fmt);
        var original=g.Save();g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.PixelOffsetMode=PixelOffsetMode.HighQuality;
        g.DrawImage(im,rect);g.Restore(original);
       }
     }else g.DrawString(text,font,brush,rect,fmt);
   }
  }
 }
 internal sealed class Ink:Label {
  public Ink(){DoubleBuffered=true;}
  protected override void OnPaint(PaintEventArgs e){
    if(Text.IndexOf('\n')>=0){
     var lines=Text.Split('\n');int h=Font.Height+Pal.D(2),y=(Height-h*lines.Length)/2;
     foreach(var l in lines){Pal.Write(e.Graphics,l,Font,new Rectangle(1,y,Width-2,h),ForeColor,StringAlignment.Near);y+=h;}
     return;
    }
    var r=ClientRectangle;r.Inflate(-1,0);
    Pal.Write(e.Graphics,Text,Font,r,ForeColor,TextAlign==ContentAlignment.MiddleRight?StringAlignment.Far:TextAlign==ContentAlignment.MiddleCenter?StringAlignment.Center:StringAlignment.Near);
  }
 }
 internal class BasePanel:Panel{public BasePanel(){DoubleBuffered=true;}}
 internal class Frame:BasePanel {
  public Color Fill;
  protected override void OnEnter(EventArgs e){base.OnEnter(e);Invalidate();}
  protected override void OnLeave(EventArgs e){base.OnLeave(e);Invalidate();}
  protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);Pal.Tile(e.Graphics,ClientRectangle,Fill,ContainsFocus?Pal.Hex("967448"):Pal.Line,7);if(Height>Pal.D(80))Inlay.Edges(e.Graphics,ClientRectangle);}
 }
 internal sealed class Leaf:Button {
  public int Style;public bool LeftAlign;public bool Picked;bool over;
  public Leaf(){FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.Opaque|ControlStyles.ResizeRedraw,true);BackColor=Pal.Base;Cursor=Cursors.Hand;}
  protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);over=true;Invalidate();}
  protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);over=false;Invalidate();}
  protected override void OnPaint(PaintEventArgs e){
   bool hover=over||Focused&&ShowFocusCues;
   Color fill=Style==2?(hover?Pal.Amber:Pal.Gold):hover?Pal.Raised:Style==1?Pal.Card:Style==3?Pal.Deep:Color.Transparent;
   Color ink=!Enabled?Pal.Dim:Style==2?Pal.Deep:Picked||Style==4?Pal.Gold:hover?Pal.Light:Style==0?Pal.Dim:Pal.Light;
   Graphics g=e.Graphics;
   g.SmoothingMode=SmoothingMode.None;g.PixelOffsetMode=PixelOffsetMode.Default;
   // Paint the complete local background on each frame, including rounded
   // corners. Never replay a sibling or rely on a transparent WinForms button.
   var banner=Parent as Head;
   g.CompositingMode=CompositingMode.SourceCopy;
   if(banner!=null)banner.PaintSlice(g,Bounds);
   else using(var bg=new SolidBrush(Parent==null?Pal.Base:Parent.BackColor))g.FillRectangle(bg,ClientRectangle);
   g.CompositingMode=CompositingMode.SourceOver;
   if(Style==2||Style==1){
     g.SmoothingMode=SmoothingMode.AntiAlias;
     using(var path=Pal.Round(new Rectangle(0,0,Width-1,Height-1),5))
     using(var shade=new LinearGradientBrush(ClientRectangle,
       Style==2?(hover?Pal.Hex("FFECCA"):Pal.Hex("F9D69E")):(hover?Pal.Hex("493829"):Pal.Hex("262B26")),
       Style==2?(hover?Pal.Hex("D9A363"):Pal.Hex("CA904F")):(hover?Pal.Hex("2C211A"):Pal.Hex("171B19")),90f))
     using(var rule=new Pen(Style==2?Pal.Hex("F0CB90"):hover?Pal.Gold:Pal.Hex("645037"))){
       if(Style==2){
        shade.InterpolationColors=new ColorBlend{
         Colors=new[]{Pal.Hex("FFEDBA"),hover?Pal.Hex("FFE3A3"):Pal.Hex("F7D496"),hover?Pal.Hex("F5C37E"):Pal.Hex("DFA761"),Pal.Hex("BF8847")},
         Positions=new[]{0f,.15f,.82f,1f}};
       }
       g.FillPath(shade,path);g.DrawPath(rule,path);
       if(Style==2){
        var inner=ClientRectangle;inner.Inflate(-Pal.D(3),-Pal.D(3));inner.Width--;inner.Height--;
        using(var fine=Pal.Round(inner,3))using(var pen=new Pen(Color.FromArgb(115,115,68,24),.8f*Pal.Scale))g.DrawPath(pen,fine);
       }
     }
   }else if(fill.A>0)Pal.Tile(g,ClientRectangle,fill,Style==3?Pal.Line:Color.Transparent,5);
   var rect=ClientRectangle;
   if(LeftAlign)rect.Inflate(-Pal.D(10),0);
   if(Style==6){
    var track=new Rectangle(Pal.D(5),Pal.D(8),Pal.D(27),Pal.D(14));
    Pal.Tile(g,track,Picked?Pal.Hex("6C4C25"):Pal.Card,Picked?Pal.Gold:Pal.Hex("706B60"),7);
    using(var b=new SolidBrush(Picked?Pal.Amber:Pal.Dim))g.FillEllipse(b,Pal.D(Picked?20:8),Pal.D(10.5f),Pal.D(8),Pal.D(8));
    rect.X+=Pal.D(29);rect.Width-=Pal.D(29);
   }
   if(Style==1&&LeftAlign){
    var state=g.Save();g.SmoothingMode=SmoothingMode.AntiAlias;
    g.TranslateTransform(Width-Pal.D(18),Height/2f);g.ScaleTransform(Pal.Scale,Pal.Scale);
    using(var p=new Pen(Pal.Gold,1.2f))g.DrawLines(p,new[]{new Point(-4,-2),new Point(0,2),new Point(4,-2)});
    g.Restore(state);
   }
   if(Style==5){
    if(!hover){
     var state=g.Save();g.SmoothingMode=SmoothingMode.AntiAlias;
     using(var circle=new GraphicsPath()){
      circle.AddEllipse(rect);
      using(var shade=new PathGradientBrush(circle)){
       shade.CenterColor=Color.FromArgb(157,7,7,5);shade.SurroundColors=new[]{Color.FromArgb(0,7,7,5)};
       shade.FocusScales=new PointF(.34f,.34f);g.FillPath(shade,circle);
      }
     }
     g.Restore(state);
    }
    if(Text=="\uE91B"||Text=="\uECCA"){Inlay.Icon(g,rect,Text=="\uECCA",Text=="\uECCA"?Pal.Gold:ink);return;}
    if(Picked)ink=Pal.Amber;
   }
   var mark=Text=="美音"||Text=="英音"?"\uE767":Text=="慢速"?"\uE916":Text=="框选截图"?"\uE722":"";
   if(mark!=""){
     int start=Pal.D(Text=="框选截图"?17:7);
     Pal.Write(g,mark,Pal.F(13,false,"Segoe MDL2 Assets"),new RectangleF(start,0,Pal.D(16),Height),Pal.Gold,StringAlignment.Center);
     rect.X+=Pal.D(17);rect.Width-=Pal.D(17);
   }
   Pal.Write(g,Text,Font,rect,ink,LeftAlign?StringAlignment.Near:StringAlignment.Center);
  }
 }
 internal sealed class HintBox:TextBox {
  public string Hint="";
  internal TextRail Rail;
  int wheel;
  internal void AttachRail(){
   Rail=new TextRail(this);Parent.Controls.Add(Rail);
   LocationChanged+=(s,e)=>Rail.Sync();SizeChanged+=(s,e)=>Rail.Sync();
   TextChanged+=(s,e)=>Rail.Sync();VisibleChanged+=(s,e)=>Rail.Sync();
   FontChanged+=(s,e)=>Rail.Sync();Rail.Sync();
  }
  internal void Roll(int delta){
   wheel+=delta;int turns=wheel/120;wheel-=turns*120;
   int count=SystemInformation.MouseWheelScrollLines;
   if(turns!=0)Rail.ScrollTo(Rail.First-turns*(count<0?Rail.Page:Math.Min(count,Rail.Page)));
  }
  protected override void WndProc(ref Message m){
    if(Rail!=null&&m.Msg==0x20a){Roll((short)(m.WParam.ToInt64()>>16));return;}
    base.WndProc(ref m);
    if(Rail!=null&&(m.Msg==15||m.Msg==0x115||m.Msg==0x100||m.Msg==0xb6||m.Msg==0xb7||m.Msg==0xc2||m.Msg==0x201||m.Msg==0x202))Rail.Sync();
    if((m.Msg==15||m.Msg==0x318||m.Msg==0x317)&&TextLength==0&&Hint.Length>0&&!IsDisposed)
      using(var g=m.Msg==15||m.WParam==IntPtr.Zero?CreateGraphics():Graphics.FromHdc(m.WParam)){
        var r=ClientRectangle;r.Height=Math.Min(r.Height,Font.Height+Pal.D(2));r.X+=Pal.D(2);r.Width-=Pal.D(3);
        using(var b=new SolidBrush(BackColor))g.FillRectangle(b,r);
        Pal.Write(g,Hint,Font,r,Pal.Dim,StringAlignment.Near);
      }
  }
  protected override void OnKeyDown(KeyEventArgs e){
   if(e.Control&&e.KeyCode==Keys.A){SelectAll();e.SuppressKeyPress=true;}
   base.OnKeyDown(e);
  }
 }
 // Keep the native EDIT for selection, IME and accessibility. Its visual
 // lines include soft wraps. Read the viewport without moving the caret.
 internal sealed class TextRail:Control {
  readonly HintBox box;int page=1,total=1,first,offset;bool hot,busy;
  internal int First{get{return first;}}
  internal int Page{get{return page;}}
  internal TextRail(HintBox target){
   box=target;BackColor=box.BackColor;TabStop=false;DoubleBuffered=true;Cursor=Cursors.Hand;
   SetStyle(ControlStyles.Selectable,false);AccessibleName="滚动文本";
  }
  int Value(int message){return Native.SendMessage(box.Handle,message,IntPtr.Zero,IntPtr.Zero).ToInt32();}
  internal void Sync(){
   if(busy||IsDisposed||box.IsDisposed||!box.IsHandleCreated)return;
   busy=true;
   try{
    int rows=Value(0xba),top=Value(0xce);
    int line=box.Font.Height;
    if(rows>1){
     int i=box.GetFirstCharIndexFromLine(top),j=box.GetFirstCharIndexFromLine(top+1);
     if(i>=0&&j>=0&&j<box.TextLength){
      int d=box.GetPositionFromCharIndex(j).Y-box.GetPositionFromCharIndex(i).Y;
      if(d>0)line=d;
     }
    }
    int available=Pal.D(((Rectangle)box.Tag).Height);
    int visible=Math.Max(1,available/line);
    // Constrain the native text area to complete rows, including after DPI changes.
    int height=Math.Min(available,visible*line);
    if(height>0&&box.Height!=height){box.Height=height;top=Value(0xce);}
    var bounds=new Rectangle(box.Right+Pal.D(2),box.Top,Pal.D(10),box.Height);
    bool changed=Bounds!=bounds||rows!=total||visible!=page||first!=top;
    if(Bounds!=bounds)Bounds=bounds;
    total=rows;page=visible;first=top;
    Visible=box.Visible&&total>page;
    if(changed)Invalidate();
   }finally{busy=false;}
  }
  int Length{get{return Math.Min(Height,Math.Max(Pal.D(15),Height*page/Math.Max(1,total)));}}
  int Y{get{return (int)Math.Round((Height-Length)*Math.Min(1,first/(double)Math.Max(1,total-page)));}}
  internal void ScrollTo(int row){
   Sync();int delta=Math.Max(0,Math.Min(total-page,row))-first;
   if(delta!=0)Native.SendMessage(box.Handle,0xb6,IntPtr.Zero,(IntPtr)delta);
   Sync();
  }
  void Drag(int y){ScrollTo((int)Math.Round((y-offset)*(total-page)/(double)Math.Max(1,Height-Length)));}
  protected override void OnMouseDown(MouseEventArgs e){
   if(e.Button!=MouseButtons.Left)return;
   offset=e.Y>=Y&&e.Y<Y+Length?e.Y-Y:Length/2;Capture=true;Drag(e.Y);
  }
  protected override void OnMouseMove(MouseEventArgs e){if(Capture)Drag(e.Y);}
  protected override void OnMouseUp(MouseEventArgs e){Capture=false;Invalidate();}
  protected override void OnMouseWheel(MouseEventArgs e){box.Roll(e.Delta);}
  protected override void OnMouseEnter(EventArgs e){hot=true;Invalidate();}
  protected override void OnMouseLeave(EventArgs e){hot=false;Invalidate();}
  protected override void OnPaint(PaintEventArgs e){
   int w=Math.Max(3,Pal.D(hot||Capture?5:3));
   var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
   using(var p=new Pen(Pal.Line,Math.Max(1,Pal.Scale)))g.DrawLine(p,Width/2,1,Width/2,Height-2);
   using(var path=Pal.Round(new Rectangle((Width-w)/2,Y,w,Length-1),2))
   using(var b=new LinearGradientBrush(ClientRectangle,hot||Capture?Pal.Amber:Pal.Gold,Pal.Hex("A47B42"),90f))g.FillPath(b,path);
  }
 }
 internal class Head:BasePanel {
  Bitmap cache;string scene="valley.jpg";
  public string Scene{
   get{return scene;}
   set{if(scene==value)return;scene=value;if(cache!=null)cache.Dispose();cache=null;Invalidate(true);}
  }
  public Head(){
   MouseDown+=(o,e)=>{if(e.Button==MouseButtons.Left){Native.ReleaseCapture();Native.SendMessage(FindForm().Handle,0xA1,new IntPtr(2),IntPtr.Zero);}};
  }
  protected override void OnPaintBackground(PaintEventArgs e){PaintSlice(e.Graphics,ClientRectangle);}
  public void PaintSlice(Graphics output,Rectangle section){
   if(cache==null||cache.Size!=Size){
    if(cache!=null)cache.Dispose();
    cache=new Bitmap(Width,Height,PixelFormat.Format32bppPArgb);
    using(var g=Graphics.FromImage(cache))
    using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream(Scene))
    using(var sky=Image.FromStream(stream)){
     g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.PixelOffsetMode=PixelOffsetMode.HighQuality;
     float ratio=Math.Max((float)Width/sky.Width,(float)Height/sky.Height);
     float w=sky.Width*ratio,h=sky.Height*ratio;g.DrawImage(sky,(Width-w)/2,(Height-h)/2,w,h);
     using(var shade=new LinearGradientBrush(ClientRectangle,Color.Black,Pal.Base,90f)){
      var grad=new ColorBlend(7);
      grad.Positions=new[]{0f,.11f,.33f,.58f,.73f,.915f,1f};
      grad.Colors=new[]{Color.FromArgb(187,4,3,3),Color.FromArgb(125,10,7,5),Color.Transparent,Color.Transparent,Color.FromArgb(26,Pal.Base),Color.FromArgb(223,Pal.Base),Pal.Base};
      shade.InterpolationColors=grad;g.FillRectangle(shade,ClientRectangle);
     }
     using(var br=new SolidBrush(Pal.Base))g.FillRectangle(br,0,Height-1,Width,1);
     Inlay.Crest(g,Width,Height);
     using(var mark=Pal.ImageResource("letter.png")){
       g.DrawImage(mark,new Rectangle(Pal.D(19),Pal.D(10),Pal.D(104),Pal.D(44)));
     }
     using(var p=new Pen(Color.FromArgb(145,205,168,112),Math.Max(1,Pal.Scale*.75f)))g.DrawLine(p,Pal.D(135),Pal.D(18),Pal.D(135),Pal.D(33));
     Pal.Write(g,"戒 语",Pal.F(15),new Rectangle(Pal.D(146),Pal.D(11),Pal.D(64),Pal.D(28)),Pal.Light,StringAlignment.Near);
    }
   }
   output.DrawImage(cache,new Rectangle(Point.Empty,section.Size),section,GraphicsUnit.Pixel);
  }
  protected override void Dispose(bool disposing){if(disposing&&cache!=null){cache.Dispose();cache=null;}base.Dispose(disposing);}
 }
 internal class DarkRenderer:ToolStripProfessionalRenderer {
  protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e){e.Graphics.Clear(Pal.Base);}
  protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e){using(var p=new Pen(Pal.Line))e.Graphics.DrawRectangle(p,0,0,e.ToolStrip.Width-1,e.ToolStrip.Height-1);}
  protected override void OnRenderImageMargin(ToolStripRenderEventArgs e){}
  protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e){if(e.Item.Selected)using(var b=new SolidBrush(Pal.Raised))e.Graphics.FillRectangle(b,new Rectangle(Point.Empty,e.Item.Size));}
  protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e){e.TextColor=e.Item.Selected?Pal.Gold:Pal.Light;base.OnRenderItemText(e);}
 }
}
