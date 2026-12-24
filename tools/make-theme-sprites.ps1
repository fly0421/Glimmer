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

public static class ThemeSprites
{
    private static float Hash(int x, int y, int seed)
    {
        uint h = (uint)(x * 374761393 + y * 668265263 + seed * 144665 + 1274126177);
        h = (h ^ (h >> 13)) * 1274126177u;
        h ^= h >> 16;
        return (h & 0xFFFFFF) / (float)0xFFFFFF;
    }

    private static float ValueNoise(float x, float y, int seed)
    {
        int xi = (int)Math.Floor(x), yi = (int)Math.Floor(y);
        float fx = x - xi, fy = y - yi;
        fx = fx * fx * (3f - 2f * fx);
        fy = fy * fy * (3f - 2f * fy);
        float a = Hash(xi, yi, seed), b = Hash(xi + 1, yi, seed);
        float c = Hash(xi, yi + 1, seed), d = Hash(xi + 1, yi + 1, seed);
        return (a + (b - a) * fx) + ((c + (d - c) * fx) - (a + (b - a) * fx)) * fy;
    }

    private static float Fbm(float x, float y, int seed, int octaves)
    {
        float sum = 0f, amp = 0.5f, freq = 1f;
        for (int i = 0; i < octaves; i++)
        {
            sum += ValueNoise(x * freq, y * freq, seed + i * 131) * amp;
            freq *= 2f; amp *= 0.5f;
        }
        return sum;
    }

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

    // ---------------- neon tubes ----------------
    private static void MakeNeon(string path, float cr, float cg, float cb, int seed)
    {
        const int W = 512, H = 128;
        int stride = W * 4;
        byte[] px = new byte[stride * H];
        for (int y = 0; y < H; y++)
        {
            float ny = (y + 0.5f) / H * 2f - 1f;
            float ax = Math.Abs(ny);
            float core = (float)Math.Exp(-Sq(ax / 0.075f));
            float mid = (float)Math.Exp(-Sq(ax / 0.30f));
            float wide = (float)Math.Exp(-Sq(ax / 0.72f));
            int row = y * stride;
            for (int x = 0; x < W; x++)
            {
                float nx = (x + 0.5f) / W;
                float endFade = Smooth(0f, 0.17f, nx) * Smooth(0f, 0.17f, 1f - nx);
                float seg = 0.82f + 0.18f * Smooth(0.25f, 0.75f, Fbm(nx * 6.5f + seed, 1.7f, seed, 2));
                float alpha = Clamp((core + mid * 0.5f + wide * 0.22f) * endFade * seg, 0f, 1f) * 0.95f;
                if (alpha <= 0.003f) continue;
                float whiteMix = Clamp(core * 0.85f + 0.10f, 0f, 1f);
                float r = Mix(cr, 255f, whiteMix);
                float g = Mix(cg, 255f, whiteMix);
                float b = Mix(cb, 255f, whiteMix);
                int p = row + x * 4;
                px[p] = (byte)b; px[p + 1] = (byte)g; px[p + 2] = (byte)r; px[p + 3] = (byte)(alpha * 255f + 0.5f);
            }
        }
        WritePng(path, W, H, px, stride);
    }

    public static void MakeNeonAll(string dir)
    {
        Directory.CreateDirectory(dir);
        float[][] cols = new float[][]
        {
            new float[] { 0f, 229f, 255f },
            new float[] { 255f, 43f, 214f },
            new float[] { 255f, 230f, 0f },
            new float[] { 123f, 97f, 255f },
            new float[] { 124f, 255f, 107f },
        };
        for (int i = 0; i < cols.Length; i++)
        {
            MakeNeon(Path.Combine(dir, "neon" + (i + 1) + ".png"), cols[i][0], cols[i][1], cols[i][2], 31 + i * 47);
        }
    }

