using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

public static partial class PoeticSprites
{
    static void WindChime(string dir,bool light){
        using(var b=new Bitmap(256,128,PixelFormat.Format32bppArgb))using(var g=Canvas(b)){
            using(var cap=new LinearGradientBrush(new Point(70,40),new Point(175,77),C(230,188,169,130),C(230,108,111,101)))g.FillEllipse(cap,49,39,158,32);
            using(var pin=new Pen(C(200,135,145,138),2.2f))g.DrawArc(pin,112,19,31,30,180,180);
            Save(b,dir,"windchime",1,light);
        }
        using(var b=new Bitmap(384,384,PixelFormat.Format32bppArgb))using(var g=Canvas(b))using(var bell=new GraphicsPath()){
            bell.AddBezier(192,48,92,61,111,170,71,270);bell.AddBezier(71,270,130,307,257,307,313,270);bell.AddBezier(313,270,273,170,292,61,192,48);bell.CloseFigure();
            using(var fill=new PathGradientBrush(bell)){fill.CenterPoint=new PointF(170,175);fill.CenterColor=C(8,160,213,228);fill.SurroundColors=new[]{light?C(115,77,141,164):C(120,143,215,234)};g.FillPath(fill,bell);}
            using(var rim=new Pen(light?C(170,84,140,158):C(175,171,229,244),2.3f))g.DrawPath(rim,bell);
            using(var shine=new Pen(C(180,238,253,255),4)){shine.StartCap=shine.EndCap=LineCap.Round;g.DrawBezier(shine,168,76,120,106,146,181,108,246);}
            using(var edge=new Pen(C(130,113,164,182),2))g.DrawArc(edge,71,249,242,61,0,180);
            using(var cord=new Pen(C(160,152,151,122),2))g.DrawLine(cord,192,52,192,294);
            using(var clapper=new SolidBrush(C(220,182,158,91)))g.FillEllipse(clapper,181,252,22,31);
            for(int i=0;i<3;i++)using(var petal=new SolidBrush(C(100,107,172,185)))g.FillEllipse(petal,205+i*7,160+i*18,16,26);
            Save(b,dir,"windchime",2,light);
        }
        using(var b=new Bitmap(160,384,PixelFormat.Format32bppArgb))using(var g=Canvas(b)){
            using(var paper=new LinearGradientBrush(new Point(40,40),new Point(120,340),C(235,249,242,216),C(220,208,211,187)))g.FillPolygon(paper,new[]{new Point(40,35),new Point(119,37),new Point(126,338),new Point(37,335)});
            using(var rim=new Pen(C(105,144,155,137),1.2f))g.DrawRectangle(rim,40,37,79,299);
            using(var ink=new SolidBrush(C(175,79,109,105)))using(var font=new Font("Microsoft YaHei UI",32,FontStyle.Regular,GraphicsUnit.Pixel))g.DrawString("安",font,ink,58,112);
            using(var seal=new SolidBrush(C(155,171,78,64)))g.FillRectangle(seal,78,234,19,23);
            using(var hole=new SolidBrush(C(150,108,128,118)))g.FillEllipse(hole,77,44,6,6);
            Save(b,dir,"windchime",3,light);
        }
        using(var b=new Bitmap(16,256,PixelFormat.Format32bppArgb))using(var g=Canvas(b)){
            using(var thread=new Pen(light?C(145,119,134,127):C(150,186,202,188),2))g.DrawLine(thread,8,0,8,255);Save(b,dir,"windchime",4,light);
        }
    }
    static void Marble(string dir,int n,bool light){
        Color[] tints={Color.FromArgb(90,164,201),Color.FromArgb(156,116,188),Color.FromArgb(92,167,142),Color.FromArgb(191,144,77)};Color tint=tints[n-1];
        using(var b=new Bitmap(256,256,PixelFormat.Format32bppArgb))using(var g=Canvas(b))using(var ball=new GraphicsPath()){
            ball.AddEllipse(25,25,206,206);using(var fill=new PathGradientBrush(ball)){fill.CenterPoint=new PointF(110,106);fill.CenterColor=Color.FromArgb(3,tint);fill.SurroundColors=new[]{Color.FromArgb(light?85:98,tint)};g.FillPath(fill,ball);}
            using(var edge=new Pen(Color.FromArgb(120,tint),1.6f))g.DrawPath(edge,ball);
            var state=g.Save();g.SetClip(ball);
            for(int i=0;i<3;i++)using(var swirl=new Pen(Color.FromArgb(28+i*7,tint),14-i*3))g.DrawBezier(swirl,44,197-i*18,176,205,57,40,219,52+i*23);
            g.Restore(state);
            using(var shine=new Pen(C(225,247,255,255),4)){shine.StartCap=shine.EndCap=LineCap.Round;g.DrawArc(shine,37,37,181,181,207,52);g.DrawArc(shine,42,42,172,172,61,31);}
            Halo(g,77,77,9,9,C(170,249,255,255));Save(b,dir,"marble",n,light);
        }
    }
    static void Plane(string dir,int n,bool light){
        using(var b=new Bitmap(512,320,PixelFormat.Format32bppArgb))using(var g=Canvas(b)){
            Color top=n==1?C(245,238,244,247):n==2?C(240,186,214,232):C(245,240,222,191);
            Color side=n==1?C(235,171,196,212):n==2?C(235,122,170,201):C(235,195,169,133);
            PointF nose=new PointF(472,94),fold=new PointF(196,169),rear=new PointF(49,37),bottom=new PointF(164,279);
            using(var f=new LinearGradientBrush(rear,nose,top,Color.FromArgb(245,252,253,246)))g.FillPolygon(f,new[]{nose,rear,fold});
            using(var f=new LinearGradientBrush(fold,bottom,top,side))g.FillPolygon(f,new[]{nose,fold,bottom});
            using(var f=new SolidBrush(side))g.FillPolygon(f,new[]{fold,bottom,new PointF(239,190)});
            using(var edge=new Pen(C(145,116,145,164),1.8f)){g.DrawPolygon(edge,new[]{nose,rear,fold,bottom});g.DrawLine(edge,nose,fold);g.DrawLine(edge,fold,new PointF(239,190));}
            Save(b,dir,"plane",n,light);
        }
    }
    static void PlaneTrail(string dir,bool light){
        using(var b=new Bitmap(512,64,PixelFormat.Format32bppArgb))using(var g=Canvas(b)){
            using(var pen=new Pen(light?C(65,142,171,185):C(70,209,231,240),2))g.DrawBezier(pen,4,43,170,46,315,17,510,31);
            for(int y=0;y<64;y++)for(int x=0;x<512;x++){Color c=b.GetPixel(x,y);if(c.A==0)continue;b.SetPixel(x,y,Color.FromArgb((int)(c.A*x/511.0),c.R,c.G,c.B));}
            Save(b,dir,"plane",4,light);
        }
    }
    static void MakeObjects(string root,bool light){
        WindChime(Path.Combine(root,"windchime"),light);
        for(int n=1;n<=4;n++)Marble(Path.Combine(root,"glassmarbles"),n,light);
        string plane=Path.Combine(root,"paperplanes");for(int n=1;n<=3;n++)Plane(plane,n,light);PlaneTrail(plane,light);
    }
}
