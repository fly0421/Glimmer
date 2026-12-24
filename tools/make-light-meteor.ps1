param([string]$DataDir = "$PSScriptRoot\..\src\Glimmer\data")
Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @"
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
public static class SunMeteorGen
{
    static double Clamp(double x,double a,double b){return Math.Max(a,Math.Min(b,x));}
    static double Smooth(double a,double b,double x){double t=Clamp((x-a)/(b-a),0,1);return t*t*(3-2*t);}
    static double Hash(int x,int y,int seed){unchecked{uint h=(uint)(x*374761393+y*668265263+seed*144665+1274126177);h=(h^(h>>13))*1274126177u;h^=h>>16;return(h&0xffffff)/(double)0xffffff;}}
    static double Noise(double x,double y,int s){int a=(int)Math.Floor(x),b=(int)Math.Floor(y);double u=x-a,v=y-b;u=u*u*(3-2*u);v=v*v*(3-2*v);return(Hash(a,b,s)*(1-u)+Hash(a+1,b,s)*u)*(1-v)+(Hash(a,b+1,s)*(1-u)+Hash(a+1,b+1,s)*u)*v;}
    static void Pixel(byte[] p,int i,double r,double g,double b,double a){p[i]=(byte)Clamp(b,0,255);p[i+1]=(byte)Clamp(g,0,255);p[i+2]=(byte)Clamp(r,0,255);p[i+3]=(byte)(Clamp(a,0,1)*255+.5);}
    static void Save(string path,int w,int h,byte[] p){using(var b=new Bitmap(w,h,PixelFormat.Format32bppArgb)){var d=b.LockBits(new Rectangle(0,0,w,h),ImageLockMode.WriteOnly,PixelFormat.Format32bppArgb);for(int y=0;y<h;y++)Marshal.Copy(p,y*w*4,IntPtr.Add(d.Scan0,y*d.Stride),w*4);b.UnlockBits(d);b.Save(path,ImageFormat.Png);}}
    static void Beam(string path,int seed,bool narrow)
    {
        int w=narrow?192:448,h=1536;var p=new byte[w*h*4];
        for(int y=0;y<h;y++)for(int x=0;x<w;x++){
            double t=(y+.5)/h,u=(x+.5)/w*2-1;
            double width=.055+.88*Math.Pow(t,.82);
            double center=(Noise(t*2+3,1,seed)-.5)*.06*t;
            double q=(u-center)/width;
            double edge=Math.Exp(-q*q*(narrow?4.0:2.7))*(1-Smooth(.78,1,Math.Abs(u)));
            double column=.65+.35*Noise(u*15+8,t*.65+2,seed+7);
            double grain=.88+.12*Noise(u*39+11,t*7+4,seed+19);
            double length=(1-Math.Exp(-t/ .035))*Math.Exp(-t*.65)*(1-Smooth(.62,1,t));
            double a=edge*column*grain*length*(narrow?.82:.69);
            if(a<.002)continue;
            double heat=Clamp(1-Math.Abs(q)*.25-t*.20,0,1);
            Pixel(p,(y*w+x)*4,255,235+18*heat,196+43*heat,a);
        }
        Save(path,w,h,p);
    }
    static void Glow(string path)
    {
        const int w=640,h=640;var p=new byte[w*h*4];
        for(int y=0;y<h;y++)for(int x=0;x<w;x++){
            double dx=(x+.5)/w*2-1,dy=(y+.5)/h*2-1,r2=dx*dx+dy*dy;
            double a=(Math.Exp(-r2*6)*.27+Math.Exp(-r2*24)*.33+Math.Exp(-r2*110)*.35)*(1-Smooth(.65,1,Math.Sqrt(r2)));
            Pixel(p,(y*w+x)*4,255,246,221,a);
        }
        Save(path,w,h,p);
    }
    static void Meteor(string path)
    {
        const int w=1024,h=128;var p=new byte[w*h*4];
        for(int y=0;y<h;y++)for(int x=0;x<w;x++){
            double u=(x+.5)/w,v=(y+.5)/h*2-1;
            double headX=.86,tail=Clamp(u/headX,0,1);
            double along=Smooth(.015,.84,u)*(1-Smooth(headX,headX+.028,u));
            double thickness=.012+.031*tail;
            double core=Math.Exp(-Math.Pow(v/thickness,2))*Math.Pow(tail,1.3)*along;
            double haze=Math.Exp(-Math.Pow(v/(.06+.12*tail),2))*.22*along;
            double dx=(u-headX)*w/h;
            double head=Math.Exp(-(dx*dx+v*v)/.006);
            double bloom=Math.Exp(-(dx*dx+v*v)/.055)*.43;
            double a=core*.85+haze+head+bloom;
            // Faint paired filaments dissolve toward the tail.
            double thread=Math.Exp(-Math.Pow((Math.Abs(v)-.04*(1-tail))/.014,2))*.14*along*tail;
            a=Clamp(a+thread,0,1)*(1-Smooth(.75,1,Math.Abs(v)));
            double hot=Clamp(head+core*.7,0,1);
            Pixel(p,(y*w+x)*4,115+140*hot,180+75*hot,255-12*hot,a);
        }
        Save(path,w,h,p);
    }
    public static void Make(string dir){string light=Path.Combine(dir,"light"),galaxy=Path.Combine(dir,"galaxy");Directory.CreateDirectory(light);Directory.CreateDirectory(galaxy);for(int i=1;i<=3;i++)Beam(Path.Combine(light,"beam"+i+".png"),101+i*127,false);Beam(Path.Combine(light,"streak.png"),613,true);Glow(Path.Combine(light,"glow.png"));Meteor(Path.Combine(galaxy,"meteor.png"));}
}
"@
[SunMeteorGen]::Make($DataDir)
Get-ChildItem -LiteralPath "$DataDir\light","$DataDir\galaxy" -File | Select-Object Name,Length