    // ---------------- galaxy band ----------------
    private static void MakeGalaxyBand(string path, int W, int H, int seed, float brightness, float laneStrength)
    {
        int stride = W * 4;
        byte[] px = new byte[stride * H];
        for (int y = 0; y < H; y++)
        {
            float ny = (y + 0.5f) / H;
            float py = ny * 2f - 1f;
            float wy = Smooth(0f, 0.17f, ny) * Smooth(0f, 0.17f, 1f - ny);
            int row = y * stride;
            for (int x = 0; x < W; x++)
            {
                float nx = (x + 0.5f) / W;
                float pxn = nx * 2f - 1f;
                float wxw = Smooth(0f, 0.09f, nx) * Smooth(0f, 0.09f, 1f - nx);
                float window = wxw * wy;
                if (window <= 0.002f) continue;

                float yc = 0.10f * (float)Math.Sin(pxn * 1.9f + seed * 0.7f) + 0.045f * (float)Math.Sin(pxn * 4.6f + seed * 1.3f);
                float width = 0.46f + 0.12f * (float)Math.Sin(pxn * 1.3f + seed);
                float dy = (py - yc) / width;
                float bandEnv = (float)Math.Exp(-dy * dy * 1.35f);
                float halo = (float)Math.Exp(-dy * dy * 0.35f) * 0.30f;
                float envelope = Clamp(bandEnv + halo, 0f, 1.4f);
                if (envelope <= 0.004f) continue;

                float q1 = Fbm(pxn * 1.4f + 3.1f, py * 1.4f + 7.4f, seed + 3, 3) - 0.5f;
                float q2 = Fbm(pxn * 1.4f + 9.3f, py * 1.4f + 1.8f, seed + 19, 3) - 0.5f;
                float wxp = pxn + q1 * 0.55f;
                float wyp = py + q2 * 0.55f;

                float n1 = Fbm(wxp * 2.2f + 5f, wyp * 2.2f + 2f, seed, 5);
                float n2 = Fbm(wxp * 4.5f + 1f, wyp * 4.5f + 8f, seed + 41, 4);
                float ridgeN = Fbm(wxp * 2.6f + 7f, wyp * 2.6f + 2f, seed + 77, 4);
                float ridge = 1f - Math.Abs(2f * ridgeN - 1f);
                ridge *= ridge;
                float dens = n1 * 0.58f + n2 * 0.18f + ridge * 0.24f;
                float cloud = Smooth(0.34f, 0.68f, dens);

                float shape = envelope * (0.35f + 0.75f * cloud) + envelope * envelope * 0.15f;

                // dark dust lanes running along the band
                float laneN = Fbm(pxn * 1.5f + 13f, py * 5.2f + 6f, seed + 113, 4);
                float lane = Smooth(0.43f, 0.34f, laneN) * Smooth(0.12f, 0.45f, bandEnv);
                shape *= 1f - lane * laneStrength;

                float alpha = Clamp(shape * brightness, 0f, 1f) * window * 0.88f;
                if (alpha <= 0.003f) continue;

                float coreT = Clamp(cloud * envelope, 0f, 1f);
                float tintN = Fbm(wxp * 1.5f + 21f, wyp * 1.5f + 4f, seed + 151, 3);
                float r = Mix(176f, 255f, coreT);
                float g = Mix(196f, 248f, coreT);
                float b = Mix(236f, 228f, coreT);
                if (tintN > 0.55f)
                {
                    float k = (tintN - 0.55f) / 0.45f * 0.45f;
                    r = Mix(r, 225f, k); g = Mix(g, 190f, k); b = Mix(b, 255f, k);
                }
                else if (tintN < 0.42f)
                {
                    float k = (0.42f - tintN) / 0.42f * 0.35f;
                    r = Mix(r, 255f, k); g = Mix(g, 226f, k); b = Mix(b, 196f, k);
                }

                // baked faint stars
                float star = Hash(x, y, seed + 9);
                if (star > 0.9962f && envelope > 0.22f)
                {
                    r = 255f; g = 255f; b = 255f;
                    alpha = Math.Min(1f, alpha + 0.5f);
                }

                int p = row + x * 4;
                px[p] = (byte)Clamp(b, 0f, 255f);
                px[p + 1] = (byte)Clamp(g, 0f, 255f);
                px[p + 2] = (byte)Clamp(r, 0f, 255f);
                px[p + 3] = (byte)(Clamp(alpha, 0f, 1f) * 255f + 0.5f);
            }
        }
        WritePng(path, W, H, px, stride);
    }

