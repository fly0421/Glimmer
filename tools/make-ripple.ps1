param([string]$DataDir = "$PSScriptRoot\assets")
Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @"
using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
public static class WaterSprites {
 static double G(double x,double s){return Math.Exp(-x*x/(2*s*s));}
 public static void Make(string dir){
  Directory.CreateDirectory(dir);
  for(int v=0;v<3;v++)for(int light=0;light<2;light++)using(var b=new Bitmap(512,320,PixelFormat.Format32bppArgb)){
   for(int y=0;y<320;y++)for(int x=0;x<512;x++){
    double dx=(x-255.5)/231,dy=(y-159.5)/142,r=Math.Sqrt(dx*dx+dy*dy),a=Math.Atan2(dy,dx);
    if(r>1.02)continue;
    double crest=0,trough=0,halo=0;
    for(int ring=0;ring<3;ring++){
     double radius=.89-ring*(.185+v*.008)+.0017*Math.Sin(a*7+v);
     double strength=1-ring*.26;
     double reflection=.58+.42*Math.Pow(Math.Cos(a+.9),2);
     crest+=G(r-radius,.006+ring*.001)*strength*reflection;
     trough+=G(r-radius-.013,.008)*strength*.65;
     halo+=G(r-radius,.023)*strength;
    }
    double alpha=Math.Min(240,crest*200+trough*65+halo*17);if(alpha<1)continue;
    double spec=crest/(crest+trough+halo*.15+.001);
    double rr,gg,bb;
    if(light==0){rr=65+155*spec+v*4;gg=129+112*spec-v*5;bb=174+80*spec;}
    else{rr=22+64*spec+v*6;gg=73+63*spec-v*4;bb=106+60*spec;alpha=Math.Min(245,alpha*1.12);}
    b.SetPixel(x,y,Color.FromArgb((int)alpha,(int)Math.Min(255,rr),(int)Math.Min(255,gg),(int)Math.Min(255,bb)));
   }
   b.Save(Path.Combine(dir,"water"+(light==1?"-light":"")+(v+1)+".png"),ImageFormat.Png);
  }
 }
}
"@
[WaterSprites]::Make($DataDir)
