using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

public static partial class ScenesSprites
{
    static void Web(string dir,bool light) {
        using(var b=new Bitmap(640,640,PixelFormat.Format32bppArgb))using(var g=Canvas(b)){
            Color tint=light?C(115,106,133,148):C(125,195,222,232);
            using(var spoke=new Pen(tint,1.3f))for(int k=0;k<9;k++){
                double a=.04+k*1.49/8;g.DrawLine(spoke,0,0,(float)Math.Cos(a)*610,(float)Math.Sin(a)*610);
            }
            for(int ring=1;ring<=8;ring++){
                float radius=ring*71;
                for(int k=0;k<8;k++){
                    double a=.04+k*1.49/8,aa=.04+(k+1)*1.49/8;
                    var p0=new PointF((float)Math.Cos(a)*radius,(float)Math.Sin(a)*radius);
                    var p1=new PointF((float)Math.Cos(aa)*radius,(float)Math.Sin(aa)*radius);
                    using(var pen=new Pen(Color.FromArgb(65+ring*5,tint),1.1f))g.DrawBezier(pen,p0,new PointF(p0.X*.98f+(p1.X-p0.X)*.30f,p0.Y*.98f+(p1.Y-p0.Y)*.30f),new PointF(p0.X*.98f+(p1.X-p0.X)*.70f,p0.Y*.98f+(p1.Y-p0.Y)*.70f),p1);
                }
            }Save(b,dir,"dewweb",1,light);
        }
        using(var b=new Bitmap(128,128,PixelFormat.Format32bppArgb))using(var g=Canvas(b))using(var body=new GraphicsPath()){
            body.AddEllipse(18,18,92,92);using(var fill=new PathGradientBrush(body)){fill.CenterColor=C(4,165,205,219);fill.SurroundColors=new[]{light?C(105,84,126,146):C(120,167,217,236)};g.FillPath(fill,body);}
            using(var pen=new Pen(light?C(110,96,137,156):C(140,202,239,249),1.8f))g.DrawPath(pen,body);
            using(var shine=new Pen(C(220,250,255,255),3)){shine.StartCap=shine.EndCap=LineCap.Round;g.DrawArc(shine,27,27,74,74,205,56);}
            Save(b,dir,"dewweb",2,light);
        }
        Star(dir,"dewweb",3,light,light?Color.FromArgb(99,146,167):Color.FromArgb(222,250,255));
    }
    static void BambooLeaf(Graphics g,float x,float y,double angle,float length,Color color) {
        var state=g.Save();g.TranslateTransform(x,y);g.RotateTransform((float)(angle*180/Math.PI));
        using(var p=new GraphicsPath()){
            p.AddBezier(0,0,length*.35f,-length*.18f,length*.83f,-length*.07f,length,0);
            p.AddBezier(length,0,length*.65f,length*.13f,length*.27f,length*.13f,0,0);
            using(var fill=new SolidBrush(color))g.FillPath(fill,p);
            using(var vein=new Pen(Color.FromArgb(Math.Min(200,color.A+20),color),1))g.DrawBezier(vein,0,0,length*.4f,length*.015f,length*.7f,0,length,0);
        }g.Restore(state);
    }
    static void Bamboo(string dir,int v,bool light) {
        using(var b=new Bitmap(384,768,PixelFormat.Format32bppArgb))using(var g=Canvas(b)){
            if(v==2){g.TranslateTransform(384,0);g.ScaleTransform(-1,1);}
            Color color=light?C(145,34,77,65):C(150,118,169,143);
            var rng=new Random(420+v);
            using(var stalk=new Pen(Color.FromArgb(125,color),11))g.DrawBezier(stalk,100,790,119,560,83,250,107,-15);
            for(int node=0;node<5;node++){
                float y=48+node*153+rng.Next(-24,25),x=103+(float)Math.Sin(node*1.5)*6;
                using(var ring=new Pen(Color.FromArgb(180,color),2))g.DrawLine(ring,x-8,y,x+8,y-1);
                for(int side=-1;side<=1;side+=2){
                    float ex=x+side*rng.Next(99,177),ey=y-rng.Next(30,96);
                    using(var twig=new Pen(Color.FromArgb(125,color),2))g.DrawBezier(twig,x,y,x+side*30,y-8,ex-side*25,ey-7,ex,ey);
                    int leafCount=rng.Next(3,7);
                    for(int j=1;j<leafCount;j++){
                        float t=j/(float)leafCount,px=x+(ex-x)*t,py=y+(ey-y)*t;
                        double lift=-1.05+j*.13+rng.NextDouble()*.27;
                        BambooLeaf(g,px,py,side==1?lift:Math.PI-lift,rng.Next(51,100),Color.FromArgb(105+j*7,color));
                        if(j%2==0)BambooLeaf(g,px,py,side==1?.35+rng.NextDouble()*.5:2.3+rng.NextDouble()*.5,rng.Next(40,78),Color.FromArgb(115+j*5,color));
                    }
                }
            }Save(b,dir,"bamboo",v,light);
        }
    }
    static void LooseBamboo(string dir,bool light) {
        using(var b=new Bitmap(256,128,PixelFormat.Format32bppArgb))using(var g=Canvas(b)){
            BambooLeaf(g,20,64,-.03,216,light?C(150,43,83,65):C(165,126,173,144));Save(b,dir,"bamboo",3,light);
        }
    }
    static void Lantern(string dir,int index,bool light) {
        using(var b=new Bitmap(384,640,PixelFormat.Format32bppArgb))using(var g=Canvas(b)){
            Halo(g,192,291,176,238,C(light?32:60,255,174,75));
            float left=index==2?98:85,top=164,w=index==2?188:214,h=index==2?226:257;
            using(var body=new GraphicsPath()){
                if(index==2){body.AddBezier(left,top,left+40,top-24,left+w-40,top-24,left+w,top);body.AddLine(left+w,top,left+w-8,top+h);body.AddBezier(left+w-8,top+h,left+w-40,top+h+18,left+40,top+h+18,left+8,top+h);body.CloseFigure();}
                else body.AddEllipse(left,top,w,h);
                Color edge=index==1?C(210,171,58,43):index==2?C(215,186,139,77):C(220,203,114,46);
                using(var fill=new PathGradientBrush(body)){fill.CenterPoint=new PointF(192,292);fill.CenterColor=C(235,255,226,139);fill.SurroundColors=new[]{edge};g.FillPath(fill,body);}
                using(var line=new Pen(C(145,112,65,35),2))g.DrawPath(line,body);
                var state=g.Save();g.SetClip(body);
                for(int i=0;i<7;i++)using(var rib=new Pen(C(50,126,65,35),1.6f))g.DrawArc(rib,left+i*13,top,w-i*26,h,85,190);
                for(int i=0;i<8;i++)using(var rib=new Pen(C(40,136,77,40),1.1f))g.DrawLine(rib,left,top+22+i*29,left+w,top+22+i*29);
                g.Restore(state);
            }
            using(var cap=new SolidBrush(C(225,135,77,39))){g.FillEllipse(cap,162,top-3,60,12);g.FillEllipse(cap,162,top+h-6,60,12);}
            if(index!=2){
                using(var cord=new Pen(C(175,158,104,58),2))g.DrawLine(cord,192,top+h,192,top+h+43);
                for(int i=-3;i<=3;i++)using(var tassel=new Pen(C(175,197,101,58),2))g.DrawBezier(tassel,192,top+h+38,192+i*2,top+h+49,192+i*3,top+h+65,192+i*4,top+h+72);
            }else Halo(g,192,top+h-14,21,15,C(200,255,221,132));
            Save(b,dir,"lantern",index,light);
        }
    }
    static void FlowerPetal(Graphics g,double angle,float len,float width,bool white) {
        var state=g.Save();g.TranslateTransform(192,192);g.RotateTransform((float)(angle*180/Math.PI));
        using(var path=new GraphicsPath()){
            path.AddBezier(0,7,-width,-len*.18f,-width,-len*.92f,0,-len);path.AddBezier(0,-len,width,-len*.92f,width,-len*.18f,0,7);
            using(var fill=new LinearGradientBrush(new PointF(0,-len),new PointF(0,10),white?C(238,251,247,224):C(240,255,209,222),white?C(235,221,187,122):C(240,205,95,143)))g.FillPath(fill,path);
            using(var edge=new Pen(white?C(135,185,167,122):C(145,224,126,161),1.8f))g.DrawPath(edge,path);
            using(var vein=new Pen(white?C(60,175,147,96):C(65,189,87,133),1))g.DrawBezier(vein,0,0,-4,-len*.35f,3,-len*.6f,0,-len*.85f);
        }g.Restore(state);
    }
    static void Bloom(string dir,int index,bool light) {
        bool white=index==2||index==4;
        using(var b=new Bitmap(384,384,PixelFormat.Format32bppArgb))using(var g=Canvas(b)){
            if(index<=2){
                int count=white?12:6;
                for(int i=0;i<count;i++)FlowerPetal(g,i*Math.PI*2/count+(white?.1:0),white?134:141,white?23:64,white);
                for(int i=0;i<count;i++)FlowerPetal(g,(i+.5)*Math.PI*2/count,white?102:106,white?19:46,white);
                using(var center=new SolidBrush(C(245,222,166,63)))g.FillEllipse(center,167,167,50,50);
                for(int i=0;i<24;i++){double a=i*2.4,r=3+Math.Sqrt(i)*4;using(var seed=new SolidBrush(C(230,255,223,133)))g.FillEllipse(seed,190+(float)(Math.Cos(a)*r),190+(float)(Math.Sin(a)*r),3.5f,3.5f);}
            }else {g.TranslateTransform(0,65);FlowerPetal(g,.1,137,white?26:58,white);}
            Save(b,dir,"bloom",index,light);
        }
    }
    static void MakeNature(string root,bool light) {
        Web(Path.Combine(root,"dewweb"),light);
        Bamboo(Path.Combine(root,"bamboo"),1,light);Bamboo(Path.Combine(root,"bamboo"),2,light);LooseBamboo(Path.Combine(root,"bamboo"),light);
        for(int v=1;v<=3;v++)Lantern(Path.Combine(root,"lanterns"),v,light);
        for(int v=1;v<=4;v++)Bloom(Path.Combine(root,"bloom"),v,light);
    }
}
