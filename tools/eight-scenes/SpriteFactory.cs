using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

public static partial class ScenesSprites
{
    static Graphics Canvas(Bitmap b) { var g=Graphics.FromImage(b); g.Clear(Color.Transparent); g.SmoothingMode=SmoothingMode.AntiAlias;g.PixelOffsetMode=PixelOffsetMode.HighQuality;return g; }
    static Color C(int a,int r,int g,int b) { return Color.FromArgb(Math.Max(0,Math.Min(255,a)),r,g,b); }
    static void Save(Bitmap b,string dir,string prefix,int index,bool light) { b.Save(Path.Combine(dir,prefix+(light?"-light":"")+index+".png"),ImageFormat.Png); }
    static void Halo(Graphics g,float cx,float cy,float rx,float ry,Color color) {
        using(var path=new GraphicsPath()) {path.AddEllipse(cx-rx,cy-ry,rx*2,ry*2);using(var fill=new PathGradientBrush(path)){fill.CenterColor=color;fill.SurroundColors=new[]{Color.FromArgb(0,color)};g.FillPath(fill,path);}}
    }
    static void Star(string dir,string prefix,int index,bool light,Color tint) {
        using(var b=new Bitmap(96,96,PixelFormat.Format32bppArgb))using(var g=Canvas(b)){
            Halo(g,48,48,37,37,Color.FromArgb(95,tint));
            using(var path=new GraphicsPath()){
                path.AddPolygon(new[]{new PointF(48,15),new PointF(51,44),new PointF(81,48),new PointF(51,51),new PointF(48,81),new PointF(44,51),new PointF(15,48),new PointF(44,44)});
                using(var brush=new SolidBrush(Color.FromArgb(190,tint)))g.FillPath(brush,path);
            }
            Halo(g,48,48,7,7,Color.FromArgb(245,tint));Save(b,dir,prefix,index,light);
        }
    }
    static void Wave(string dir,int index,bool light) {
        using(var b=new Bitmap(1024,256,PixelFormat.Format32bppArgb)){
            for(int x=0;x<1024;x++)for(int y=0;y<256;y++){
                double u=x/1023.0,edge=Math.Pow(Math.Sin(Math.PI*u),.65);
                double line=122+Math.Sin(u*10+index*1.7)*13+Math.Sin(u*27+index)*4+Math.Sin(u*68+index)*1.7;
                double d=y-line;
                double glow=55*Math.Exp(-d*d/360)+135*Math.Exp(-d*d/7);
                glow*=edge*(.24+.76*Math.Pow(.5+.5*Math.Sin(u*37+index),2));
                if(d>0)glow+=9*Math.Exp(-d/28)*edge*(.5+.5*Math.Sin(u*79+index));
                b.SetPixel(x,y,light?C((int)glow,8,113+index*8,171+index*10):C((int)glow,50,197+index*8,249));
            }Save(b,dir,"bluetears",index,light);
        }
    }
    static void Caustic(string dir,int index,bool light) {
        using(var b=new Bitmap(640,640,PixelFormat.Format32bppArgb))using(var g=Canvas(b)){
            var rng=new Random(180+index);Color tint=light?C(65,41,133,166):C(65,111,215,237);
            // Uneven rounded cells resemble refracted sunlight rather than a regular grid.
            for(int row=0;row<6;row++)for(int col=0;col<7;col++){
                using(var path=new GraphicsPath()){
                    float cx=col*108+(row%2)*49+rng.Next(-19,20),cy=row*112+rng.Next(-17,18);
                    var points=new PointF[6];for(int j=0;j<points.Length;j++){
                        double a=j*Math.PI/3+rng.NextDouble()*.24,r=46+rng.NextDouble()*19;
                        points[j]=new PointF(cx+(float)(Math.Cos(a)*r),cy+(float)(Math.Sin(a)*r));
                    }path.AddClosedCurve(points,.48f);
                    using(var glow=new Pen(Color.FromArgb(12,tint),12))g.DrawPath(glow,path);
                    using(var core=new Pen(tint,2.3f))g.DrawPath(core,path);
                }
            }
            // Taper the patch to transparency, so separate caustic fields overlap gently.
            for(int y=0;y<640;y++)for(int x=0;x<640;x++){
                Color p=b.GetPixel(x,y);if(p.A==0)continue;
                double fade=Math.Pow(Math.Sin(Math.PI*x/639)*Math.Sin(Math.PI*y/639),.7);
                b.SetPixel(x,y,Color.FromArgb((int)(p.A*fade),p.R,p.G,p.B));
            }Save(b,dir,"underwater",index,light);
        }
    }
    static void Beam(string dir,bool light) {
        using(var b=new Bitmap(256,768,PixelFormat.Format32bppArgb))using(var g=Canvas(b))using(var path=new GraphicsPath()){
            path.AddPolygon(new[]{new PointF(100,0),new PointF(127,0),new PointF(252,760),new PointF(4,760)});
            using(var fill=new LinearGradientBrush(new Point(100,0),new Point(128,768),light?C(29,76,157,185):C(33,117,207,239),C(0,117,207,239)))g.FillPath(fill,path);
            Save(b,dir,"underwater",3,light);
        }
    }
    static void Glass(string dir,int index,bool light) {
        using(var b=new Bitmap(768,512,PixelFormat.Format32bppArgb))using(var g=Canvas(b)){
            Color[] colors={C(80,230,147,77),C(78,204,106,150),C(75,114,119,217),C(76,73,167,190),C(70,115,181,125),C(70,237,202,111)};
            var rng=new Random(330+index);
            // Irregular illuminated facets, with narrow soft seams between panes.
            PointF[,] grid=new PointF[6,5];for(int x=0;x<6;x++)for(int y=0;y<5;y++)grid[x,y]=new PointF(64+x*126+(x==0||x==5?0:rng.Next(-20,21)),50+y*103+(y==0||y==4?0:rng.Next(-17,18)));
            if(index==1){
                for(int k=0;k<24;k++){
                    double a=k*Math.PI/12,beta=(k+1)*Math.PI/12;
                    PointF[] petal={new PointF(384+(float)Math.Cos(a)*93,256+(float)Math.Sin(a)*63),new PointF(384+(float)Math.Cos(a)*311,256+(float)Math.Sin(a)*211),new PointF(384+(float)Math.Cos(beta)*311,256+(float)Math.Sin(beta)*211),new PointF(384+(float)Math.Cos(beta)*93,256+(float)Math.Sin(beta)*63)};
                    Color tint=colors[(k/2+index)%colors.Length];
                    using(var fill=new SolidBrush(tint))g.FillPolygon(fill,petal);
                    using(var seam=new Pen(Color.FromArgb(12,tint),7))g.DrawPolygon(seam,petal);
                }
                for(int k=0;k<8;k++)using(var fill=new SolidBrush(colors[k%6]))g.FillPie(fill,291,193,186,126,k*45,43);
            }
            else for(int x=0;x<5;x++)for(int y=0;y<4;y++){
                PointF[] quad={grid[x,y],grid[x+1,y],grid[x+1,y+1],grid[x,y+1]};
                Color tint=colors[(x+y*2+index)%colors.Length];if(light)tint=Color.FromArgb(93,tint);
                using(var fill=new LinearGradientBrush(quad[0],quad[2],Color.FromArgb(tint.A/3,tint),tint))g.FillPolygon(fill,quad);
                if(index==3)using(var facet=new SolidBrush(Color.FromArgb(30,colors[(x+y+2)%6])))g.FillPolygon(facet,new[]{quad[0],quad[2],quad[3]});
                using(var edge=new Pen(Color.FromArgb(15,tint),10))g.DrawPolygon(edge,quad);
            }
            for(int y=0;y<512;y++)for(int x=0;x<768;x++){
                Color p=b.GetPixel(x,y);if(p.A==0)continue;
                double edge=Math.Pow(Math.Sin(Math.PI*x/767)*Math.Sin(Math.PI*y/511),.8);
                b.SetPixel(x,y,Color.FromArgb((int)(p.A*edge),p.R,p.G,p.B));
            }Save(b,dir,"glasslight",index,light);
        }
    }
    public static void Make(string root) {
        foreach(string folder in new[]{"bluetears","underwater","goldsand","glasslight","dewweb","bamboo","lanterns","bloom"})Directory.CreateDirectory(Path.Combine(root,folder));
        for(int l=0;l<2;l++){
            bool light=l==1;
            Wave(Path.Combine(root,"bluetears"),1,light);Wave(Path.Combine(root,"bluetears"),2,light);
            Star(Path.Combine(root,"bluetears"),"bluetears",3,light,light?Color.FromArgb(20,131,175):Color.FromArgb(80,224,255));
            Caustic(Path.Combine(root,"underwater"),1,light);Caustic(Path.Combine(root,"underwater"),2,light);Beam(Path.Combine(root,"underwater"),light);
            for(int v=1;v<=3;v++){
                Star(Path.Combine(root,"goldsand"),"goldsand",v,light,light?Color.FromArgb(146+v*12,96+v*10,31):Color.FromArgb(255,192+v*15,97+v*17));
                Glass(Path.Combine(root,"glasslight"),v,light);
            }
            MakeNature(root,light);
        }
    }
}
