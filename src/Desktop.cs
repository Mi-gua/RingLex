using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Collections.Generic;
namespace Ring {
 internal static class Native {
  [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int RegisterWindowMessage(string msg);
  public static readonly int Wake=RegisterWindowMessage("RingLex.Open.1");
  [DllImport("user32.dll")]public static extern bool PostMessage(IntPtr h,int msg,IntPtr w,IntPtr l);
#if SELECTION_TEST
  public static IntPtr GetForegroundWindow(){return Selection.TestSource;}
#else
  [DllImport("user32.dll")]public static extern IntPtr GetForegroundWindow();
#endif
  [DllImport("user32.dll")]static extern IntPtr MonitorFromPoint(Point p,uint flags);
  [DllImport("shcore.dll")]static extern int GetDpiForMonitor(IntPtr mon,int mode,out uint x,out uint y);
  [DllImport("dwmapi.dll")]public static extern int DwmFlush();
  internal static float ScaleAt(Point pt){
    uint x,y;
    return GetDpiForMonitor(MonitorFromPoint(pt,2),0,out x,out y)==0&&x>0?x/96f:1f;
  }
  [DllImport("user32.dll")]public static extern bool SetForegroundWindow(IntPtr hwnd);
  [DllImport("user32.dll")]public static extern bool RegisterHotKey(IntPtr h,int id,uint mod,uint key);
  [DllImport("user32.dll")]public static extern bool UnregisterHotKey(IntPtr h,int id);
  [DllImport("user32.dll")]static extern short GetAsyncKeyState(int key);
  [DllImport("user32.dll")]static extern IntPtr SetWindowsHookEx(int type,Hook fn,IntPtr mod,uint thread);
  [DllImport("user32.dll")]public static extern bool UnhookWindowsHookEx(IntPtr hook);
  [DllImport("user32.dll")]static extern IntPtr CallNextHookEx(IntPtr hook,int code,IntPtr w,IntPtr l);
  [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]static extern IntPtr GetModuleHandle(string name);
  [DllImport("user32.dll")]public static extern bool ReleaseCapture();
  [DllImport("user32.dll")]public static extern IntPtr SendMessage(IntPtr h,int msg,IntPtr w,IntPtr l);
  [DllImport("dwmapi.dll")]public static extern int DwmSetWindowAttribute(IntPtr h,int id,ref int val,int size);
#if SELECTION_TEST
  public static bool Down(Keys k){return k==Keys.Menu&&Selection.HoldingAlt;}
#else
  public static bool Down(Keys k){return GetAsyncKeyState((int)k)<0;}
#endif
  public static bool Add(IntPtr h,int i,string s){
   try {
    Keys key=(Keys)new KeysConverter().ConvertFromInvariantString(s);
    uint mod=0x4000;
    if((key&Keys.Alt)!=0)mod|=1;
    if((key&Keys.Control)!=0)mod|=2;
    if((key&Keys.Shift)!=0)mod|=4;
    return mod!=0x4000&&RegisterHotKey(h,101+i,mod,(uint)(key&Keys.KeyCode));
   }catch{return false;}
  }
  delegate IntPtr Hook(int code,IntPtr w,IntPtr l);
  static Hook mouse;
  static IntPtr hook;
#if SELECTION_TEST
  internal static void ReplayDrag(){
   IntPtr mem=Marshal.AllocHGlobal(Marshal.SizeOf(typeof(Point)));
   try{
    Selection.HoldingAlt=true;
    Marshal.StructureToPtr(new Point(12,10),mem,false);
    mouse(0,(IntPtr)0x201,mem);
    Marshal.StructureToPtr(new Point(140,10),mem,false);
    mouse(0,(IntPtr)0x202,mem);
   }finally{Marshal.FreeHGlobal(mem);}
  }
  static IntPtr WindowAtStart(Point p){return Selection.TestSource;}
#else
  [DllImport("user32.dll")]static extern IntPtr WindowFromPoint(Point p);
  [DllImport("user32.dll")]static extern IntPtr GetAncestor(IntPtr w,uint flags);
  static IntPtr WindowAtStart(Point p){return GetAncestor(WindowFromPoint(p),2);}
#endif
  public static bool SetDrag(bool enable,Action<IntPtr> done){
    if(hook!=IntPtr.Zero)UnhookWindowsHookEx(hook);
    hook=IntPtr.Zero;
    if(!enable){mouse=null;return true;}
    IntPtr target=IntPtr.Zero;Point p=Point.Empty;
    mouse=delegate(int code,IntPtr w,IntPtr l){
     if(code>=0){
      int m=w.ToInt32();
      if(m==0x201){
       target=IntPtr.Zero;
       if(Down(Keys.Menu)&&!Down(Keys.ControlKey)&&!Down(Keys.ShiftKey)){
        // A click can activate a previously background reader. Bind to
        // the window under the drag start, then require it in front on release.
        p=(Point)Marshal.PtrToStructure(l,typeof(Point));target=WindowAtStart(p);
       }
      } else if(m==0x202&&target!=IntPtr.Zero){
       IntPtr initial=target;target=IntPtr.Zero;
       Point end=(Point)Marshal.PtrToStructure(l,typeof(Point));
       if(Math.Abs(p.X-end.X)+Math.Abs(p.Y-end.Y)>5)done(initial);
      }
     }
#if SELECTION_TEST
     return IntPtr.Zero;
#else
     return CallNextHookEx(hook,code,w,l);
#endif
    };
#if SELECTION_TEST
    return true;
#else
    hook=SetWindowsHookEx(14,mouse,GetModuleHandle(null),0);
    return hook!=IntPtr.Zero;
#endif
  }
 }
 internal sealed class Snip:Form {
  Bitmap screen;
  Point start,cur;
  bool drag,closing,armed;
  Rectangle frame;
  public Point PickPoint;
  public Bitmap Crop;
  public Snip():this(null){}
  internal Snip(Bitmap sample){
   FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;StartPosition=FormStartPosition.Manual;
   frame=sample==null?SystemInformation.VirtualScreen:new Rectangle(Point.Empty,sample.Size);
   Bounds=frame;TopMost=true;DoubleBuffered=true;KeyPreview=true;
   AutoScaleMode=AutoScaleMode.None;Cursor=Cursors.Cross;
   screen=sample==null?new Bitmap(frame.Width,frame.Height,System.Drawing.Imaging.PixelFormat.Format32bppRgb):new Bitmap(sample);
   if(sample==null)using(var g=Graphics.FromImage(screen))g.CopyFromScreen(frame.Location,Point.Empty,frame.Size,CopyPixelOperation.SourceCopy);
   cur=PointToClient(Cursor.Position);
  }
  protected override void OnShown(EventArgs e){
   base.OnShown(e);if(Opacity>0&&Bounds!=frame)Bounds=frame;
   Activate();Native.SetForegroundWindow(Handle);armed=true;
  }
  void Finish(){if(closing)return;closing=true;drag=false;Capture=false;DialogResult=Crop==null?DialogResult.Cancel:DialogResult.OK;}
  protected override bool ProcessCmdKey(ref Message m,Keys k){
    if((k&Keys.KeyCode)==Keys.Escape){Finish();return true;}return base.ProcessCmdKey(ref m,k);
  }
  protected override void OnDeactivate(EventArgs e){base.OnDeactivate(e);if(armed&&!closing&&Visible)Finish();}
  protected override void OnMouseDown(MouseEventArgs e){
    if(e.Button!=MouseButtons.Left){Finish();return;}
    drag=true;start=e.Location;cur=e.Location;Capture=true;
  }
  protected override void OnMouseMove(MouseEventArgs e){
    var before=Box;Point old=cur;cur=e.Location;
    if(drag){var dirty=Rectangle.Union(before,Box);dirty.Inflate(7,7);Invalidate(dirty);}
    Invalidate(new Rectangle(old.X-400,old.Y-100,810,140));Invalidate(new Rectangle(cur.X-400,cur.Y-100,810,140));
  }
  Rectangle Box{get{return Rectangle.Intersect(ClientRectangle,Rectangle.FromLTRB(Math.Min(start.X,cur.X),Math.Min(start.Y,cur.Y),Math.Max(start.X,cur.X),Math.Max(start.Y,cur.Y)));}}
  protected override void OnMouseUp(MouseEventArgs e){
    if(!drag)return;
    drag=false;Capture=false;cur=e.Location;
    var box=Box;
    if(box.Width<=5||box.Height<=5){Invalidate();return;}
    PickPoint=new Point(Left+box.Right-1,Top+box.Bottom-1);
    Crop=screen.Clone(box,screen.PixelFormat);
    Finish();
  }
  protected override void OnPaint(PaintEventArgs e){
    Graphics g=e.Graphics;var clip=e.ClipRectangle;g.DrawImage(screen,clip,clip,GraphicsUnit.Pixel);
    using(var dim=new SolidBrush(Color.FromArgb(111,9,8,6)))g.FillRectangle(dim,clip);
    var box=Box;
    if(drag&&box.Width>0&&box.Height>0){
      g.DrawImage(screen,box,box,GraphicsUnit.Pixel);
      using(var pen=new Pen(Pal.Gold,2))g.DrawRectangle(pen,box);
      foreach(int x in new[]{box.Left,box.Right})foreach(int y in new[]{box.Top,box.Bottom})g.FillRectangle(Brushes.Wheat,x-3,y-3,6,6);
    }
    string hint=drag?box.Width+"  ×  "+box.Height:"拖动框选翻译区域     ·     Esc 取消";
    using(var f=new Font("Microsoft YaHei UI",10)){
     Size s=TextRenderer.MeasureText(hint,f);int x=Math.Min(Width-s.Width-28,Math.Max(0,cur.X+12)),y=Math.Max(0,cur.Y-s.Height-34);
     var label=new Rectangle(x,y,s.Width+22,s.Height+14);
     Pal.Tile(g,label,Pal.Base,Pal.Gold,5);
     Pal.Write(g,hint,Pal.F(13),label,Pal.Gold,StringAlignment.Center);
    }
  }
  protected override void Dispose(bool disposing){if(disposing&&screen!=null){screen.Dispose();screen=null;}base.Dispose(disposing);}
 }
}
