using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
public static partial class ShowcaseSprites
{
 static void Lamp(string dir,bool light){
  using(var b=new Bitmap(512,768,PixelFormat.Format32bppArgb))using(var g=Canvas(b)){
   Color metal=light?C(235,61,78,87):C(240,102,125,133);
   using(var p=new Pen(metal,10)){p.StartCap=LineCap.Round;g.DrawBezier(p,267,719,264,535,269,321,271,243);g.DrawBezier(p,271,244,270,229,266,224,264,218);}
   using(var f=new SolidBrush(metal)){g.FillEllipse(f,226,708,85,23);g.FillRectangle(f,248,688,38,30);g.FillPolygon(f,new[]{new Point(217,131),new Point(281,94),new Point(345,131)});g.FillRectangle(f,226,132,109,9);g.FillEllipse(f,244,231,76,13);}
   using(var f=new LinearGradientBrush(new Point(238,140),new Point(321,232),C(225,255,234,170),C(180,229,172,86)))g.FillPolygon(f,new[]{new Point(235,142),new Point(327,142),new Point(311,231),new Point(249,231)});
   using(var p=new Pen(metal,3)){g.DrawLine(p,235,141,249,231);g.DrawLine(p,327,141,311,231);g.DrawLine(p,281,141,281,232);}
   Halo(g,281,185,52,55,C(70,255,222,151));Save(b,dir,"snowlamp",1,light);
  }
  using(var b=new Bitmap(512,768,PixelFormat.Format32bppArgb))using(var g=Canvas(b))using(var cone=new GraphicsPath()){
   cone.AddPolygon(new[]{new Point(241,222),new Point(320,222),new Point(501,754),new Point(27,754)});
   using(var f=new LinearGradientBrush(new Point(281,222),new Point(281,755),C(light?43:67,255,215,134),C(0,255,215,134)))g.FillPath(f,cone);Save(b,dir,"snowlamp",2,light);
  }
  for(int n=3;n<=4;n++)using(var b=new Bitmap(96,96,PixelFormat.Format32bppArgb))using(var g=Canvas(b)){
   Color tint=n==4?C(225,255,238,193):(light?C(200,145,166,184):C(225,225,239,250));Halo(g,48,48,29,29,Color.FromArgb(165,tint));Halo(g,48,48,9,9,tint);Save(b,dir,"snowlamp",n,light);
  }
 }
 static void Gear(string dir,int n,bool light){int teeth=n==1?24:n==2?16:12;
  using(var b=new Bitmap(512,512,PixelFormat.Format32bppArgb))using(var g=Canvas(b))using(var gear=new GraphicsPath(FillMode.Alternate)){
   var outline=new PointF[teeth*4];for(int i=0;i<outline.Length;i++){double a=(i+.5)*Math.PI*2/outline.Length,r=i%4==1||i%4==2?225:201;outline[i]=new PointF(256+(float)(Math.Cos(a)*r),256+(float)(Math.Sin(a)*r));}
   gear.AddPolygon(outline);gear.AddEllipse(160,160,192,192);for(int i=0;i<8;i++){double a=i*Math.PI/4;gear.AddEllipse(256+(float)Math.Cos(a)*153-17,256+(float)Math.Sin(a)*153-17,34,34);}
   using(var f=new LinearGradientBrush(new Point(50,60),new Point(455,455),C(235,217,188,125),C(235,111,91,54)))g.FillPath(f,gear);
   using(var edge=new Pen(C(210,92,81,55),2))g.DrawPath(edge,gear);
   for(int i=0;i<4;i++){double a=i*Math.PI/2+.4;using(var spoke=new Pen(C(230,168,143,88),21))g.DrawLine(spoke,256+(float)Math.Cos(a)*25,256+(float)Math.Sin(a)*25,256+(float)Math.Cos(a)*113,256+(float)Math.Sin(a)*113);}
   using(var f=new LinearGradientBrush(new Point(220,220),new Point(290,300),C(240,222,202,150),C(240,128,112,74)))g.FillEllipse(f,210,210,92,92);
   using(var axle=new SolidBrush(C(245,75,74,63)))g.FillEllipse(axle,242,242,28,28);
   using(var edge=new Pen(C(100,252,232,176),1.5f))g.DrawEllipse(edge,77,77,358,358);Save(b,dir,"gear",n,light);
  }
 }
 static void Hourglass(string dir,bool light){
  using(var b=new Bitmap(256,384,PixelFormat.Format32bppArgb))using(var g=Canvas(b)){
   g.ScaleTransform(.5f,.5f);
   using(var glass=new GraphicsPath()){
    glass.AddBezier(128,132,141,242,224,318,244,384);glass.AddBezier(244,384,225,450,144,527,128,636);glass.AddLine(128,636,384,636);glass.AddBezier(384,636,368,527,287,450,268,384);glass.AddBezier(268,384,288,318,371,242,384,132);glass.CloseFigure();
    using(var f=new PathGradientBrush(glass)){f.CenterColor=C(2,175,205,217);f.SurroundColors=new[]{light?C(48,94,143,161):C(45,172,218,229)};g.FillPath(f,glass);}
    using(var line=new Pen(light?C(130,95,137,154):C(135,174,215,231),2.5f))g.DrawPath(line,glass);
   }
   foreach(int x in new[]{83,413})using(var post=new LinearGradientBrush(new Point(x-8,100),new Point(x+10,100),C(245,160,125,71),C(245,224,193,130)))g.FillRectangle(post,x-7,102,14,564);
   foreach(int y in new[]{92,676}){
    using(var f=new LinearGradientBrush(new Point(80,y-15),new Point(80,y+17),C(245,218,187,123),C(245,122,94,54)))g.FillRectangle(f,79,y-14,354,28);
    using(var f=new SolidBrush(C(240,183,147,88)))g.FillEllipse(f,79,y-23,354,19);
   }
   using(var glint=new Pen(C(130,244,254,255),3.5f)){g.DrawBezier(glint,154,153,166,215,190,276,230,335);g.DrawBezier(glint,282,435,319,483,341,540,352,605);}
   Save(b,dir,"hourglass",1,light);
  }
  for(int bottom=0;bottom<2;bottom++)for(int level=0;level<12;level++)using(var b=new Bitmap(256,384,PixelFormat.Format32bppArgb))using(var g=Canvas(b)){
   g.ScaleTransform(.5f,.5f);double fill=level/11.0,root=Math.Sqrt(fill);float half=(float)(105*root),y=bottom==0?384-(float)(210*root):594-(float)(210*root);
   PointF[] triangle=bottom==0?new[]{new PointF(256-half,y),new PointF(256+half,y),new PointF(256,384)}:new[]{new PointF(256,y),new PointF(256+half,594),new PointF(256-half,594)};
   if(level>0){using(var f=new LinearGradientBrush(new Point(150,170),new Point(370,600),C(225,233,192,101),C(225,173,124,50)))g.FillPolygon(f,triangle);
    var state=g.Save();using(var clip=new GraphicsPath()){clip.AddPolygon(triangle);g.SetClip(clip);var r=new Random(2010+bottom*100+level);for(int k=0;k<130;k++){float x=151+r.Next(210),yy=170+r.Next(424);using(var dot=new SolidBrush(C(110,255,225,154)))g.FillEllipse(dot,x,yy,1.5f,1.5f);}}g.Restore(state);}
   Save(b,dir,"hourglass",2+bottom*12+level,light);
  }
  using(var b=new Bitmap(16,256,PixelFormat.Format32bppArgb))using(var g=Canvas(b)){using(var p=new Pen(C(180,233,188,98),2))g.DrawLine(p,8,0,8,255);Save(b,dir,"hourglass",26,light);}
  using(var b=new Bitmap(64,64,PixelFormat.Format32bppArgb))using(var g=Canvas(b)){Halo(g,32,32,20,20,C(130,250,207,120));using(var f=new SolidBrush(C(245,255,224,145)))g.FillEllipse(f,25,25,14,14);Save(b,dir,"hourglass",27,light);}
 }
 static void Fan(string dir,int n,bool light){
  using(var b=new Bitmap(256,512,PixelFormat.Format32bppArgb))using(var g=Canvas(b))using(var paper=new GraphicsPath()){
   paper.AddLine(128,490,81,63);paper.AddBezier(81,63,106,53,151,53,175,63);paper.CloseFigure();
   Color tint=n==1?C(240,235,226,202):n==2?C(240,205,222,205):C(240,229,205,209);
   using(var f=new LinearGradientBrush(new Point(81,60),new Point(175,490),tint,C(235,180,166,134)))g.FillPath(f,paper);
   var state=g.Save();g.SetClip(paper);
   using(var twig=new Pen(C(115,83,112,95),1.7f))g.DrawBezier(twig,109,292,146,240,102,173,158,112);
   for(int k=0;k<7;k++){float x=120+(float)Math.Sin(k*2)*17,y=118+k*24;using(var flower=new SolidBrush(C(145,174,111,129)))for(int j=0;j<5;j++){double a=j*Math.PI*2/5;g.FillEllipse(flower,x+(float)Math.Cos(a)*5-3,y+(float)Math.Sin(a)*5-3,6,6);}}
   g.Restore(state);using(var rib=new Pen(C(205,132,108,70),2.8f))g.DrawLine(rib,128,490,128,61);using(var edge=new Pen(C(110,167,143,105),1.2f))g.DrawPath(edge,paper);
   using(var pin=new SolidBrush(C(240,112,91,61)))g.FillEllipse(pin,122,482,12,12);Save(b,dir,"fan",n,light);
  }
 }
 static void Vinyl(string dir,bool light){
  using(var b=new Bitmap(512,512,PixelFormat.Format32bppArgb))using(var g=Canvas(b)){
   using(var p=new GraphicsPath()){p.AddEllipse(32,32,448,448);using(var f=new PathGradientBrush(p)){f.CenterPoint=new PointF(190,160);f.CenterColor=C(250,64,68,73);f.SurroundColors=new[]{C(250,14,20,27)};g.FillPath(f,p);}}
   for(int r=80;r<222;r+=4)using(var groove=new Pen(C(r%12==0?75:35,153,159,165),.9f))g.DrawEllipse(groove,256-r,256-r,r*2,r*2);
   using(var label=new SolidBrush(C(250,149,81,86)))g.FillEllipse(label,190,190,132,132);
   using(var ring=new Pen(C(180,235,207,160),1.5f)){g.DrawEllipse(ring,197,197,118,118);g.DrawEllipse(ring,221,221,70,70);}
   using(var f=new SolidBrush(C(220,241,225,193)))using(var font=new Font("Microsoft YaHei UI",18,FontStyle.Regular,GraphicsUnit.Pixel))g.DrawString("拾 光",font,f,223,225);
   using(var f=new SolidBrush(C(255,29,35,40)))g.FillEllipse(f,249,249,14,14);Save(b,dir,"vinyl",1,light);
  }
  using(var b=new Bitmap(512,512,PixelFormat.Format32bppArgb))using(var g=Canvas(b)){
   using(var shadow=new Pen(C(80,0,0,0),13))g.DrawLines(shadow,new[]{new Point(482,61),new Point(426,127),new Point(374,318)});
   using(var metal=new Pen(C(240,177,187,184),8)){metal.StartCap=metal.EndCap=LineCap.Round;g.DrawLines(metal,new[]{new Point(477,57),new Point(421,123),new Point(369,314)});}
   using(var shine=new Pen(C(190,241,247,234),1.8f))g.DrawLines(shine,new[]{new Point(474,57),new Point(418,123),new Point(366,309)});
   using(var pivot=new SolidBrush(C(245,132,147,147)))g.FillEllipse(pivot,455,35,44,44);using(var screw=new SolidBrush(C(240,72,85,88)))g.FillEllipse(screw,470,50,14,14);
   using(var head=new SolidBrush(C(250,93,107,109)))g.FillPolygon(head,new[]{new Point(363,302),new Point(382,307),new Point(375,340),new Point(356,334)});Save(b,dir,"vinyl",2,light);
  }
  using(var b=new Bitmap(512,512,PixelFormat.Format32bppArgb))using(var g=Canvas(b)){Halo(g,256,256,250,250,C(light?24:46,226,171,98));Save(b,dir,"vinyl",3,light);}
 }
 static void MakeObjects(string root,bool light){
  Lamp(Path.Combine(root,"snowlamp"),light);for(int n=1;n<=3;n++){Gear(Path.Combine(root,"clockwork"),n,light);Fan(Path.Combine(root,"foldingfan"),n,light);}Hourglass(Path.Combine(root,"hourglass"),light);Vinyl(Path.Combine(root,"vinylrecord"),light);
 }
}
