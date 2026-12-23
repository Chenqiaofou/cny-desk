// 除夕桌面 CnyDesk —— 光效：直接往画布的像素里加光（烟花、灯笼、鞭炮的火光都走这里）
// 为什么不用 GDI+ 一颗一颗画：烟花最密时有两三千颗火星，GDI+ 每颗要好几微秒，会掉帧；
// 直接改像素每颗不到 1 微秒，而且能做到真正的“发光”（越叠越亮）。
// 画布是 32 位预乘透明度（BGRA）。C# 5 语法，编译要带 /unsafe。
using System;
using System.Collections.Generic;
using System.Drawing;

namespace CnyDesk
{
    // 画布：Bits 指向像素，K = 世界坐标 → 像素的倍数，(OX, OY) = 画布左上角的世界坐标
    public struct Canvas { public IntPtr Bits; public int W, H; public float K, OX, OY; }

    // L～R：每一行从第几个点到第几个点有东西；A～B：其中最长的一段完全不透明的（贴的时候整段照抄，快很多）。没扫过就是 null
    public class Sprite
    {
        public int W, H; public int[] P, L, R, A, B;
        public void Scan()
        {
            if (L == null || L.Length < H) { L = new int[H]; R = new int[H]; A = new int[H]; B = new int[H]; }
            for (int y = 0; y < H; y++)
            {
                int a = y * W, l = 0, r = W; while (l < W && P[a + l] == 0) l++; while (r > l && P[a + r - 1] == 0) r--;
                int from = l, s0 = l, s1 = l; for (int x = l; x <= r; x++) if (x == r || (uint)P[a + x] < 0xFF000000u) { if (x - from > s1 - s0) { s0 = from; s1 = x; } from = x + 1; } L[y] = l; R[y] = r; A[y] = s0; B[y] = s1;
            }
        }
    }

    // 画布切成 32×32 的小格，记住哪些格子画过东西，下一帧只擦这些
    public class Tiles
    {
        public const int Cell = 32; public byte[] M; public int CW, CH;
        public Tiles(int w, int h) { CW = (w + Cell - 1) / Cell; CH = (h + Cell - 1) / Cell; M = new byte[CW * CH]; }
        public bool Any() { foreach (byte b in M) if (b != 0) return true; return false; }
        public void Mark(float x0, float y0, float x1, float y1)
        {
            if (x1 < 0 || y1 < 0) return;
            int a = Math.Max(0, (int)x0 / Cell), b = Math.Min(CW - 1, (int)x1 / Cell), c = Math.Max(0, (int)y0 / Cell), d = Math.Min(CH - 1, (int)y1 / Cell);
            for (int y = c; y <= d; y++) for (int x = a; x <= b; x++) M[y * CW + x] = 1;
        }
    }

    public static unsafe class Px
    {
        static int* p; static int W, H; static float K, OX, OY;
        public static int Splats;                         // 统计：这一帧加了多少次光

        static readonly byte[] Soft = new byte[1025];     // 柔和的光团
        static readonly byte[] Star = new byte[1025];     // 亮芯 + 一圈光
        static readonly byte[] Side = new byte[257];      // 光条的横截面

        static Px()
        {
            for (int i = 0; i <= 1024; i++)
            {
                double q = i / 1024.0, d = Math.Sqrt(q);
                Soft[i] = (byte)(255 * Math.Pow(1 - q, 2.2));
                Star[i] = (byte)Math.Min(255, 255 * (Math.Exp(-d * d * 15) + 0.34 * (1 - d) * (1 - d)));
            }
            for (int i = 0; i <= 256; i++) { double d = i / 256.0; Side[i] = (byte)(255 * Math.Pow(1 - d * d, 2)); }
        }

        public static void Bind(Canvas c) { p = (int*)c.Bits; W = c.W; H = c.H; K = c.K; OX = c.OX; OY = c.OY; Splats = 0; }

        static int Ceil(float v) { return (int)Math.Ceiling(v); }
        static int Flr(float v) { return (int)Math.Floor(v); }