    private static void MakeGalaxyMeteor(string path)
    {
        const int W = 320, H = 80;
        int stride = W * 4;
        byte[] px = new byte[stride * H];
        const float headX = 0.86f;
        for (int y = 0; y < H; y++)
        {
            float ny = (y + 0.5f) / H * 2f - 1f;
            float wy = Smooth(0f, 0.10f, 1f - Math.Abs(ny));
            int row = y * stride;
            for (int x = 0; x < W; x++)
            {
                float nx = (x + 0.5f) / W;
                float wx = Smooth(0f, 0.02f, nx) * Smooth(0f, 0.02f, 1f - nx);
                float dxHead = nx - headX;
                float t = -dxHead / 0.82f; // 0 at head, grows toward tail (left)
                if (t < -0.08f || t > 1f) continue;
                float tail = t < 0f ? 0f : t;
                float wdt = 0.05f + 0.27f * (float)Math.Pow(Math.Max(0f, 1f - tail), 1.35f);
                float along = (float)Math.Pow(Math.Max(0f, 1f - tail), 1.55f);
                float core = (float)Math.Exp(-Sq(ny / wdt));
                float glow = (float)Math.Exp(-Sq(ny / (wdt * 2.4f)));
                float head = (float)Math.Exp(-(Sq(dxHead * 4.2f) + Sq(ny)) / 0.016f);
                float alpha = Clamp(core * along * 0.82f + glow * along * 0.26f + head, 0f, 0.96f) * wx * wy;
                if (alpha <= 0.003f) continue;
                float white = Clamp(head * 1.5f + along * 0.25f + 0.25f, 0f, 1f);
                float r = Mix(205f, 255f, white);
                float g = Mix(224f, 252f, white);
                float b = Mix(255f, 240f, white);
                int p = row + x * 4;
                px[p] = (byte)b; px[p + 1] = (byte)g; px[p + 2] = (byte)r; px[p + 3] = (byte)(alpha * 255f + 0.5f);
            }
        }
        WritePng(path, W, H, px, stride);
    }

    public static void MakeGalaxyAll(string dir)
    {
        Directory.CreateDirectory(dir);
        MakeGalaxyBand(Path.Combine(dir, "galaxy1.png"), 1536, 512, 61, 1.15f, 0.62f);
        MakeGalaxyBand(Path.Combine(dir, "galaxy2.png"), 1024, 512, 173, 0.62f, 0.32f);
        MakeGalaxyMeteor(Path.Combine(dir, "meteor.png"));
    }

