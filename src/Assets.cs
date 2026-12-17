using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
class Assets {
 static Bitmap Fit(Image src,int w,int h){
   Bitmap result=new Bitmap(w,h,PixelFormat.Format32bppArgb);
   using(var g=Graphics.FromImage(result))using(var mode=new ImageAttributes()){
     mode.SetWrapMode(WrapMode.TileFlipXY);
     g.InterpolationMode=InterpolationMode.HighQualityBicubic;
     g.PixelOffsetMode=PixelOffsetMode.HighQuality;
     g.DrawImage(src,new Rectangle(0,0,w,h),0,0,src.Width,src.Height,GraphicsUnit.Pixel,mode);
   }
   return result;
 }
 static void Main(){
  foreach(string key in new[]{"ashland","valley","library"})
  using(var full=new Bitmap(key+"-original.png"))
  using(var banner=Fit(full,1500,(int)Math.Round(1500.0*full.Height/full.Width)))
  using(var pr=new EncoderParameters(1)){
    pr.Param[0]=new EncoderParameter(Encoder.Quality,95L);
    banner.Save(key+".jpg",ImageCodecInfo.GetImageEncoders().First(x=>x.MimeType=="image/jpeg"),pr);
  }
  using(var full=new Bitmap("signet-original.png")){
   var sizes=new[]{16,20,24,32,40,48,64,96,128,256};
   int start=6+16*sizes.Length;
   using(var file=new BinaryWriter(File.Create("signet.ico")))using(var bytes=new MemoryStream()){
    file.Write((short)0);file.Write((short)1);file.Write((short)sizes.Length);
    foreach(var n in sizes)using(var b=Fit(full,n,n))using(var mem=new MemoryStream()){
     if(n==64||n==256||n==16)b.Save("signet-"+n+".png",ImageFormat.Png);
     b.Save(mem,ImageFormat.Png);
     file.Write((byte)n);file.Write((byte)n);file.Write((short)0);file.Write((short)1);file.Write((short)32);
     file.Write((int)mem.Length);file.Write(start+(int)bytes.Length);mem.WriteTo(bytes);
    }
    bytes.WriteTo(file.BaseStream);
   }
  }
 }
}
