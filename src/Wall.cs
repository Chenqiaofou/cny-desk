// 除夕桌面 CnyDesk —— 壁纸：代码画的除夕夜（除夕没有月亮，只有星星）。上半边留空给烟花。C# 5 语法。
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace CnyDesk
{
    public static partial class Draw
    {
        static void Grad(float x, float y, float w, float h, int a, int b, float aa, float ab, float ang) { using (var lg = new LinearGradientBrush(new RectangleF(x - 1, y - 1, w + 2, h + 2), HA(a, aa), HA(b, ab), ang)) g.FillRectangle(lg, x, y, w, h); }
        static void Hill(float w, float h, float baseY, float amp, float f1, float f2, float ph, int top, int bottom, int snow, float snowW)
        {
            var p = new List<PointF>(); int n = 90; p.Add(new PointF(-10, h + 10)); for (int i = 0; i <= n; i++) { float x = (w + 20) * i / n - 10, t = i / (float)n; p.Add(new PointF(x, baseY - amp * (float)(Math.Sin(t * f1 + ph) * .6 + Math.Sin(t * f2 + ph * 2.3) * .4))); } p.Add(new PointF(w + 10, h + 10));
            var arr = p.ToArray(); using (var lg = new LinearGradientBrush(new RectangleF(0, baseY - amp - 2, w, h - baseY + amp + 14), H(top), H(bottom), 90)) g.FillPolygon(lg, arr);
            if (snowW > 0) { var ln = arr; var q = new PointF[n + 1]; Array.Copy(ln, 1, q, 0, n + 1); g.DrawLines(P(HA(snow, .85f), snowW), q); }
        }
        // 一座小房子：白墙、积雪的翘角屋顶、亮着的窗、门口的灯笼和春联。(x, y) = 墙脚中点
        static void House(float x, float y, float k, int wall, bool door, int seed)
        {
            float w = 74 * k, h = 58 * k; Grad(x - w, y - h, w * 2, h, wall, Dk(wall, .62f), 1, 1, 90); Rounded(Bh(0x3A2C3C), null, x - w - 3 * k, y - 6 * k, w * 2 + 6 * k, 8 * k, 2 * k);
            for (int i = -1; i <= 1; i += 2) g.FillRectangle(Bh(0x5A3238), x + i * w * .97f - 2.4f * k, y - h, 4.8f * k, h);
            // 屋顶：灰瓦、翘起来的檐角、屋脊，上面盖着雪
            float ry = y - h, rw = w + 30 * k, rh = 40 * k; Roof(x, ry, rw, rh, k, 0); g.FillPath(Bh(0x40395C), gp); for (int i = -8; i <= 8; i++) { float q = i / 8f, ex = x + q * rw * .84f, ey = ry + 1.5f * k - Math.Max(0, Math.Abs(q) - .62f) * 22 * k; Ell(Bh(0x2E2846), ex, ey, 3.2f * k, 3.2f * k); Ell(Bh(0x6A6088), ex, ey, 1.6f * k, 1.6f * k); }
            Roof(x, ry - 6.5f * k, rw * .985f, rh - 5 * k, k, 1); g.FillPath(Bh(0xEAF0FC), gp); Blob(B(HA(0xAEBEE4, .5f)), null, x - rw * .74f, ry - 12 * k, x - rw * .2f, ry - 10 * k, x + rw * .4f, ry - 11 * k, x + rw * .78f, ry - 13 * k, x + rw * .56f, ry - rh * .5f, x + rw * .1f, ry - rh * .4f, x - rw * .5f, ry - rh * .46f);
            for (int i = -1; i <= 1; i += 2) Curve(P(H(0x40395C), 5.6f * k), x + i * rw * .46f, ry - rh - 1 * k, x + i * rw * .56f, ry - rh - 2 * k, x + i * rw * .62f, ry - rh - 10 * k); Rounded(Bh(0x40395C), null, x - rw * .54f, ry - rh - 5 * k, rw * 1.08f, 8 * k, 3 * k); Blob(Bh(0xF6F9FF), null, x - rw * .52f, ry - rh - 3 * k, x - rw * .3f, ry - rh - 8.6f * k, x, ry - rh - 9.6f * k, x + rw * .3f, ry - rh - 8.4f * k, x + rw * .52f, ry - rh - 3 * k, x, ry - rh - 1.6f * k);
            // 窗户
            float[] wx = door ? new[] { -46f, 46f } : new[] { -40f, 0f, 40f }; foreach (float q in wx)
            {
                float cx = x + q * k, ww = 15 * k, wy = y - 46 * k, wh = 26 * k; Px0Glow(cx, wy + wh / 2, 50 * k, 0xFFB04A, .30f); Rounded(Bh(0x5A3238), null, cx - ww - 2.4f * k, wy - 2.4f * k, ww * 2 + 4.8f * k, wh + 4.8f * k, 2 * k); Grad(cx - ww, wy, ww * 2, wh, 0xFFE6A0, 0xFFAE4E, 1, 1, 90);
                var fr = P(H(0x7A4232), 1.7f * k); Line(fr, cx, wy, cx, wy + wh); Line(fr, cx - ww, wy + wh * .5f, cx + ww, wy + wh * .5f); Star(cx, wy + wh * .5f, 7.4f * k, .42f, 8, 0, B(HA(0xD8262E, .92f))); Ell(Bh(0xFFE6A0), cx, wy + wh * .5f, 1.6f * k, 1.6f * k); Blob(Bh(0xF2F6FF), null, cx - ww - 4 * k, wy + wh + 3.4f * k, cx, wy + wh + .4f * k, cx + ww + 4 * k, wy + wh + 3.4f * k, cx, wy + wh + 5 * k);
            }
            if (door)
            {
                Rounded(Bh(0x4A2630), null, x - 17 * k, y - 48 * k, 34 * k, 48 * k, 2 * k); g.FillRectangle(Bh(0xA8323A), x - 14.4f * k, y - 45 * k, 13.6f * k, 45 * k); g.FillRectangle(Bh(0xA8323A), x + .8f * k, y - 45 * k, 13.6f * k, 45 * k); for (int i = -1; i <= 1; i += 2) { g.TranslateTransform(x + i * 7.6f * k, y - 28 * k); g.RotateTransform(45); g.FillRectangle(Bh(0xE0343C), -4.4f * k, -4.4f * k, 8.8f * k, 8.8f * k); g.RotateTransform(-45); g.TranslateTransform(-x - i * 7.6f * k, -y + 28 * k); Text("福", F(7.6f * k, true, true), H(0xFFDC86), x + i * 7.6f * k, y - 28 * k); Ell(Bh(0xF2C25A), x + i * 2.4f * k, y - 18 * k, 1.1f * k, 1.1f * k); g.FillRectangle(Bh(0xD8262E), x + i * 22 * k - 3.6f * k, y - 46 * k, 7.2f * k, 40 * k); for (int j = 0; j < 5; j++) Ell(Bh(0xFFDC86), x + i * 22 * k, y - 41 * k + j * 7.4f * k, 1.5f * k, 1.9f * k); }
                g.FillRectangle(Bh(0xD8262E), x - 18 * k, y - 56 * k, 36 * k, 6.6f * k); for (int j = 0; j < 4; j++) Ell(Bh(0xFFDC86), x - 11 * k + j * 7.4f * k, y - 52.6f * k, 1.7f * k, 1.6f * k); for (int i = -1; i <= 1; i += 2) { Px0Glow(x + i * 31 * k, y - 46 * k, 34 * k, 0xFF6A32, .42f); LanternArt(x + i * 31 * k, y - h, 7.4f * k, .02f * i, .03f * i, 0, 1); }
            }
            else for (int i = -1; i <= 1; i += 2) { Px0Glow(x + i * 62 * k, y - 46 * k, 30 * k, 0xFF6A32, .4f); LanternArt(x + i * 62 * k, y - h, 6.4f * k, .02f, .03f, 0, 1); }
            // 烟囱冒烟
            float sx = x + rw * .34f, sy = ry - rh - 4 * k; g.FillRectangle(Bh(0x5A4A5E), sx - 5 * k, sy - 13 * k, 10 * k, 18 * k); Rounded(Bh(0xE8EEFA), null, sx - 6.4f * k, sy - 16 * k, 12.8f * k, 5 * k, 2.4f * k); for (int i = 0; i < 7; i++) Px0Glow(sx + (float)Math.Sin(i * .8f + seed) * 7 * k + i * 2.4f * k, sy - (22 + i * 13) * k, (8 + i * 3.4f) * k, 0x8E9AC4, .20f - i * .022f);
        }
        static void Roof(float x, float ry, float rw, float rh, float k, int wavy)
        {
            gp.Reset(); gp.FillMode = FillMode.Winding; float e = ry + 2 * k; gp.AddBezier(x - rw, ry - 15 * k, x - rw * .88f, ry - 3 * k, x - rw * .72f, e, x - rw * .5f, e);
            if (wavy == 0) gp.AddLine(x - rw * .5f, e, x + rw * .5f, e); else for (int i = 0; i < 6; i++) { float a = x - rw * .5f + rw * i / 6f, b = a + rw / 6f, d = (i * 37 % 5 + 2) * 1.1f * k; gp.AddBezier(a, e, a + rw * .03f, e + d, b - rw * .03f, e + d, b, e); }
            gp.AddBezier(x + rw * .5f, e, x + rw * .72f, e, x + rw * .88f, ry - 3 * k, x + rw, ry - 15 * k); gp.AddBezier(x + rw, ry - 15 * k, x + rw * .76f, ry - 15 * k, x + rw * .6f, ry - rh * .6f, x + rw * .52f, ry - rh); gp.AddLine(x + rw * .52f, ry - rh, x - rw * .52f, ry - rh); gp.AddBezier(x - rw * .52f, ry - rh, x - rw * .6f, ry - rh * .6f, x - rw * .76f, ry - 15 * k, x - rw, ry - 15 * k); gp.CloseFigure();
        }
        // 柔和的光团（壁纸用，不走像素层）：几层半透明的圆叠起来
        static void Px0Glow(float x, float y, float r, int rgb, float a) { int n = Math.Max(14, Math.Min(90, (int)(r / 7))); for (int i = 0; i < n; i++) { float q = 1 - i / (float)n; Ell(B(HA(rgb, a / n * 1.9f)), x, y, r * q, r * q); } }
        static void Pine(float x, float y, float k, int c) { g.FillRectangle(Bh(0x3A2A36), x - 2.4f * k, y - 10 * k, 4.8f * k, 12 * k); for (int i = 0; i < 4; i++) { float w = (26 - i * 5.4f) * k, yy = y - (8 + i * 15) * k, hh = 24 * k; Poly(Bh(c), x - w, yy, x + w, yy, x, yy - hh); Blob(B(HA(0xE8EEFA, .92f)), null, x - w * .98f, yy - 1 * k, x - w * .5f, yy - 5.4f * k, x, yy - 3.4f * k, x + w * .5f, yy - 6 * k, x + w * .98f, yy - 1 * k, x + w * .4f, yy - hh * .58f, x, yy - hh * 1.02f, x - w * .4f, yy - hh * .58f); } }
        // 梅花：几根弯弯的枝，花开在枝上
        static void Plum(float u, float oy)
        {
            float[][] br = { new[] { -30f, 330, 60, 268, 150, 246, 236, 188, 338, 168, 418, 120 }, new[] { 150f, 246, 210, 262, 276, 256, 340, 282, 384, 272 }, new[] { 92f, 258, 112, 196, 150, 150, 158, 92, 196, 48 }, new[] { 236f, 188, 262, 140, 256, 96, 284, 58 }, new[] { 150f, 150, 200, 128, 232, 96 }, new[] { 338f, 168, 384, 176, 430, 164 }, new[] { 276f, 256, 300, 304, 296, 344 }, new[] { 60f, 268, 104, 306, 120, 356, 160, 384 } }; float[] wd = { 11, 5.5f, 7, 4.4f, 3.4f, 3.4f, 3.2f, 4.6f }; var r = new Random(8);
            for (int k = 0; k < br.Length; k++) { var q = (float[])br[k].Clone(); for (int i = 0; i < q.Length; i++) q[i] = q[i] * u + (i % 2 == 1 ? oy : 0); Curve(P(H(0x33273C), wd[k] * u), q); for (int i = 1; i < q.Length; i += 2) q[i] -= wd[k] * .34f * u; Curve(P(HA(0xE8EEFA, .8f), wd[k] * .36f * u), q); }
            for (int k = 0; k < br.Length; k++) for (int i = 2; i + 1 < br[k].Length; i += 2) for (int j = 0; j < 3; j++) { float t = j / 3f, px = (br[k][i - 2] * (1 - t) + br[k][i] * t) * u + (float)(r.NextDouble() - .5) * 16 * u, py = (br[k][i - 1] * (1 - t) + br[k][i + 1] * t) * u + oy + (float)(r.NextDouble() - .5) * 16 * u; int z = r.Next(100); if ((k == 0 && i < 4) || z % 100 < 46) continue; Flower(px, py, (4.4f + (float)r.NextDouble() * 5.6f) * u, z); }
            for (int k = 0; k < br.Length; k++) Flower(br[k][br[k].Length - 2] * u, br[k][br[k].Length - 1] * u + oy, 6.5f * u, k * 13);
        }
        static void Flower(float x, float y, float s, int seed) { int c = seed % 3 == 0 ? 0xF7899A : (seed % 3 == 1 ? 0xE8485C : 0xF0647A); if (seed % 7 == 0) { Ell(Bh(0xD03A4E), x, y, s * .55f, s * .6f); return; } for (int i = 0; i < 5; i++) { double a = i * 1.2566 + seed; Ell(Bh(i % 2 == 0 ? c : Lt(c, .12f)), x + (float)Math.Cos(a) * s * .78f, y + (float)Math.Sin(a) * s * .78f, s * .66f, s * .66f); } Ell(Bh(0xFFE9A8), x, y, s * .34f, s * .34f); for (int i = 0; i < 5; i++) { double a = i * 1.2566 + seed + .6; Ell(Bh(0xFFD25A), x + (float)Math.Cos(a) * s * .55f, y + (float)Math.Sin(a) * s * .55f, s * .1f, s * .1f); } }

        // 程序图标：一盏红灯笼
        public static void IconArt(Graphics gr, float px)
        {
            var old = g; var ot = tiles; float oS = S, oK = CK; g = gr; tiles = null; S = 1; CK = 1; g.SmoothingMode = SmoothingMode.AntiAlias; var st = g.Save(); g.ScaleTransform(px / 64f, px / 64f);
            Line(P(H(0x8A5A2A), 2.6f), 32, 2, 32, 9); for (int i = -1; i <= 1; i++) Line(P(H(0xE8323A), 3f), 32 + i * 5, 50, 32 + i * 6.4f, 61 - Math.Abs(i) * 2); Ell(Bh(0xD8262E), 32, 30, 27, 20.5f); Ell(Bh(0xF0483C), 32, 30, 18, 20.5f); Ell(Bh(0xFF7A48), 32, 30, 9, 20.5f); g.DrawEllipse(P(H(0x9E1620), 2f), 5, 9.5f, 54, 41); Rounded(Bh(0xF6C24E), null, 20, 6.5f, 24, 6.4f, 2.4f); Rounded(Bh(0xF6C24E), null, 20, 47.2f, 24, 6.4f, 2.4f);
            if (px >= 40) { g.TextRenderingHint = TextRenderingHint.AntiAlias; Text("福", F(23, true, true), H(0xFFE9A8), 32, 30.5f); } else { g.TranslateTransform(32, 30); g.RotateTransform(45); g.FillRectangle(Bh(0xFFDC86), -7, -7, 14, 14); }
            g.Restore(st); g = old; tiles = ot; S = oS; CK = oK;
        }
        // 画到一张图上
        public static void Night(Graphics gr, int W, int Ht) { Night(gr, W, Ht, true); }
        public static void Night(Graphics gr, int W, int Ht, bool plum)
        {
            var old = g; var ot = tiles; float oS = S, oK = CK; g = gr; tiles = null; S = 1; CK = 1; float u = Ht / 1080f, w = W, h = Ht; var r = new Random(2027); g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAlias;
            // 天空
            float h1 = (float)Math.Round(h * .46f), h2 = (float)Math.Round(h * .76f); g.FillRectangle(Bh(0x5A3A6E), 0, h1, w, h - h1); Grad(0, h1 - 1, w, h2 - h1 + 1, 0x1B1F52, 0x5A3A6E, 1, 1, 90); Grad(0, 0, w, h1, 0x0B1030, 0x1B1F52, 1, 1, 90); Px0Glow(w * .5f, h * .78f, h * .62f, 0xFF8A5A, .16f);
            for (int i = 0; i < (int)(w / u / 8); i++) { float x = (float)r.NextDouble() * w, y = (float)Math.Pow(r.NextDouble(), 1.4) * h * .58f, q = (float)Math.Pow(r.NextDouble(), 3), s = (.5f + q * 1.5f) * u; Ell(B(HA(r.Next(5) == 0 ? 0xFFE6C0 : 0xDCE6FF, .3f + q * .6f)), x, y, s, s); if (q > .8f) { Px0Glow(x, y, 7 * u, 0xBFD0FF, .16f); var p = P(HA(0xFFFFFF, .5f), .7f * u); Line(p, x - 5 * u, y, x + 5 * u, y); Line(p, x, y - 5 * u, x, y + 5 * u); } }
            // 远山、近山
            Hill(w, h, h * .66f, 62 * u, 9, 21, .6f, 0x3E3A78, 0x3A3468, 0x8E9AD8, 1.6f * u); Hill(w, h, h * .725f, 44 * u, 7, 17, 2.1f, 0x2E2C60, 0x2A2850, 0xAAB6E8, 2f * u);
            for (int i = 0; i < 46; i++) { float x = (float)r.NextDouble() * w, y = h * (.765f + (float)r.NextDouble() * .025f); Px0Glow(x, y, 9 * u, 0xFFB860, .22f); g.FillRectangle(Bh(0xFFD890), x - 1.6f * u, y - 1.4f * u, 3.2f * u, 2.8f * u); }      // 远处村子的灯火
            Hill(w, h, h * .80f, 20 * u, 6, 13, 4.2f, 0x7F8CC6, 0x5B629E, 0xE8EEFA, 2.4f * u); for (int i = 0; i < 26; i++) { float x = (float)r.NextDouble() * w; Pine(x, h * .815f, (.5f + (float)r.NextDouble() * .3f) * u, 0x243062); }
            // 雪地和三座房子
            Hill(w, h, h * .865f, 16 * u, 5, 11, 1.2f, 0xB9C6EC, 0x7E8AC2, 0xF4F7FF, 3f * u);
            House(w * .165f, h * .885f, 1.12f * u, 0xE6D3C4, false, 1); House(w * .82f, h * .88f, 1.18f * u, 0xE2CFC6, false, 5); House(w * .5f, h * .905f, 1.5f * u, 0xEEDCCB, true, 3);
            Pine(w * .295f, h * .9f, 1.35f * u, 0x26406A); Pine(w * .335f, h * .905f, .95f * u, 0x2C4A76); Pine(w * .69f, h * .9f, 1.2f * u, 0x26406A); Pine(w * .945f, h * .905f, 1.5f * u, 0x26406A); Pine(w * .035f, h * .905f, 1.45f * u, 0x26406A);
            // 门口到前面的路，被灯照暖
            Hill(w, h, h * .935f, 11 * u, 4.4f, 9, 3.3f, 0xDCE5FB, 0x98A6D8, 0xFFFFFF, 3f * u); Px0Glow(w * .5f, h * .935f, 250 * u, 0xFFA45A, .13f); Px0Glow(w * .5f, h * .925f, 110 * u, 0xFFC070, .2f);
            for (int i = 0; i < 9; i++) { float t = i / 8f, x = w * .5f + (float)Math.Sin(t * 3) * 70 * u + (i % 2 * 2 - 1) * 6 * u, y = h * .945f + t * h * .05f; Ell(B(HA(0x7886C2, .55f)), x, y, (4 + t * 3) * u, (2 + t * 1.4f) * u); }
            for (int i = 0; i < 60; i++) { float x = w * .5f + (float)(r.NextDouble() + r.NextDouble() - 1) * 210 * u, y = h * (.93f + (float)r.NextDouble() * .03f); g.TranslateTransform(x, y); g.RotateTransform(r.Next(180)); g.FillRectangle(Bh(Px.Reds[r.Next(8)]), -2.6f * u, -1.3f * u, 5.2f * u, 2.6f * u); g.ResetTransform(); }      // 门前刚放过的鞭炮碎红
            // 左上角一枝梅花，压压边
            if (plum) Plum(u, 0);
            g = old; tiles = ot; S = oS; CK = oK;
        }
    }
}
