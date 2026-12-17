// Offline build helper. No WPF dependency in the main process.
using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
class Lettering {
 static BitmapSource Mark(int style,string text){
  var block=new TextBlock{
    Text=text,FontFamily=new FontFamily("Gabriola"),FontSize=150,
    Foreground=Brushes.White,Padding=new Thickness(260,110,10,10)
  };
  Typography.SetStandardLigatures(block,true);
  Typography.SetContextualAlternates(block,true);
  Typography.SetContextualLigatures(block,true);
  if(style>0)typeof(Typography).GetMethod("SetStylisticSet"+style).Invoke(null,new object[]{block,true});
  block.Measure(new Size(1100,500));block.Arrange(new Rect(0,0,1100,500));block.UpdateLayout();
  var img=new RenderTargetBitmap(1100,500,96,96,PixelFormats.Pbgra32);
  img.Render(block);
  byte[] bgra=new byte[1100*500*4];img.CopyPixels(bgra,4400,0);
  int top=500,bottom=0,left=1100,right=0;
  for(int y=0;y<500;y++)for(int x=0;x<1100;x++){
   int k=(y*1100+x)*4;int a=bgra[k+3];
   if(a==0)continue;
   top=Math.Min(top,y);bottom=Math.Max(bottom,y);left=Math.Min(left,x);right=Math.Max(right,x);
  }
  int[] hi={255,241,209},lo={220,166,87};
  for(int i=0;i<bgra.Length;i+=4){
   double t=Math.Max(0,Math.Min(1,((double)(i/4400)-top)/Math.Max(1,bottom-top)));
   for(int j=0;j<3;j++)bgra[i+j]=(byte)(((1-t)*hi[2-j]+t*lo[2-j])*bgra[i+3]/255);
  }
  Console.WriteLine(style+" "+left+","+top+".."+right+","+bottom);
  return new CroppedBitmap(BitmapSource.Create(1100,500,96,96,PixelFormats.Pbgra32,null,bgra,4400),new Int32Rect(left,top,right-left+1,bottom-top+1));
 }
 static void Save(BitmapSource b,string file){var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(b));using(var s=File.Create(file))enc.Save(s);}
 [STAThread] static void Main(){try{Run();}catch(Exception e){Console.WriteLine(e.GetType().Name);Console.WriteLine(e.Message);Console.WriteLine(e.StackTrace);}}
 static void Run(){
  var v=new DrawingVisual();
  using(var ctx=v.RenderOpen()){
   ctx.DrawRectangle(new SolidColorBrush(Color.FromRgb(22,18,16)),null,new Rect(0,0,720,640));
   for(int s=0;s<=7;s++){
    for(int i=0;i<2;i++){
      var a=Mark(s,i==0?"RingLex":"Ringlex");
      Save(a,"letter-"+s+"-"+i+".png");
      double w=240,h=w*a.PixelHeight/a.PixelWidth;
      if(h>74){w*=74/h;h=74;}
      ctx.DrawImage(a,new Rect(i*340+43,80*s+2,w,h));
    }
   }
  }
  var proof=new RenderTargetBitmap(720,640,96,96,PixelFormats.Pbgra32);proof.Render(v);Save(proof,"proof.png");
 }
}
