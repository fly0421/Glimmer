param([string]$DataDir = "$PSScriptRoot\assets")
Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @"
using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
public static class BubbleSprites {
 static double G(double x,double s){return Math.Exp(-x*x/(2*s*s));}
 static double Arc(double a,double center,double spread){return G(Math.Atan2(Math.Sin(a-center),Math.Cos(a-center)),spread);}
 public static void Make(string dir){
  Directory.CreateDirectory(dir);
  for(int variant=0;variant<3;variant++)for(int light=0;light<2;light++){
   using(var bmp=new Bitmap(384,384,PixelFormat.Format32bppArgb)){
    for(int y=0;y<384;y++)for(int x=0;x<384;x++){
     double dx=(x-191.5)/166,dy=(y-191.5)/166,r=Math.Sqrt(dx*dx+dy*dy),a=Math.Atan2(dy,dx);
     if(r>1.055)continue;
     double rim=G(r-.986,.0075),film=G(r-.967,.024),inner=G(r-.90,.036);
     double top=Arc(a,-2.20,.43),bottom=Arc(a,.88,.53);
     double shine=G(r-.925,.012)*top,echo=G(r-.94,.009)*bottom;
     double hue=a*2.7+variant*1.65+r*19;
     double cr=155+90*Math.Sin(hue),cg=168+80*Math.Sin(hue+2.1),cb=182+70*Math.Sin(hue+4.2);
     double baseA=112*rim+40*film+12*inner;
     double specA=205*shine+85*echo;
     double wash=r<.97?4+7*Math.Pow(r,3):0;
     double alpha=Math.Min(245,baseA+specA+wash);
     if(alpha<1)continue;
     double spec=specA/(baseA+specA+wash+.001);
     double rr=cr*(1-spec)+252*spec,gg=cg*(1-spec)+255*spec,bb=cb*(1-spec)+255*spec;
     if(light==1){rr=rr*(1-spec)*.60+245*spec;gg=gg*(1-spec)*.64+252*spec;bb=bb*(1-spec)*.72+255*spec;alpha=Math.Min(250,alpha*1.20);}
     bmp.SetPixel(x,y,Color.FromArgb((int)alpha,(int)Math.Min(255,rr),(int)Math.Min(255,gg),(int)Math.Min(255,bb)));
    }
    using(var g=Graphics.FromImage(bmp)){
     g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
     using(var b=new SolidBrush(Color.FromArgb(225,250,255,255))){g.FillEllipse(b,87+variant*2,72,14,8);g.FillEllipse(b,77+variant*2,86,5,4);}
    }
    bmp.Save(Path.Combine(dir,"bubble"+(light==1?"-light":"")+(variant+1)+".png"),ImageFormat.Png);
   }
  }
 }
}
"@
[BubbleSprites]::Make($DataDir)
