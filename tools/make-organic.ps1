param([string]$DataDir = "$PSScriptRoot\..\src\Glimmer\data")
Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @"
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
public static class OrganicSprites
{
    static Color Tint(int alpha,Color c){return Color.FromArgb(alpha,c.R,c.G,c.B);}
    static Graphics Canvas(Bitmap b){var g=Graphics.FromImage(b);g.Clear(Color.Transparent);g.SmoothingMode=SmoothingMode.AntiAlias;g.CompositingQuality=CompositingQuality.HighQuality;g.PixelOffsetMode=PixelOffsetMode.HighQuality;return g;}
    static void Dandelion(string path,int seed)
    {
        const int w=384,h=512;var rng=new Random(seed);
        using(var b=new Bitmap(w,h,PixelFormat.Format32bppArgb))using(var g=Canvas(b)){
            float hx=w*.50f,hy=h*.41f;int strands=37;
            for(int i=0;i<strands;i++){
                double theta=-Math.PI*.94+Math.PI*.88*i/(strands-1)+(rng.NextDouble()-.5)*.045;
                float len=(float)(.88+rng.NextDouble()*.15);
                float tx=hx+(float)Math.Cos(theta)*w*.405f*len;
                float ty=hy+(float)Math.Sin(theta)*h*.325f*len;
                float curl=(float)(rng.NextDouble()-.5)*12;
                using(var pen=new Pen(Color.FromArgb(155+rng.Next(80),244,245,228),1.5f+(float)rng.NextDouble()*.75f)){
                    pen.StartCap=pen.EndCap=LineCap.Round;
                    g.DrawBezier(pen,hx,hy,hx+(tx-hx)*.37f+curl,hy+(ty-hy)*.33f,tx+curl,ty+9,tx,ty);
                }
                // Fine split filaments near each tip give the canopy a feathery edge.
                for(int j=-1;j<=1;j+=2)using(var fine=new Pen(Color.FromArgb(120,251,249,233),1.15f)){
                    g.DrawBezier(fine,tx-(tx-hx)*.13f,ty-(ty-hy)*.13f,tx+j*4,ty+5,tx+j*7,ty-2,tx+j*5,ty-6);
                }
            }
            float endX=hx+(seed%2==0?9:-10),endY=h*.83f;
            using(var stem=new Pen(Color.FromArgb(190,182,164,116),2.2f))g.DrawBezier(stem,hx,hy,hx+2,hy+65,endX-3,endY-35,endX,endY);
            using(var hub=new SolidBrush(Color.FromArgb(170,246,236,203)))g.FillEllipse(hub,hx-3.4f,hy-3.4f,6.8f,6.8f);
            using(var seedPath=new GraphicsPath()){
                seedPath.AddBezier(endX,endY-3,endX-8,endY+9,endX-5,endY+24,endX+1,endY+27);
                seedPath.AddBezier(endX+1,endY+27,endX+7,endY+14,endX+6,endY+4,endX,endY-3);
                using(var fill=new LinearGradientBrush(new PointF(endX-5,endY),new PointF(endX+7,endY+25),Color.FromArgb(225,192,147,82),Color.FromArgb(225,111,81,45)))g.FillPath(fill,seedPath);
                using(var ridge=new Pen(Color.FromArgb(180,237,209,142),1.2f))g.DrawBezier(ridge,endX,endY+2,endX-2,endY+8,endX+1,endY+16,endX+1,endY+21);
            }
            b.Save(path,ImageFormat.Png);
        }
    }
    static void Jellyfish(string path,Color color,int seed)
    {
        const int w=384,h=640;var rng=new Random(seed);
        using(var b=new Bitmap(w,h,PixelFormat.Format32bppArgb))using(var g=Canvas(b)){
            float cx=w*.5f,rx=w*.35f,rim=h*.315f,top=h*.075f;
            using(var haloPath=new GraphicsPath()){
                haloPath.AddEllipse(cx-rx-22,top-15,rx*2+44,rim-top+65);
                using(var glow=new PathGradientBrush(haloPath)){glow.CenterColor=Tint(30,color);glow.SurroundColors=new[]{Tint(0,color)};g.FillPath(glow,haloPath);}
            }
            // Long, tapered tentacles are curved all the way down, with a faint luminous fringe.
            for(int i=0;i<10;i++){
                float x=cx+(i-4.5f)/4.5f*rx*.76f;
                float length=h*(.37f+(float)rng.NextDouble()*.24f);
                float amplitude=14+(float)rng.NextDouble()*17;
                using(var pathLine=new GraphicsPath()){
                    pathLine.StartFigure();float px=x,py=rim;
                    for(int segment=0;segment<4;segment++){
                        float ny=rim+length*(segment+1)/4;
                        float nx=x+(float)Math.Sin((segment+1)*1.6+i*.7)*amplitude*(.35f+.65f*(segment+1)/4);
                        pathLine.AddBezier(px,py,px+amplitude*.6f,py+length*.10f,nx-amplitude*.6f,ny-length*.09f,nx,ny);px=nx;py=ny;
                    }
                    using(var outer=new Pen(Tint(25,color),7)){outer.StartCap=outer.EndCap=LineCap.Round;g.DrawPath(outer,pathLine);}
                    using(var inner=new Pen(Tint(155+(i%3)*22,color),1.6f+(i%3)*.4f)){inner.StartCap=inner.EndCap=LineCap.Round;g.DrawPath(inner,pathLine);}
                }
            }
            // Two translucent oral arms form loose ribbons inside the finer tentacles.
            for(int side=-1;side<=1;side+=2){
                var pts=new PointF[45];for(int k=0;k<pts.Length;k++){float t=k/(float)(pts.Length-1);pts[k]=new PointF(cx+side*17+(float)Math.Sin(t*15+side)*18*t,rim+t*h*.48f);}
                using(var soft=new Pen(Tint(45,color),8))g.DrawCurve(soft,pts);
                using(var inner=new Pen(Tint(150,color),2.1f))g.DrawCurve(inner,pts);
            }
            using(var bell=new GraphicsPath()){
                bell.AddBezier(cx-rx,rim,cx-rx*.99f,top+12,cx-rx*.49f,top,cx,top);
                bell.AddBezier(cx,top,cx+rx*.49f,top,cx+rx*.99f,top+12,cx+rx,rim);
                for(int i=0;i<6;i++){
                    float x=cx+rx-rx*2*i/6;float next=cx+rx-rx*2*(i+1)/6;
                    bell.AddBezier(x,rim,x-(x-next)*.25f,rim+12,next+(x-next)*.25f,rim+12,next,rim);
                }
                bell.CloseFigure();
                using(var fill=new LinearGradientBrush(new PointF(cx,top),new PointF(cx,rim),Color.FromArgb(125,Math.Min(255,color.R+35),Math.Min(255,color.G+25),Math.Min(255,color.B+15)),Tint(30,color)))g.FillPath(fill,bell);
                using(var edge=new Pen(Tint(170,color),2.5f))g.DrawPath(edge,bell);
            }
            // Radial canals and a small luminous four-petal centre inside the bell.
            for(int i=-2;i<=2;i++)using(var vein=new Pen(Tint(85,color),1.5f))g.DrawBezier(vein,cx,top+8,cx+i*rx*.10f,top+24,cx+i*rx*.33f,rim-35,cx+i*rx*.40f,rim-2);
            for(int i=0;i<4;i++){
                double theta=i*Math.PI/2;float x=cx+(float)Math.Cos(theta)*12,y=h*.225f+(float)Math.Sin(theta)*9;
                using(var petal=new SolidBrush(Tint(105,color)))g.FillEllipse(petal,x-8,y-5,16,10);
            }
            b.Save(path,ImageFormat.Png);
        }
    }
    static void Matrix(string path,int seed)
    {
        const int w=64,h=800;var rng=new Random(seed);
        using(var b=new Bitmap(w,h,PixelFormat.Format32bppArgb))using(var g=Canvas(b))using(var font=new Font("Consolas",32,FontStyle.Bold,GraphicsUnit.Pixel))using(var format=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center}){
            g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            for(int i=0;i<20;i++){
                double t=i/19.0;int alpha=(int)(18+225*Math.Pow(t,1.65));
                Color color=i==19?Color.FromArgb(250,222,255,232):(i==18?Color.FromArgb(235,115,255,167):Color.FromArgb(alpha,18,195+(int)(t*40),82+(int)(t*32)));
                string digit=rng.Next(10).ToString();var rect=new RectangleF(0,i*40,w,40);
                using(var glow=new SolidBrush(Color.FromArgb(alpha/7,92,255,145))){g.DrawString(digit,font,glow,new RectangleF(-1,i*40,w,40),format);g.DrawString(digit,font,glow,new RectangleF(1,i*40,w,40),format);}
                using(var brush=new SolidBrush(color))g.DrawString(digit,font,brush,rect,format);
            }
            b.Save(path,ImageFormat.Png);
        }
    }
    static void Ribbon(string path,Color color,int seed)
    {
        const int w=256,h=512;var rng=new Random(seed);
        using(var b=new Bitmap(w,h,PixelFormat.Format32bppArgb))using(var g=Canvas(b)){
            double phase=rng.NextDouble()*2;var left=new PointF[65];var right=new PointF[65];
            for(int i=0;i<left.Length;i++){
                double t=i/64.0;float x=w*.5f+(float)Math.Sin(t*8+phase)*w*.24f;
                float half=(float)(7+11*(.5+.5*Math.Sin(t*9+phase)));
                float y=28+(h-56)*(float)t;left[i]=new PointF(x-half,y);right[i]=new PointF(x+half,y);
            }
            using(var shape=new GraphicsPath()){
                shape.AddCurve(left);Array.Reverse(right);shape.AddCurve(right);shape.CloseFigure();
                using(var fill=new LinearGradientBrush(new Rectangle(0,0,w,h),Color.FromArgb(255,Math.Min(255,color.R+45),Math.Min(255,color.G+45),Math.Min(255,color.B+45)),Color.FromArgb(255,(int)(color.R*.57),(int)(color.G*.57),(int)(color.B*.57)),25))g.FillPath(fill,shape);
                using(var outline=new Pen(Color.FromArgb(160,255,255,255),1.4f))g.DrawCurve(outline,left);
            }
            b.Save(path,ImageFormat.Png);
        }
    }
    static void Confetti(string path,Color color,int seed)
    {
        using(var b=new Bitmap(96,96,PixelFormat.Format32bppArgb))using(var g=Canvas(b)){
            PointF[] pts=seed%2==0?new[]{new PointF(22,18),new PointF(76,24),new PointF(70,78),new PointF(18,73)}:new[]{new PointF(21,30),new PointF(79,22),new PointF(74,68),new PointF(16,76)};
            using(var fill=new LinearGradientBrush(new Rectangle(16,18,64,62),Color.FromArgb(255,Math.Min(255,color.R+25),Math.Min(255,color.G+25),Math.Min(255,color.B+25)),Color.FromArgb(255,(int)(color.R*.68),(int)(color.G*.68),(int)(color.B*.68)),70))g.FillPolygon(fill,pts);
            using(var fold=new SolidBrush(Color.FromArgb(180,255,255,255)))g.FillPolygon(fold,new[]{pts[1],new PointF(pts[1].X-14,pts[1].Y+1),new PointF(pts[1].X-2,pts[1].Y+14)});
            b.Save(path,ImageFormat.Png);
        }
    }
    static void NeonRain(string path,Color color)
    {
        const int w=64,h=384;
        using(var b=new Bitmap(w,h,PixelFormat.Format32bppArgb)){
            for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                double u=(x+.5-w*.5)/(w*.5),t=(y+.5)/h;
                double tail=Math.Pow(Math.Max(0,Math.Min(1,t/.86)),1.1)*(1-Math.Pow(Math.Max(0,(t-.86)/.14),.7));
                double core=Math.Exp(-Math.Pow(u/.038,2));double glow=Math.Exp(-Math.Pow(u/.19,2))*.19;
                double head=Math.Exp(-Math.Pow((t-.86)/.032,2)-Math.Pow(u/.12,2))*.40;
                double a=Math.Max(0,Math.Min(1,(core*.87+glow)*tail+head));
                double hot=Math.Min(1,core*.58+head);
                b.SetPixel(x,y,Color.FromArgb((int)(a*255),(int)(color.R+(255-color.R)*hot),(int)(color.G+(255-color.G)*hot),(int)(color.B+(255-color.B)*hot)));
            }
            b.Save(path,ImageFormat.Png);
        }
    }
    public static void Make(string dir){string d=Path.Combine(dir,"dandelion"),j=Path.Combine(dir,"jellyfish"),m=Path.Combine(dir,"matrix"),r=Path.Combine(dir,"ribbons"),c=Path.Combine(dir,"confetti"),n=Path.Combine(dir,"neonrain");foreach(string folder in new[]{d,j,m,r,c,n})Directory.CreateDirectory(folder);for(int i=1;i<=3;i++)Dandelion(Path.Combine(d,"dandelion"+i+".png"),13+i*31);Color[] colors={Color.FromArgb(133,224,249),Color.FromArgb(201,159,251),Color.FromArgb(250,164,206)};for(int i=0;i<3;i++)Jellyfish(Path.Combine(j,"jellyfish"+(i+1)+".png"),colors[i],71+i*43);for(int i=1;i<=8;i++)Matrix(Path.Combine(m,"matrix"+i+".png"),97+i*71);Color[] festive={Color.FromArgb(246,104,157),Color.FromArgb(75,206,224),Color.FromArgb(255,199,80),Color.FromArgb(161,121,239),Color.FromArgb(101,207,164),Color.FromArgb(92,155,244)};for(int i=0;i<6;i++){Ribbon(Path.Combine(r,"ribbon"+(i+1)+".png"),festive[i],113+i*47);Confetti(Path.Combine(c,"confetti"+(i+1)+".png"),festive[i],i);NeonRain(Path.Combine(n,"neonrain"+(i+1)+".png"),festive[i]);}}
}
"@
[OrganicSprites]::Make($DataDir)
Get-ChildItem -LiteralPath "$DataDir\dandelion","$DataDir\jellyfish","$DataDir\matrix","$DataDir\ribbons","$DataDir\confetti","$DataDir\neonrain" -File | Select-Object Name,Length