        // 把标记过的小格刷成底色（bg = 0 就是擦干净）；all = 整张都刷
        public static void Clear(Tiles t, int bg, bool all)
        {
            long two = ((long)(uint)bg << 32) | (uint)bg;
            for (int cy = 0; cy < t.CH; cy++)
                for (int cx = 0; cx < t.CW; )
                {
                    if (!all && t.M[cy * t.CW + cx] == 0) { cx++; continue; }
                    int e = cx + 1; while (e < t.CW && (all || t.M[cy * t.CW + e] != 0)) e++;
                    int x0 = cx * Tiles.Cell, n = Math.Min(W, e * Tiles.Cell) - x0, y1 = Math.Min(H, (cy + 1) * Tiles.Cell); cx = e;
                    for (int y = cy * Tiles.Cell; y < y1; y++)
                    {
                        int* q = p + (long)y * W + x0; int i = 0;
                        if (((long)q & 7) != 0) { *q = bg; q++; i++; }
                        long* lq = (long*)q;
                        for (; i + 7 < n; i += 8, lq += 4) { lq[0] = two; lq[1] = two; lq[2] = two; lq[3] = two; }
                        q = (int*)lq;
                        for (; i < n; i++, q++) *q = bg;
                    }
                }
            Array.Clear(t.M, 0, t.M.Length);
        }
        public static void Mark(Tiles t, float wx, float wy, float r) { t.Mark((wx - r - OX) * K, (wy - r - OY) * K, (wx + r - OX) * K, (wy + r - OY) * K); }

        // 一小片纸屑：转了角度的小长方形，边缘带一点抗锯齿
        public static void Chip(float wx, float wy, float hw, float hh, float rot, int rgb, float alpha)
        {
            ChipTo(p, W, H, (wx - OX) * K - 0.5f, (wy - OY) * K - 0.5f, hw * K, hh * K, (float)Math.Cos(rot), (float)Math.Sin(rot), rgb, alpha);
        }
        static void ChipTo(int* bits, int W, int H, float cx, float cy, float hw, float hh, float cs, float sn, int rgb, float alpha)
        {
            if (hw < 0.35f) hw = 0.35f; if (hh < 0.35f) hh = 0.35f;
            float ex = Math.Abs(cs) * hw + Math.Abs(sn) * hh + 0.6f, ey = Math.Abs(sn) * hw + Math.Abs(cs) * hh + 0.6f;
            int x0 = Math.Max(0, Ceil(cx - ex)), x1 = Math.Min(W - 1, Flr(cx + ex)), y0 = Math.Max(0, Ceil(cy - ey)), y1 = Math.Min(H - 1, Flr(cy + ey));
            int cr = (rgb >> 16) & 255, cg = (rgb >> 8) & 255, cb = rgb & 255; float al = alpha * 256;
            for (int y = y0; y <= y1; y++)
            {
                int* q = bits + (long)y * W + x0; float dy = y - cy;
                for (int x = x0; x <= x1; x++, q++)
                {
                    float dx = x - cx, u = hw + 0.5f - Math.Abs(dx * cs + dy * sn), v = hh + 0.5f - Math.Abs(dy * cs - dx * sn); if (u <= 0 || v <= 0) continue;
                    if (u > 1) u = 1; if (v > 1) v = 1; int a = (int)(u * v * al); if (a <= 0) continue; if (a > 255) a = 255; int ia = 255 - a, d = *q;
                    *q = (Math.Min(255, a + (int)((uint)d >> 24) * ia / 255) << 24) | (Math.Min(255, (cr * a + ((d >> 16) & 255) * ia) / 255) << 16) | (Math.Min(255, (cg * a + ((d >> 8) & 255) * ia) / 255) << 8) | Math.Min(255, (cb * a + (d & 255) * ia) / 255);
                }
            }
        }
        // 碎红堆：把一条边上的高度画成一层层纸屑，存成小图
        public static readonly int[] Reds = { 0xD8262E, 0xC41E28, 0xE8423E, 0xB31824, 0xDD3A35, 0xF0655A, 0xA81420, 0xE0303A, 0xF2C14E, 0xCE2030, 0xD94848, 0xE98A8A };
        public static void Pile(Sprite sp, float[] h, float K, float S)
        {
            Array.Clear(sp.P, 0, sp.P.Length); float step = 2.5f * S, lay = 1.75f * S;
            fixed (int* bits = sp.P)
                for (int i = 0; i * step < h.Length; i++)
                {
                    int j = (int)(i * step); float hh = h[j]; if (hh < 0.7f * S) continue; int n = Math.Min(13, 1 + (int)(hh / lay));
                    for (int k = 0; k < n; k++)
                    {
                        uint r = (uint)(i * 7919 + k * 104729 + 12345); r ^= r << 13; r ^= r >> 17; r ^= r << 5; r *= 2654435761; r ^= r >> 15;
                        float jx = ((r & 63) / 63f - .5f) * step * 1.7f, ang = ((r >> 6) & 63) / 63f * 3.14f; if (k == n - 1) ang *= .7f; else ang *= .35f; int c = (int)((r >> 12) % 12); if (c == 8 && ((r >> 18) & 3) != 0) c = 1;
                        float sz = (1.5f + ((r >> 20) & 15) / 15f * 1.0f) * S, y = Math.Min(hh, (k + .55f) * lay), dk = k == n - 1 ? 1f : .82f; int rgb = Reds[c]; if (dk < 1) rgb = ((int)(((rgb >> 16) & 255) * dk) << 16) | ((int)(((rgb >> 8) & 255) * dk) << 8) | (int)((rgb & 255) * dk);
                        ChipTo(bits, sp.W, sp.H, (j + jx) * K, sp.H - 1 - y * K, sz * K, sz * .58f * K, (float)Math.Cos(ang), (float)Math.Sin(ang), rgb, 1f);
                    }
                }
        }

