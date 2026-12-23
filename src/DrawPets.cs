// 除夕桌面 CnyDesk —— 画小人：小羊、男孩、女孩、年兽、财神、妈妈、大姨、奶奶、舞狮
// 全部用代码一笔一笔画，没有用任何图片。设计单位里脚底 = 0、面朝右，外面再缩放和翻转。C# 5 语法。
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace CnyDesk
{
    public static partial class Draw
    {
        // ---- 画软软的形状 ----
        static readonly GraphicsPath gp = new GraphicsPath(FillMode.Winding);
        static PointF[] Pts(float[] a) { var p = new PointF[a.Length / 2]; for (int i = 0; i < p.Length; i++) p[i] = new PointF(a[i * 2], a[i * 2 + 1]); return p; }
        static void Blob(Brush b, Pen o, params float[] xy) { gp.Reset(); gp.FillMode = FillMode.Winding; gp.AddClosedCurve(Pts(xy), .5f); if (o != null) g.DrawPath(o, gp); if (b != null) g.FillPath(b, gp); }
        static void Curve(Pen p, params float[] xy) { gp.Reset(); gp.AddCurve(Pts(xy), .5f); g.DrawPath(p, gp); }
        // 带边的椭圆：里面盖得住的时候，先用边的颜色填一个大一圈的，再填里面。看着跟描边一样，快三倍（细长的不行，两头会不一样粗）
        static void Oval(Brush b, Pen o, float cx, float cy, float rx, float ry)
        {
            if (o != null) { var sb = b as SolidBrush; if (sb != null && sb.Color.A == 255 && rx < ry * 3 && ry < rx * 3) { float w = o.Width / 2; g.FillEllipse(B(o.Color), cx - rx - w, cy - ry - w, (rx + w) * 2, (ry + w) * 2); } else g.DrawEllipse(o, cx - rx, cy - ry, rx * 2, ry * 2); }
            g.FillEllipse(b, cx - rx, cy - ry, rx * 2, ry * 2);
        }
        static readonly Dictionary<int, GraphicsPath> clouds = new Dictionary<int, GraphicsPath>();
        static readonly Dictionary<GraphicsPath, PointF[]> cloudPts = new Dictionary<GraphicsPath, PointF[]>(); static readonly Dictionary<PointF[], Dictionary<int, GraphicsPath>> cloudOuts = new Dictionary<PointF[], Dictionary<int, GraphicsPath>>();
        // 云朵一样的卷边（羊毛、卷发、祥云）
        static GraphicsPath Cloud(int id, float cx, float cy, float rx, float ry, int n, float amp)
        {
            GraphicsPath q; if (clouds.TryGetValue(id, out q)) return q;
            var p = new PointF[n * 7];
            for (int i = 0; i < p.Length; i++) { double a = Math.PI * 2 * i / p.Length; float r = 1 + amp * (float)Math.Abs(Math.Sin(a * n / 2)); p[i] = new PointF(cx + rx * r * (float)Math.Cos(a), cy + ry * r * (float)Math.Sin(a)); }
            q = new GraphicsPath(FillMode.Winding); q.AddPolygon(p); clouds[id] = q; cloudPts[q] = p; cloudOuts[p] = new Dictionary<int, GraphicsPath>(); return q;
        }
        // 卷边的描边特别慢（七八十个拐角）：跟椭圆一样，先填一个往外扩了半个线宽的，再填本体
        static void CloudFill(Brush b, Pen o, GraphicsPath q) { if (o != null) g.FillPath(B(o.Color), CloudOut(q, o.Width / 2)); g.FillPath(b, q); }
        static GraphicsPath CloudOut(GraphicsPath q, float w)
        {
            var p = cloudPts[q]; var all = cloudOuts[p]; int key = (int)(w * 32); GraphicsPath o; if (all.TryGetValue(key, out o)) return o; int n = p.Length; var r = new PointF[n];
            for (int i = 0; i < n; i++)      // 每个点沿着两边的平分线往外挪，两条边就都正好外移 w
            {
                PointF a = p[(i + n - 1) % n], c = p[i], d = p[(i + 1) % n]; double ax = c.Y - a.Y, ay = a.X - c.X, bx = d.Y - c.Y, by = c.X - d.X, la = Math.Sqrt(ax * ax + ay * ay), lb = Math.Sqrt(bx * bx + by * by); ax /= la; ay /= la; bx /= lb; by /= lb;
                double k = w / (1 + ax * bx + ay * by); r[i] = new PointF(c.X + (float)((ax + bx) * k), c.Y + (float)((ay + by) * k));
            }
            o = new GraphicsPath(FillMode.Winding); o.AddPolygon(r); all[key] = o; return o;
        }
        static Color H(int rgb) { return Color.FromArgb((rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255); }
        static Color HA(int rgb, float a) { return Color.FromArgb((int)(Sim.Clamp(a, 0, 1) * 255), (rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255); }
        static SolidBrush Bh(int rgb) { return B(H(rgb)); }
        static int Dk(int rgb, float k) { return ((int)(((rgb >> 16) & 255) * k + 28 * (1 - k)) << 16) | ((int)(((rgb >> 8) & 255) * k + 14 * (1 - k)) << 8) | (int)((rgb & 255) * k + 30 * (1 - k)); }
        static int Lt(int rgb, float k) { return ((int)(((rgb >> 16) & 255) * (1 - k) + 255 * k) << 16) | ((int)(((rgb >> 8) & 255) * (1 - k) + 255 * k) << 8) | (int)((rgb & 255) * (1 - k) + 255 * k); }
        static Pen Out(int rgb, float w) { return P(HA(Dk(rgb, .52f), .95f), w); }

        const int Skin = 0xFFE0C6, Ink = 0x3A2430;

        // ---- 表情 ----
        // 眼：0 平常 1 笑 2 闭 3 挤成 > < 4 瞪圆 5 眯一只 6 贼溜溜 7 生气 8 难过 9 熏黑后只剩眼白
        static int EyeOf(Pet p)
        {
            if (p.Soot > .5f) return p.Act == Act.Cough ? 3 : 9;
            switch (p.Act) { case Act.Ears: return p.AlarmT > 3 ? 4 : 3; case Act.Light: return 5; case Act.Shake: return 3; case Act.Sleep: return 2; case Act.Cough: return 3; case Act.Laugh: return 1; case Act.Roar: return p.ActT > .3f ? 7 : 2; case Act.Sneak: return 6; case Act.Freeze: return 4; case Act.Sad: return 8; case Act.Flinch: return 3; case Act.Pole: return 3; case Act.Peek: return 4; }
            if (p.State == 2 || p.AlarmT > 0) return 4; if (p.Angry > .25f) return 7; if (p.HappyT > 0 || p.Act == Act.Cheer || p.Act == Act.Clap) return 1; return p.Blink > 0 ? 2 : 0;
        }
        // 嘴：0 微笑 1 张嘴笑 2 小圆嘴 3 波浪 4 撇嘴 5 嚼 6 大吼 7 咧嘴
        static int MouthOf(Pet p)
        {
            if (p.Soot > .5f) return p.Act == Act.Cough ? 2 : 3;
            switch (p.Act) { case Act.Ears: return 3; case Act.Light: return 3; case Act.Laugh: case Act.Cheer: case Act.Clap: return 1; case Act.LookUp: return 1; case Act.Roar: return p.ActT > .3f ? 6 : 4; case Act.Eat: case Act.Crack: return 5; case Act.Sad: return 4; case Act.Freeze: return 2; case Act.Point: return 1; case Act.Think: return 2; case Act.Sneak: return 7; case Act.Shake: case Act.Flinch: case Act.Pole: return 3; case Act.Sleep: return 2; }
            if (p.State == 2 || p.AlarmT > 0) return 2; if (p.Angry > .25f) return 4; if (p.HappyT > 0) return 1; return 0;
        }
        static void EyeAt(Pet p, int k, float x, float y, float r, int side)
        {
            var ink = Bh(Ink);
            switch (k)
            {
                case 1: Curve(P(H(Ink), r * .72f), x - r * 1.15f, y + r * .5f, x, y - r * .7f, x + r * 1.15f, y + r * .5f); return;
                case 2: Curve(P(H(Ink), r * .62f), x - r * 1.05f, y, x, y + r * .45f, x + r * 1.05f, y); return;
                case 3: { float s = side; var q = P(H(Ink), r * .66f); g.DrawLines(q, new[] { new PointF(x - s * r * -.95f, y - r * .85f), new PointF(x - s * r * .75f, y), new PointF(x + s * r * .95f, y + r * .85f) }); return; }
                case 5: if (side < 0) { EyeAt(p, 2, x, y, r, side); return; } break;
                case 9: Oval(B(255, 255, 255, 255), null, x, y, r * 1.45f, r * 1.6f); Oval(ink, null, x + r * .1f, y, r * .42f, r * .42f); return;
            }
            float lx = p.Cur.LookX * r * .28f, ly = p.Cur.LookY * r * .28f;
            if (k == 4) { Oval(B(255, 255, 255, 255), P(H(Ink), r * .3f), x, y, r * 1.5f, r * 1.6f); Oval(ink, null, x + lx * 2, y + ly * 2, r * .72f, r * .76f); Oval(B(255, 255, 255, 255), null, x + lx * 2 - r * .22f, y + ly * 2 - r * .3f, r * .25f, r * .25f); return; }
            Oval(ink, null, x + lx, y + ly, r, r * 1.18f); Oval(B(255, 255, 255, 255), null, x + lx + r * .3f, y + ly - r * .42f, r * .38f, r * .4f); Oval(B(150, 255, 255, 255), null, x + lx - r * .32f, y + ly + r * .46f, r * .2f, r * .2f);
            if (k == 6) { g.FillRectangle(Bh(Skin), x - r * 1.3f, y - r * 1.6f, r * 2.6f, r * 1.1f); Line(P(H(Ink), r * .4f), x - r * 1.2f, y - r * .5f, x + r * 1.2f, y - r * .5f); }
            if (k == 7) Line(P(H(Ink), r * .62f), x - side * r * 1.4f, y - r * 1.25f, x + side * r * 1.2f, y - r * 2.2f);
            if (k == 8) Line(P(H(Ink), r * .5f), x - side * r * 1.1f, y - r * 2.3f, x + side * r * 1.1f, y - r * 1.6f);
        }
        static void MouthAt(Pet p, int k, float x, float y, float w)
        {
            var q = P(H(Ink), w * .24f);
            switch (k)
            {
                case 1: Blob(Bh(0x9C2B36), P(H(Ink), w * .16f), x - w, y - w * .25f, x, y - w * .1f, x + w, y - w * .25f, x + w * .55f, y + w * .75f, x, y + w * .95f, x - w * .55f, y + w * .75f); Oval(Bh(0xF58A8A), null, x, y + w * .6f, w * .42f, w * .26f); break;
                case 2: Oval(Bh(0x7C2430), P(H(Ink), w * .14f), x, y + w * .15f, w * .38f, w * .46f); break;
                case 3: Curve(q, x - w * .9f, y + w * .1f, x - w * .45f, y - w * .2f, x, y + w * .15f, x + w * .45f, y - w * .2f, x + w * .9f, y + w * .1f); break;
                case 4: Curve(q, x - w * .75f, y + w * .35f, x, y - w * .15f, x + w * .75f, y + w * .35f); break;
                case 5: { float m = (float)Math.Sin(p.ActT * 14) * .3f; Oval(Bh(0x7C2430), null, x + m, y + w * .1f, w * .5f, w * (.18f + .16f * Math.Abs(m) * 3)); break; }
                case 7: Blob(B(255, 255, 255, 255), P(H(Ink), w * .18f), x - w, y - w * .15f, x, y + w * .1f, x + w, y - w * .25f, x + w * .4f, y + w * .5f, x - w * .4f, y + w * .5f); break;
                default: Curve(q, x - w * .75f, y - w * .1f, x, y + w * .38f, x + w * .75f, y - w * .1f); break;
            }
        }
        static void Cheeks(float x, float y, float dx, float rx, float ry) { var b = B(120, 255, 120, 110); Oval(b, null, x - dx, y, rx, ry); Oval(b, null, x + dx, y, rx, ry); }
        static void SootOn(Pet p, float x, float y, float rx, float ry)
        {
            if (p.Soot <= .02f) return; var b = B((int)(225 * p.Soot), 48, 42, 50); Oval(b, null, x, y, rx, ry); Oval(b, null, x - rx * .55f, y - ry * .5f, rx * .55f, ry * .5f); Oval(b, null, x + rx * .5f, y + ry * .45f, rx * .5f, ry * .45f);
        }

        // ---- 胳膊、腿 ----
        static void Arm(Pet p, bool front, int sleeve, int cuff, int hand, float w, float handR)
        {
            int k = p.Kind; float sx = front ? Rig.ShX[k] : -Rig.ShX[k], sy = Rig.ShY[k] + 1; var h = p.Hand(front); float dx = h.X - sx, dy = h.Y - sy, d = (float)Math.Sqrt(dx * dx + dy * dy) + .01f, L = Rig.Reach[k] * 1.12f;
            float bend = (float)Math.Sqrt(Math.Max(0, L * L - d * d)) * .42f, side = front ? 1 : -1; if (h.Y < sy - 4) side = -side * -1; float mx = (sx + h.X) / 2 + dy / d * bend * side * (front ? 1 : 1), my = (sy + h.Y) / 2 - dx / d * bend * side + bend * .25f;
            float cx = sx + (h.X - sx) * .84f + (mx - (sx + h.X) / 2) * .42f, cy = sy + (h.Y - sy) * .84f + (my - (sy + h.Y) / 2) * .42f;
            Oval(Bh(hand), Out(hand, 1.5f), h.X, h.Y, handR, handR);
            Curve(P(HA(Dk(sleeve, .52f), .95f), w + 1.7f), sx, sy, mx, my, cx, cy); Curve(P(H(sleeve), w), sx, sy, mx, my, cx, cy);
            if (cuff >= 0) { float nx = h.X - cx, ny = h.Y - cy, nd = (float)Math.Sqrt(nx * nx + ny * ny) + .01f; nx /= nd; ny /= nd; Line(P(H(cuff), 2.9f), cx - ny * w * .46f, cy + nx * w * .46f, cx + ny * w * .46f, cy - nx * w * .46f); }
        }
        static void Legs(Pet p, int pants, int shoe, float spread, float w, float stride, float footRx, float footRy)
        {
            float hip = Rig.Hip[p.Kind] + p.Drop + 2, amp = p.WalkAmp * (p.Gait == 1 ? 1.45f : 1), sit = p.Cur.Sit;
            for (int i = 1; i >= 0; i--)
            {
                float ph = p.Walk + (i == 0 ? 0 : (float)Math.PI), s = i == 0 ? 1 : -1, fx = s * spread + (float)Math.Sin(ph) * stride * amp, lift = Math.Max(0, (float)Math.Cos(ph)) * stride * .62f * amp;
                if (p.State == 2 || (p.State == 0 && !p.Umb)) { fx = s * spread + (float)Math.Sin(ph) * 3; lift = -1.5f + (float)Math.Cos(ph) * 2; }
                if (p.Act == Act.Freeze && i == 1 && sit < .1f) { lift = 7; fx = -spread - 3; }
                fx += sit * (spread * 1.6f + (i == 0 ? 3 : 0)); float fy = -footRy - lift, hx = s * spread * .8f;
                int c = i == 1 ? Dk(pants, .85f) : pants, sc = i == 1 ? Dk(shoe, .85f) : shoe;
                Curve(P(HA(Dk(c, .5f), .95f), w + 1.6f), hx, hip, (hx + fx) / 2 + 1.2f + sit * 2, (hip + fy) / 2 - sit * 3, fx, fy - 1); Curve(P(H(c), w), hx, hip, (hx + fx) / 2 + 1.2f + sit * 2, (hip + fy) / 2 - sit * 3, fx, fy - 1);
                Oval(Bh(sc), Out(sc, 1.5f), fx + footRx * .28f, fy, footRx, footRy);
            }
        }

        // ---- 手里拿的东西 ----
        static void PropIn(Pet p)
        {
            if (p.Prop == Prop.None) return; var h = p.Hand(true); float x = h.X, y = h.Y, t = p.PropT;
            switch (p.Prop)
            {
                case Prop.Tube: { Tube tb = null; foreach (var q in sim.Tubes) if (q.Owner == p) tb = q; TubeArt(x - 3.5f, y + 10.5f, 1f, tb == null ? 0 : tb.Kind, true, 0, 1); break; }
                case Prop.Incense: Line(P(H(0x8A3B2E), 1.2f), x, y, x + 15, y - 5.5f); Line(P(H(0xD8A35A), 1.2f), x, y, x + 6, y - 2.2f); Oval(Bh(0xFFB45A), null, x + 15, y - 5.5f, 1.3f, 1.3f); var iw = p.Upper(x + 15, y - 5.5f); AddHalo(iw.X, iw.Y, 7 * p.U, 0xFF7A2A, .9f, true); break;
                case Prop.Sparkler: Line(P(H(0x9A8F88), .9f), x, y, x + 5, y - 15); break;
                case Prop.Popper: Oval(Bh(0xF6E9D8), Out(0xE8C9A0, 1), x + 1, y - 2, 2.6f, 3); Line(P(H(0xE0B070), 1), x + 1, y - 5, x + 2, y - 7.5f); break;
                case Prop.Packet: Envelope(x + 1, y - 9, 13, 18, .08f, 1); break;
                case Prop.Ingot: IngotArt(x + 1, y - 6, 1); break;
                case Prop.Pole: Line(P(HA(0x4A3A1C, .9f), 3.1f), x - 14, y + 19, x + 46, y - 62); Line(P(H(0xB99A4E), 2f), x - 14, y + 19, x + 46, y - 62); for (int i = 1; i < 5; i++) Line(P(H(0x8A6E30), 2.2f), x - 14 + 60 * i / 5f, y + 19 - 81 * i / 5f, x - 13.3f + 60 * i / 5f, y + 18 - 81 * i / 5f); break;
                case Prop.Seeds: Oval(Bh(0xF2E3C8), Out(0xD8B98A, 1), p.Hand(false).X, p.Hand(false).Y - 2, 4.6f, 3); for (int i = 0; i < 4; i++) Oval(Bh(0x3A3230), null, p.Hand(false).X - 2.6f + i * 1.8f, p.Hand(false).Y - 3.6f - i % 2, .8f, 1.3f); break;
                case Prop.Broom:
                    { float bx = x + 13 + (float)Math.Sin(p.ActT * 5.2f) * 5, by = -3.8f - p.Drop - p.Cur.Lean * bx; var b = p.Hand(false); Line(P(H(0xB8934E), 2.1f), b.X + 1, b.Y - 5, bx, by - 9); Blob(Bh(0xE0B95C), Out(0xE0B95C, 1.3f), bx - 3, by - 11, bx + 3, by - 11, bx + 9, by + 2.4f, bx + 1, by + 3.4f, bx - 6, by + 2.4f); for (int i = 0; i < 3; i++) Line(P(H(0xB58B38), .8f), bx - 2 + i * 2, by - 8, bx - 4 + i * 4.4f, by + 2); break; }
                case Prop.Dumpling: DumplingArt(x + 2.5f, y - 2.5f, .62f, 0); break;
                case Prop.Lantern: { float a = p.Sway * .7f + (float)Math.Sin(p.PropT * 3) * .06f; Line(P(H(0x8A5A34), 1.4f), x - 2, y + 1, x + 12, y - 9); LanternArt(x + 12, y - 9, 7f, a, a * 1.4f, p.Var, 1); var lw = p.Upper(x + 12, y + 1); AddHalo(lw.X, lw.Y, 24 * p.U, 0xFF8A3C, .3f, false); break; }
                case Prop.Money: Envelope(x + 1, y - 5, 12, 16, .3f, 1); break;
            }
        }

        // ================= 小孩和大人共用的一套 =================
        class Cloth { public int Coat, Trim, Pants, Shoe, Cuff; public float ArmW = 7.4f, HandR = 3.5f, LegW = 6.6f; }
        static readonly Cloth[] boyC = { new Cloth { Coat = 0x3B78C9, Trim = 0xFFF3DF, Pants = 0x4A4E6B, Shoe = 0x2E2A38, Cuff = 0xFFF3DF }, new Cloth { Coat = 0x3FA28C, Trim = 0xFFF3DF, Pants = 0x5B4B55, Shoe = 0x2E2A38, Cuff = 0xFFF3DF } };
        static readonly Cloth[] girlC = { new Cloth { Coat = 0xF0718F, Trim = 0xFFFFFF, Pants = 0xB93A55, Shoe = 0xC9283A, Cuff = 0xFFFFFF }, new Cloth { Coat = 0xF39A4A, Trim = 0xFFFFFF, Pants = 0x9A4A3A, Shoe = 0xB43A2E, Cuff = 0xFFFFFF } };
        static readonly Cloth momC = new Cloth { Coat = 0x6E9BC4, Trim = 0xD8454C, Pants = 0x4F5478, Shoe = 0x7A4A4A, Cuff = 0xE8EEF6, ArmW = 6.6f, HandR = 3.4f, LegW = 7.4f };
        static readonly Cloth auntC = new Cloth { Coat = 0x9B3E86, Trim = 0xF4C24F, Pants = 0x3B3547, Shoe = 0x2B2530, Cuff = 0xD9A65E, ArmW = 8.2f, HandR = 3.5f, LegW = 8f };
        static readonly Cloth granC = new Cloth { Coat = 0x7C3346, Trim = 0xE9C27A, Pants = 0x4E5266, Shoe = 0x2F2B36, Cuff = 0xC9A7A7, ArmW = 6.6f, HandR = 3.3f, LegW = 7f };

        static void UpperBegin(Pet p) { float hip = Rig.Hip[p.Kind]; g.TranslateTransform(0, hip + p.Drop); g.RotateTransform(p.Cur.Lean * 57.3f); g.TranslateTransform(0, -hip); }
        static void HeadBegin(Pet p) { float ny = Rig.HeadY[p.Kind] + 11; g.TranslateTransform(0, ny + p.Cur.HeadDY); g.RotateTransform(p.Cur.HeadTilt * 57.3f); g.TranslateTransform(0, -ny); }

        static void Child(Pet p, bool boy)
        {
            var c = (boy ? boyC : girlC)[p.Var % 2]; bool ear = p.Cur.Ear > .45f; var hb = p.Hand(false); bool bFront = !ear && hb.X > -5 && hb.Y < -12 && p.Cur.BX > -.35f;
            Legs(p, c.Pants, c.Shoe, 5.2f, c.LegW, 5.4f, 5f, 3.1f);
            var st = g.Save(); UpperBegin(p);
            if (!bFront && !ear) Arm(p, false, Dk(c.Coat, .86f), c.Cuff, Skin, c.ArmW, c.HandR);
            // 棉袄：鼓鼓的，下摆一圈白毛
            Blob(Bh(c.Coat), Out(c.Coat, 1.9f), -13, -9.5f, -13, -16, -10, -24.5f, -4, -27.5f, 4, -27.5f, 10, -24.5f, 13, -16, 13, -9.5f, 7, -6.6f, 0, -6f, -7, -6.6f);
            Oval(B(46, 255, 255, 255), null, -4, -19, 5, 6.5f);
            Curve(P(HA(Dk(c.Trim, .8f), 1), 5.6f), -11.6f, -8.4f, -5, -6.4f, 2, -6f, 11.6f, -8.4f); Curve(P(H(c.Trim), 4.2f), -11.6f, -8.4f, -5, -6.4f, 2, -6f, 11.6f, -8.4f);
            for (int i = 0; i < 2; i++) { float by = -20.5f + i * 6; Line(P(H(0xFFCE5C), 1.5f), .2f, by, 5.6f, by); Oval(Bh(0xFFCE5C), null, 3, by, 1.5f, 1.5f); }     // 盘扣
            if (bFront) Arm(p, false, Dk(c.Coat, .9f), c.Cuff, Skin, c.ArmW, c.HandR);
            // 围巾（男孩）/ 白毛领（女孩）
            if (boy) { float s = p.Sway * 9; Blob(Bh(0xD42B34), Out(0xD42B34, 1.3f), -9, -27.5f, -10.5f + s * .5f, -21, -13 + s, -15 + Math.Abs(s) * .2f, -8.5f + s, -14.5f, -6 + s * .4f, -21, -4, -27); Blob(Bh(0xE33A40), Out(0xD42B34, 1.3f), -10, -28.5f, 0, -26, 10, -28.5f, 9.5f, -24.5f, 0, -22, -9.5f, -24.5f); }
            else { var q = Cloud(11, 0, -26, 10.5f, 3.4f, 11, .16f); CloudFill(B(255, 255, 255, 255), P(HA(0xC9A9B4, 1), 1.3f), q); }
            var hs = g.Save(); HeadBegin(p); if (boy) BoyHead(p); else GirlHead(p); g.Restore(hs);
            if (ear) Arm(p, false, Dk(c.Coat, .93f), c.Cuff, Skin, c.ArmW, c.HandR);
            if (p.Prop != Prop.Tube) { PropIn(p); Arm(p, true, c.Coat, c.Cuff, Skin, c.ArmW, c.HandR); }
            else { Arm(p, true, c.Coat, c.Cuff, Skin, c.ArmW, c.HandR); PropIn(p); var h = p.Hand(true); Oval(Bh(Skin), Out(Skin, 1.3f), h.X - .5f, h.Y + 3, 3.4f, 3.2f); Oval(Bh(Skin), Out(Skin, 1.3f), h.X - 7, h.Y + 1, 3f, 2.8f); }
            g.Restore(st);
        }
        static void Face(Pet p, float cx, float cy, float rx, float ry, float eyeDx, float eyeR, float mouthY, float mouthW, bool cheeks)
        {
            float lx = 2.0f + p.Cur.LookX * 2.4f, ly = p.Cur.LookY * 2.2f; int e = EyeOf(p);
            SootOn(p, cx, cy + 1, rx * .92f, ry * .85f);
            if (cheeks && p.Soot < .5f) Cheeks(cx + lx * .8f, cy + ry * .38f + ly * .6f, eyeDx * 1.42f, 2.7f, 1.8f);
            EyeAt(p, e, cx - eyeDx + lx, cy + ly, eyeR, -1); EyeAt(p, e, cx + eyeDx + lx, cy + ly, eyeR, 1);
            MouthAt(p, MouthOf(p), cx + lx * 1.05f, cy + mouthY + ly * .8f, mouthW);
        }
        static void BoyHead(Pet p)      // 虎头帽
        {
            const int hat = 0xF9B233; float s = p.Sway * 5;
            for (int i = -1; i <= 1; i += 2) { Oval(Bh(hat), Out(hat, 1.7f), i * 10.5f, -52.5f, 5, 5); Oval(Bh(0xFFE3B0), null, i * 10.5f, -52, 2.7f, 2.7f); }
            Oval(Bh(hat), Out(hat, 1.9f), 0, -40.5f, 16.2f, 15f);
            Oval(Bh(Skin), null, .8f, -36.6f, 13f, 10.4f);
            Curve(P(H(0xFFF8EA), 3.2f), -12.4f, -37, -9.6f, -43.6f, .8f, -46.4f, 11.2f, -43.6f, 14f, -37);
            var k = P(H(0x6B3A1E), 1.35f); float hx = 1.6f + p.Cur.LookX; Line(k, hx - 3.4f, -53, hx + 3.4f, -53); Line(k, hx - 2.8f, -50.6f, hx + 2.8f, -50.6f); Line(k, hx - 3.8f, -48.2f, hx + 3.8f, -48.2f); Line(k, hx, -53, hx, -48.2f);
            for (int i = -1; i <= 1; i += 2) { Line(k, i * 13.6f, -46.5f, i * 10.8f, -46.9f); Line(k, i * 14.8f, -42.6f, i * 12.4f, -43); Line(P(H(0xD42B34), 1f), i * 13.2f, -31, i * 13.6f + s, -25.5f); Oval(Bh(0xE33A40), Out(0xD42B34, 1), i * 13.6f + s, -24, 2.5f, 2.5f); }
            Face(p, .6f, -37.2f, 12.6f, 10, 5.6f, 2.15f, 5.2f, 2.7f, true);
        }
        static void GirlHead(Pet p)     // 两个小丸子头 + 红头绳
        {
            const int hair = 0x43302F; float s = p.Sway * 5;
            for (int i = -1; i <= 1; i += 2)
            {
                Oval(Bh(hair), Out(hair, 1.4f), i * 11.4f, -52, 5.8f, 5.6f); Oval(Bh(0x5E4745), null, i * 11.4f - 1.4f, -53.6f, 2, 1.6f);
                Line(P(H(0xE33A40), 1.3f), i * 12.4f, -47.4f, i * 17.4f + s, -37.5f); Line(P(H(0xE33A40), 1.3f), i * 12.4f, -47.4f, i * 19.6f + s, -40.5f); Oval(Bh(0xE33A40), Out(0xD42B34, 1), i * 11.2f, -47.4f, 3.4f, 1.9f); Oval(Bh(0xFFCE5C), null, i * 11.2f, -47.4f, 1.1f, 1.1f);
            }
            Oval(Bh(hair), Out(hair, 1.8f), 0, -40, 15.6f, 14.4f); Oval(Bh(Skin), null, 1, -37, 13f, 11);
            Blob(Bh(hair), null, -14.4f, -39, -13.6f, -48, -5, -53.6f, 6, -53.4f, 14.4f, -47, 15, -38.6f, 11.6f, -42.6f, 7, -44.4f, 2.4f, -42.8f, -3, -44.6f, -8, -42.6f, -11.8f, -40);
            Oval(B(60, 255, 255, 255), null, -4.4f, -49.6f, 4.6f, 1.7f);
            Face(p, .8f, -36.4f, 12.8f, 10, 5.7f, 2.25f, 5, 2.5f, true);
            if (EyeOf(p) == 0) for (int i = -1; i <= 1; i += 2) { float ex = .8f + i * 5.7f + 2 + p.Cur.LookX * 2.4f, ey = -38.4f + p.Cur.LookY * 2.2f; Line(P(H(Ink), .8f), ex + i * 1.9f, ey + 1.1f, ex + i * 3.1f, ey + .7f); }
        }

        // ================= 小羊 =================
        static void SheepArt(Pet p)
        {
            int wool = p.Var == 0 ? 0xFFF8EC : 0xF3E4CF; const int hoof = 0x5B4038, face = 0xFFE2C4; bool ear = p.Cur.Ear > .45f;
            if (p.Fluff > .03f && p.Fluff > .6f) { FluffBall(p, wool); return; }
            Legs(p, 0x6B4C42, hoof, 5.4f, 5f, 4.6f, 4f, 2.8f);
            var st = g.Save(); UpperBegin(p);
            if (!ear) Arm(p, false, Dk(wool, .9f), -1, hoof, 6.8f, 3.1f);
            var body = Cloud(1, 0, -17, 13.2f, 11, 10, .13f); CloudFill(Bh(wool), Out(0xC9A98C, 1.9f), body);
            var cur = P(HA(0xD9BFA0, .8f), 1.1f); Curve(cur, -8, -13, -5.6f, -10.6f, -3, -13); Curve(cur, 2, -10.4f, 4.4f, -8, 7, -10.4f); Curve(cur, -10, -20, -7.6f, -17.6f, -5, -20);
            float s = p.Sway * 8; Blob(Bh(0xD42B34), Out(0xD42B34, 1.3f), -6, -24, -10 + s * .5f, -18, -13 + s, -11.6f, -8 + s, -11, -5.5f + s * .4f, -17, -2, -23);
            var hs = g.Save(); HeadBegin(p);
            // 羊角 → 毛 → 脸 → 刘海
            var cap = Cloud(2, 0, -36, 12.4f, 10.4f, 9, .14f); CloudFill(Bh(wool), Out(0xC9A98C, 1.9f), cap);
            for (int i = -1; i <= 1; i += 2) { g.TranslateTransform(i * 11.5f, -30.5f); float ea = i * (24 + p.Sway * 26 + (p.HappyT > 0 ? (float)Math.Sin(p.ActT * 12) * 8 : 0)); g.RotateTransform(ea); Oval(Bh(face), Out(face, 1.5f), i * 4.6f, 0, 5.6f, 2.9f); Oval(Bh(0xFFB9AE), null, i * 4.8f, .3f, 3.4f, 1.4f); g.RotateTransform(-ea); g.TranslateTransform(-i * 11.5f, 30.5f); }
            Oval(Bh(face), Out(face, 1.5f), 1.6f, -30.6f, 9.6f, 9.2f);
            Face(p, 1f, -32, 9, 8, 4.5f, 1.95f, 5.4f, 2f, true);
            float nx = 3f + p.Cur.LookX * 2.6f, ny = -28.6f + p.Cur.LookY * 1.8f; if (p.Soot < .5f) Oval(Bh(0xE58F86), null, nx, ny, 1.5f, 1f);
            for (int i = -1; i <= 1; i += 2) Horn(i * 9.8f, -40.6f, i, 7.2f, 0xE3A24C);
            var fr = Cloud(3, 1.4f, -40.4f, 5.8f, 3.6f, 6, .2f); CloudFill(Bh(wool), P(HA(0xC9A98C, .9f), 1.2f), fr);
            g.Restore(hs);
            Blob(Bh(0xE33A40), Out(0xD42B34, 1.3f), -9.5f, -24.4f, 0, -22, 9.8f, -24.4f, 9, -20.4f, 0, -18, -9, -20.4f); float b = p.Sway * 3; Oval(Bh(0xFFCB4D), Out(0xE09A2A, 1.2f), 3 + b, -17, 2.9f, 2.9f); Line(P(H(0x8A5A1C), .9f), 1.4f + b, -16.4f, 4.6f + b, -16.4f);
            if (ear) Arm(p, false, Dk(wool, .95f), -1, hoof, 6.8f, 3.1f);
            PropIn(p); Arm(p, true, wool, -1, hoof, 6.8f, 3.1f);
            if (p.Prop == Prop.Tube) PropIn(p);
            g.Restore(st);
        }
        static void Horn(float x, float y, int s, float r, int rgb)      // 盘起来的羊角
        {
            var pt = new float[22]; for (int i = 0; i < 11; i++) { double a = -2.5 + i * .52, q = r * (1 - i * .072); pt[i * 2] = x + s * (float)(Math.Cos(a) * q * .8 + 2.4); pt[i * 2 + 1] = y + (float)(Math.Sin(a) * q * .82) + 3; }
            Curve(P(H(Dk(rgb, .55f)), 5.6f), pt); Curve(P(H(rgb), 3.9f), pt); for (int i = 1; i < 9; i += 2) { float ax = pt[i * 2], ay = pt[i * 2 + 1], cx = x + s * 2.4f, cy = y + 3, d = (float)Math.Sqrt(Sim.D2(ax, ay, cx, cy)) + .01f, ux = (ax - cx) / d, uy = (ay - cy) / d; Line(P(HA(Dk(rgb, .6f), .75f), .9f), ax - ux * 1.7f, ay - uy * 1.7f, ax + ux * 1.7f, ay + uy * 1.7f); }
        }
        static void FluffBall(Pet p, int wool)
        {
            float k = p.Fluff, w = 1 + .05f * (float)Math.Sin(p.ActT * 9); var st = g.Save(); g.TranslateTransform(0, -22); g.ScaleTransform(k * w, k / w); g.TranslateTransform(0, 22);
            CloudFill(Bh(wool), Out(0xC9A98C, 1.9f), Cloud(4, 0, -23, 23, 21, 15, .12f)); var cur = P(HA(0xD9BFA0, .8f), 1.2f); for (int i = 0; i < 6; i++) { double a = i * 1.05; float x = (float)Math.Cos(a) * 14, y = -23 + (float)Math.Sin(a) * 13; Curve(cur, x - 3, y, x, y + 2.6f, x + 3, y); }
            EyeAt(p, 4, -3, -25, 2, -1); EyeAt(p, 4, 6, -25, 2, 1); Oval(Bh(0xE58F86), null, 1.8f, -20.4f, 1.6f, 1.1f); g.Restore(st);
        }

        // ================= 大人 =================
        static void Grown(Pet p)
        {
            var c = p.Kind == 5 ? momC : (p.Kind == 6 ? auntC : granC); bool ear = p.Cur.Ear > .45f; float sh = Rig.ShY[p.Kind], hip = Rig.Hip[p.Kind], wd = p.Kind == 6 ? 15.5f : 12.6f; var hb = p.Hand(false); bool bFront = !ear && hb.X > -4 && p.Cur.BX > -.35f && hb.Y < hip + 4;
            if (p.Kind == 6 && p.Cur.Sit > .1f) { float sy = hip + p.Drop + 4; Line(P(H(0x8A2A2A), 2.6f), -8, sy + 2, -10, -1); Line(P(H(0x8A2A2A), 2.6f), 6, sy + 2, 8, -1); Oval(Bh(0xD8454C), Out(0xC0303A, 1.4f), -1, sy + 1, 12, 3); }      // 小板凳
            Legs(p, c.Pants, c.Shoe, 5.4f, c.LegW, 8f, 5.4f, 3.1f);
            var st = g.Save(); UpperBegin(p);
            if (!bFront && !ear) Arm(p, false, Dk(c.Coat, .86f), c.Cuff, Skin, c.ArmW, c.HandR);
            Blob(Bh(c.Coat), Out(c.Coat, 1.9f), -wd, hip + 6, -wd * .98f, hip - 6, -wd * .8f, sh + 1, -4, sh - 4, 4, sh - 4, wd * .8f, sh + 1, wd * .98f, hip - 6, wd, hip + 6, 0, hip + 8);
            if (p.Kind == 5)       // 妈妈：红围裙
            {
                Blob(Bh(0xD8454C), Out(0xD8454C, 1.2f), -7.6f, sh + 7, 8, sh + 7, 11.6f, hip - 4, 12, hip + 9, 0, hip + 11, -11.4f, hip + 9, -11, hip - 4); Curve(P(H(0xD8454C), 1.6f), -6, sh + 7, -4, sh - 3); Curve(P(H(0xD8454C), 1.6f), 6.4f, sh + 7, 4.6f, sh - 3);
                Oval(Bh(0xFFD56A), null, .6f, hip - 3, 4.6f, 4.6f); Line(P(H(0xC93A40), 1.1f), -1.6f, hip - 4.4f, 2.8f, hip - 4.4f); Line(P(H(0xC93A40), 1.1f), .6f, hip - 6, .6f, hip); Line(P(H(0xC93A40), 1.1f), -1.8f, hip - 1.6f, 3, hip - 1.6f);
            }
            else if (p.Kind == 6)  // 大姨：毛领、金扣子、金链子
            {
                for (int i = 0; i < 3; i++) Oval(Bh(0xF4C24F), null, 1.4f, sh + 7 + i * 7, 1.7f, 1.7f); CloudFill(Bh(0xD9A65E), Out(0xB98238, 1.3f), Cloud(12, 0, -40, 12, 4, 10, .16f)); for (int i = 0; i < 6; i++) Oval(Bh(0x7A4E22), null, -8.6f + i * 3.5f, -40 + (i % 2) * 2.2f - 1, .9f, 1.1f); Curve(P(H(0xFFD95E), 1.5f), -5, -37, 1, -32.6f, 7, -37);
            }
            else { for (int i = 0; i < 7; i++) Oval(Bh(i % 2 == 0 ? 0xE9A0A8 : 0xF0C878), null, -8 + (i * 5.3f) % 17, sh + 5 + (i * 7.1f) % 19, 1.3f, 1.3f); Line(P(H(c.Trim), 1.4f), 1, sh - 2, 1, hip + 6); }
            if (bFront) Arm(p, false, Dk(c.Coat, .9f), c.Cuff, Skin, c.ArmW, c.HandR);
            var hs = g.Save(); HeadBegin(p); float hy = Rig.HeadY[p.Kind];
            if (p.Kind == 5)
            {
                const int hair = 0x4A342F; Oval(Bh(hair), Out(hair, 1.6f), -9.5f, hy - 9.5f, 6, 5.6f); Oval(Bh(hair), Out(hair, 1.8f), -.4f, hy - 1.4f, 13.4f, 13); Oval(Bh(Skin), null, 1.2f, hy + 1, 11, 10.4f);
                Blob(Bh(hair), null, -12.8f, hy + 1, -11, hy - 9, -2, hy - 13.6f, 8, hy - 11.6f, 12.8f, hy - 2, 9, hy - 6.4f, 3, hy - 7.6f, -3, hy - 6, -9, hy - 3); Oval(Bh(0xE33A40), null, -6.4f, hy - 8.4f, 2, 2.6f); Face(p, .8f, hy + 1.4f, 10.4f, 9, 4.6f, 1.8f, 5, 2.3f, true);
            }
            else if (p.Kind == 6)
            {
                CloudFill(Bh(0x5A3344), Out(0x5A3344, 1.7f), Cloud(13, -.4f, hy - 2.4f, 15, 13.4f, 12, .13f)); var cu = P(HA(0x87506A, .9f), 1.2f); for (int i = 0; i < 5; i++) { double a = 3.5 + i * .62; float x = (float)Math.Cos(a) * 11.4f, y = hy - 2 + (float)Math.Sin(a) * 10.6f; Curve(cu, x - 2.4f, y, x, y - 2, x + 2.4f, y); }
                Oval(Bh(Skin), null, 1, hy + 2, 10.8f, 9.8f); Face(p, .7f, hy + 1.6f, 10, 9, 4.6f, 1.8f, 5, 2.6f, true); if (MouthOf(p) == 0) { float lx = 2.8f + p.Cur.LookX * 2.5f; Curve(P(H(0xD0303C), 1.5f), lx - 2, hy + 6.4f + p.Cur.LookY * 1.8f, lx, hy + 7.6f + p.Cur.LookY * 1.8f, lx + 2, hy + 6.4f + p.Cur.LookY * 1.8f); }
                for (int i = -1; i <= 1; i += 2) Oval(Bh(0xFFD95E), null, i * 11.4f + p.Sway * 2, hy + 7.6f, 1.6f, 1.9f);
            }
            else
            {
                const int hair = 0xDAD7DE; Oval(Bh(hair), Out(0xA9A4B4, 1.5f), -7.4f, hy - 11, 5.4f, 5); Oval(Bh(hair), Out(0xA9A4B4, 1.7f), -.4f, hy - 1.2f, 13.2f, 12.6f); Oval(Bh(Skin), null, 1.2f, hy + 1.4f, 11, 10); Blob(Bh(hair), null, -12.6f, hy + 1, -10.6f, hy - 9, -1, hy - 13.2f, 8, hy - 11, 12.6f, hy - 2, 7, hy - 6.8f, 1, hy - 8.4f, -7, hy - 5.4f);
                Face(p, .8f, hy + 1.8f, 10.4f, 9, 4.6f, 1.6f, 5, 2.2f, true); float lx = 2.8f + p.Cur.LookX * 2.4f, ly = hy + 1.8f + p.Cur.LookY * 2.2f; var gl = P(H(0x8A7A5A), .9f); g.DrawEllipse(gl, lx - 4.6f - 3.4f, ly - 3.4f, 6.8f, 6.8f); g.DrawEllipse(gl, lx + 4.6f - 3.4f, ly - 3.4f, 6.8f, 6.8f); Line(gl, lx - 1.2f, ly, lx + 1.2f, ly);
            }
            g.Restore(hs);
            if (ear) Arm(p, false, c.Coat, c.Cuff, Skin, c.ArmW, c.HandR);
            PropIn(p); Arm(p, true, c.Coat, c.Cuff, Skin, c.ArmW, c.HandR); g.Restore(st);
        }

        // ================= 财神：踩着祥云 =================
        static void Caishen(Pet p, float t)
        {
            const int robe = 0xD4252F, gold = 0xFFC94A; float hy = Rig.HeadY[4], sh = Rig.ShY[4];
            var st = g.Save(); g.TranslateTransform(0, (float)Math.Sin(t * 2.1f) * 1.2f);
            Curve(P(HA(0xFFD98A, .8f), 3f), -26, 4, -44, 0 + (float)Math.Sin(t * 3) * 2, -62, 5, -80, 1); Curve(P(HA(0xFFD98A, .5f), 2f), -24, 10, -42, 8, -58, 12 + (float)Math.Sin(t * 3 + 1) * 2, -70, 9);
            CloudFill(Bh(0xFFF0D2), Out(0xE2A85A, 1.9f), Cloud(21, 0, 3, 33, 9.4f, 11, .22f)); var sw = P(H(0xEDB45E), 1.6f);
            for (int i = -1; i <= 1; i++) { float x = i * 19, y = 4 + Math.Abs(i) * 1.5f; Curve(sw, x + 5, y + 2, x - 4, y + 3, x - 5, y - 3, x + 1, y - 4.6f, x + 3, y - .6f, x - .6f, y); }
            UpperBegin(p); Arm(p, false, Dk(robe, .86f), gold, Skin, 10, 3.5f);
            Blob(Bh(robe), Out(robe, 1.9f), -16, 1, -15, hy + 38, -11, sh, -4, sh - 4, 4, sh - 4, 11, sh, 15, hy + 38, 17, 1, 0, 4); Curve(P(H(gold), 2.6f), -15, -.6f, 0, 2.2f, 16, -.6f); Curve(P(H(gold), 3.4f), -13.8f, -23.4f, 0, -20.6f, 14, -23.4f); Oval(Bh(0xFFE9A8), Out(0xE09A2A, 1), .8f, -21, 4, 3.6f); Line(P(H(gold), 2f), 1, -17, 1, 0);
            Oval(Bh(gold), null, .6f, -32, 5, 5); Curve(P(H(robe), 1.1f), -2, -32, .6f, -34.4f, 3.2f, -32, .6f, -29.6f);
            var hs = g.Save(); HeadBegin(p); const int hat = 0x2D2330; float wg = (float)Math.Sin(t * 5) * 6 + p.Sway * 14;
            for (int i = -1; i <= 1; i += 2) { var ws = g.Save(); g.TranslateTransform(i * 10, hy - 8); g.RotateTransform(i * (-8 + wg)); Oval(Bh(hat), P(H(gold), 1.5f), i * 11, 0, 9.4f, 3.5f); Oval(Bh(gold), null, i * 15, 0, 1.6f, 1.6f); g.Restore(ws); }
            Oval(Bh(Skin), Out(Skin, 1.7f), 0, hy + 1, 12.4f, 11.4f); Blob(Bh(hat), Out(hat, 1.4f), -12.6f, hy - 4, -12, hy - 11, -7.4f, hy - 12, -6.6f, hy - 19, 0, hy - 21, 6.8f, hy - 19, 7.6f, hy - 12, 12, hy - 11, 12.6f, hy - 4, 0, hy - 6.4f); Curve(P(H(gold), 2.2f), -12, hy - 5.4f, 0, hy - 7.8f, 12, hy - 5.4f); Oval(Bh(0xE33A40), P(H(gold), 1.3f), 1.4f, hy - 13, 3.2f, 3.2f);
            float bw = (float)Math.Sin(t * 2.6f) * 1.4f + p.Sway * 6, lk = 2 + p.Cur.LookX * 2.4f; Blob(Bh(0x352A35), null, -8 + lk * .4f, hy + 5, 0 + lk, hy + 7, 9 + lk * .4f, hy + 5, 7.6f + bw * .5f, hy + 15, 2 + bw, hy + 25, -4.6f + bw * .5f, hy + 15);
            Face(p, 0, hy + .6f, 11, 10, 4.8f, 1.8f, 4.6f, 2.6f, true); Curve(P(H(0x352A35), 1.8f), lk - .4f, hy + 4.2f, lk - 5, hy + 4.6f, lk - 8.4f, hy + 8.6f); Curve(P(H(0x352A35), 1.8f), lk + .6f, hy + 4.2f, lk + 5, hy + 4.6f, lk + 8.4f, hy + 8.6f);
            g.Restore(hs);
            var h = p.Hand(true); IngotArt(h.X + 2, h.Y - 6, 1.15f); Arm(p, true, robe, gold, Skin, 10, 3.5f); g.Restore(st);
        }

        // ================= 年兽：又凶又萌 =================
        static void Mane(float cx, float cy, float r, int n, float len, float t, int rgb, double a0, double a1)
        {
            var pt = new List<PointF>(); for (int i = 0; i <= n * 2; i++) { double a = a0 + (a1 - a0) * i / (n * 2.0); float w = (i & 1) == 1 ? r + len + (float)Math.Sin(t * 4 + i * 1.3f) * 1.5f : r; double sk = (i & 1) == 1 ? .07 * Math.Sin(t * 3 + i) : 0; pt.Add(new PointF(cx + (float)Math.Cos(a + sk) * w, cy + (float)Math.Sin(a + sk) * w)); }
            gp.Reset(); gp.FillMode = FillMode.Winding; gp.AddClosedCurve(pt.ToArray(), .32f); g.DrawPath(Out(rgb, 2.2f), gp); g.FillPath(Bh(rgb), gp);
        }
        static void Nian(Pet p, float t)
        {
            const int fur = 0x6E63D6, belly = 0xBDB6F7, mane = 0xFF9A3C, gold = 0xFFD25A; bool ear = p.Cur.Ear > .45f; float hy = Rig.HeadY[3], sh = Rig.ShY[3];
            // 尾巴：一团火苗
            var ts = g.Save(); g.TranslateTransform(-19, -16 + p.Drop); g.RotateTransform((float)Math.Sin(t * 3.4f) * 11 + p.Sway * 24 - (ear ? 25 : 0)); Curve(P(H(Dk(fur, .55f)), 8.4f), 2, 2, -10, 0, -16, -10); Curve(P(H(fur), 6.4f), 2, 2, -10, 0, -16, -10); Blob(Bh(mane), Out(mane, 1.7f), -11, -11, -21, -8, -26, -17, -20, -21, -20, -31, -12.5f, -24, -8, -18); Blob(Bh(gold), null, -13.4f, -13, -19.6f, -13, -21, -18.6f, -16.6f, -24, -11.6f, -18); g.Restore(ts);
            Legs(p, fur, Dk(fur, .8f), 11, 13, 8.4f, 9.4f, 5); float amp = p.WalkAmp * (p.Gait == 1 ? 1.45f : 1);
            for (int i = 1; i >= 0; i--) { float ph = p.Walk + (i == 0 ? 0 : (float)Math.PI), fx = (i == 0 ? 11 : -11) + (float)Math.Sin(ph) * 8.4f * amp + p.Cur.Sit * (17.6f + (i == 0 ? 3 : 0)), lf = Math.Max(0, (float)Math.Cos(ph)) * 5.2f * amp; if (p.Act == Act.Freeze && i == 1) { lf = 7; fx = -14; } if (p.State == 2) continue; for (int k = 0; k < 3; k++) Oval(B(255, 255, 250, 235), null, fx + 5 + k * 3.2f, -2.4f - lf, 1.5f, 1.9f); }
            var st = g.Save(); UpperBegin(p); if (!ear) Arm(p, false, Dk(fur, .86f), -1, Dk(fur, .8f), 11.5f, 6);
            Blob(Bh(fur), Out(fur, 2.3f), -23, -14, -24, -27, -19, -41, 0, -46, 19, -41, 24, -27, 23, -14, 12, -7.4f, 0, -6.4f, -12, -7.4f); Oval(Bh(belly), null, 3.6f, -23, 14.4f, 14.6f); var bl = P(HA(0x9188E6, .8f), 1.4f); for (int i = 0; i < 3; i++) Curve(bl, -5 + i * 1.2f, -29 + i * 7.6f, 3.6f, -26.6f + i * 7.6f, 12.6f - i * 1.2f, -29 + i * 7.6f);
            if (p.Tame) { float s = p.Sway * 10; Blob(Bh(0xD42B34), Out(0xD42B34, 1.6f), -12, -39, -20 + s * .5f, -30, -25 + s, -19, -16 + s, -18, -11 + s * .4f, -29, -5, -37); }
            var hs = g.Save(); HeadBegin(p); float cy = hy;
            Mane(0, cy + 1, 25, 11, 9.6f, t, mane, -Math.PI * 1.32f, Math.PI * .32f); Mane(0, cy, 23, 9, 5.4f, t + 2, gold, -Math.PI * 1.2f, Math.PI * .2f);
            for (int i = -1; i <= 1; i += 2) { Blob(Bh(fur), Out(fur, 1.9f), i * 14, cy - 15, i * 24, cy - 26, i * 26, cy - 15, i * 20, cy - 7); Blob(Bh(0xF6A9C0), null, i * 17, cy - 14.4f, i * 22.6f, cy - 21, i * 23.4f, cy - 14.6f, i * 19.6f, cy - 10); }
            Oval(Bh(fur), Out(fur, 2.3f), 0, cy, 24, 20.4f); Blob(Bh(gold), Out(0xE09A2A, 1.7f), -4.6f, cy - 18, -2.4f, cy - 29, 3.6f, cy - 37, 5, cy - 28, 5.6f, cy - 18, .6f, cy - 15.6f); Line(P(H(0xE09A2A), 1.4f), -2.6f, cy - 24, 4.4f, cy - 25); Line(P(H(0xE09A2A), 1.4f), -.8f, cy - 30, 4, cy - 31);
            float lx = 3.4f + p.Cur.LookX * 3.2f, ly = p.Cur.LookY * 2.8f; int e = EyeOf(p); bool roar = MouthOf(p) == 6;
            Oval(Bh(belly), null, lx * 1.2f, cy + 9 + ly * .7f, 15.4f, 9.6f);
            if (e == 1 || e == 2 || e == 3) { EyeAt(p, e, -9 + lx, cy - 3 + ly, 3.4f, -1); EyeAt(p, e, 9 + lx, cy - 3 + ly, 3.4f, 1); }
            else for (int i = -1; i <= 1; i += 2)
            {
                float ex = i * 9 + lx, ey = cy - 3.4f + ly, big = e == 4 ? 1.12f : 1; Oval(Bh(0xFFF7DC), P(H(Ink), 1.3f), ex, ey, 6.6f * big, 7f * big); float px = ex + p.Cur.LookX * 2.6f, py = ey + p.Cur.LookY * 2.6f, pr = e == 4 ? 2.4f : 3.9f; Oval(Bh(0xF6B52E), null, px, py, pr + 1.2f, pr + 1.2f); Oval(Bh(Ink), null, px, py, pr, pr); Oval(B(255, 255, 255, 255), null, px + pr * .32f, py - pr * .42f, pr * .38f, pr * .4f);
                if (e == 6) { Blob(Bh(fur), null, ex - 8, ey - 8.6f, ex + 8, ey - 8.6f, ex + 7.4f, ey - 1.8f, ex - 7.4f, ey - 1.8f); Line(P(H(Ink), 1.6f), ex - 7, ey - 1.6f, ex + 7, ey - 1.6f); }
                float br = e == 7 ? 4 : (e == 8 || p.Act == Act.Ears ? -3.4f : (e == 6 ? 1 : 1.6f)); Curve(P(H(mane), 4f), ex - i * 7, ey - 9.4f + br, ex, ey - 11.6f, ex + i * 7, ey - 9.4f - br);
            }
            Cheeks(lx, cy + 6 + ly, 15.4f, 3.6f, 2.3f); Blob(Bh(0xE8566A), Out(0xC23A52, 1.2f), lx * 1.3f - 4.4f, cy + 3.4f + ly, lx * 1.3f, cy + 2.2f + ly, lx * 1.3f + 4.4f, cy + 3.4f + ly, lx * 1.3f, cy + 7.4f + ly);
            float mx = lx * 1.2f, my = cy + 10.4f + ly;
            if (roar) { Blob(Bh(0x8E2038), P(H(Ink), 1.5f), mx - 11.4f, my - 1, mx, my - 2.6f, mx + 11.4f, my - 1, mx + 8, my + 9, mx, my + 11.4f, mx - 8, my + 9); Oval(Bh(0xF58A8A), null, mx, my + 7.4f, 5.6f, 3); }
            else if (e == 3 || p.Act == Act.Ears) Curve(P(H(Ink), 1.7f), mx - 8, my + 2.4f, mx - 4, my, mx, my + 2.8f, mx + 4, my, mx + 8, my + 2.4f);
            else if (MouthOf(p) == 1 || p.Act == Act.Eat) { float o = p.Act == Act.Eat ? .4f + .6f * Math.Abs((float)Math.Sin(p.ActT * 8)) : 1; Blob(Bh(0x8E2038), P(H(Ink), 1.4f), mx - 8, my - .6f, mx, my + .4f, mx + 8, my - .6f, mx + 4.6f, my + 5.4f * o, mx, my + 7 * o, mx - 4.6f, my + 5.4f * o); Oval(Bh(0xF58A8A), null, mx, my + 4.4f * o, 3.4f, 1.8f * o); }
            else Curve(P(H(Ink), 1.7f), mx - 8, my + .4f, mx - 4, my + 2.6f, mx, my + 1, mx + 4, my + 2.6f, mx + 8, my + .4f);
            for (int i = -1; i <= 1; i += 2) { float fx = mx + i * 6.4f, fy = my + (roar ? -.6f : 1.2f); Poly(B(255, 255, 255, 250), fx - 1.9f, fy, fx + 1.9f, fy, fx + i * .4f, fy + (roar ? 5 : 3.8f)); }       // 两颗小獠牙
            g.Restore(hs);
            if (p.Tame) { Blob(Bh(0xE33A40), Out(0xD42B34, 1.6f), -18, -39, 0, -34, 18.6f, -39, 17.6f, -32.6f, 0, -28, -17, -32.6f); Oval(Bh(0xFFCB4D), Out(0xE09A2A, 1.4f), 4 + p.Sway * 4, -27, 4, 4); }
            if (ear) Arm(p, false, Dk(fur, .93f), -1, Dk(fur, .85f), 11.5f, 6.4f);
            PropIn(p); Arm(p, true, fur, -1, Dk(fur, .85f), 11.5f, 6.4f); g.Restore(st);
        }

        // ================= 舞狮：两个人顶着一头狮子 =================
        static void Lion(Pet p, float t)
        {
            const int red = 0xE0303A, gold = 0xFFC94A; float w = p.Walk, amp = Math.Max(p.WalkAmp, .15f), bob = Math.Abs((float)Math.Sin(w)) * 3 * amp, cr = p.Cur.Crouch * 12, shake = p.Act == Act.Shake ? (float)Math.Sin(p.ActT * 26) : 0, rear = p.Act == Act.Cheer || p.Act == Act.Proud ? 1 : 0;
            for (int i = 0; i < 4; i++) { float bx = i < 2 ? -40 : 22, ph = w + i * 1.57f, fx = bx + (i % 2 == 0 ? 7 : -7) + (float)Math.Sin(ph) * 7 * amp, lf = Math.Max(0, (float)Math.Cos(ph)) * 5 * amp; int c = i % 2 == 0 ? 0xF2B23A : 0xD9942A; Line(P(H(Dk(c, .55f)), 9), bx + (i % 2 == 0 ? 6 : -6), -24, fx, -5 - lf); Line(P(H(c), 7), bx + (i % 2 == 0 ? 6 : -6), -24, fx, -5 - lf); CloudFill(B(255, 255, 255, 255), P(H(0xC9A98C), 1), CloudAt(31, fx, -8.4f - lf, 5, 2.4f, 7, .2f)); Oval(Bh(0x2E2A38), null, fx + 2, -3 - lf, 6, 3); }
            // 身子
            Blob(Bh(red), Out(red, 2.2f), -58, -22 + bob, -56, -44 + bob + cr, -36, -52 + bob + cr, -6, -48 - bob + cr, 20, -52 + bob + cr, 30, -34, 24, -17, 2, -20 + bob, -26, -16 - bob, -48, -14); for (int i = 0; i < 6; i++) { float x = -50 + i * 13; Curve(P(H(gold), 2.4f), x, -46 + (i % 2) * 2 + bob + cr, x + 4, -34, x + 1, -20); CloudFill(Bh(0xFFF3DF), null, CloudAt(32, x + 4, -16.6f, 5.6f, 2.8f, 7, .22f)); }
            var tl = g.Save(); g.TranslateTransform(-57, -40 + bob + cr); g.RotateTransform((float)Math.Sin(t * 9) * 18); Blob(Bh(gold), Out(0xE09A2A, 1.6f), 2, 0, -9, -4, -14, -15, -6, -13, -3, -20, 3, -8); g.Restore(tl);
            // 头
            var st = g.Save(); g.TranslateTransform(36, -46 + cr - bob - rear * 7); g.RotateTransform(shake * 13 + (float)Math.Sin(w * .9f) * 5 - rear * 14); 
            CloudFill(Bh(0xFFF3DF), Out(0xE0B060, 2), Cloud(33, 0, 0, 27, 25, 13, .13f)); Oval(Bh(red), Out(red, 1.8f), 1, 0, 23, 20.4f); Blob(Bh(gold), Out(0xE09A2A, 1.4f), -4, -18, 1, -31, 6, -18); Oval(Bh(0xE0303A), P(H(gold), 1.4f), 1, -30, 4, 4); Oval(Bh(0xEAF4FF), P(H(gold), 1.6f), 1.4f, -11.6f, 4.6f, 4.6f);
            for (int i = -1; i <= 1; i += 2) { CloudFill(Bh(0xFFF3DF), null, CloudAt(34, i * 10 + 3, -8, 8.6f, 8, 8, .16f)); float lid = p.Blink > 0 || (p.Act == Act.Proud && Math.Sin(t * 8) > .4) ? 1 : 0; Oval(B(255, 255, 255, 255), P(H(Ink), 1.2f), i * 10 + 3, -8, 6.2f, 6.6f); Oval(Bh(Ink), null, i * 10 + 4.4f, -7, 3.3f, 3.6f); Oval(B(255, 255, 255, 255), null, i * 10 + 5.4f, -8.6f, 1.2f, 1.3f); if (lid > 0) Oval(Bh(0xF2B23A), P(H(Ink), 1.1f), i * 10 + 3, -8, 6.3f, 6.7f); Blob(Bh(gold), Out(0xE09A2A, 1.2f), i * 21, -14, i * 31, -20 + (float)Math.Sin(t * 12 + i) * 2, i * 27, -8); }
            float open = p.Act == Act.Proud || p.Act == Act.Cheer ? 1 : .35f + .35f * (float)Math.Sin(w * 1.8f); Blob(Bh(0x8E2038), P(H(gold), 1.8f), -13, 6, 2, 3.6f, 18, 6, 14, 10 + 9 * open, 2, 12 + 10 * open, -10, 10 + 9 * open); for (int i = 0; i < 5; i++) g.FillRectangle(B(255, 255, 255, 255), -9 + i * 5, 5, 4, 3.6f); Oval(Bh(0xFFB02E), Out(0xE09A2A, 1.2f), 3, 2, 5.4f, 3.8f); CloudFill(Bh(0xFFF3DF), P(H(0xE0B060), 1.2f), CloudAt(35, 2, 15 + 9 * open, 12, 3.4f, 9, .24f));
            g.Restore(st);
        }
        // 每帧位置不一样的小云朵：按原点存一份，画的时候挪过去
        struct At { public GraphicsPath Q; public float X, Y; }
        static At CloudAt(int id, float cx, float cy, float rx, float ry, int n, float amp) { var a = new At(); a.Q = Cloud(id, 0, 0, rx, ry, n, amp); a.X = cx; a.Y = cy; return a; }
        static void CloudFill(Brush b, Pen o, At a) { g.TranslateTransform(a.X, a.Y); CloudFill(b, o, a.Q); g.TranslateTransform(-a.X, -a.Y); }

        // ================= 总入口 =================
        static void DrawPet(Pet p, Sim s)
        {
            float u = p.U, r = Math.Max(p.H, p.W) * 1.25f + (p.Umb ? 40 * u : 0) + (p.Prop == Prop.Pole ? 60 * u : 0) + (p.Kind == 4 ? 60 * u : 0); if (!Vis(p.X, p.Bottom - p.H * .5f, r)) return;
            Dirty(p.X, p.Bottom - p.HopY - p.H * .55f, r); if (!Still(p)) { PetArt(p, s); return; }
            KeyStart(p.X, p.Bottom); float e = Tiny / u, reach = Rig.Reach[p.Kind], tall = Rig.H[p.Kind]; var c = p.Cur; Key(p.Kind * 100 + p.Var, 0); Key((int)p.Prop * 1000 + EyeOf(p) * 20 + MouthOf(p), 0); Key((p.Act == Act.Freeze ? 1 : 0) + (p.HappyT > 0 ? 2 : 0), 0); Key(u, .001f);
            Key(c.FX, e / reach); Key(c.FY, e / reach); Key(c.BX, e / reach); Key(c.BY, e / reach); Key(c.Ear, e / 30); Key(c.Lean, e / tall); Key(c.Crouch, e / 12); Key(c.HeadTilt, e / 26); Key(c.HeadDY, e); Key(c.LookX, e / 2.6f); Key(c.LookY, e / 2.4f); Key(c.Hop, e); Key(c.Sit, e / 14);
            Key(p.Turn, e / 20); Key(p.Sq, e / (tall * .17f)); Key(p.HopY, Tiny); Key(p.Tilt, e / tall); Key(p.Sway, e / 12); Key(p.WalkAmp, e / 6); if (p.WalkAmp > e / 6) Key(p.Walk, .05f); if (p.Prop == Prop.Lantern) Key((float)Math.Sin(p.PropT * 3), e / 1.8f);
            int how = Look(ref p.Pic); if (how == 0) return; if (how == 1) BakeStart(p.X - r, p.Bottom - p.HopY - p.H * .55f - r, p.X + r, p.Bottom - p.HopY - p.H * .55f + r); PetArt(p, s); if (how == 1) BakeEnd(p.Pic);
        }
        // 这会儿的样子是不是只由姿势决定：没在走、没在抖、没冒汗，手里的东西也不会自己动
        static bool Still(Pet p)
        {
            if (p.State != 1 || p.Kind == 3 || p.Kind == 4 || p.Kind == 8 || p.Umb || p.Speed > 0 || p.HopV != 0 || p.Angry > 0 || p.Sweat > .05f || p.Soot > 0 || p.Fluff > 0) return false;
            switch (p.Prop) { case Prop.None: case Prop.Lantern: case Prop.Seeds: case Prop.Packet: case Prop.Money: case Prop.Ingot: case Prop.Dumpling: case Prop.Sparkler: case Prop.Popper: break; default: return false; }
            return MouthOf(p) != 5 && !(p.Kind == 0 && p.HappyT > 0);
        }
        static void PetArt(Pet p, Sim s)
        {
            float u = p.U;
            if (p.State == 1 && p.Kind != 4) { float sh = 1 / (1 + p.HopY / (18 * u)); Ell(B((int)(46 * sh), 20, 10, 20), p.X, p.Bottom, p.W * .5f * sh, 3 * u * sh); }
            var st = g.Save(); g.TranslateTransform(p.X, p.Bottom); g.RotateTransform(p.Tilt * 57.3f); g.TranslateTransform(0, -p.HopY); float tn = p.Turn; if (Math.Abs(tn) < .42f) tn = tn < 0 ? -.42f : .42f;
            float air = p.State == 0 && !p.Umb ? Sim.Clamp(p.VY / (60 * s.S), 0, .16f) : 0; g.ScaleTransform(tn * u * (1 + .13f * p.Sq - air * .6f), u * (1 - .17f * p.Sq + air)); g.TranslateTransform(0, -p.Cur.Hop);
            if (p.Umb) Umbrella(p, false);
            if (p.Prop == Prop.Sky) { float k2 = EaseOutBack(Math.Min(1, p.PropT / .5f)), ty = -Rig.H[p.Kind] - 14; var hh = p.Hand(true); Line(P(H(0xA8682E), 1.1f), hh.X, hh.Y, -10 * k2, ty); Line(P(H(0xA8682E), 1.1f), hh.X, hh.Y, 11 * k2, ty); g.Restore(st); var sp = p.Place(0, ty); SkyLantern(sp.X, sp.Y, u * k2, 0); st = g.Save(); g.TranslateTransform(p.X, p.Bottom); g.RotateTransform(p.Tilt * 57.3f); g.TranslateTransform(0, -p.HopY); g.ScaleTransform(tn * u, u); }
            switch (p.Kind) { case 0: SheepArt(p); break; case 1: Child(p, true); break; case 2: Child(p, false); break; case 3: Nian(p, s.T + p.Var); break; case 4: Caishen(p, s.T); break; case 8: Lion(p, s.T); break; default: Grown(p); break; }
            if (p.Umb) Umbrella(p, true);
            float hy = Rig.HeadY[p.Kind] + p.Drop, hw = Rig.EarX[p.Kind];
            if (p.Sweat > .05f) for (int i = 0; i < 2; i++) { float q = (s.T * 1.6f + i * .5f) % 1; Sweat(hw + 3 + q * 3, hy - 8 + q * 11 + i * 3, 2.2f, Math.Min(1, p.Sweat) * (1 - q * .6f)); }
            if (p.Angry > .25f) Vein(hw * .8f, hy - 11, 3.6f + (float)Math.Sin(s.T * 12) * .5f, Math.Min(1, p.Angry * 1.6f));
            if (p.State == 2 && p.HeldT < .7f) for (int i = -1; i <= 1; i++) Line(P(HA(0xFFD25A, 1 - p.HeldT / .7f), 1.8f), i * 7, hy - 19 - Math.Abs(i) * -2, i * 10, hy - 26 + Math.Abs(i) * 2.4f);
            g.Restore(st);
        }
        static void Sweat(float x, float y, float r, float a) { Blob(B((int)(235 * a), 120, 200, 255), P(HA(0x3A7EC0, a), .7f), x, y - r * 1.7f, x + r, y + r * .2f, x, y + r * 1.1f, x - r, y + r * .2f); }
        static void Vein(float x, float y, float r, float a) { var q = P(HA(0xE0303A, a), 1.5f); Curve(q, x - r, y - r * .3f, x - r * .3f, y - r * .3f, x - r * .3f, y - r); Curve(q, x + r, y - r * .3f, x + r * .3f, y - r * .3f, x + r * .3f, y - r); Curve(q, x - r, y + r * .3f, x - r * .3f, y + r * .3f, x - r * .3f, y + r); Curve(q, x + r, y + r * .3f, x + r * .3f, y + r * .3f, x + r * .3f, y + r); }

        // 红油纸伞
        static void Umbrella(Pet p, bool top)
        {
            var h = p.Hand(true); float k = EaseOutBack(Math.Min(1, p.UmbT / .35f)), y0 = -p.H / p.U * 1.36f, x0 = h.X * .5f, hw = 31 * k * (p.Kind == 3 ? 1.6f : 1), hh = 17 * (p.Kind == 3 ? 1.5f : 1), rim = y0 + hh;
            if (!top) { Line(P(H(0x6B4526), 2.6f), h.X, h.Y + 3, x0, y0 - 2); Line(P(H(0xA87440), 1.5f), h.X, h.Y + 3, x0, y0 - 2); CanopyIn(x0, y0, hw, hh, rim); return; }
            CanopyArt(x0, y0, hw, hh, p.Var, 1);
        }
        static void CanopyIn(float x, float y, float hw, float hh, float rim) { g.FillEllipse(Bh(0x8E1A24), x - hw * .96f, rim - 4.4f, hw * 1.92f, 7.4f); for (int i = -2; i <= 2; i++) Line(P(H(0xC98A4A), .8f), x, y + 3, x + i * hw * .4f, rim); }
        static void CanopyArt(float x, float y, float hw, float hh, int var, float a)
        {
            int c1 = var == 0 ? 0xDB2F36 : 0xE8862E; float rim = y + hh;
            var pt = new List<PointF>(); for (int i = 0; i <= 12; i++) { double q = Math.PI * i / 12; pt.Add(new PointF(x - (float)Math.Cos(q) * hw, rim - (float)Math.Pow(Math.Sin(q), .8) * hh)); }
            for (int i = 6; i > 0; i--) { float xa = x - hw + hw * 2 * (i - .5f) / 6, xb = x - hw + hw * 2 * (i - 1) / 6; pt.Add(new PointF(xa, rim - 2.6f)); if (i > 1) pt.Add(new PointF(xb, rim)); }
            gp.Reset(); gp.FillMode = FillMode.Winding; gp.AddPolygon(pt.ToArray()); g.DrawPath(P(HA(Dk(c1, .5f), a), 2), gp); g.FillPath(B(HA(c1, a)), gp);
            for (int i = 1; i < 6; i++) { float q = i / 6f * 2 - 1; Curve(P(HA(Dk(c1, .72f), a), 1f), x, y, x + q * hw * .7f, y + hh * (.12f + .3f * q * q), x + q * hw, rim - .4f); }
            Curve(P(HA(0xFFD56A, a), 1.5f), x - hw * .78f, y + hh * .5f, x - hw * .4f, y + hh * .23f, x, y + hh * .17f, x + hw * .4f, y + hh * .23f, x + hw * .78f, y + hh * .5f); Oval(B(HA(0xFFD56A, a)), P(HA(0xB87A2A, a), 1), x, y - 1, 2.2f, 2.6f);
        }
    }
}
