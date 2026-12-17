using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
namespace Ring {
 internal static class Inlay {
  static Color Brass=Pal.Hex("C99A56");
  static void Blade(Graphics g,Brush gold,float x,float y,float dx,float dy,float radius){
   using(var shape=new GraphicsPath()){
    float d=(float)Math.Sqrt(dx*dx+dy*dy);
    float u=dy*radius/d,v=-dx*radius/d;
    shape.AddBezier(x,y,x+dx*.25f+u,y+dy*.25f+v,x+dx*.68f+u,y+dy*.68f+v,x+dx,y+dy);
    shape.AddBezier(x+dx,y+dy,x+dx*.75f-u,y+dy*.75f-v,x+dx*.30f-u,y+dy*.30f-v,x,y);
    g.FillPath(gold,shape);
   }
  }
  public static void Star(Graphics g,Brush b,float x,float y,float size){
   var pts=new PointF[16];
   for(int i=0;i<16;i++){
    float r=size*(i%2!=0?.23f:i%4==0?1:.56f);
    pts[i]=new PointF(x+r*(float)Math.Cos(i*Math.PI/8),y+r*(float)Math.Sin(i*Math.PI/8));
   }
   g.FillPolygon(b,pts);
  }
  public static void Crest(Graphics g,int w,int h){
   var st=g.Save();g.SmoothingMode=SmoothingMode.AntiAlias;
   g.TranslateTransform(w/2f,h-Pal.D(10));g.ScaleTransform(Pal.Scale,Pal.Scale);
   using(var gold=new SolidBrush(Pal.Hex("EABD75")))
   using(var p=new Pen(Brass,.78f))
   using(var faint=new Pen(Color.FromArgb(148,Brass),.65f)){
    for(int side=0;side<2;side++){
     g.ScaleTransform(-1,1);
     using(var beam=new LinearGradientBrush(new Point(43,0),new Point(232,0),Brass,Color.FromArgb(20,Brass)))
     using(var line=new Pen(beam,.8f))g.DrawLine(line,44,0,230,0);
     g.DrawBezier(p,8,0,21,-9,31,0,50,0);
     g.DrawBezier(p,8,0,24,9,33,0,50,0);
     g.DrawBezier(faint,13,0,40,0,39,-7,69,0);
     g.DrawBezier(faint,13,0,40,0,39,7,69,0);
     g.DrawBezier(p,0,-9,1,-4,8,-2,8,0);
     g.DrawBezier(p,0,9,1,4,8,2,8,0);
     Blade(g,gold,15,0,12,-2,1.4f);
     Blade(g,gold,15,0,12,2,1.4f);
     Blade(g,gold,41,-1,13,-5,1.2f);
     Blade(g,gold,41,1,13,5,1.2f);
     Star(g,gold,74,0,2.7f);
    }
    Star(g,Brushes.Wheat,0,0,5.8f);
   }
   g.Restore(st);
  }
  public static void Edges(Graphics g,Rectangle r){
   for(int i=0;i<4;i++){
    var st=g.Save();bool right=i%2==1,bottom=i>=2;
    g.TranslateTransform(right?r.Width-1:0,bottom?r.Height-1:0);
    g.ScaleTransform(right?-Pal.Scale:Pal.Scale,bottom?-Pal.Scale:Pal.Scale);
    using(var nib=new Pen(Brass,.85f))using(var gold=new SolidBrush(Brass)){
     g.DrawBezier(nib,0,27,0,7,7,0,28,0);
     Blade(g,gold,0,20,4,-12,1.15f);Blade(g,gold,20,0,-12,3,1.1f);
     g.FillEllipse(gold,2,2,2,2);
    }
    g.Restore(st);
   }
  }
  public static void Icon(Graphics g,Rectangle r,bool ring,Color c){
   var st=g.Save();g.SmoothingMode=SmoothingMode.AntiAlias;
   g.TranslateTransform(r.Width/2f,r.Height/2f);g.ScaleTransform(Pal.Scale,Pal.Scale);
   using(var p=new Pen(c,1.2f))using(var b=new SolidBrush(c)){
    p.LineJoin=LineJoin.Round;
    if(ring){
     g.RotateTransform(-32);
     g.DrawEllipse(p,-8,-5,16,9);g.DrawArc(p,-8,-3,16,9,0,180);Star(g,b,4,-4,3.5f);
    }else{
     g.DrawLines(p,new[]{new Point(-8,5),new Point(-3,-4),new Point(0,1),new Point(3,-2),new Point(8,5),new Point(-8,5)});
     g.DrawEllipse(p,2,-7,3,3);
    }
   }
   g.Restore(st);
  }
 }
 internal sealed class KeyGuide:BasePanel {
  internal string[] KeysText;
  internal bool Drag;
  protected override void OnPaint(PaintEventArgs e){
   base.OnPaint(e);if(KeysText==null)return;
   var g=e.Graphics;
   string[] labels={"选中后翻译","截图翻译","快速输入",Drag?"拖选翻译":"收起窗口"};
   for(int i=0;i<4;i++){
    int x=Pal.D(i%2==0?3:244),y=Pal.D(i/2*38+8);
    string k=i<3?KeysText[i]:Drag?"Alt":"Esc";
    var rec=new Rectangle(x,y,Pal.D(k.Length>8?103:73),Pal.D(25));
    Pal.Tile(g,rec,Pal.Card,Pal.Line,4);
    Pal.Write(g,k.Replace("+"," + "),Pal.F(k.Length>8?11:13,false,"Segoe UI Semibold"),rec,Pal.Gold,StringAlignment.Center);
    Pal.Write(g,labels[i],Pal.F(13),new Rectangle(rec.Right+Pal.D(10),y,Pal.D(97),rec.Height),Pal.Light,StringAlignment.Near);
   }
  }
 }
}