    // ---------------- bubbles ----------------
    private static void MakeBubble(string path, int seed)
    {
        const int S = 320;
        int stride = S * 4;
        byte[] px = new byte[stride * S];
        float phase = seed * 0.73f;
        for (int y = 0; y < S; y++)
        {
            float ny = (y + 0.5f) / S * 2f - 1f;
            int row = y * stride;
            for (int x = 0; x < S; x++)
            {
                float nx = (x + 0.5f) / S * 2f - 1f;
                float rr = nx * nx + ny * ny;
                float r = (float)Math.Sqrt(rr);
                if (r >= 1f) continue;

                float ang = (float)Math.Atan2(ny, nx);
                float h1 = 0.5f + 0.5f * (float)Math.Cos(ang * 2f + phase);
                float h2 = 0.5f + 0.5f * (float)Math.Cos(ang * 2f + phase + 2.094f);
                float h3 = 0.5f + 0.5f * (float)Math.Cos(ang * 2f + phase + 4.188f);

                float rim = (float)Math.Exp(-Sq((r - 0.925f) / 0.028f));
                float inner = (float)Math.Exp(-Sq((r - 0.84f) / 0.02f)) * 0.22f;
                float fresnel = (float)Math.Pow(r, 6f) * 0.10f * (0.5f + 0.5f * h2);

                float d1 = (float)Math.Sqrt(Sq(nx + 0.42f) + Sq(ny + 0.48f));
                float hi1 = (float)Math.Exp(-Sq(d1 / 0.17f));
                float d2 = (float)Math.Sqrt(Sq(nx + 0.25f) + Sq(ny + 0.62f));
                float hi2 = (float)Math.Exp(-Sq(d2 / 0.07f)) * 0.7f;
                float cres = Math.Max(0f, (float)Math.Cos(ang + 2.2f));
                cres = (float)Math.Pow(cres, 8f) * (float)Math.Exp(-Sq((r - 0.80f) / 0.09f)) * 0.55f;

                float edge = Smooth(1.0f, 0.975f, r);
                float alpha = Clamp(rim * 0.85f + inner + fresnel + hi1 * 0.85f + hi2 * 0.8f + cres, 0f, 0.95f) * edge;
                if (alpha <= 0.003f) continue;

                float white = Clamp(hi1 * 0.9f + hi2 * 0.9f + cres * 0.6f + rim * 0.25f, 0f, 1f);
                float rC = Mix(150f + 85f * h1, 255f, white);
                float gC = Mix(150f + 85f * h2, 255f, white);
                float bC = Mix(150f + 85f * h3, 255f, white);

                int p = row + x * 4;
                px[p] = (byte)Clamp(bC, 0f, 255f);
                px[p + 1] = (byte)Clamp(gC, 0f, 255f);
                px[p + 2] = (byte)Clamp(rC, 0f, 255f);
                px[p + 3] = (byte)(alpha * 255f + 0.5f);
            }
        }
        WritePng(path, S, S, px, stride);
    }

    public static void MakeBubbleAll(string dir)
    {
        Directory.CreateDirectory(dir);
        MakeBubble(Path.Combine(dir, "bubble1.png"), 11);
        MakeBubble(Path.Combine(dir, "bubble2.png"), 37);
        MakeBubble(Path.Combine(dir, "bubble3.png"), 71);
    }

