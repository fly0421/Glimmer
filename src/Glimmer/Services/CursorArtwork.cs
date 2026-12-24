using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using Glimmer.Models;

namespace Glimmer.Services;

internal static class CursorArtwork
{
    internal const int AssetVersion=6;
    private const int ArtworkUnits=160, PointerOffset=64;
    internal static int CanvasSize(int size) => Math.Min(256, Math.Clamp(size, 24, 64) * 5);
    internal static string PaletteName(CursorPalette palette) => palette switch
    {
        CursorPalette.Midnight => "曜石黑", CursorPalette.Sakura => "樱花粉",
        CursorPalette.Mint => "薄荷绿", CursorPalette.Aurora => "极光紫",
        CursorPalette.Sunset => "落日橙", CursorPalette.DesktopAssistant => "经典黑白",
        CursorPalette.OceanGlint => "海蓝微光", CursorPalette.RoseNebula => "玫瑰星云",
        CursorPalette.PeachSunset => "蜜桃晚霞", CursorPalette.JadeLight => "翡翠流光",
        CursorPalette.MoonSilver => "月银星辉", _ => "冰川白"
    };
    internal static Point Hotspot(int size,CursorRole role)
    {
        PointF point=role switch
        {
            CursorRole.Arrow or CursorRole.Working=>new PointF(3,2),
            CursorRole.Hand=>new PointF(12,3),CursorRole.UpArrow=>new PointF(16,3),
            _=>new PointF(16,16)
        };
        return new Point((int)Math.Round((point.X+PointerOffset)*size/ArtworkUnits),(int)Math.Round((point.Y+PointerOffset)*size/ArtworkUnits));
    }
    internal static Bitmap Draw(CursorPalette palette,int size,CursorRole role=CursorRole.Arrow,int frame=0)
    {
        size=CanvasSize(size);
        using var large=new Bitmap(size*4,size*4,PixelFormat.Format32bppArgb);
        using(var g=Graphics.FromImage(large))
        {
            g.Clear(Color.Transparent);g.ScaleTransform(size*4f/ArtworkUnits,size*4f/ArtworkUnits);
            g.SmoothingMode=SmoothingMode.AntiAlias;g.PixelOffsetMode=PixelOffsetMode.HighQuality;
            g.TranslateTransform(PointerOffset,PointerOffset);
            var colors=palette switch
            {
                CursorPalette.Midnight=>("#617089","#202838","#F1F5F9","#A8CCFF"),
                CursorPalette.Sakura=>("#FFE6F0","#EC7DAF","#813858","#EC7DAF"),
                CursorPalette.Mint=>("#D7FFF1","#42CCAA","#1C6458","#42CCAA"),
                CursorPalette.Aurora=>("#DFCBFF","#6BA8FF","#D9CCFF","#6BA8FF"),
                CursorPalette.Sunset=>("#FFBB78","#F07842","#7E3A1B","#E97736"),
                CursorPalette.DesktopAssistant=>("#17191D","#050608","#FFFFFF","#53AEFF"),
                CursorPalette.OceanGlint=>("#A3FFF2","#2483F4","#C0F9FF","#4ECFFF"),
                CursorPalette.RoseNebula=>("#FFC4E9","#974DF1","#F9DAFF","#E99FFF"),
                CursorPalette.PeachSunset=>("#FFE2A1","#F66F92","#FFF0D9","#FFADC3"),
                CursorPalette.JadeLight=>("#ECFCA8","#21AB81","#E7FFCF","#9EEFB3"),
                CursorPalette.MoonSilver=>("#F6FAFF","#7E97C7","#D9E9FF","#C0D5FF"),
                _=>("#FFFFFF","#DCEBFA","#26344A","#FFFFFF")
            };
            using var fill=new LinearGradientBrush(new Rectangle(2,2,28,29),ColorTranslator.FromHtml(colors.Item1),ColorTranslator.FromHtml(colors.Item2),65);
            using var outline=new Pen(ColorTranslator.FromHtml(colors.Item3),1.6f){LineJoin=LineJoin.Round,StartCap=LineCap.Round,EndCap=LineCap.Round};
            using var stroke=new Pen(fill,2.4f){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round};
            using var outerStroke=new Pen(ColorTranslator.FromHtml(colors.Item3),4.8f){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round};
            void Line(params PointF[] points){g.DrawLines(outerStroke,points);g.DrawLines(stroke,points);}
            void Polygon(params PointF[] points){using var path=new GraphicsPath();path.AddPolygon(points);g.FillPath(fill,path);g.DrawPath(outline,path);}
            void Arrow()
            {
                using var rounded=new GraphicsPath();
                rounded.AddBezier(4,3,2,2,1,3,2,6);
                rounded.AddLine(2,6,9,25);
                rounded.AddBezier(9,25,10,28,13,28,14,25);
                rounded.AddLine(14,25,17,17);
                rounded.AddLine(17,17,25,14);
                rounded.AddBezier(25,14,28,13,27,10,24,9);
                rounded.AddLine(24,9,4,3);rounded.CloseFigure();
                g.FillPath(fill,rounded);g.DrawPath(outline,rounded);
            }
            void Spinner(RectangleF bounds)
            {
                using var backdrop=new Pen(ColorTranslator.FromHtml(colors.Item3),4.6f);
                using var track=new Pen(ColorTranslator.FromHtml(colors.Item2),2.6f);
                g.DrawEllipse(backdrop,bounds);g.DrawEllipse(track,bounds);
                using var active=new Pen(palette==CursorPalette.DesktopAssistant?Color.FromArgb(83,174,255):ColorTranslator.FromHtml(colors.Item4),2.6f){StartCap=LineCap.Round,EndCap=LineCap.Round};
                g.DrawArc(active,bounds,frame*30-90,110);
            }
            switch(role)
            {
                case CursorRole.Arrow:Arrow();break;
                case CursorRole.Working:Arrow();Spinner(new RectangleF(18,2,11,11));break;
                case CursorRole.Wait:Spinner(new RectangleF(7,7,18,18));break;
                case CursorRole.Text:
                    Line(new PointF(16,5),new PointF(16,27));
                    Line(new PointF(11,5),new PointF(16,6),new PointF(21,5));
                    Line(new PointF(11,27),new PointF(16,26),new PointF(21,27));break;
                case CursorRole.Cross:
                    Line(new PointF(16,3),new PointF(16,29));Line(new PointF(3,16),new PointF(29,16));break;
                case CursorRole.UpArrow:
                    Polygon(new PointF(16,3),new PointF(28,16),new PointF(21,16),new PointF(21,29),new PointF(11,29),new PointF(11,16),new PointF(4,16));break;
                case CursorRole.Hand:
                    using(var path=new GraphicsPath())
                    {
                        path.StartFigure();path.AddLine(8,19,8,6);path.AddBezier(8,6,8,1,14,1,14,6);path.AddLine(14,6,14,14);
                        path.AddBezier(14,14,16,11,19,12,19,15);path.AddBezier(19,15,21,12,24,14,24,17);
                        path.AddBezier(24,17,29,14,29,19,28,23);path.AddBezier(28,23,27,27,25,29,23,30);
                        path.AddLine(23,30,12,30);path.AddBezier(12,30,9,27,6,23,4,21);path.AddBezier(4,21,0,15,5,14,8,19);
                        path.CloseFigure();g.FillPath(fill,path);g.DrawPath(outline,path);
                    }break;
                case CursorRole.Unavailable:
                    using(var pen=new Pen(fill,3.5f))using(var outside=new Pen(ColorTranslator.FromHtml(colors.Item3),6))
                    {g.DrawEllipse(outside,5,5,22,22);g.DrawEllipse(pen,5,5,22,22);Line(new PointF(8,24),new PointF(24,8));}break;
                default:
                    float angle=role switch{CursorRole.SizeVertical=>90,CursorRole.SizeNorthWest=>45,CursorRole.SizeNorthEast=>-45,_=>0};
                    var state=g.Save();g.TranslateTransform(16,16);g.RotateTransform(angle);g.TranslateTransform(-16,-16);
                    Polygon(new PointF(2,16),new PointF(10,9),new PointF(10,13),new PointF(22,13),new PointF(22,9),new PointF(30,16),new PointF(22,23),new PointF(22,19),new PointF(10,19),new PointF(10,23));
                    g.Restore(state);
                    if(role==CursorRole.Move)
                    {
                        var vertical=g.Save();g.TranslateTransform(16,16);g.RotateTransform(90);g.TranslateTransform(-16,-16);
                        Polygon(new PointF(2,16),new PointF(10,9),new PointF(10,13),new PointF(22,13),new PointF(22,9),new PointF(30,16),new PointF(22,23),new PointF(22,19),new PointF(10,19),new PointF(10,23));g.Restore(vertical);
                    }break;
            }
        }
        var result=new Bitmap(size,size,PixelFormat.Format32bppArgb);
        using(var g=Graphics.FromImage(result)){g.CompositingMode=CompositingMode.SourceCopy;g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.DrawImage(large,new Rectangle(0,0,size,size));}
        return result;
    }
    internal static byte[] CursorBytes(CursorPalette palette,int size,CursorRole role=CursorRole.Arrow,int frame=0)
    {
        using var bitmap=Draw(palette,size,role,frame);size=bitmap.Width;
        var hotspot=Hotspot(size,role);
        int maskStride=((size+31)/32)*4,imageBytes=40+size*size*4+maskStride*size;
        using var stream=new MemoryStream();using var writer=new BinaryWriter(stream);
        writer.Write((ushort)0);writer.Write((ushort)2);writer.Write((ushort)1);
        writer.Write((byte)size);writer.Write((byte)size);writer.Write((byte)0);writer.Write((byte)0);
        writer.Write((ushort)hotspot.X);writer.Write((ushort)hotspot.Y);writer.Write(imageBytes);writer.Write(22);
        writer.Write(40);writer.Write(size);writer.Write(size*2);writer.Write((ushort)1);writer.Write((ushort)32);
        writer.Write(0);writer.Write(size*size*4);writer.Write(0);writer.Write(0);writer.Write(0);writer.Write(0);
        for(int y=size-1;y>=0;y--)for(int x=0;x<size;x++){var c=bitmap.GetPixel(x,y);writer.Write(c.B);writer.Write(c.G);writer.Write(c.R);writer.Write(c.A);}
        for(int y=size-1;y>=0;y--){var row=new byte[maskStride];for(int x=0;x<size;x++)if(bitmap.GetPixel(x,y).A==0)row[x/8]|=(byte)(0x80>>(x%8));writer.Write(row);}
        return stream.ToArray();
    }
    internal static byte[] AnimatedBytes(CursorPalette palette,int size,CursorRole role)
    {
        using var body=new MemoryStream();using(var writer=new BinaryWriter(body,System.Text.Encoding.ASCII,true))
        {
            writer.Write(System.Text.Encoding.ASCII.GetBytes("ACON"));
            writer.Write(System.Text.Encoding.ASCII.GetBytes("anih"));writer.Write(36);
            foreach(int value in new[]{36,12,12,0,0,32,1,5,1})writer.Write(value);
            using var frames=new MemoryStream();using(var frameWriter=new BinaryWriter(frames,System.Text.Encoding.ASCII,true))
            {
                frameWriter.Write(System.Text.Encoding.ASCII.GetBytes("fram"));
                for(int i=0;i<12;i++){var data=CursorBytes(palette,size,role,i);frameWriter.Write(System.Text.Encoding.ASCII.GetBytes("icon"));frameWriter.Write(data.Length);frameWriter.Write(data);if(data.Length%2!=0)frameWriter.Write((byte)0);}
            }
            writer.Write(System.Text.Encoding.ASCII.GetBytes("LIST"));writer.Write((int)frames.Length);writer.Write(frames.ToArray());
        }
        using var result=new MemoryStream();using(var writer=new BinaryWriter(result)){writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));writer.Write((int)body.Length);writer.Write(body.ToArray());}
        return result.ToArray();
    }
}



