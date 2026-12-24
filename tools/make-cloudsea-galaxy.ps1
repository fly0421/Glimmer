param([string]$DataDir = "$PSScriptRoot\..\src\Glimmer\data")
Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @"
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

public static class AtmosphereGen
{
    static double Clamp(double x,double lo,double hi) { return Math.Max(lo,Math.Min(hi,x)); }
    static double Mix(double a,double b,double t) { return a+(b-a)*t; }
    static double Smooth(double a,double b,double x) { double t=Clamp((x-a)/(b-a),0,1);return t*t*(3-2*t); }
    static double Hash(int x,int y,int seed)
    {
        unchecked {uint h=(uint)(x*374761393+y*668265263+seed*144665+1274126177);h=(h^(h>>13))*1274126177u;h^=h>>16;return (h&0xffffff)/(double)0xffffff;}
    }
    static double Noise(double x,double y,int seed)
    {
        int ix=(int)Math.Floor(x),iy=(int)Math.Floor(y);double fx=x-ix,fy=y-iy;
        fx=fx*fx*(3-2*fx);fy=fy*fy*(3-2*fy);
        return Mix(Mix(Hash(ix,iy,seed),Hash(ix+1,iy,seed),fx),Mix(Hash(ix,iy+1,seed),Hash(ix+1,iy+1,seed),fx),fy);
    }
    static double Fbm(double x,double y,int seed)
    {
        return Noise(x,y,seed)*.52+Noise(x*2.03,y*2.03,seed+19)*.27+Noise(x*4.1,y*4.1,seed+51)*.14+Noise(x*8.3,y*8.3,seed+79)*.07;
    }
    static void Save(string path,int w,int h,byte[] data)
    {
        using(var bitmap=new Bitmap(w,h,PixelFormat.Format32bppArgb)) {
            var bits=bitmap.LockBits(new Rectangle(0,0,w,h),ImageLockMode.WriteOnly,PixelFormat.Format32bppArgb);
            for(int y=0;y<h;y++)Marshal.Copy(data,y*w*4,IntPtr.Add(bits.Scan0,y*bits.Stride),w*4);
            bitmap.UnlockBits(bits);bitmap.Save(path,ImageFormat.Png);
        }
    }
    static void Pixel(byte[] data,int p,double r,double g,double b,double a)
    {
        data[p]=(byte)Clamp(b,0,255);data[p+1]=(byte)Clamp(g,0,255);data[p+2]=(byte)Clamp(r,0,255);data[p+3]=(byte)(Clamp(a,0,1)*255+.5);
    }
    static void Cloud(string path,int seed)
    {
        const int w=1280,h=512,count=27;
        var data=new byte[w*h*4];
        var xs=new double[count];var ys=new double[count];var rx=new double[count];var ry=new double[count];
        for(int k=0;k<count;k++) {
            xs[k]=.06+.88*(k%14)/13.0+(Hash(k,1,seed)-.5)*.04;
            ys[k]=k<14?.58+Hash(k,2,seed)*.10:.39+Hash(k,3,seed)*.15;
            rx[k]=.035+Hash(k,4,seed)*.047;ry[k]=.09+Hash(k,5,seed)*.13;
        }
        for(int y=0;y<h;y++)for(int x=0;x<w;x++) {
            double u=(x+.5)/w,v=(y+.5)/h;
            double n=Fbm(u*18+1,v*9+3,seed);
            double wx=u+(n-.5)*.014,wy=v+(Fbm(u*12+5,v*7+7,seed+11)-.5)*.035;
            double density=0,grad=0;
            for(int k=0;k<count;k++) {
                double dx=(wx-xs[k])/rx[k],dy=(wy-ys[k])/ry[k],r=dx*dx+dy*dy;
                if(r>3.5)continue;
                double value=Math.Exp(-r*2.2);
                density+=value;
                grad+=-dy/ry[k]*value;
            }
            double sides=Smooth(.01,.10,u)*(1-Smooth(.90,.99,u));
            double feather=Smooth(.025,.14,v)*(1-Smooth(.67,.98,v));
            density*=.78+.44*Fbm(u*45,v*18,seed+95);
            double a=(Smooth(.03,.65,density)*.55+(1-Math.Exp(-density*.8))*.45)*sides*feather;
            if(a<.002)continue;
            // Raised, warm tops and cool folds: directional shading of the density field.
            double detail=Fbm(u*80+n*2,v*35,seed+55);
            double lighting=Clamp(.55+Math.Tanh(grad*.10)*.27-Math.Tanh(density)*.06+(n-.5)*.24+(detail-.5)*.16,0,1);
            double silver=Smooth(.12,.95,lighting);
            Pixel(data,(y*w+x)*4,Mix(157,255,silver),Mix(176,253,silver),Mix(203,248,silver),a*.94);
        }
        Save(path,w,h,data);
    }
    static void Galaxy(string path,bool halo)
    {
        const int w=2048,h=640,seed=367;
        var data=new byte[w*h*4];
        for(int y=0;y<h;y++)for(int x=0;x<w;x++) {
            double u=(x+.5)/w,v=(y+.5)/h*2-1;
            double side=Smooth(.0,.13,u)*(1-Smooth(.87,1,u));
            double center=.12*Math.Sin(u*6.3+1)+.035*Math.Sin(u*19);
            double warp=Fbm(u*9+2,v*3+8,seed)-.5;
            double dy=v-center-warp*.13;
            double width=.28+.08*Math.Sin(u*4+1);
            double env=Math.Exp(-Math.Pow(dy/width,2)*1.45);
            double outer=Math.Exp(-Math.Pow(dy/(width*1.7),2)*1.2);
            double n=Fbm(u*21+warp*1.2,dy*7+3,seed+53);
            double small=Fbm(u*75+warp*2,dy*29+7,seed+101);
            double clouds=Smooth(.26,.75,n*.72+small*.28);
            double laneY=center+.055*Math.Sin(u*17+2)+(Noise(u*41,4,seed+9)-.5)*.07;
            double laneWidth=.035+.036*Fbm(u*27+6,v*6+2,seed+157);
            double lane=Math.Exp(-Math.Pow((v-laneY)/laneWidth,2)*1.1);
            lane*=.50+.50*Fbm(u*46,v*19+1,seed+191);
            double branch=Math.Exp(-Math.Pow((v-laneY-.13*Math.Sin(u*12))/ .032,2))*Smooth(.35,.72,n)*.32;
            double dust=Clamp(lane+branch,0,1);
            double brightness=env*(.17+.77*clouds)+outer*.055;
            double a=halo?outer*(1-env*.87)*(.10+.08*clouds):Math.Max(brightness,dust*env*.69);
            a*=side*(1-Smooth(.77,.99,Math.Abs(v)));
            if(a<.002)continue;
            double core=Clamp(env*(.18+.85*clouds),0,1);
            double warm=Math.Exp(-Math.Pow((u-.60)/.20,2))*.20;
            double r=Mix(83,252,core)+warm*12;
            double g=Mix(99,235,core)+warm*5;
            double b=Mix(165,220,core)-warm*17;
            double tint=(Fbm(u*8+1,v*3+9,seed+239)-.5)*.20;
            r+=tint*90;b-=tint*20;
            if(!halo) {
                double absorb=Clamp(dust*.94,0,.94);
                r=Mix(r,17,absorb);g=Mix(g,20,absorb);b=Mix(b,34,absorb);
                // Tiny stars form a resolved granular field instead of large glowing dots.
                double random=Hash(x,y,seed+293);
                if(random>1-(.001+.010*env)*(1-dust*.84)) {
                    double sparkle=Hash(x+17,y+23,seed+7);
                    r=Mix(207,255,sparkle);g=Mix(215,252,sparkle);b=Mix(245,218,sparkle);
                    a=Math.Max(a,(.38+sparkle*.58)*side);
                }
            }
            Pixel(data,(y*w+x)*4,r,g,b,a);
        }
        Save(path,w,h,data);
    }
    public static void Make(string dir)
    {
        string mist=Path.Combine(dir,"mist"),galaxy=Path.Combine(dir,"galaxy");
        Directory.CreateDirectory(mist);Directory.CreateDirectory(galaxy);
        for(int k=0;k<4;k++)Cloud(Path.Combine(mist,"mist"+(k+1)+".png"),211+k*127);
        Galaxy(Path.Combine(galaxy,"galaxy1.png"),false);
        Galaxy(Path.Combine(galaxy,"galaxy2.png"),true);
    }
}
"@
[AtmosphereGen]::Make($DataDir)
Get-ChildItem -LiteralPath "$DataDir\mist","$DataDir\galaxy" -File | Select-Object Name,Length