    // ---------------- dandelion seeds ----------------
    private static void MakeDandelion(string path, int seed)
    {
        const int W = 192, H = 256;
        int stride = W * 4;
        byte[] px = new byte[stride * H];
        float hubX = W * 0.5f;
        float hubY = H * 0.43f;
        const int RayCount = 21;
        float[] dirX = new float[RayCount];
        float[] dirY = new float[RayCount];
        float[] len = new float[RayCount];
        float[] strength = new float[RayCount];
        var rng = new Random(seed);
        for (int k = 0; k < RayCount; k++)
        {
            float f = RayCount <= 1 ? 0.5f : k / (float)(RayCount - 1);
            float ang = -1.5708f + (f - 0.5f) * 2.15f + ((float)rng.NextDouble() - 0.5f) * 0.12f;
            dirX[k] = (float)Math.Cos(ang);
            dirY[k] = (float)Math.Sin(ang);
            len[k] = H * (0.26f + (float)rng.NextDouble() * 0.13f);
            strength[k] = 0.72f + (float)rng.NextDouble() * 0.28f;
        }
        float stemLen = H * 0.36f;

        for (int y = 0; y < H; y++)
        {
            int row = y * stride;
            for (int x = 0; x < W; x++)
            {
                float dx = x + 0.5f - hubX;
                float dy = y + 0.5f - hubY;

                float hair = 0f;
                for (int k = 0; k < RayCount; k++)
                {
                    float t = dx * dirX[k] + dy * dirY[k];
                    if (t < 2f || t > len[k]) continue;
                    float perp = Math.Abs(dx * dirY[k] - dy * dirX[k]);
                    float line = (float)Math.Exp(-Sq(perp / 1.15f));
                    float tipFade = Smooth(len[k], len[k] * 0.86f, t);
                    float curl = 1f - 0.25f * Sq(t / len[k]);
                    float v = line * tipFade * curl * strength[k];
                    if (v > hair) hair = v;
                }

                // fluff at ray tips and hub
                float fluff = 0f;
                for (int k = 0; k < RayCount; k++)
                {
                    float tx = dirX[k] * len[k];
                    float ty = dirY[k] * len[k];
                    float d2 = Sq(dx - tx) + Sq(dy - ty);
                    float f = (float)Math.Exp(-d2 / 22f) * 0.55f;
                    if (f > fluff) fluff = f;
                }
                float hubFluff = (float)Math.Exp(-(dx * dx + dy * dy) / 26f) * 0.5f;

                // stem
                float stem = 0f;
                if (dy > -2f && dy < stemLen + 4f)
                {
                    float sx = dx - (dy / stemLen) * (dy / stemLen) * 3.2f * (seed % 2 == 0 ? 1f : -1f);
                    stem = (float)Math.Exp(-Sq(sx / 0.95f)) * Smooth(stemLen + 4f, stemLen * 0.75f, dy) * 0.62f;
                }

                // seed at the bottom of the stem
                float seedX = -3.2f * (seed % 2 == 0 ? 1f : -1f);
                float seedD = Sq((dx - seedX) / 2.4f) + Sq((dy - stemLen - 4f) / 6f);
                float seedDot = (float)Math.Exp(-seedD) * 0.8f;

                float alpha = Clamp(hair * 0.92f + fluff + hubFluff + stem * 0.55f + seedDot * 0.7f, 0f, 0.92f);
                if (alpha <= 0.004f) continue;

                float r = 246f, g = 250f, b = 255f;
                if (seedDot > 0.15f)
                {
                    float k = Clamp(seedDot, 0f, 1f) * 0.85f;
                    r = Mix(r, 196f, k); g = Mix(g, 184f, k); b = Mix(b, 162f, k);
                }
                else if (stem > 0.2f)
                {
                    float k = 0.35f;
                    r = Mix(r, 205f, k); g = Mix(g, 226f, k); b = Mix(b, 205f, k);
                }

                int p = row + x * 4;
                px[p] = (byte)b; px[p + 1] = (byte)g; px[p + 2] = (byte)r; px[p + 3] = (byte)(alpha * 255f + 0.5f);
            }
        }
        WritePng(path, W, H, px, stride);
    }

    public static void MakeDandelionAll(string dir)
    {
        Directory.CreateDirectory(dir);
        MakeDandelion(Path.Combine(dir, "dandelion1.png"), 13);
        MakeDandelion(Path.Combine(dir, "dandelion2.png"), 29);
        MakeDandelion(Path.Combine(dir, "dandelion3.png"), 47);
    }

    // ---------------- firework sparks ----------------
    private static void MakeSpark(string path, float cr, float cg, float cb)
    {
        const int S = 128;
        int stride = S * 4;
        byte[] px = new byte[stride * S];
        for (int y = 0; y < S; y++)
        {
            float dy = (y + 0.5f) / S * 2f - 1f;
            int row = y * stride;
            for (int x = 0; x < S; x++)
            {
                float dx = (x + 0.5f) / S * 2f - 1f;
                float r = (float)Math.Sqrt(dx * dx + dy * dy);
                if (r >= 1f) continue;

                float vert = (float)(Math.Exp(-Sq(dy / 0.055f)) * Math.Exp(-Sq(dx / 0.55f)));
                float horz = (float)(Math.Exp(-Sq(dx / 0.055f)) * Math.Exp(-Sq(dy / 0.55f)));
                float flare = vert + horz;
                float core = (float)Math.Exp(-Sq(r / 0.16f));
                float halo = (float)Math.Exp(-Sq(r / 0.36f));
                float outer = (float)Math.Exp(-Sq(r / 0.78f));

                float edge = Smooth(1.0f, 0.82f, r);
                float alpha = Clamp(core * 0.95f + halo * 0.55f + outer * 0.16f + flare * 0.65f, 0f, 1f) * edge * 0.95f;
                if (alpha <= 0.003f) continue;

                float white = Clamp(core * 0.9f + flare * 0.55f, 0f, 1f);
                float rC = Mix(cr, 255f, white);
                float gC = Mix(cg, 255f, white);
                float bC = Mix(cb, 255f, white);

                int p = row + x * 4;
                px[p] = (byte)bC; px[p + 1] = (byte)gC; px[p + 2] = (byte)rC; px[p + 3] = (byte)(alpha * 255f + 0.5f);
            }
        }
        WritePng(path, S, S, px, stride);
    }

