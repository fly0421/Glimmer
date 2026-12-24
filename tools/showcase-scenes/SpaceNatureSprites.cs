using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
public static partial class ShowcaseSprites
{
 static Graphics Canvas(Bitmap b){var g=Graphics.FromImage(b);g.Clear(Color.Transparent);g.SmoothingMode=SmoothingMode.AntiAlias;g.PixelOffsetMode=PixelOffsetMode.HighQuality;return g;}
 static Color C(int a,int r,int g,int b){return Color.FromArgb(Math.Max(0,Math.Min(255,a)),Math.Max(0,Math.Min(255,r)),Math.Max(0,Math.Min(255,g)),Math.Max(0,Math.Min(255,b)));}
 static void Save(Bitmap b,string dir,string prefix,int n,bool light){b.Save(Path.Combine(dir,prefix+(light?"-light":"")+n+".png"),ImageFormat.Png);}
 static void Halo(Graphics g,float x,float y,float rx,float ry,Color c){using(var p=new GraphicsPath()){p.AddEllipse(x-rx,y-ry,rx*2,ry*2);using(var f=new PathGradientBrush(p)){f.CenterColor=c;f.SurroundColors=new[]{Color.FromArgb(0,c)};g.FillPath(f,p);}}}
 static void Planet(string dir,int n,bool light){
  using(var b=new Bitmap(384,384,PixelFormat.Format32bppArgb)){
   for(int y=0;y<384;y++)for(int x=0;x<384;x++){
    double dx=(x-191.5)/153,dy=(y-191.5)/153,r2=dx*dx+dy*dy;if(r2>1.018)continue;
    double z=Math.Sqrt(Math.Max(0,1-r2)),shade=.28+.72*Math.Max(0,-dx*.46-dy*.30+z*.72);
    double band=Math.Sin(dy*46+Math.Sin(dx*4+dy*9)*.55)*.5+.5;
    double detail=Math.Sin(dy*113+dx*9)*.5+.5;int alpha=(int)(245*Math.Max(0,Math.Min(1,(1.018-r2)*70)));
    double red=n==1?177+band*58+detail*9:64+band*51,green=n==1?142+band*48:122+band*61,blue=n==1?98+band*40:165+band*49;
    b.SetPixel(x,y,C(alpha,(int)(red*shade),(int)(green*shade),(int)(blue*shade)));
   }Save(b,dir,"planet",n==1?1:4,light);
  }
 }
 static void Rings(string dir,int n,bool light){
  using(var b=new Bitmap(640,320,PixelFormat.Format32bppArgb))using(var g=Canvas(b)){
   for(int i=0;i<21;i++){
    float inset=i*4.0f;int alpha=i==12||i==13?18:95+(i%4)*18;
    using(var p=new Pen(C(alpha,light?159:218,light?138:195,light?107:153),2.4f))g.DrawArc(p,35+inset,58+inset*.31f,570-inset*2,204-inset*.62f,n==2?180:0,180);
   }Save(b,dir,"planet",n,light);
  }
 }
 static void Eclipse(string dir,bool light){
  using(var b=new Bitmap(512,512,PixelFormat.Format32bppArgb))using(var g=Canvas(b)){
   Halo(g,256,256,239,239,C(40,255,204,122));Halo(g,256,256,164,164,C(100,255,228,162));
   for(int k=0;k<180;k++){double a=k*Math.PI/90;float len=119+(float)(Math.Sin(k*1.37)*Math.Sin(k*.17)+1)*40;
    using(var pen=new Pen(C(12+(k%7)*3,255,230,181),1.8f))g.DrawLine(pen,256+(float)Math.Cos(a)*109,256+(float)Math.Sin(a)*109,256+(float)Math.Cos(a)*len,256+(float)Math.Sin(a)*len);}
   using(var p=new GraphicsPath()){p.AddEllipse(158,158,196,196);using(var f=new PathGradientBrush(p)){f.CenterColor=C(255,255,251,215);f.SurroundColors=new[]{C(255,250,181,72)};g.FillPath(f,p);}}
   Save(b,dir,"eclipse",1,light);
  }
  using(var b=new Bitmap(512,512,PixelFormat.Format32bppArgb))using(var g=Canvas(b)){
   using(var f=new SolidBrush(C(255,13,21,35)))g.FillEllipse(f,156,156,200,200);
   using(var edge=new Pen(C(70,66,76,91),1))g.DrawEllipse(edge,156,156,200,200);Save(b,dir,"eclipse",2,light);
  }
  using(var b=new Bitmap(128,128,PixelFormat.Format32bppArgb))using(var g=Canvas(b)){
   Halo(g,64,64,60,60,C(160,255,223,161));using(var p=new Pen(C(230,255,251,226),2)){g.DrawLine(p,64,18,64,110);g.DrawLine(p,18,64,110,64);}Halo(g,64,64,9,9,C(255,255,255,241));Save(b,dir,"eclipse",3,light);
  }
 }
 static void CoralBranch(Graphics g,Color tint,float x,float y,double angle,float len,float thick,int depth,Random r){
  float ex=x+(float)Math.Cos(angle)*len,ey=y+(float)Math.Sin(angle)*len;
  using(var p=new Pen(tint,thick)){p.StartCap=p.EndCap=LineCap.Round;g.DrawBezier(p,x,y,x+(ex-x)*.15f,y+(ey-y)*.45f,ex,ey+len*.17f,ex,ey);}
  if(depth==0){using(var p=new SolidBrush(Color.FromArgb(210,Math.Min(255,tint.R+36),Math.Min(255,tint.G+40),Math.Min(255,tint.B+30))))g.FillEllipse(p,ex-3,ey-3,6,6);return;}
  CoralBranch(g,tint,ex,ey,angle-.30-r.NextDouble()*.32,len*.66f,thick*.66f,depth-1,r);
  CoralBranch(g,tint,ex,ey,angle+.30+r.NextDouble()*.32,len*.69f,thick*.66f,depth-1,r);
 }
 static void Coral(string dir,int n,bool light){
  using(var b=new Bitmap(512,512,PixelFormat.Format32bppArgb))using(var g=Canvas(b)){
   var r=new Random(1510+n);Color tint=n==1?C(200,205,106,111):n==2?C(200,160,117,187):C(200,84,161,172);
   if(n<3){for(int k=0;k<3;k++)CoralBranch(g,tint,256+(k-1)*16,493,-Math.PI/2+(k-1)*.36,112,16,4,r);}
   else for(int k=0;k<23;k++){
    float x=100+k*14,top=110+r.Next(140);
    using(var p=new Pen(tint,4.2f)){p.StartCap=p.EndCap=LineCap.Round;g.DrawBezier(p,256,490,x,400,x-35,top+60,x,top);}
    using(var dot=new SolidBrush(C(205,143,218,213)))g.FillEllipse(dot,x-4,top-4,8,8);
   }
   Save(b,dir,"coral",n,light);
  }
 }
 static void Lavender(string dir,int n,bool light){
  using(var b=new Bitmap(256,640,PixelFormat.Format32bppArgb))using(var g=Canvas(b)){
   float cx=128,top=n==1?100:135;
   using(var stem=new Pen(C(210,91,126,94),3))g.DrawBezier(stem,130,625,115,432,139,287,cx,top);
   for(int i=0;i<5;i++)using(var leaf=new GraphicsPath()){
    float y=390+i*39;int side=i%2==0?-1:1;leaf.AddBezier(cx,y,cx+side*52,y-15,cx+side*60,y-67,cx+side*12,y-14);leaf.CloseFigure();using(var f=new SolidBrush(C(180,107,145,110)))g.FillPath(f,leaf);
   }
   for(int row=0;row<13;row++)for(int side=-1;side<=1;side+=2){
    float y=top+row*15,width=(float)Math.Sin((row+1)/14.0*Math.PI)*19+5,x=cx+side*width*.58f;
    using(var f=new LinearGradientBrush(new PointF(x-8,y-6),new PointF(x+10,y+11),C(235,188,163,223),n==1?C(230,108,80,159):C(230,135,86,173)))g.FillEllipse(f,x-8,y-6,16,19);
   }Save(b,dir,"lavender",n,light);
  }
 }
 static void LavenderPetal(string dir,bool light){using(var b=new Bitmap(96,96,PixelFormat.Format32bppArgb))using(var g=Canvas(b)){using(var f=new LinearGradientBrush(new Point(30,20),new Point(65,76),C(200,190,160,226),C(220,116,85,160)))g.FillEllipse(f,28,19,39,60);Save(b,dir,"lavender",3,light);}}
 static void IceFloe(string dir,int n,bool light){
  using(var b=new Bitmap(512,320,PixelFormat.Format32bppArgb))using(var g=Canvas(b)){
   var r=new Random(1720+n);var top=new PointF[7];for(int i=0;i<7;i++){double a=i*Math.PI*2/7;top[i]=new PointF(256+(float)Math.Cos(a)*(178+r.Next(30)),141+(float)Math.Sin(a)*(78+r.Next(17)));}
   var side=new PointF[top.Length];for(int i=0;i<side.Length;i++)side[i]=new PointF(top[i].X,top[i].Y+25);
   using(var f=new SolidBrush(C(110,75,150,185)))g.FillPolygon(f,side);
   using(var f=new LinearGradientBrush(new Point(95,70),new Point(390,226),C(170,235,251,252),C(150,139,202,222)))g.FillPolygon(f,top);
   using(var edge=new Pen(C(180,218,247,253),2))g.DrawPolygon(edge,top);
   for(int k=0;k<5;k++)using(var vein=new Pen(C(100,101,176,202),1.4f))g.DrawBezier(vein,250,143,190+k*23,110+k*6,130+k*39,108+k*14,top[k].X*.8f+50,top[k].Y*.8f+24);
   Save(b,dir,"floe",n,light);
  }
 }
 public static void Make(string root){
  foreach(string f in new[]{"ringplanets","eclipsering","coralgarden","lavenderfield","snowlamp","clockwork","hourglass","foldingfan","vinylrecord","polarice"})Directory.CreateDirectory(Path.Combine(root,f));
  for(int l=0;l<2;l++){
   bool light=l==1;string p=Path.Combine(root,"ringplanets");Planet(p,1,light);Rings(p,2,light);Rings(p,3,light);Planet(p,2,light);Eclipse(Path.Combine(root,"eclipsering"),light);
   for(int n=1;n<=3;n++){Coral(Path.Combine(root,"coralgarden"),n,light);IceFloe(Path.Combine(root,"polarice"),n,light);}
   Lavender(Path.Combine(root,"lavenderfield"),1,light);Lavender(Path.Combine(root,"lavenderfield"),2,light);LavenderPetal(Path.Combine(root,"lavenderfield"),light);
   MakeObjects(root,light);
  }
 }
}
