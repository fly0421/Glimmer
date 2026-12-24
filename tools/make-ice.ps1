param(
    [string]$DataDir = "$PSScriptRoot\..\src\Glimmer\data"
)

Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @"
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

public static class IceSprites
{
    private static float Smooth(float edge0, float edge1, float x)
    {
        float t = (x - edge0) / (edge1 - edge0);
        if (t < 0f) t = 0f; else if (t > 1f) t = 1f;
        return t * t * (3f - 2f * t);
    }

    private static float Clamp(float v, float lo, float hi) { return v < lo ? lo : (v > hi ? hi : v); }
    private static float Mix(float a, float b, float t) { return a + (b - a) * t; }
    private static float Sq(float v) { return v * v; }

    private static void WritePng(string path, int W, int H, byte[] bgra, int stride)
    {
        using (var bmp = new Bitmap(W, H, PixelFormat.Format32bppArgb))
        {
            BitmapData data = bmp.LockBits(new Rectangle(0, 0, W, H), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            for (int y = 0; y < H; y++)
            {
                Marshal.Copy(bgra, y * stride, IntPtr.Add(data.Scan0, y * data.Stride), stride);
            }
            bmp.UnlockBits(data);
            bmp.Save(path, ImageFormat.Png);
        }
    }

    private static float SegDist(float px, float py, float ax, float ay, float bx, float by)
    {
        float abx = bx - ax, aby = by - ay;
        float l2 = abx * abx + aby * aby;
        float t = l2 > 0.00001f ? ((px - ax) * abx + (py - ay) * aby) / l2 : 0f;
        if (t < 0f) t = 0f; else if (t > 1f) t = 1f;
        float dx = px - (ax + abx * t);
        float dy = py - (ay + aby * t);
        return (float)Math.Sqrt(dx * dx + dy * dy);
    }

    // Crisp anti-aliased line: solid core with ~1.2px AA edge.
    private static float SegCore(float px, float py, float ax, float ay, float bx, float by, float halfW)
    {
        float d = SegDist(px, py, ax, ay, bx, by);
        return Smooth(halfW + 1.3f, halfW - 0.5f, d);
    }

    private static float SegGlow(float px, float py, float ax, float ay, float bx, float by, float radius)
    {
        float d = SegDist(px, py, ax, ay, bx, by);
        return (float)Math.Exp(-Sq(d / radius));
    }

    private static void MakeIce(string path, int variant)
    {
        const int S = 128;
        int stride = S * 4;
        byte[] px = new byte[stride * S];
        float cx = S * 0.5f, cy = S * 0.5f;
        float armLen = 45f;
        float rot = variant == 0 ? 0f : variant == 1 ? 0.5236f : 0.26f;
        int branchSets = variant == 2 ? 3 : 2;
        float halfW = 3.0f;
        float edgeOuter = S * 0.5f - 1.5f;
        float edgeInner = S * 0.5f - 6.5f;

        for (int y = 0; y < S; y++)
        {
            float py = (y + 0.5f) - cy;
            int row = y * stride;
            for (int x = 0; x < S; x++)
            {
                float pxx = (x + 0.5f) - cx;
                float r = (float)Math.Sqrt(pxx * pxx + py * py);
                if (r > S * 0.5f) continue;

                float core = SegCore(pxx, py, 0f, 0f, 0f, 0f, halfW);
                float glow = SegGlow(pxx, py, 0f, 0f, 0f, 0f, 7f) * 0.32f;

                for (int arm = 0; arm < 6; arm++)
                {
                    float angle = rot + arm * (float)(Math.PI / 3.0);
                    float ca = (float)Math.Cos(angle), sa = (float)Math.Sin(angle);
                    float ex = ca * armLen, ey = sa * armLen;

                    float c = SegCore(pxx, py, 0f, 0f, ex, ey, halfW);
                    if (c > core) core = c;
                    float g = SegGlow(pxx, py, 0f, 0f, ex, ey, halfW * 2.6f) * 0.30f;
                    if (g > glow) glow = g;

                    // Small bright tip
                    float tipD = SegDist(pxx, py, ex, ey, ex, ey);
                    if (tipD < halfW * 1.5f)
                    {
                        float tip = Math.Max(0f, 1f - tipD / (halfW * 1.5f));
                        if (tip > core) core = tip;
                    }

                    for (int b = 0; b < branchSets; b++)
                    {
                        float frac = variant == 2 ? 0.36f + b * 0.15f : 0.42f + b * 0.21f;
                        float bl = armLen * (0.32f - b * 0.05f) * (variant == 1 ? 1.15f : 1f);
                        float bx = ca * armLen * frac;
                        float by = sa * armLen * frac;
                        float bw = halfW * 0.78f;

                        for (int side = -1; side <= 1; side += 2)
                        {
                            float ba = angle + side * 0.62f;
                            float tipx = bx + (float)Math.Cos(ba) * bl;
                            float tipy = by + (float)Math.Sin(ba) * bl;
                            float bc = SegCore(pxx, py, bx, by, tipx, tipy, bw);
                            if (bc > core) core = bc;
                            float bg = SegGlow(pxx, py, bx, by, tipx, tipy, bw * 2.4f) * 0.24f;
                            if (bg > glow) glow = bg;
                        }
                    }
                }

                float edge = Smooth(edgeOuter, edgeInner, r);
                float alpha = Clamp(core + glow * (1f - core), 0f, 1f) * edge;
                if (alpha <= 0.004f) continue;

                float rr = Mix(210f, 255f, core);
                float gg = Mix(232f, 255f, core);
                float bb = 255f;
                int p = row + x * 4;
                px[p] = (byte)bb; px[p + 1] = (byte)gg; px[p + 2] = (byte)rr; px[p + 3] = (byte)(alpha * 255f + 0.5f);
            }
        }
        WritePng(path, S, S, px, stride);
    }

    public static void MakeIceAll(string dir)
    {
        Directory.CreateDirectory(dir);
        MakeIce(Path.Combine(dir, "ice1.png"), 0);
        MakeIce(Path.Combine(dir, "ice2.png"), 1);
        MakeIce(Path.Combine(dir, "ice3.png"), 2);
    }
}
"@

[IceSprites]::MakeIceAll((Join-Path $DataDir "ice"))
Write-Host "ice sprites generated"