    private static float SegLine(float px, float py, float ax, float ay, float bx, float by, float thick)
    {
        float abx = bx - ax, aby = by - ay;
        float l2 = abx * abx + aby * aby;
        float t = l2 > 0.00001f ? ((px - ax) * abx + (py - ay) * aby) / l2 : 0f;
        if (t < 0f) t = 0f; else if (t > 1f) t = 1f;
        float dx = px - (ax + abx * t);
        float dy = py - (ay + aby * t);
        float dist = (float)Math.Sqrt(dx * dx + dy * dy);
        return (float)Math.Exp(-Sq(dist / thick));
    }

    private static void MakeSnow(string path, int variant)
    {
        const int S = 48;
        int stride = S * 4;
        byte[] px = new byte[stride * S];
        float phase = variant * 1.3f;
        for (int y = 0; y < S; y++)
        {
            float ny = (y + 0.5f) / S * 2f - 1f;
            int row = y * stride;
            for (int x = 0; x < S; x++)
            {
                float nx = (x + 0.5f) / S * 2f - 1f;
                float r = (float)Math.Sqrt(nx * nx + ny * ny);
                if (r >= 1f) continue;
                float ang = (float)Math.Atan2(ny, nx);
                float core = (float)Math.Exp(-Sq(r / 0.42f));
                float halo = (float)Math.Exp(-Sq(r / 0.85f)) * 0.35f;
                float star = 0f;
                if (variant == 1)
                {
                    float six = 0.5f + 0.5f * (float)Math.Cos(ang * 6f + phase);
                    star = (float)Math.Pow(six, 4f) * (float)Math.Exp(-Sq(r / 0.55f)) * 0.35f;
                }
                else if (variant == 2)
                {
                    float six = 0.5f + 0.5f * (float)Math.Cos(ang * 6f + phase);
                    star = (float)Math.Pow(six, 2f) * 0.18f * (float)Math.Exp(-Sq(r / 0.7f));
                }
                float edge = Smooth(1.0f, 0.62f, r);
                float alpha = Clamp((core * 0.9f + halo + star) * edge, 0f, 0.95f);
                if (alpha <= 0.003f) continue;
                float heat = Clamp(core + star, 0f, 1f);
                float rr = Mix(205f, 255f, heat);
                float gg = Mix(230f, 255f, heat);
                int p = row + x * 4;
                px[p] = 255; px[p + 1] = (byte)gg; px[p + 2] = (byte)rr; px[p + 3] = (byte)(alpha * 255f + 0.5f);
            }
        }
        WritePng(path, S, S, px, stride);
    }

    public static void MakeSnowAll(string dir)
    {
        Directory.CreateDirectory(dir);
        MakeSnow(Path.Combine(dir, "snow1.png"), 0);
        MakeSnow(Path.Combine(dir, "snow2.png"), 1);
        MakeSnow(Path.Combine(dir, "snow3.png"), 2);
    }