        // 加一团光。power 1 = 最亮处就是这个颜色；star = true 用亮芯那种
        public static void Glow(float wx, float wy, float wr, int rgb, float power, bool star)
        {
            float cx = (wx - OX) * K - 0.5f, cy = (wy - OY) * K - 0.5f, r = wr * K;
            if (r < 0.8f) r = 0.8f;
            if (power <= 0.004f || cx + r < 0 || cy + r < 0 || cx - r > W || cy - r > H) return;
            int x0 = Math.Max(0, Ceil(cx - r)), x1 = Math.Min(W - 1, Flr(cx + r)), y0 = Math.Max(0, Ceil(cy - r)), y1 = Math.Min(H - 1, Flr(cy + r));
            int pw = (int)(Math.Min(4f, power) * 256);
            int cr = ((rgb >> 16) & 255) * pw >> 8, cg = ((rgb >> 8) & 255) * pw >> 8, cb = (rgb & 255) * pw >> 8;
            float inv = 1024f / (r * r);
            Splats++; if (r > 12) { Big(cx, cy, r, inv, x0, x1, y0, y1, cr, cg, cb, star); return; }
            fixed (byte* tab = star ? Star : Soft)
                for (int y = y0; y <= y1; y++)
                {
                    float dy = y - cy, dy2 = dy * dy; int* q = p + (long)y * W + x0; float dx = x0 - cx;
                    for (int x = x0; x <= x1; x++, q++, dx += 1f)
                    {
                        int k = (int)((dx * dx + dy2) * inv); if (k >= 1024) continue;
                        int f = tab[k]; if (f == 0) continue;
                        int ar = cr * f >> 8, ag = cg * f >> 8, ab = cb * f >> 8;
                        int m = ar > ag ? ar : ag; if (ab > m) m = ab; if (m == 0) continue; if (m > 255) m = 255;
                        int d = *q, db = (d & 255) + ab, dg = ((d >> 8) & 255) + ag, dr = ((d >> 16) & 255) + ar, da = (int)((uint)d >> 24);
                        da += (255 - da) * m >> 8;
                        if (dr > 255) dr = 255; if (dg > 255) dg = 255; if (db > 255) db = 255;
                        if (da < dr) da = dr; if (da < dg) da = dg; if (da < db) da = db;
                        *q = (da << 24) | (dr << 16) | (dg << 8) | db;
                    }
                }
        }

