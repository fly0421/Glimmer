param([string]$DataDir = "$PSScriptRoot\assets")
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @"
using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
public static class WeatherParticles {
 static Graphics Canvas(Bitmap b){var g=Graphics.FromImage(b);g.Clear(Color.Transparent);g.SmoothingMode=SmoothingMode.AntiAlias;g.PixelOffsetMode=PixelOffsetMode.HighQuality;return g;}
 static PointF Point(double a,double r){return new PointF(160+(float)(Math.Cos(a)*r),160+(float)(Math.Sin(a)*r));}
 static void Line(Graphics g,Pen p,double a,double r,double branch,double length){var start=Point(a,r);g.DrawLine(p,start,new PointF(start.X+(float)(Math.Cos(a+branch)*length),start.Y+(float)(Math.Sin(a+branch)*length)));}
 static void Snow(string path,int v,bool light){
  using(var b=new Bitmap(320,320,PixelFormat.Format32bppArgb))using(var g=Canvas(b)){
   var c=light?Color.FromArgb(235,92,133,167):Color.FromArgb(245,235,248,255);
   using(var pen=new Pen(c,4.8f))using(var fine=new Pen(Color.FromArgb(light?180:205,c.R,c.G,c.B),2.9f)){
    pen.StartCap=pen.EndCap=fine.StartCap=fine.EndCap=LineCap.Round;
    for(int arm=0;arm<6;arm++){
     double a=arm*Math.PI/3-Math.PI/2;g.DrawLine(pen,Point(a,8),Point(a,132-v*3));
     int branches=4+v;
     for(int j=0;j<branches;j++){
      double r=34+j*(78.0/(branches-1)),length=(28-j*3.4)*(1+v*.08);
      for(int side=-1;side<=1;side+=2){
       Line(g,pen,a,r,side*Math.PI/3,length);
       if(v>0&&j<3){var origin=Point(a,r);double ba=a+side*Math.PI/3;
        var mid=new PointF(origin.X+(float)(Math.Cos(ba)*length*.56),origin.Y+(float)(Math.Sin(ba)*length*.56));
        g.DrawLine(fine,mid,new PointF(mid.X+(float)Math.Cos(a+side*Math.PI*2/3)*8,mid.Y+(float)Math.Sin(a+side*Math.PI*2/3)*8));}
      }
     }
    }
    var center=new PointF[6];for(int k=0;k<6;k++)center[k]=Point(k*Math.PI/3-Math.PI/2,15+v*3);g.DrawPolygon(fine,center);
   }
   b.Save(path,ImageFormat.Png);
  }
 }
 static void Drop(string path,int v,bool light){
  using(var b=new Bitmap(256,256,PixelFormat.Format32bppArgb))using(var g=Canvas(b))using(var body=new GraphicsPath()){
   float radius=103-v*2,left=128-radius,diameter=radius*2;
   body.AddEllipse(left,left,diameter,diameter);
   using(var fill=new PathGradientBrush(body)){
    fill.CenterPoint=new PointF(117,111);fill.CenterColor=Color.FromArgb(2,170,204,220);
    fill.SurroundColors=new[]{light?Color.FromArgb(58,67,108,132):Color.FromArgb(64,154,196,216)};g.FillPath(fill,body);
   }
   using(var edge=new Pen(light?Color.FromArgb(92,51,91,117):Color.FromArgb(104,170,213,232),1.8f))g.DrawPath(edge,body);
   using(var shadow=new Pen(light?Color.FromArgb(105,42,75,96):Color.FromArgb(80,48,85,110),5))g.DrawArc(shadow,left+4,left+4,diameter-8,diameter-8,8,103);
   using(var halo=new Pen(Color.FromArgb(40,231,250,255),11))g.DrawArc(halo,left+12,left+12,diameter-24,diameter-24,204,65);
   using(var shine=new Pen(Color.FromArgb(225,249,255,255),4.8f)){
    shine.StartCap=shine.EndCap=LineCap.Round;g.DrawArc(shine,left+12,left+12,diameter-24,diameter-24,209+v*3,48);
    g.DrawArc(shine,left+15,left+15,diameter-30,diameter-30,58,45);
   }
   using(var spot=new SolidBrush(Color.FromArgb(185,248,255,255)))g.FillEllipse(spot,66+v*2,72,9,12);
   b.Save(path,ImageFormat.Png);
  }
 }
 public static void Make(string root){
  string snow=Path.Combine(root,"snowflakes"),water=Path.Combine(root,"waterdrops");Directory.CreateDirectory(snow);Directory.CreateDirectory(water);
  for(int v=0;v<3;v++)for(int light=0;light<2;light++){
   Snow(Path.Combine(snow,"snowflake"+(light==1?"-light":"")+(v+1)+".png"),v,light==1);
   Drop(Path.Combine(water,"waterdrop"+(light==1?"-light":"")+(v+1)+".png"),v,light==1);
  }
 }
}
"@
[WeatherParticles]::Make($DataDir)
