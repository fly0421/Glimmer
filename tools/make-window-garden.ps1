param([string]$DataDir = "$PSScriptRoot\assets")
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @"
using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
public static class WindowGardenSprites {
 static Graphics Canvas(Bitmap b){var g=Graphics.FromImage(b);g.Clear(Color.Transparent);g.SmoothingMode=SmoothingMode.AntiAlias;g.PixelOffsetMode=PixelOffsetMode.HighQuality;return g;}
 static Color C(int a,int r,int g,int b){return Color.FromArgb(a,r,g,b);}
 static void Feather(string path,int v,bool light){
  using(var b=new Bitmap(256,512,PixelFormat.Format32bppArgb))using(var g=Canvas(b)){
   Color tint=light?C(210,110+v*7,125,142+v*5):C(225,244-v*7,242-v*3,233+v*7);
   using(var body=new GraphicsPath()){
    body.AddBezier(117,447,19,386,35,122,149,36);body.AddBezier(149,36,226,142,224,339,117,447);
    using(var fill=new LinearGradientBrush(new Point(40,200),new Point(213,240),Color.FromArgb(12,tint),Color.FromArgb(75,tint)))g.FillPath(fill,body);
   }
   for(int i=0;i<61;i++){
    float t=i/60f,y=65+t*360,cx=146-29*t+(float)Math.Sin(t*3)*7;
    float width=(float)Math.Pow(Math.Sin(Math.PI*(.06+.88*t)),.75)*(67-v*4);
    float gap=(i%13==0)? .65f:1;
    using(var pen=new Pen(Color.FromArgb(120+(i%5)*20,tint),1.4f+(i%3)*.22f)){
     g.DrawBezier(pen,cx,y,cx-width*.3f,y-6,cx-width*.8f,y-25,cx-width*gap,y-39+v*2);
     g.DrawBezier(pen,cx,y,cx+width*.3f,y-4,cx+width*.85f,y-14,cx+width*gap,y-28);
    }
   }
   using(var shaft=new Pen(Color.FromArgb(225,tint),2.3f)){shaft.EndCap=LineCap.Round;g.DrawBezier(shaft,111,481,118,344,133,164,149,39);}
   for(int i=0;i<12;i++)using(var down=new Pen(Color.FromArgb(80,tint),1))g.DrawBezier(down,120,437-i*2,105-i,442-i*4,101-i*2,450-i*5,93-i,456-i*6);
   b.Save(path,ImageFormat.Png);
  }
 }
 static void Branch(Graphics g,Color c,float x,float y,double angle,double length,int level,Random rng){
  float ex=x+(float)(Math.Cos(angle)*length),ey=y+(float)(Math.Sin(angle)*length);
  using(var p=new Pen(Color.FromArgb(level==3?175:120,c),level==3?2.4f:1.1f)){p.StartCap=p.EndCap=LineCap.Round;g.DrawLine(p,x,y,ex,ey);}
  if(level<=0)return;
  for(int i=1;i<=5;i++){
   float t=i/6f,bx=x+(ex-x)*t,by=y+(ey-y)*t;
   for(int side=-1;side<=1;side+=2)Branch(g,c,bx,by,angle+side*(.52+rng.NextDouble()*.13),length*(.32-.024*i),level-1,rng);
  }
 }
 static void Frost(string path,int v,bool light){
  using(var b=new Bitmap(512,512,PixelFormat.Format32bppArgb))using(var g=Canvas(b)){
   var rng=new Random(740+v);Color tint=light?Color.FromArgb(83,129,161):Color.FromArgb(209,237,251);
   // Branches originate on the frame and grow into the glass.
   for(int i=0;i<5;i++)Branch(g,tint,100+i*72,502,-Math.PI/2+(i-2)*.12,220+rng.Next(130),3,rng);
   for(int i=0;i<95;i++){
    float x=rng.Next(35,477),y=360+rng.Next(140);float r=1+(float)rng.NextDouble()*2;
    using(var dot=new SolidBrush(Color.FromArgb(rng.Next(35,95),tint)))g.FillEllipse(dot,x,y,r,r);
   }
   b.Save(path,ImageFormat.Png);
  }
 }
 static void Leaf(string path,bool light){
  using(var b=new Bitmap(512,320,PixelFormat.Format32bppArgb))using(var g=Canvas(b))using(var leaf=new GraphicsPath()){
   leaf.AddArc(24,40,464,240,-82,350);leaf.AddLine(leaf.GetLastPoint(),new PointF(270,172));leaf.CloseFigure();
   using(var fill=new LinearGradientBrush(new Point(60,70),new Point(440,270),C(205,91,158,115),C(225,28,90,75)))g.FillPath(fill,leaf);
   using(var edge=new Pen(C(180,136,186,135),2.5f))g.DrawPath(edge,leaf);
   var leafState=g.Save();g.SetClip(leaf);
   for(int i=0;i<17;i++){
    double a=i*Math.PI*2/17;float ex=256+(float)Math.Cos(a)*217,ey=160+(float)Math.Sin(a)*104;
    using(var vein=new Pen(C(88,179,207,141),1.6f))g.DrawBezier(vein,263,171,263+(ex-263)*.3f,171+(ey-171)*.1f,ex,ey+5,ex,ey);
   }
   g.Restore(leafState);
   using(var drop=new SolidBrush(C(150,224,250,236)))g.FillEllipse(drop,214,118,9,6);
   b.Save(path,ImageFormat.Png);
  }
 }
 static void Petal(Graphics g,float cx,float cy,float w,float h,double angle,bool pale){
  var state=g.Save();g.TranslateTransform(cx,cy);g.RotateTransform((float)(angle*180/Math.PI));
  using(var p=new GraphicsPath()){
   p.AddBezier(0,0,-w,-h*.2f,-w*.55f,-h*.78f,0,-h);p.AddBezier(0,-h,w*.55f,-h*.78f,w,-h*.2f,0,0);
   using(var fill=new LinearGradientBrush(new PointF(0,-h),new PointF(0,0),pale?C(245,255,230,235):C(240,245,158,186),C(235,190,81,125)))g.FillPath(fill,p);
   using(var edge=new Pen(C(170,255,220,230),1.3f))g.DrawPath(edge,p);
  }g.Restore(state);
 }
 static void Lotus(string path,bool light){
  using(var b=new Bitmap(384,320,PixelFormat.Format32bppArgb))using(var g=Canvas(b)){
   for(int i=-3;i<=3;i++)Petal(g,192,257,35,149-Math.Abs(i)*9,i*.27,true);
   for(int i=-3;i<=3;i++)Petal(g,192,260,41,133-Math.Abs(i)*7,i*.39,false);
   for(int i=-2;i<=2;i++)Petal(g,192,266,43,100-Math.Abs(i)*10,i*.54,true);
   for(int i=0;i<17;i++)using(var stamen=new Pen(C(220,255,211,123),2))g.DrawLine(stamen,176+i*2,255,176+i*2,242-(i%4)*2);
   b.Save(path,ImageFormat.Png);
  }
 }
 static void SinglePetal(string path,bool light){using(var b=new Bitmap(160,240,PixelFormat.Format32bppArgb))using(var g=Canvas(b)){Petal(g,80,213,56,180,.10,true);b.Save(path,ImageFormat.Png);}}
 static void Trace(string path,bool light){
  using(var b=new Bitmap(24,256,PixelFormat.Format32bppArgb)){
   for(int y=0;y<256;y++)for(int x=0;x<24;x++){
    double dx=(x-11.5)/5.0,t=y/255.0;double a=38*Math.Exp(-dx*dx*.8)*Math.Sin(Math.PI*t);
    int shade=x<12?(light?85:163):(light?173:224);b.SetPixel(x,y,Color.FromArgb((int)a,shade,Math.Min(255,shade+18),Math.Min(255,shade+28)));
   }b.Save(path,ImageFormat.Png);
  }
 }
 public static void Make(string root){
  foreach(string name in new[]{"feathers","frostwindow","lotuspond","waterdrops"})Directory.CreateDirectory(Path.Combine(root,name));
  for(int l=0;l<2;l++){
   bool light=l==1;string suffix=light?"-light":"";
   for(int v=0;v<3;v++){Feather(Path.Combine(root,"feathers","feather"+suffix+(v+1)+".png"),v,light);Frost(Path.Combine(root,"frostwindow","frost"+suffix+(v+1)+".png"),v,light);}
   Leaf(Path.Combine(root,"lotuspond","pond"+suffix+"1.png"),light);Lotus(Path.Combine(root,"lotuspond","pond"+suffix+"2.png"),light);SinglePetal(Path.Combine(root,"lotuspond","pond"+suffix+"3.png"),light);
   Trace(Path.Combine(root,"waterdrops","trace"+suffix+"1.png"),light);
  }
 }
}
"@
[WindowGardenSprites]::Make($DataDir)
