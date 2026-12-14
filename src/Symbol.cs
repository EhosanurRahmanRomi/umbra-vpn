using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
class Symbol {
 public static void Main(){
  using(var img=new Bitmap(256,256)){
   using(var g=Graphics.FromImage(img)){
    g.SmoothingMode=SmoothingMode.AntiAlias;
    using(var bg=new LinearGradientBrush(new Point(20,0),new Point(230,230),Color.FromArgb(26,18,28),Color.FromArgb(8,8,15))){
     g.FillEllipse(bg,26,26,204,204);
    }
    using(var fill=new LinearGradientBrush(new Point(44,48),new Point(203,199),Color.FromArgb(255,245,219),Color.FromArgb(255,116,47))){
     g.DrawEllipse(new Pen(fill,18),45,45,166,166);
     g.TranslateTransform(128,128);g.RotateTransform(-24);
     var p=new Pen(fill,11){StartCap=LineCap.Round,EndCap=LineCap.Round};
     g.DrawArc(p,-128,-31,256,62,-42,264);
     g.FillEllipse(Brushes.White,80,-64,26,26);
    }
   }
   img.Save("mark.png",ImageFormat.Png);
   using(var f=new BinaryWriter(File.Create("Umbra.ico"))){
    var data=File.ReadAllBytes("mark.png");f.Write((short)0);f.Write((short)1);f.Write((short)1);f.Write(0);f.Write((short)1);f.Write((short)32);f.Write(data.Length);f.Write(22);f.Write(data);
   }
  }
 }
}
