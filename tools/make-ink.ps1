param([string]$OutDir = "$PSScriptRoot\..\src\Glimmer\data\ink")
Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @"
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

// Deterministic, transparent pigment textures. All noise is baked at build time.
public static class LandscapeInkGen
{
    static double Hash(int x, int y, int seed)
    {
        unchecked {
            uint h = (uint)(x * 374761393 + y * 668265263 + seed * 144665 + 1274126177);
            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= h >> 16;
            return (h & 0xffffff) / (double)0xffffff;
        }
    }
    static double Noise(double x, double y, int seed)
    {
        int ix = (int)Math.Floor(x), iy = (int)Math.Floor(y);
        double fx = x - ix, fy = y - iy;
        fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
        double a = Hash(ix, iy, seed), b = Hash(ix + 1, iy, seed);
        double c = Hash(ix, iy + 1, seed), d = Hash(ix + 1, iy + 1, seed);
        return (a + (b-a)*fx)*(1-fy) + (c+(d-c)*fx)*fy;
    }
    static double Fbm(double x, double y, int seed)
    {
        return Noise(x,y,seed)*0.57 + Noise(x*2.03,y*2.03,seed+17)*0.28 + Noise(x*4.07,y*4.07,seed+43)*0.15;
    }
    static double Smooth(double lo, double hi, double x)
    {
        double t = Math.Max(0, Math.Min(1, (x-lo)/(hi-lo)));
        return t*t*(3-2*t);
    }
    static void Save(string path, int width, int height, byte[] data)
    {
        using (var bmp = new Bitmap(width,height,PixelFormat.Format32bppArgb)) {
            var bits = bmp.LockBits(new Rectangle(0,0,width,height),ImageLockMode.WriteOnly,PixelFormat.Format32bppArgb);
            for(int y=0;y<height;y++) Marshal.Copy(data,y*width*4,IntPtr.Add(bits.Scan0,y*bits.Stride),width*4);
            bmp.UnlockBits(bits);
            bmp.Save(path,ImageFormat.Png);
        }
    }
    static void Ridge(string path, int seed, int layer)
    {
        const int w=1536, h=384;
        var data=new byte[w*h*4];
        // Each mountain range has its own composition, with gaps and uneven peaks.
        double[][] peaks = {
            new double[] { .11,.27,.38,.62,.76,.89 },
            new double[] { .05,.22,.47,.57,.78,.95 },
            new double[] { .12,.32,.67,.83,.96 }
        };
        for(int x=0;x<w;x++) {
            double u=(x+.5)/w;
            double ridge=.73;
            for(int k=0;k<peaks[layer].Length;k++) {
                double center=peaks[layer][k];
                double spread=.045+Hash(k,3,seed)*.075;
                double height=.24+Hash(k,7,seed)*.30;
                double d=Math.Abs(u-center)/spread;
                double peak=.73-height*Math.Exp(-Math.Pow(d,1.35));
                ridge=Math.Min(ridge,peak);
            }
            ridge+=(Fbm(u*24,1.7,seed)-.5)*.065;
            ridge+=(Noise(u*123,2.4,seed+51)-.5)*.012;
            double horizontalFade=Smooth(.015,.11,u)*(1-Smooth(.89,.985,u));
            for(int y=0;y<h;y++) {
                double v=(y+.5)/h;
                double pigment=Fbm(u*42+Math.Sin(v*6)*.7,v*8,seed+5);
                double localRidge=ridge+(Noise(u*95,v*27,seed+32)-.5)*.010;
                double depth=v-localRidge;
                // Feathered ridge, pigment collects along rock faces, base dissolves into mist.
                double edge=Smooth(-.012,.016,depth);
                double body=Math.Exp(-Math.Max(0,depth)*(3.8+layer*.55));
                double folds=Fbm(u*85+v*3,v*4,seed+91);
                double wash=.22+.35*pigment+.24*folds*folds;
                double rim=Math.Exp(-Math.Abs(depth)*75)*(.11+.13*pigment);
                double dryBrush= .84 + .16*Noise(u*340+v*10,v*155,seed+9);
                double a=(wash*body+rim)*edge*horizontalFade*dryBrush;
                a*=1-Smooth(.74,.98,v);
                a*=layer==0?.66:(layer==1?.91:1.17);
                if(a<.002)continue;
                int p=(y*w+x)*4;
                double tone=37+22*(1-pigment);
                data[p]=(byte)(tone+1); data[p+1]=(byte)(tone+4); data[p+2]=(byte)tone;
                data[p+3]=(byte)(Math.Min(.83,a)*255);
            }
        }
        Save(path,w,h,data);
    }
    static void Bloom(string path,int seed)
    {
        const int w=512,h=512;
        var data=new byte[w*h*4];
        for(int y=0;y<h;y++)for(int x=0;x<w;x++) {
            double u=(x+.5)/w*2-1, v=(y+.5)/h*2-1;
            double wx=u+(Fbm(u*3+9,v*3+5,seed)-.5)*.30;
            double wy=v+(Fbm(u*3+2,v*3+8,seed+5)-.5)*.30;
            double theta=Math.Atan2(wy,wx);
            double r=Math.Sqrt(wx*wx+wy*wy);
            double ragged=1+.12*Math.Sin(theta*7+1)+.06*Math.Sin(theta*13+2);
            double n=Fbm(u*12+3,v*12+6,seed+71);
            double core=Math.Exp(-r*r*ragged*10);
            double halo=Math.Exp(-r*r*ragged*5)*.16;
            double granules=.76+.24*n;
            double a=(1-Math.Exp(-core*2.5))*granules+halo;
            a*=1-Smooth(.65,.94,Math.Sqrt(u*u+v*v));
            if(a<.002)continue;
            int p=(y*w+x)*4;
            data[p]=34;data[p+1]=37;data[p+2]=32;data[p+3]=(byte)(Math.Min(.92,a)*255);
        }
        Save(path,w,h,data);
    }
    public static void Make(string dir)
    {
        Directory.CreateDirectory(dir);
        for(int i=0;i<3;i++)Ridge(Path.Combine(dir,"ink"+(i+1)+".png"),37+i*43,i);
        Bloom(Path.Combine(dir,"ink4.png"),137);
        Bloom(Path.Combine(dir,"ink5.png"),251);
    }
}
"@
[LandscapeInkGen]::Make($OutDir)
Get-ChildItem -LiteralPath $OutDir -Filter 'ink*.png' | Select-Object Name,Length