    private static void MakeIce(string path, int variant)
    {
        const int S = 64;
        int stride = S * 4;
        byte[] px = new byte[stride * S];
        float cx = S * 0.5f, cy = S * 0.5f;
        float cxf = cx - 0.5f, cyf = cy - 0.5f;
        float armLen = 22f;
        float rot = variant == 0 ? 0f : variant == 1 ? 0.5236f : 0.26f;
        int branchSets = variant == 2 ? 3 : 2;
        float thickness = 2.7f;
        for (int y = 0; y < S; y++)
        {
            float py = (y + 0.5f) - cy;
            int row = y * stride;
            for (int x = 0; x < S; x++)
            {
                float pxx = (x + 0.5f) - cx;
                float r = (float)Math.Sqrt(pxx * pxx + py * py);
                if (r > 30f) continue;

                float best = (float)Math.Exp(-Sq(r / 3.6f));
                float halo = (float)Math.Exp(-Sq(r / 8.5f)) * 0.42f;

                for (int arm = 0; arm < 6; arm++)
                {
                    float angle = rot + arm * (float)(Math.PI / 3.0);
                    float ca = (float)Math.Cos(angle), sa = (float)Math.Sin(angle);
                    float ex = ca * armLen, ey = sa * armLen;
                    float line = SegLine(pxx, py, 0f, 0f, ex, ey, thickness);
                    if (line > best) best = line;
                    float hl = SegLine(pxx, py, 0f, 0f, ex, ey, thickness * 2.4f) * 0.32f;
                    if (hl > halo) halo = hl;

                    for (int b = 0; b < branchSets; b++)
                    {
                        float frac = variant == 2 ? 0.36f + b * 0.15f : 0.42f + b * 0.21f;
                        float bl = armLen * (0.32f - b * 0.05f) * (variant == 1 ? 1.15f : 1f);
                        float bx = ca * armLen * frac;
                        float by = sa * armLen * frac;
                        for (int side = -1; side <= 1; side += 2)
                        {
                            float ba = angle + side * 0.62f;
                            float tipx = bx + (float)Math.Cos(ba) * bl;
                            float tipy = by + (float)Math.Sin(ba) * bl;
                            float br = SegLine(pxx, py, bx, by, tipx, tipy, thickness * 0.82f);
                            if (br > best) best = br;
                            float bhl = SegLine(pxx, py, bx, by, tipx, tipy, thickness * 2.1f) * 0.28f;
                            if (bhl > halo) halo = bhl;
                        }
                    }
                }

                float edge = Smooth(29f, 24f, r);
                float alpha = Clamp(best + halo, 0f, 0.96f) * edge;
                if (alpha <= 0.003f) continue;
                float heat = Clamp(best * 1.25f, 0f, 1f);
                float rr = Mix(188f, 255f, heat);
                float gg = Mix(223f, 255f, heat);
                int p = row + x * 4;
                px[p] = 255; px[p + 1] = (byte)gg; px[p + 2] = (byte)rr; px[p + 3] = (byte)(alpha * 255f + 0.5f);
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

    public static void MakeFireworksAll(string dir)
    {
        Directory.CreateDirectory(dir);
        float[][] cols = new float[][]
        {
            new float[] { 255f, 209f, 102f },
            new float[] { 255f, 111f, 165f },
            new float[] { 110f, 231f, 255f },
            new float[] { 179f, 136f, 255f },
            new float[] { 124f, 255f, 178f },
        };
        for (int i = 0; i < cols.Length; i++)
        {
            MakeSpark(Path.Combine(dir, "fireworks" + (i + 1) + ".png"), cols[i][0], cols[i][1], cols[i][2]);
        }
    }
}
"@

[ThemeSprites]::MakeNeonAll((Join-Path $DataDir "neon"))
[ThemeSprites]::MakeGalaxyAll((Join-Path $DataDir "galaxy"))
[ThemeSprites]::MakeBubbleAll((Join-Path $DataDir "bubble"))
[ThemeSprites]::MakeDandelionAll((Join-Path $DataDir "dandelion"))
[ThemeSprites]::MakeFireworksAll((Join-Path $DataDir "fireworks"))
[ThemeSprites]::MakeSnowAll((Join-Path $DataDir "snow"))
[ThemeSprites]::MakeIceAll((Join-Path $DataDir "ice"))
Write-Host "theme sprites generated"
