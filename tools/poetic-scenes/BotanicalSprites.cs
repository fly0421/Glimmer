using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

public static partial class PoeticSprites
{
    static void LongPetal(Graphics g,double a,float len,float w){var state=g.Save();g.TranslateTransform(256,256);g.RotateTransform((float)(a*180/Math.PI));
        using(var p=new GraphicsPath()){p.AddBezier(0,14,-w,-len*.2f,-w*.8f,-len*.75f,0,-len);p.AddBezier(0,-len,w*.8f,-len*.75f,w,-len*.2f,0,14);
            using(var fill=new LinearGradientBrush(new PointF(-w,-len),new PointF(w,15),C(240,251,250,237),C(230,167,194,188)))g.FillPath(fill,p);
            using(var edge=new Pen(C(115,150,174,171),1.5f))g.DrawPath(edge,p);using(var vein=new Pen(C(65,137,166,161),1))g.DrawBezier(vein,0,0,-4,-len*.4f,4,-len*.7f,0,-len*.95f);
        }g.Restore(state);
    }
    static void MoonFlower(string dir,bool light){
        using(var b=new Bitmap(512,512,PixelFormat.Format32bppArgb))using(var g=Canvas(b)){
            for(int i=0;i<15;i++)LongPetal(g,i*Math.PI*2/15,211-(i%3)*9,20);
            for(int i=0;i<12;i++)LongPetal(g,(i+.4)*Math.PI*2/12,156,24);
            for(int i=0;i<9;i++)LongPetal(g,(i+.2)*Math.PI*2/9,103,24);
            for(int i=0;i<45;i++){double a=i*2.399,r=10+Math.Sqrt(i)*5;float x=256+(float)Math.Cos(a)*(float)r,y=256+(float)Math.Sin(a)*(float)r;
                using(var stamen=new Pen(C(190,225,206,132),1.2f))g.DrawLine(stamen,256,263,x,y);using(var tip=new SolidBrush(C(240,248,230,166)))g.FillEllipse(tip,x-2,y-2,4,4);}
            Save(b,dir,"moonflower",1,light);
        }
        using(var b=new Bitmap(512,640,PixelFormat.Format32bppArgb))using(var g=Canvas(b)){
            for(int i=0;i<5;i++)using(var leaf=new GraphicsPath()){
                float bx=260,by=628,tx=80+i*76,ty=65+(i%3)*63;
                leaf.AddBezier(bx,by,bx-90+i*21,by-250,tx-50,ty+85,tx,ty);leaf.AddBezier(tx,ty,tx+50,ty+100,bx+25,by-170,bx,by);
                using(var fill=new LinearGradientBrush(new PointF(tx,ty),new PointF(bx,by),light?C(165,75,112,85):C(175,102,150,119),C(200,39,82,67)))g.FillPath(fill,leaf);
                using(var vein=new Pen(C(100,164,188,144),1.7f))g.DrawBezier(vein,bx,by,bx-20,by-190,tx,ty+130,tx,ty);
            }Save(b,dir,"moonflower",2,light);
        }
        Moon(dir,"moonflower",3,light);
    }
    static void Mountain(string dir,int n,bool light){
        using(var b=new Bitmap(1024,384,PixelFormat.Format32bppArgb))using(var g=Canvas(b))using(var p=new GraphicsPath()){
            var rng=new Random(1040+n);var ridge=new PointF[18];for(int i=0;i<ridge.Length;i++)ridge[i]=new PointF(-35+i*1094f/(ridge.Length-1),75+rng.Next(130)+(float)Math.Sin(i*.9+n)*35);
            p.AddCurve(ridge,.35f);p.AddLine(ridge[ridge.Length-1],new PointF(1050,384));p.AddLine(1050,384,-35,384);p.CloseFigure();
            Color top=light?(n==1?C(110,113,150,162):C(135,70,115,131)):(n==1?C(110,111,156,176):C(135,73,129,150));
            using(var fill=new LinearGradientBrush(new Point(0,0),new Point(0,384),top,Color.FromArgb(18,top)))g.FillPath(fill,p);
            Save(b,dir,"mistymountains",n,light);
        }
    }
    static void MountainAtmosphere(string dir,bool light){
        using(var b=new Bitmap(1024,256,PixelFormat.Format32bppArgb))using(var g=Canvas(b)){
            for(int i=0;i<7;i++)Halo(g,90+i*145,122+(i%3)*9,210,54,light?C(40,234,244,243):C(30,185,215,225));Save(b,dir,"mistymountains",3,light);
        }
        using(var b=new Bitmap(48,384,PixelFormat.Format32bppArgb))using(var g=Canvas(b)){
            using(var pen=new Pen(light?C(70,91,137,157):C(60,170,210,230),2.1f))g.DrawLine(pen,24,35,24,349);Save(b,dir,"mistymountains",4,light);
        }
    }
    static void Cup(string dir,bool light){
        using(var b=new Bitmap(384,256,PixelFormat.Format32bppArgb))using(var g=Canvas(b)){
            using(var saucer=new SolidBrush(light?C(175,161,180,183):C(170,156,187,193)))g.FillEllipse(saucer,48,189,270,38);
            using(var handle=new Pen(C(220,184,207,209),14))g.DrawArc(handle,261,78,74,89,-95,270);
            using(var cup=new GraphicsPath()){
                cup.AddBezier(75,81,82,153,93,202,174,204);cup.AddBezier(174,204,254,204,269,153,275,81);cup.CloseFigure();
                using(var fill=new LinearGradientBrush(new Point(75,100),new Point(270,130),C(240,231,237,223),C(225,131,174,180)))g.FillPath(fill,cup);
                using(var line=new Pen(C(140,103,143,153),1.7f))g.DrawPath(line,cup);
            }
            using(var rim=new SolidBrush(C(240,218,231,220)))g.FillEllipse(rim,75,54,200,56);
            using(var tea=new SolidBrush(C(200,146,119,55)))g.FillEllipse(tea,87,64,176,33);
            using(var shine=new Pen(C(145,250,245,208),2))g.DrawArc(shine,94,66,156,27,185,140);
            using(var detail=new Pen(C(120,94,132,141),1.5f))g.DrawBezier(detail,124,130,150,143,205,129,235,140);
            Save(b,dir,"teasmoke",1,light);
        }
    }
    static void Smoke(string dir,int n,bool light){
        using(var b=new Bitmap(320,768,PixelFormat.Format32bppArgb))using(var g=Canvas(b)){
            if(n==3){g.TranslateTransform(320,0);g.ScaleTransform(-1,1);}
            for(int strand=0;strand<5;strand++)using(var p=new GraphicsPath()){
                p.AddBezier(157+strand*3,739,102,640,265,572,183,453);p.AddBezier(183,453,78,313,68+strand*8,206,168,90);p.AddBezier(168,90,201,50,223,26,213,5);
                for(int glow=3;glow>=0;glow--)using(var pen=new Pen(light?C(3+strand,115,132,137):C(4+strand,222,233,236),3+glow*7)){pen.StartCap=pen.EndCap=LineCap.Round;g.DrawPath(pen,p);}
            }
            for(int y=0;y<768;y++)for(int x=0;x<320;x++){Color c=b.GetPixel(x,y);if(c.A==0)continue;double fade=Math.Pow(Math.Sin(Math.PI*y/767),.7);b.SetPixel(x,y,Color.FromArgb((int)(c.A*fade),c.R,c.G,c.B));}
            Save(b,dir,"teasmoke",n,light);
        }
    }
    static void RosePetal(string dir,int n,bool light){
        using(var b=new Bitmap(256,320,PixelFormat.Format32bppArgb))using(var g=Canvas(b))using(var p=new GraphicsPath()){
            p.AddBezier(127,274,41,219,22,88,86,47);p.AddBezier(86,47,104,33,120,62,140,48);p.AddBezier(140,48,234,33,232,208,127,274);p.CloseFigure();
            using(var fill=new LinearGradientBrush(new Point(64,65),new Point(210,256),n==1?C(235,176,58,85):C(230,135,41,72),n==1?C(240,80,23,48):C(240,69,27,54)))g.FillPath(fill,p);
            using(var rim=new Pen(C(130,225,128,145),2))g.DrawBezier(rim,77,52,113,74,140,24,183,65);
            using(var vein=new Pen(C(65,238,135,151),1.5f))g.DrawBezier(vein,127,262,146,190,108,119,134,59);
            Save(b,dir,"rosestardust",n,light);
        }
    }
    static void MakeBotanical(string root,bool light){
        MoonFlower(Path.Combine(root,"moonflower"),light);
        string mountain=Path.Combine(root,"mistymountains");Mountain(mountain,1,light);Mountain(mountain,2,light);MountainAtmosphere(mountain,light);
        string tea=Path.Combine(root,"teasmoke");Cup(tea,light);Smoke(tea,2,light);Smoke(tea,3,light);
        string rose=Path.Combine(root,"rosestardust");RosePetal(rose,1,light);RosePetal(rose,2,light);Spark(rose,"rosestardust",3,light,light?Color.FromArgb(166,113,50):Color.FromArgb(255,214,145));
    }
}
