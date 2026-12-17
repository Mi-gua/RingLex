using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;
namespace Ring {
 internal sealed class Look {
  public int Scene=0,X=0,Y=0;
  public bool Floating=true,Placed=false;
 }
 internal sealed class Pendant:Form {
  [DllImport("user32.dll",SetLastError=true)] static extern bool UpdateLayeredWindow(IntPtr hwnd,IntPtr dest,ref Point pt,ref Size size,IntPtr src,ref Point origin,int key,ref int blend,int flags);
  [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
  [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
  [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr obj);
  [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
  readonly Action open,record;
  Point down,start;
  bool held,moved,hot;
  Bitmap lit,rest;
  public Pendant(Action expand,Action save){
   open=expand;record=save;TopMost=true;ShowInTaskbar=false;AutoScaleMode=AutoScaleMode.None;
   FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.Manual;
   Text="戒语 · 悬浮魔戒";AccessibleName="单击展开，拖动移位，右键菜单";Cursor=Cursors.Hand;
  }
  protected override bool ShowWithoutActivation{get{return true;}}
  protected override CreateParams CreateParams{
   get{var p=base.CreateParams;p.ExStyle|=0x80000|0x80|0x08000000;return p;}
  }
  internal Point Center{get{return new Point(Left+Width/2,Top+Height/2);}}
  // Only rebuild the two still surfaces when moving between DPI scales.
  internal static Bitmap Surface(int n,bool glow){
   int side=(int)Math.Round(n*0.71),edge=(n-side)/2;
   var img=new Bitmap(n,n,PixelFormat.Format32bppPArgb);
   using(var g=Graphics.FromImage(img))using(var icon=Pal.ImageResource("signet.png")){
    g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.PixelOffsetMode=PixelOffsetMode.HighQuality;
    g.DrawImage(icon,new Rectangle(edge,edge,side,side));
   }
   var bits=img.LockBits(new Rectangle(0,0,n,n),ImageLockMode.ReadWrite,PixelFormat.Format32bppPArgb);
   try{
    byte[] data=new byte[bits.Stride*n];Marshal.Copy(bits.Scan0,data,0,data.Length);
    var sum=new int[n+1,n+1];
    for(int y=0;y<n;y++)for(int x=0;x<n;x++){
     int i=y*bits.Stride+x*4;int a=data[i+3];
     if(a<9){a=0;Array.Clear(data,i,4);}
     sum[x+1,y+1]=sum[x,y+1]+sum[x+1,y]-sum[x,y]+a;
    }
    for(int y=0;y<n;y++)for(int x=0;x<n;x++){
     int i=y*bits.Stride+x*4,a=data[i+3];
     int shadow=0;
     for(int j=1;j<=3;j++){
      int r=Math.Max(1,n*j/32),yy=y-n/24;
      int l=Math.Max(0,x-r),t=Math.Max(0,yy-r),b=Math.Max(0,Math.Min(n,yy+r+1)),right=Math.Min(n,x+r+1);
      shadow+=(sum[right,b]-sum[right,t]-sum[l,b]+sum[l,t])/((2*r+1)*(2*r+1));
     }
     shadow=shadow*(255-a)/1360;
     // Windows routes clicks only through pixels with exactly zero alpha.
     // Keep shadows outside the band. No nonzero halo across its opening.
     int left=sum[x,y+1]-sum[x,y],whole=sum[n,y+1]-sum[n,y];
     if(shadow<5||(left>=128&&whole-left-a>=128))shadow=0;
     if(glow){
      data[i+2]=(byte)Math.Min(a+shadow,data[i+2]+a/10+shadow);
      data[i+1]=(byte)Math.Min(a+shadow,data[i+1]+a/14+shadow*3/5);
      data[i]=(byte)Math.Min(a+shadow,data[i]+a/25+shadow/7);
     }
     data[i+3]=(byte)(a+shadow);
    }
    Marshal.Copy(data,0,bits.Scan0,data.Length);
   }finally{img.UnlockBits(bits);}
   return img;
  }
  void Render(){
   if(rest==null||IsDisposed)return;
   var dest=Location;var size=rest.Size;var origin=Point.Empty;
   IntPtr mem=CreateCompatibleDC(IntPtr.Zero),h=(hot?lit:rest).GetHbitmap(Color.FromArgb(0)),old=SelectObject(mem,h);
   try{
    int blend=0x01ff0000;
    if(!UpdateLayeredWindow(Handle,IntPtr.Zero,ref dest,ref size,mem,ref origin,0,ref blend,2))
     throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
   }finally{SelectObject(mem,old);DeleteObject(h);DeleteDC(mem);}
  }
  public void PlaceAt(Point center){
   var r=Screen.FromPoint(center).WorkingArea;int n=(int)Math.Round(76*Native.ScaleAt(center));
   if(rest==null||rest.Width!=n){
    Release();rest=Surface(n,false);lit=Surface(n,true);
   }
   hot=false;
   Bounds=new Rectangle(Math.Max(r.Left,Math.Min(r.Right-n,center.X-n/2)),Math.Max(r.Top,Math.Min(r.Bottom-n,center.Y-n/2)),n,n);
   Render();if(!Visible)Show();Render();
  }
  protected override void WndProc(ref Message m){
   if(m.Msg==0x21){m.Result=(IntPtr)3;return;}
   base.WndProc(ref m);
   if((m.Msg==0x7e||m.Msg==0x1a)&&Visible&&!held)BeginInvoke((Action)(()=>{if(Visible)PlaceAt(Center);}));
  }
  protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);if(!held){hot=true;Render();}}
  protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);if(!held){hot=false;Render();}}
  protected override void OnMouseDown(MouseEventArgs e){
   base.OnMouseDown(e);if(e.Button!=MouseButtons.Left)return;
   start=Location;down=PointToScreen(e.Location);held=true;moved=false;Capture=true;
  }
  protected override void OnMouseMove(MouseEventArgs e){
   base.OnMouseMove(e);if(!held)return;
   var p=PointToScreen(e.Location);int dx=p.X-down.X,dy=p.Y-down.Y;
   if(!moved&&Math.Abs(dx)+Math.Abs(dy)<Math.Max(4,Width/16))return;
   moved=true;Location=new Point(start.X+dx,start.Y+dy);
  }
  protected override void OnMouseUp(MouseEventArgs e){
   base.OnMouseUp(e);if(!held||e.Button!=MouseButtons.Left)return;
   held=false;Capture=false;
   if(moved){PlaceAt(Center);record();}else open();
  }
  void Release(){if(rest!=null)rest.Dispose();if(lit!=null)lit.Dispose();rest=lit=null;}
  protected override void Dispose(bool disposing){if(disposing)Release();base.Dispose(disposing);}
 }
 internal partial class Reader {
  Look look=Store.Load<Look>("look.dat");
  static readonly string[] scenes={"valley.jpg","ashland.jpg","library.jpg"};
  Head top;Pendant ring;Leaf scenery,fold;ToolStripItem floating;
  string Scene{get{return scenes[Math.Max(0,Math.Min(scenes.Length-1,look.Scene))];}}
  void SaveLook(){
   try{Store.Save("look.dat",look);}catch{if(status!=null)Message("外观设置仅在本次运行中生效");}
  }
  void CycleScene(){
   look.Scene=(Array.IndexOf(scenes,Scene)+1)%scenes.Length;
   top.Scene=Scene;SaveLook();
  }
  void ShowRing(){
   if(exiting||dialog||Visible||!look.Floating)return;
   if(ring==null){
    ring=new Pendant(()=>{
      var p=ring.Center;ShowHere(true,p);transient=false;
      if(!compact){input.Focus();input.SelectAll();}else playUS.Focus();
     },()=>{look.Placed=true;look.X=ring.Center.X;look.Y=ring.Center.Y;SaveLook();});
    ring.ContextMenuStrip=menu;
   }
   var area=Screen.FromPoint(Cursor.Position).WorkingArea;
   var pt=new Point(look.X,look.Y);
   if(!look.Placed||!Screen.FromPoint(pt).Bounds.Contains(pt))
    pt=new Point(area.Right-(int)(58*Native.ScaleAt(Cursor.Position)),area.Top+area.Height/2);
   ring.PlaceAt(pt);
  }
  void FloatMode(bool on){
   if(dialog||view!=null)return;
   look.Floating=on;SaveLook();
   if(!on&&ring!=null)ring.Hide();
   Dismiss();
  }
 }
}
