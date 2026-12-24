param([string]$DataDir = "$PSScriptRoot\..\src\Glimmer\data")
Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @"
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
public static class LensRainbowGen
{
    static double Clamp(double x,double a,double b){return Math.Max(a,Math.Min(b,x));}
    static double Mix(double a,double b,double t){return a+(b-a)*t;}
    static double Smooth(double a,double b,double x){double t=Clamp((x-a)/(b-a),0,1);return t*t*(3-2*t);}
    static void Pixel(byte[] p,int i,double r,double g,double b,double a){p[i]=(byte)Clamp(b,0,255);p[i+1]=(byte)Clamp(g,0,255);p[i+2]=(byte)Clamp(r,0,255);p[i+3]=(byte)(Clamp(a,0,1)*255+.5);}
    static void Save(string path,int w,int h,byte[] p){using(var b=new Bitmap(w,h,PixelFormat.Format32bppArgb)){var d=b.LockBits(new Rectangle(0,0,w,h),ImageLockMode.WriteOnly,PixelFormat.Format32bppArgb);for(int y=0;y<h;y++)Marshal.Copy(p,y*w*4,IntPtr.Add(d.Scan0,y*d.Stride),w*4);b.UnlockBits(d);b.Save(path,ImageFormat.Png);}}
    static void Bokeh(string path,int[] color,int seed)
    {
        const int w=384,h=384;var p=new byte[w*h*4];
        for(int y=0;y<h;y++)for(int x=0;x<w;x++){
            double u=(x+.5)/w*2-1,v=(y+.5)/h*2-1,r=Math.Sqrt(u*u+v*v),a=Math.Atan2(v,u);
            double edge=.69+.006*Math.Cos(a*6+seed*.7);
            double rim=Math.Exp(-Math.Pow((r-edge)/.022,2));
            double fill=.145+.030*(1-Clamp(r,0,1))+.025*Math.Exp(-((u+.2)*(u+.2)+(v+.2)*(v+.2))*3);
            double disc=(1-Smooth(edge-.03,edge+.025,r))*fill;
            double halo=Math.Exp(-r*r*4)*.035*(1-Smooth(.82,1,r));
            double directional=.67+.33*Math.Cos(a+2.1+seed*.21);
            double alpha=disc+rim*.34*directional+halo;
            double iridescence=Clamp(.10+.10*Math.Cos(a+seed),0,1);
            Pixel(p,(y*w+x)*4,Mix(color[0],255,iridescence),Mix(color[1],255,iridescence),Mix(color[2],255,iridescence),alpha);
        }
        Save(path,w,h,p);
    }
    static void Rainbow(string path,bool secondary)
    {
        const int w=1536,h=640;var p=new byte[w*h*4];
        int[][] colors={new[]{171,106,245},new[]{105,131,255},new[]{79,193,247},new[]{105,218,160},new[]{255,223,120},new[]{255,167,111},new[]{249,113,148}};
        for(int y=0;y<h;y++)for(int x=0;x<w;x++){
            double dx=(x+.5-w*.5)/(w*.49),dy=(y+.5-h*1.08)/(h*1.05),r=Math.Sqrt(dx*dx+dy*dy);
            double coverage=Smooth(.70,.755,r)*(1-Smooth(.935,.99,r));
            double glow=Math.Exp(-Math.Pow((r-.845)/.155,2))*.075;
            double alpha=(coverage*(secondary?.29:.58)+glow)*(1-Smooth(.83,1,(y+.5)/h));
            if(alpha<.002)continue;
            double position=Clamp((r-.755)/.18,0,1);if(secondary)position=1-position;
            double segment=position*6;int k=Math.Min(5,(int)segment);double t=segment-k;t=t*t*(3-2*t);
            Pixel(p,(y*w+x)*4,Mix(colors[k][0],colors[k+1][0],t),Mix(colors[k][1],colors[k+1][1],t),Mix(colors[k][2],colors[k+1][2],t),alpha);
        }
        Save(path,w,h,p);
    }
    static void WarmMeteor(string path)
    {
        const int w=1024,h=128;var p=new byte[w*h*4];
        for(int y=0;y<h;y++)for(int x=0;x<w;x++){
            double u=(x+.5)/w,v=(y+.5)/h*2-1,tail=Clamp(u/.86,0,1);
            double along=Smooth(.015,.84,u)*(1-Smooth(.86,.888,u));
            double core=Math.Exp(-Math.Pow(v/(.012+.031*tail),2))*Math.Pow(tail,1.3)*along;
            double haze=Math.Exp(-Math.Pow(v/(.06+.12*tail),2))*.22*along;
            double dx=(u-.86)*w/h,head=Math.Exp(-(dx*dx+v*v)/.006),bloom=Math.Exp(-(dx*dx+v*v)/.055)*.43;
            double thread=Math.Exp(-Math.Pow((Math.Abs(v)-.04*(1-tail))/.014,2))*.14*along*tail;
            double alpha=Clamp(core*.85+haze+head+bloom+thread,0,1)*(1-Smooth(.75,1,Math.Abs(v)));
            double hot=Clamp(head+core*.7,0,1);
            Pixel(p,(y*w+x)*4,255,178+77*hot,91+154*hot,alpha);
        }
        Save(path,w,h,p);
    }
    public static void Make(string dir){string b=Path.Combine(dir,"bokeh"),r=Path.Combine(dir,"rainbow"),g=Path.Combine(dir,"galaxy");Directory.CreateDirectory(b);Directory.CreateDirectory(r);Directory.CreateDirectory(g);int[][] c={new[]{100,181,255},new[]{255,194,115},new[]{244,141,184},new[]{179,147,255},new[]{118,220,195},new[]{255,222,184}};for(int i=0;i<c.Length;i++)Bokeh(Path.Combine(b,"bokeh"+(i+1)+".png"),c[i],i);Rainbow(Path.Combine(r,"rainbow1.png"),false);Rainbow(Path.Combine(r,"rainbow2.png"),true);WarmMeteor(Path.Combine(g,"meteor-warm.png"));}
}
"@
[LensRainbowGen]::Make($DataDir)
Get-ChildItem -LiteralPath "$DataDir\bokeh","$DataDir\rainbow","$DataDir\galaxy" -File | Select-Object Name,Length