        // 大一点的光团：先把 256 档亮度各是什么颜色算好，画的时候查表；空白的地方（多半都是）直接写上。画出来跟上面那段一样
        static readonly int[] lut = new int[256]; static float[] sq = new float[4096];
        static void Big(float cx, float cy, float r, float inv, int x0, int x1, int y0, int y1, int cr, int cg, int cb, bool star)
        {
            if (sq.Length < W) sq = new float[W + 64];
            fixed (float* X = sq) fixed (int* L = lut) fixed (byte* tab = star ? Star : Soft)
            {
                for (int x = x0; x <= x1; x++) { float dx = x - cx; X[x] = dx * dx; }
                for (int f = 0; f < 256; f++)
                {
                    int ar = cr * f >> 8, ag = cg * f >> 8, ab = cb * f >> 8, m = ar > ag ? ar : ag; if (ab > m) m = ab; if (m > 255) m = 255; if (ar > 255) ar = 255; if (ag > 255) ag = 255; if (ab > 255) ab = 255;
                    int da = 255 * m >> 8; if (da < ar) da = ar; if (da < ag) da = ag; if (da < ab) da = ab; L[f] = m == 0 ? 0 : (da << 24) | (ar << 16) | (ag << 8) | ab;
                }
                for (int y = y0; y <= y1; y++)
                {
                    float dy = y - cy, dy2 = dy * dy, half = (float)Math.Sqrt(Math.Max(0, r * r - dy2)) + 1; int a = Math.Max(x0, Ceil(cx - half)), b = Math.Min(x1, Flr(cx + half)); int* q = p + (long)y * W + a;
                    for (int x = a; x <= b; x++, q++)
                    {
                        int k = (int)((X[x] + dy2) * inv); if (k >= 1024) continue;
                        int c = L[tab[k]]; if (c == 0) continue; int d = *q; if (d == 0) { *q = c; continue; }
                        int ar = (c >> 16) & 255, ag = (c >> 8) & 255, ab = c & 255, m = ar > ag ? ar : ag; if (ab > m) m = ab;
                        int db = (d & 255) + ab, dg = ((d >> 8) & 255) + ag, dr = ((d >> 16) & 255) + ar, da = (int)((uint)d >> 24);
                        da += (255 - da) * m >> 8; if (dr > 255) dr = 255; if (dg > 255) dg = 255; if (db > 255) db = 255;
                        if (da < dr) da = dr; if (da < dg) da = dg; if (da < db) da = db;
                        *q = (da << 24) | (dr << 16) | (dg << 8) | db;
                    }
                }
            }
        }

        // 一道光：从 (x0,y0) 到 (x1,y1)，亮度从 a0 渐变到 a1，半宽 w
        public static void Streak(float wx0, float wy0, float wx1, float wy1, float ww, int rgb, float a0, float a1)
        {
            float x0 = (wx0 - OX) * K - 0.5f, y0 = (wy0 - OY) * K - 0.5f, x1 = (wx1 - OX) * K - 0.5f, y1 = (wy1 - OY) * K - 0.5f, w = Math.Max(0.9f, ww * K);
            if (Math.Max(x0, x1) + w < 0 || Math.Min(x0, x1) - w > W || Math.Max(y0, y1) + w < 0 || Math.Min(y0, y1) - w > H) return;
            float dx = x1 - x0, dy = y1 - y0; bool steep = Math.Abs(dy) > Math.Abs(dx);
            float len = steep ? Math.Abs(dy) : Math.Abs(dx); if (len < 0.5f) return;
            float thick = w * (float)Math.Sqrt(1 + (steep ? dx * dx / (dy * dy) : dy * dy / (dx * dx)));   // 斜线在这个方向上要宽一点
            int cr = (rgb >> 16) & 255, cg = (rgb >> 8) & 255, cb = rgb & 255;
            int n = Math.Min(4000, Ceil(len)); float inv = 256f / thick;
            Splats++;
            fixed (byte* tab = Side)
                for (int i = 0; i < n; i++)
                {
                    float t = i / len; int pw = (int)((a0 + (a1 - a0) * t) * 256); if (pw <= 1) continue; if (pw > 512) pw = 512;
                    float px = x0 + dx * t, py = y0 + dy * t, c = steep ? px : py; int major = (int)(steep ? py : px + 0.5f);
                    if (major < 0 || major >= (steep ? H : W)) continue;
                    int lo = Math.Max(0, Ceil(c - thick)), hi = Math.Min((steep ? W : H) - 1, Flr(c + thick));
                    for (int j = lo; j <= hi; j++)
                    {
                        int k = (int)(Math.Abs(j - c) * inv); if (k > 255) continue;
                        int f = tab[k] * pw >> 8; if (f == 0) continue;
                        int ar = cr * f >> 8, ag = cg * f >> 8, ab = cb * f >> 8;
                        int m = ar > ag ? ar : ag; if (ab > m) m = ab; if (m == 0) continue; if (m > 255) m = 255;
                        int* q = steep ? p + (long)major * W + j : p + (long)j * W + major;
                        int d = *q, db = (d & 255) + ab, dg = ((d >> 8) & 255) + ag, dr = ((d >> 16) & 255) + ar, da = (int)((uint)d >> 24);
                        da += (255 - da) * m >> 8;
                        if (dr > 255) dr = 255; if (dg > 255) dg = 255; if (db > 255) db = 255;
                        if (da < dr) da = dr; if (da < dg) da = dg; if (da < db) da = db;
                        *q = (da << 24) | (dr << 16) | (dg << 8) | db;
                    }
                }
        }

