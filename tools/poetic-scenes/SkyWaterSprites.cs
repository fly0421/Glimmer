using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

public static partial class PoeticSprites
{
    static Graphics Canvas(Bitmap b){var g=Graphics.FromImage(b);g.Clear(Color.Transparent);g.SmoothingMode=SmoothingMode.AntiAlias;g.PixelOffsetMode=PixelOffsetMode.HighQuality;return g;}
    static Color C(int a,int r,int g,int b){return Color.FromArgb(Math.Max(0,Math.Min(255,a)),r,g,b);}
    static void Save(Bitmap b,string dir,string prefix,int n,bool light){b.Save(Path.Combine(dir,prefix+(light?"-light":"")+n+".png"),ImageFormat.Png);}
    static void Halo(Graphics g,float x,float y,float rx,float ry,Color c){using(var p=new GraphicsPath()){p.AddEllipse(x-rx,y-ry,rx*2,ry*2);using(var fill=new PathGradientBrush(p)){fill.CenterColor=c;fill.SurroundColors=new[]{Color.FromArgb(0,c)};g.FillPath(fill,p);}}}
    static void Spark(string dir,string prefix,int n,bool light,Color c){using(var b=new Bitmap(96,96,PixelFormat.Format32bppArgb))using(var g=Canvas(b)){
        Halo(g,48,48,38,38,Color.FromArgb(70,c));using(var pen=new Pen(Color.FromArgb(180,c),2)){g.DrawLine(pen,48,20,48,76);g.DrawLine(pen,20,48,76,48);}Halo(g,48,48,8,8,Color.FromArgb(250,c));Save(b,dir,prefix,n,light);
    }}
    static void Fish(string dir,int n,bool light){bool gold=n==2;
        using(var b=new Bitmap(384,192,PixelFormat.Format32bppArgb))using(var g=Canvas(b)){
            Color fin=gold?C(140,232,181,91):C(135,211,215,218);
            using(var p=new GraphicsPath()){
                p.AddBezier(230,80,201,28,142,19,175,74);p.AddBezier(175,74,190,86,211,88,230,80);
                using(var f=new SolidBrush(fin))g.FillPath(f,p);g.ScaleTransform(1,-1);g.TranslateTransform(0,-192);using(var f=new SolidBrush(fin))g.FillPath(f,p);g.ResetTransform();
            }
            using(var body=new GraphicsPath()){
                body.AddBezier(63,96,129,44,271,27,330,79);body.AddBezier(330,79,351,98,332,123,304,130);body.AddBezier(304,130,207,161,123,139,63,96);body.CloseFigure();
                using(var fill=new PathGradientBrush(body)){fill.CenterPoint=new PointF(246,87);fill.CenterColor=gold?C(245,255,224,143):C(245,252,247,235);fill.SurroundColors=new[]{gold?C(235,164,108,37):C(220,157,184,192)};g.FillPath(fill,body);}
                var state=g.Save();g.SetClip(body);
                if(!gold){
                    using(var patch=new SolidBrush(C(225,204,69,49))){g.FillEllipse(patch,242,40,79,74);g.FillEllipse(patch,167,72,68,78);g.FillEllipse(patch,97,57,47,56);}
                    using(var patch=new SolidBrush(C(185,155,43,38)))g.FillEllipse(patch,187,55,31,29);
                }
                for(int row=0;row<7;row++)for(int col=0;col<11;col++)using(var scale=new Pen(gold?C(65,135,89,30):C(45,97,126,133),.9f))g.DrawArc(scale,96+col*18+(row%2)*8,51+row*13,20,18,85,150);
                g.Restore(state);using(var edge=new Pen(gold?C(125,174,120,47):C(110,126,154,163),1.3f))g.DrawPath(edge,body);
            }
            using(var gill=new Pen(C(100,132,126,101),1.7f)){g.DrawArc(gill,260,62,42,67,-70,136);}
            foreach(int y in new[]{72,119}){using(var rim=new SolidBrush(C(220,211,185,121)))g.FillEllipse(rim,313,y-5,12,10);using(var eye=new SolidBrush(C(245,30,42,47)))g.FillEllipse(eye,317,y-3,6,6);}
            Save(b,dir,"koi",n,light);
        }
    }
    static void Tail(string dir,int n,bool light){bool gold=n==4;
        using(var b=new Bitmap(192,192,PixelFormat.Format32bppArgb))using(var g=Canvas(b))using(var p=new GraphicsPath()){
            p.AddBezier(170,96,120,64,63,8,24,17);p.AddBezier(24,17,35,68,73,94,86,96);p.AddBezier(86,96,55,111,25,157,24,178);p.AddBezier(24,178,88,171,126,120,170,96);p.CloseFigure();
            using(var fill=new LinearGradientBrush(new Point(35,30),new Point(170,96),gold?C(170,243,196,102):C(145,235,225,211),gold?C(215,183,130,49):C(190,191,79,62)))g.FillPath(fill,p);
            for(int i=-4;i<=4;i++)using(var line=new Pen(gold?C(95,175,115,40):C(80,148,138,128),1))g.DrawBezier(line,170,96,115,96+i*4,76,96+i*14,31,96+i*19);
            Save(b,dir,"koi",n,light);
        }
    }
    static void Constellation(string dir,int n,bool light){
        PointF[] a={new PointF(98,76),new PointF(285,54),new PointF(162,190),new PointF(202,202),new PointF(243,215),new PointF(111,342),new PointF(304,357),new PointF(356,166)};
        PointF[] z={new PointF(77,190),new PointF(151,112),new PointF(231,198),new PointF(331,88),new PointF(386,249),new PointF(288,340),new PointF(144,346)};
        int[,] ea={{0,1},{0,2},{1,4},{2,3},{3,4},{2,5},{4,6},{1,7}};int[,] ez={{0,1},{1,2},{2,3},{2,4},{4,5},{5,6},{6,2}};
        bool second=n>=3;var pts=second?z:a;var edges=second?ez:ea;bool nodes=n%2==0;
        using(var b=new Bitmap(448,416,PixelFormat.Format32bppArgb))using(var g=Canvas(b)){
            Color c=light?Color.FromArgb(72,109,151):Color.FromArgb(180,211,250);
            if(!nodes){for(int i=0;i<edges.GetLength(0);i++)using(var pen=new Pen(Color.FromArgb(light?115:105,c),1.8f))g.DrawLine(pen,pts[edges[i,0]],pts[edges[i,1]]);}
            else foreach(var p in pts){Halo(g,p.X,p.Y,16,16,Color.FromArgb(65,c));using(var dot=new SolidBrush(Color.FromArgb(235,c)))g.FillEllipse(dot,p.X-3,p.Y-3,6,6);using(var pen=new Pen(Color.FromArgb(150,c),1)) {g.DrawLine(pen,p.X-8,p.Y,p.X+8,p.Y);g.DrawLine(pen,p.X,p.Y-8,p.X,p.Y+8);}}
            Save(b,dir,"constellation",n,light);
        }
    }
    static void Moon(string dir,string prefix,int n,bool light){
        using(var b=new Bitmap(384,384,PixelFormat.Format32bppArgb))using(var g=Canvas(b)){
            Halo(g,192,192,183,183,C(light?22:45,218,232,250));
            using(var disc=new GraphicsPath()){disc.AddEllipse(95,95,194,194);using(var fill=new PathGradientBrush(disc)){fill.CenterPoint=new PointF(163,154);fill.CenterColor=C(230,251,248,227);fill.SurroundColors=new[]{C(205,201,217,225)};g.FillPath(fill,disc);}}
            var rng=new Random(812);for(int i=0;i<33;i++){float x=rng.Next(120,264),y=rng.Next(120,264),r=rng.Next(4,15);if((x-192)*(x-192)+(y-192)*(y-192)>73*73)continue;Halo(g,x,y,r,r*.8f,C(16,110,137,159));}
            Save(b,dir,prefix,n,light);
        }
    }
    static void Sea(string dir,bool light){
        Moon(dir,"seamoon",1,light);
        using(var b=new Bitmap(512,768,PixelFormat.Format32bppArgb))using(var g=Canvas(b)){
            var rng=new Random(956);
            for(int j=0;j<104;j++){
                float t=j/103f,y=20+t*720,width=12+t*150+(float)rng.NextDouble()*25,cx=256+(float)Math.Sin(j*.7)*14;
                int alpha=(int)(Math.Sin(Math.PI*t)*(light?105:135));
                using(var pen=new Pen(C(alpha,light?110:210,light?151:224,light?169:237),1.2f+(float)rng.NextDouble()*2.5f))g.DrawBezier(pen,cx-width,y,cx-width*.2f,y+4,cx+width*.3f,y-3,cx+width,y);
            }Save(b,dir,"seamoon",2,light);
        }
        using(var b=new Bitmap(1024,192,PixelFormat.Format32bppArgb))using(var g=Canvas(b)){
            for(int j=0;j<7;j++){
                var pts=new PointF[60];for(int k=0;k<60;k++){float x=k*1024/59f;pts[k]=new PointF(x,36+j*19+(float)Math.Sin(k*.25+j)*4);}
                using(var pen=new Pen(light?C(50,72,124,153):C(70,139,193,220),1.4f))g.DrawCurve(pen,pts);
            }Save(b,dir,"seamoon",3,light);
        }
    }
    public static void Make(string root){
        foreach(string f in new[]{"koi","constellation","moonflower","windchime","mistymountains","seamoon","teasmoke","rosestardust","glassmarbles","paperplanes"})Directory.CreateDirectory(Path.Combine(root,f));
        for(int l=0;l<2;l++){
            bool light=l==1;string fish=Path.Combine(root,"koi"),stars=Path.Combine(root,"constellation");
            Fish(fish,1,light);Fish(fish,2,light);Tail(fish,3,light);Tail(fish,4,light);
            for(int n=1;n<=4;n++)Constellation(stars,n,light);Spark(stars,"constellation",5,light,light?Color.FromArgb(78,123,167):Color.FromArgb(215,236,255));
            Sea(Path.Combine(root,"seamoon"),light);MakeBotanical(root,light);MakeObjects(root,light);
        }
    }
}