        // 一团烟：盖上去（不是加亮）
        public static void Smoke(float wx, float wy, float wr, int rgb, float alpha)
        {
            float cx = (wx - OX) * K - 0.5f, cy = (wy - OY) * K - 0.5f, r = wr * K;
            if (r < 1 || alpha <= 0.004f || cx + r < 0 || cy + r < 0 || cx - r > W || cy - r > H) return;
            int x0 = Math.Max(0, Ceil(cx - r)), x1 = Math.Min(W - 1, Flr(cx + r)), y0 = Math.Max(0, Ceil(cy - r)), y1 = Math.Min(H - 1, Flr(cy + r));
            int pa = (int)(Math.Min(1f, alpha) * 256), cr = (rgb >> 16) & 255, cg = (rgb >> 8) & 255, cb = rgb & 255; float inv = 1024f / (r * r);
            fixed (byte* tab = Soft)
                for (int y = y0; y <= y1; y++)
                {
                    float dy = y - cy, dy2 = dy * dy; int* q = p + (long)y * W + x0; float dx = x0 - cx;
                    for (int x = x0; x <= x1; x++, q++, dx += 1f)
                    {
                        int k = (int)((dx * dx + dy2) * inv); if (k >= 1024) continue;
                        int a = tab[k] * pa >> 8; if (a == 0) continue; int ia = 256 - a - (a >> 7);
                        int d = *q;
                        *q = (Math.Min(255, a + ((int)((uint)d >> 24) * ia >> 8)) << 24) | (Math.Min(255, (cr * a >> 8) + (((d >> 16) & 255) * ia >> 8)) << 16)
                            | (Math.Min(255, (cg * a >> 8) + (((d >> 8) & 255) * ia >> 8)) << 8) | Math.Min(255, (cb * a >> 8) + ((d & 255) * ia >> 8));
                    }
                }
        }

        // 贴一张现成的小图（左上角世界坐标 wx, wy）。alpha 0~1；rows = 只贴上面这么多行（对联展开用）；vis = 哪些列看得见
        public static void Blit(Sprite s, float wx, float wy, float alpha, int rows, bool[] vis)
        {
            BlitAt(s, (int)Math.Round((wx - OX) * K), (int)Math.Round((wy - OY) * K), alpha, rows, vis);
        }
        public static void BlitAt(Sprite s, int ox, int oy, float alpha, int rows, bool[] vis)      // 左上角直接给画布上的像素位置
        {
            int al = (int)(Math.Min(1f, alpha) * 256); if (al <= 0) return;
            int xa = Math.Max(0, -ox), xb = Math.Min(s.W, W - ox), y0 = Math.Max(0, -oy), y1 = Math.Min(Math.Min(s.H, rows), H - oy);
            if (xa >= xb) return;
            fixed (int* sp = s.P)
                for (int y = y0; y < y1; y++)
                {
                    int x0 = xa, x1 = xb; if (s.L != null) { if (s.L[y] > x0) x0 = s.L[y]; if (s.R[y] < x1) x1 = s.R[y]; if (x0 >= x1) continue; }
                    int* a = sp + y * s.W + x0; int* q = p + (long)(oy + y) * W + ox + x0;
                    int s0 = x1, s1 = x1; if (al == 256 && vis == null && s.L != null) { s0 = Math.Min(x1, Math.Max(x0, s.A[y])); s1 = Math.Min(x1, Math.Max(s0, s.B[y])); }
                    for (int x = x0; x < x1; x++, a++, q++)
                    {
                        if (x == s0) { int n = s1 - s0; x += n; for (; n >= 4; n -= 4, a += 4, q += 4) { ((long*)q)[0] = ((long*)a)[0]; ((long*)q)[1] = ((long*)a)[1]; } for (; n > 0; n--) *q++ = *a++; if (x >= x1) break; }
                        int c = *a; if (c == 0) continue;
                        if (vis != null) { int vi = (int)(x / K); if (vi < vis.Length && !vis[vi]) continue; }
                        int sa = (int)((uint)c >> 24);
                        if (al == 256 && sa == 255) { *q = c; continue; }
                        sa = sa * al >> 8; int ia = 255 - sa, d = *q;
                        int r = (((c >> 16) & 255) * al >> 8) + ((d >> 16) & 255) * ia / 255, g = (((c >> 8) & 255) * al >> 8) + ((d >> 8) & 255) * ia / 255, b = ((c & 255) * al >> 8) + (d & 255) * ia / 255;
                        *q = (Math.Min(255, sa + (int)((uint)d >> 24) * ia / 255) << 24) | (r << 16) | (g << 8) | b;
                    }
                }
        }

        // ---- 烟花的光照到旁边的东西上 ----
        // 只处理画过东西的 32×32 小格，每格四个角各算一次光、中间平滑过渡；原来画了东西的像素才会被照亮
        const int Cell = Tiles.Cell;
        public static void LightUp(Tiles t, List<Flash> lights, int bg)
        {
            if (lights.Count == 0) return;
            int cw = t.CW, ch = t.CH; var mark = t.M;
            float* L = stackalloc float[12];
            for (int cy = 0; cy < ch; cy++)
                for (int cx = 0; cx < cw; cx++)
                {
                    if (mark[cy * cw + cx] == 0) continue;
                    float any = 0;
                    for (int k = 0; k < 4; k++)
                    {
                        float r, g, b; LightAt(lights, OX + (cx + (k & 1)) * Cell / K, OY + (cy + (k >> 1)) * Cell / K, out r, out g, out b);
                        L[k * 3] = r; L[k * 3 + 1] = g; L[k * 3 + 2] = b; any = Math.Max(any, Math.Max(r, Math.Max(g, b)));
                    }
                    if (any < 4) continue;
                    int x1 = Math.Min(W, (cx + 1) * Cell), y1 = Math.Min(H, (cy + 1) * Cell);
                    for (int y = cy * Cell; y < y1; y++)
                    {
                        float v = (y - cy * Cell) / (float)Cell; int* q = p + (long)y * W + cx * Cell;
                        float lr = L[0] + (L[6] - L[0]) * v, lg = L[1] + (L[7] - L[1]) * v, lb = L[2] + (L[8] - L[2]) * v;
                        float rr = L[3] + (L[9] - L[3]) * v, rg = L[4] + (L[10] - L[4]) * v, rb = L[5] + (L[11] - L[5]) * v;
                        int fr = (int)(lr * 256), fg = (int)(lg * 256), fb = (int)(lb * 256), sr = (int)((rr - lr) * 256 / Cell), sg = (int)((rg - lg) * 256 / Cell), sb = (int)((rb - lb) * 256 / Cell);
                        for (int x = cx * Cell; x < x1; x++, q++, fr += sr, fg += sg, fb += sb)
                        {
                            int d = *q, da = (int)((uint)d >> 24); if (da < 40 || d == bg) continue;      // 压暗的夜色不照，不然会出现一块块方的
                            int dr = (d >> 16) & 255, dg = (d >> 8) & 255, db = d & 255, m = dr + dg + db; if (m > 70) m = 70;
                            dr += (fr >> 8) * (m + dr) >> 8; dg += (fg >> 8) * (m + dg) >> 8; db += (fb >> 8) * (m + db) >> 8;
                            if (dr > da) dr = da; if (dg > da) dg = da; if (db > da) db = da;
                            *q = (da << 24) | (dr << 16) | (dg << 8) | db;
                        }
                    }
                }
        }

        public static void LightAt(List<Flash> lights, float x, float y, out float r, out float g, out float b)
        {
            r = 0; g = 0; b = 0;
            foreach (var f in lights)
            {
                float dx = x - f.X, dy = y - f.Y, q = 1 - (dx * dx + dy * dy) / (f.R * f.R); if (q <= 0) continue;
                float pw = f.Power * q * q * f.Now;
                r += ((f.Rgb >> 16) & 255) * pw; g += ((f.Rgb >> 8) & 255) * pw; b += (f.Rgb & 255) * pw;
            }
            if (r > 200) r = 200; if (g > 200) g = 200; if (b > 200) b = 200;
        }
    }
}
