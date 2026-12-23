// 除夕桌面 CnyDesk —— 贺年图：自己画一张 1080×1440 的竖图，让人存下来发出去。不截用户的屏幕，所以不要权限，也不会露出桌面上的东西。C# 5 语法；不依赖 Windows。
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;

namespace CnyDesk
{
    public class GreetCard
    {
        public const int W = 1080, H = 1440, MaxWish = 40;
        public static string Default { get { return Lang.T("祝你平安喜乐，万事顺意", "Wishing you luck and joy"); } }
        public static string FileName { get { return Lang.T(Lunar.Animal(Year) + "年大吉" + Year, "Happy New Year " + Year) + ".png"; } }
        public static int Year { get { var d = DateTime.Now; int o = Lunar.Offset(d); return o >= 0 && o < 60 ? d.Year : Lunar.NextNewYear(d).Year; } }

        public readonly int[] Out = new int[W * H];      // 画好的整张图
        readonly int[] scene = new int[W * H];           // 除了那句话，别的都在这
        string wish = "";
        public string Wish { get { return wish; } set { value = (value ?? "").Replace("\r", " ").Replace("\n", " ").Trim(); if (value == wish) return; wish = value; Write(); } }
        public GreetCard(int seed) { Shuffle(seed); }

        // 重新来一张：烟花的样子和颜色、小人谁站哪、什么动作，每次都不一样
        public void Shuffle(int seed)
        {
            var px = new int[W * H]; var r = new Random(seed);
            On(scene, delegate(Graphics g, IntPtr bits) { Draw.Night(g, W, H, false); });
            On(px, delegate(Graphics g, IntPtr bits)
            {
                var s = new Sim(seed); s.AutoScenes = false; s.ShowTable = false; s.Countdown = false; s.WinLanterns = false; s.CoupletOn = false; s.CrackerOn = false; s.FuOn = false; s.Dim = false; s.PetLevel = 0; s.MidnightYear = 9999; s.Stock = 0; s.Cap = 7200; Array.Resize(ref s.Em, 9000);
                var all = new Rectangle(0, 0, W, H); s.SetDisplay(all, new List<Rectangle> { all }, new List<Rectangle> { new Rectangle(0, 0, W, H - 70) }, 0, 2f); s.ClearScraps(); s.Pets.Clear(); for (int i = 0; i < 90; i++) { s.SetWindows(new List<WinInfo>()); s.Step(1); }
                // 五六朵烟花：上面两三朵衬在大字后面，下面三朵在小人头顶。小羊、爱心这种有形状的只放下面，免得和大字搅在一起
                bool sheep = Lunar.Animal(Year) == "羊"; float[][] at = { new[] { 230f, 290, 190 }, new[] { 850f, 275, 185 }, new[] { 325f, 800, 172 }, new[] { 755f, 790, 172 }, new[] { 540f, 940, 120 }, new[] { 545f, 200, 150 } };
                int big = 2 + r.Next(2), c0 = r.Next(8), n = 5 + r.Next(2), step = r.Next(2) == 0 ? 3 : 5; int[] kinds = { Sim.FwPeony, Sim.FwMum, Sim.FwDouble, Sim.FwPalm, Sim.FwMum, Sim.FwPeony };
                for (int i = 0; i < n; i++)
                {
                    int kind = i == big ? (sheep && r.Next(3) > 0 ? Sim.FwSheep : Sim.FwHeart) : (i == 0 && r.Next(3) == 0 ? Sim.FwWillow : kinds[r.Next(kinds.Length)]), dx = i == 4 ? 20 : (i < 2 || i == 5 ? 50 : 16); float k = .9f + (float)r.NextDouble() * (i == 2 || i == 3 ? .12f : .25f);
                    s.Burst(kind, at[i][0] + r.Next(-dx, dx + 1), at[i][1] + r.Next(-dx, dx + 1), at[i][2] * k, (c0 + i * step) % 8); for (int j = 0; j < 7; j++) s.Step(1);
                }
                for (int j = 0; j < 12; j++) s.Step(1); s.Bubbles.Clear();
                var cv = new Canvas(); cv.Bits = bits; cv.W = W; cv.H = H; cv.K = 1; bool dim = false; Draw.Render(g, cv, s, new Tiles(W, H), ref dim);
            });
            MiniScene.Blend(px, scene, scene); On(scene, delegate(Graphics g, IntPtr bits) { Draw.CardArt(g, r, Year); }); Write();
        }
        void Write() { Array.Copy(scene, Out, Out.Length); On(Out, delegate(Graphics g, IntPtr bits) { Draw.CardWish(g, wish == "" ? Default : wish); }); for (int i = 0; i < Out.Length; i++) Out[i] |= unchecked((int)0xFF000000); }

        // 缩小成预览图：每个小点取它盖住的那一片的平均色，不会有锯齿
        public void Shrink(int[] o, int w, int h)
        {
            for (int y = 0; y < h; y++)
            {
                int y0 = y * H / h, y1 = Math.Max(y0 + 1, (y + 1) * H / h);
                for (int x = 0; x < w; x++)
                {
                    int x0 = x * W / w, x1 = Math.Max(x0 + 1, (x + 1) * W / w), n = (x1 - x0) * (y1 - y0), a = 0, b = 0, c = 0;
                    for (int j = y0; j < y1; j++) for (int i = x0; i < x1; i++) { int v = Out[j * W + i]; a += (v >> 16) & 255; b += (v >> 8) & 255; c += v & 255; }
                    o[y * w + x] = unchecked((int)0xFF000000) | (a / n) << 16 | (b / n) << 8 | c / n;
                }
            }
        }
        // 在一块像素上画
        public static void On(int[] px, Action<Graphics, IntPtr> draw)
        {
            var pin = GCHandle.Alloc(px, GCHandleType.Pinned);
            try { using (var b = new Bitmap(W, H, W * 4, PixelFormat.Format32bppPArgb, pin.AddrOfPinnedObject())) using (var g = Graphics.FromImage(b)) { draw(g, pin.AddrOfPinnedObject()); g.Flush(FlushIntention.Sync); } }
            finally { pin.Free(); }
        }
    }

    // 贺年图的窗口：一张图、一行字、一个“保存”。画面在 Draw.PaintCard，窗口本身由 Windows / Mac 各自开
    public class CardUI : PanelUI
    {
        public readonly GreetCard Card; public Action Save; public float IH = 480, K = 1; public int[] Small; public int SW, SH; readonly Random rnd = new Random();
        public float IW { get { return IH * .75f; } } public float FullW { get { return Math.Max(IW + 40, 330); } } public float FullH { get { return IH + 104; } }
        public CardUI(Sim s) : base(s, null) { Card = new GreetCard(rnd.Next()); }
        // room = 屏幕上放得下多高（设计单位）。矮就把图缩小，字不缩
        public void Fit(float room, float k) { IH = Math.Max(200, Math.Min(480, room - 104)); K = k; View = Full = FullH; SW = (int)Math.Round(IW * k); SH = (int)Math.Round(IH * k); Small = new int[SW * SH]; Card.Shrink(Small, SW, SH); }
        public string Words { get { return Card.Wish; } set { Card.Wish = value; if (Small != null) Card.Shrink(Small, SW, SH); } }
        public void Another() { Card.Shuffle(rnd.Next()); Card.Shrink(Small, SW, SH); }
        public void Saved(bool ok) { Say(ok ? Lang.T("存好了", "Saved") : Lang.T("没存成，换个地方试试", "Couldn’t save it there. Try another folder")); }
        public Point PicAt { get { return new Point((int)Math.Round((FullW - IW) / 2 * K), (int)Math.Round(20 * K)); } }
    }

    // 零点拜年的时候，小人旁边冒出一个“存张贺年图”。烟花还在放就一直在，整段放完再留 15 秒
    public partial class Sim
    {
        public float CardT = -1, CardLeft, CardX, CardY; Scene cardScene; public bool CardWanted; public static readonly object CardTok = new object(); public const float CardStay = 15, CardH = 32;      // CardT = 出来多久了（-1 没有），CardLeft = 还剩几秒
        public static string CardLabel { get { return Lang.T("存张贺年图", "Save a New Year card"); } } public static float CardW { get { return Lang.Zh ? 130 : 190; } }
        void OfferCard(Scene sc, float left, float right, float ground)
        {
            if (!Play) return; CardT = 0; CardLeft = CardStay; cardScene = sc; float half = (CardW / 2 + 22) * S; CardY = ground - 40 * S; CardX = right + half; bool table = ShowTable && Math.Abs(CardX - TableX) < half + 80 * S; if (table || CardX + half > Main.Right) CardX = left - half; CardX = Clamp(CardX, Main.Left + half, Main.Right - half);
        }
        public bool CardHit(PointF p) { return CardT > .1f && Math.Abs(p.X - CardX) < (CardW / 2 + 3) * S && Math.Abs(p.Y - CardY) < (CardH / 2 + 4) * S; }
        void StepCard(float sec)
        {
            if (CardT < 0) return; CardT += sec; if (cardScene != null && !cardScene.Over) return;      // 这一段还没完：不倒数
            cardScene = null; if (CardLeft < .5f || !CardHit(Cursor)) CardLeft -= sec; if (CardLeft <= 0) NoCard();      // 鼠标停在上面时不消失
        }
        void NoCard() { CardT = -1; cardScene = null; }
    }

    public static partial class Draw
    {
        static void DrawCardBtn()
        {
            float t = sim.CardT, a = Math.Min(1, Math.Min(t * 5, sim.CardLeft * 3)), pop = EaseOutBack(Math.Min(1, t * 2.6f)), w = Sim.CardW * S, h = Sim.CardH * S; if (a <= 0 || !Vis(sim.CardX, sim.CardY, w)) return; DirtyBox(sim.CardX - w * .6f, sim.CardY - h * .8f, sim.CardX + w * .6f, sim.CardY + h * .9f); bool hot = sim.CardHit(sim.Cursor);
            var st = g.Save(); g.TranslateTransform(sim.CardX, sim.CardY + (float)Math.Sin(t * 2.6f) * 1.6f * S); g.ScaleTransform(.6f + .4f * pop, .6f + .4f * pop); Rounded(B(HA(0x000000, .2f * a)), null, -w / 2, -h / 2 + 2 * S, w, h, h / 2); Rounded(B(HA(hot ? 0xE2343E : 0xC8222C, a)), P(HA(0xF2C25A, a), 1.5f * S), -w / 2, -h / 2, w, h, h / 2);
            // 小图标：一张竖着的画
            float ix = -w / 2 + 22 * S; Rounded(B(HA(0xFFE9B0, a)), null, ix - 6.5f * S, -9 * S, 13 * S, 18 * S, 2 * S); g.FillRectangle(B(HA(0x232A66, a)), ix - 4.8f * S, -7.3f * S, 9.6f * S, 14.6f * S); Star(ix + .4f * S, -2.6f * S, 4 * S, .4f, 8, 0, B(HA(0xFFC052, a))); Ell(B(HA(0xF4F7FF, a)), ix, 7 * S, 4.8f * S, 2.4f * S);
            float room = w - 48 * S, px = 14 * S; while (px > 8 * S && TextW(Sim.CardLabel, F(px, true, false)) > room) px -= .5f * S; Text(Sim.CardLabel, F(px, true, false), HA(0xFFF1C8, a), 11 * S, 0); g.Restore(st);
        }
        // picture：把缩小的图贴到 u.PicAt（Windows 用 DrawImage，Mac 直接抄像素）
        public static void PaintCard(Graphics gr, CardUI u, float k, Action picture)
        {
            var og = g; var ot = tiles; var os = sim; float oS = S, oK = CK; g = gr; tiles = null; ui = u; sim = u.S; S = 1; CK = 1; u.Hits.Clear(); Theme(u); float w = u.FullW, h = u.FullH, iw = u.IW, ih = u.IH, ix = (w - iw) / 2, y = 20 + ih + 14;
            var st0 = g.Save(); g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAlias; g.ScaleTransform(k, k); g.FillRectangle(Bh(cBg), 0, 0, w + 2, h + 2); Rounded(B(HA(0x000000, .16f)), null, ix - 1, 21.5f, iw + 2, ih + 1, 3); g.Restore(st0); g.Flush(FlushIntention.Sync); picture();
            st0 = g.Save(); g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAlias; g.ScaleTransform(k, k); HitBox("pic", ix, 20, iw, ih, u.Another);
            Rounded(Bh(cSeg), null, 20, y, w - 40 - 96, 34, 8); u.Edits[0] = new RectangleF(30, y + 8, w - 40 - 96 - 20, 18); u.EditsOn = true; Btn("save", Lang.T("保存", "Save"), w - 20 - 86, y, 86, 34, true, u.Save); TextC(Lang.T("点一下图，换一张", "Click the picture for a new one"), 11, false, H(cSub), w / 2, y + 50, w - 40); Toast(u, w, 20 + ih - 14);
            g.Restore(st0); g = og; tiles = ot; sim = os; S = oS; CK = oK;
        }
        // 借用一下全套画笔，画完还回去
        static void Alone(Graphics gr, float s, Action go)
        {
            var og = g; var ot = tiles; var os = sim; float oS = S, oK = CK, a = vx0, b = vy0, c = vx1, d = vy1; g = gr; tiles = null; S = s; CK = 1; vx0 = vy0 = 0; vx1 = GreetCard.W; vy1 = GreetCard.H; g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAlias;
            try { go(); } finally { g = og; tiles = ot; sim = os; S = oS; CK = oK; vx0 = a; vy0 = b; vx1 = c; vy1 = d; halos.Clear(); }
        }
        // 春联、大字、一排小人
        public static void CardArt(Graphics gr, Random r, int year)
        {
            Alone(gr, 2.4f, delegate
            {
                const int W = GreetCard.W, H = GreetCard.H; string[] c = Sim.Couplets[0];
                for (int k = 0; k < 2; k++)
                {
                    float w = 86, h = 570, x = k == 0 ? 42 : W - 42 - w, y = 506; var st = g.Save(); g.TranslateTransform(x, y); g.FillRectangle(B(HA(0x000000, .22f)), 5, 7, w, h); Paper(w, h, 7 + k);
                    float gap = (h - w * .4f) / 7; for (int i = 0; i < 7; i++) Gold(c[k][i].ToString(), 70, w / 2, w * .2f + gap * (i + .5f)); g.Restore(st);
                }
                // 大字：羊年大吉 2027
                string s = Lunar.Animal(year) + "年大吉"; const float z = 196; for (int i = 0; i < 4; i++) Gilded(s[i].ToString(), F(z, true, true), z, W / 2f + (i - 1.5f) * 212, 318);
                string sub = Lang.T(year.ToString(), "Year of the " + Lunar.AnimalEn(year) + " " + year); var f = Serif(Lang.Zh ? 74 : 54); float tw = TextW(sub, f); for (int i = 0; i < 9; i++) Rounded(B(HA(0x0E1238, .085f)), null, W / 2f - tw / 2 - 60 + i * 6, 468 - 52 + i * 3.4f, tw + 120 - i * 12, 104 - i * 6.8f, 52 - i * 3.4f); Gilded(sub, f, f.Size, W / 2f, 468); var p = P(HA(0xFFDC86, .9f), 3.4f);
                for (int i = -1; i <= 1; i += 2) { float x0 = W / 2f + i * (tw / 2 + 34), len = tw > 400 ? 40 : 110; Line(p, x0, 470, x0 + i * len, 470); Star(x0 + i * (len + 18), 470, 11, .42f, 4, 0, Bh(0xFFDC86)); }
                // 一排小人拜年
                var kinds = new List<int> { 0, 1, 2 }; int extra = r.Next(4); if (extra != 1) kinds.Add(3); if (extra != 2) kinds.Add(4); for (int i = kinds.Count - 1; i > 0; i--) { int j = r.Next(i + 1), q = kinds[i]; kinds[i] = kinds[j]; kinds[j] = q; }
                sim = new Sim(r.Next()); S = 3; float total = 0; float[] room = { 172, 172, 172, 236, 206 }; foreach (int q in kinds) total += room[q]; float at = W / 2f - total / 2; Act[] acts = { Act.Bow, Act.Bow, Act.Bow, Act.Wave, Act.Cheer };
                foreach (int kind in kinds)
                {
                    var pt = sim.NewPet(kind, at + room[kind] / 2, H - 74 + r.Next(-6, 7)); at += room[kind]; pt.U = kind >= 3 ? 3.15f : 3.9f; pt.H = Rig.H[kind] * pt.U; pt.W = Rig.W[kind] * pt.U; pt.Dir = pt.X < W / 2f ? 1 : -1; pt.Turn = pt.Dir; pt.State = kind == 4 ? 3 : 1; pt.HappyT = 99; pt.Var = kind == 3 ? 1 : r.Next(2); pt.Blink = 0;
                    if (kind == 4) pt.Bottom -= 26; pt.Do(kind == 3 ? Act.Wave : (kind == 4 ? Act.Bow : acts[r.Next(acts.Length)])); pt.ActT = .28f + (float)r.NextDouble() * .2f; for (int i = 0; i < 40; i++) pt.Cur = sim.PoseFor(pt, pt.Cur); DrawPet(pt, sim);
                }
                Text("cny-desk", F(19, false, false), HA(0x3A4478, .75f), W - 62, H - 24);
            });
        }
        // 用户写的那句话：一条洒金红纸。长了先缩小，再长就分两行
        public static void CardWish(Graphics gr, string s)
        {
            Alone(gr, 2f, delegate
            {
                var all = Bits(s); if (all.Count == 0) { s = GreetCard.Default; all = Bits(s); }      // 一个字都画不出来：用默认的那句
                const float max = 640; bool en = all.TrueForAll(q => q.Mark != null || Latin(q.T)); List<Bit> a = all, b = null; float px = en ? 50 : 60; while (px > 42 && BitsW(a, px, en) > max) px -= 1;
                if (BitsW(a, px, en) > max) { int cut = Half(s); a = Bits(s.Substring(0, cut).Trim()); b = Bits(s.Substring(cut).Trim()); px = en ? 44 : 50; while (px > 16 && Math.Max(BitsW(a, px, en), BitsW(b, px, en)) > max) px -= 1; }
                float tw = BitsW(a, px, en); if (b != null) tw = Math.Max(tw, BitsW(b, px, en)); float w = tw + 96, h = b == null ? px * 1.3f + 44 : px * 2.6f + 48, x = GreetCard.W / 2f - w / 2, y = 604 - h / 2; var st = g.Save(); g.TranslateTransform(x, y); g.FillRectangle(B(HA(0x000000, .22f)), 5, 7, w, h); Paper(w, h, 21); g.Restore(st);
                Action<List<Bit>, float> put = (t, cy) => { PutBits(t, px, en, HA(0x7A0F18, .75f), GreetCard.W / 2f + px * .035f, cy + px * .045f, true); PutBits(t, px, en, H(0xFFDC86), GreetCard.W / 2f, cy, false); };
                if (b == null) put(a, y + h / 2); else { put(a, y + h / 2 - px * .64f); put(b, y + h / 2 + px * .64f); }
            });
        }
        // 从中间断开：先找离中间最近的空格或标点，没有就正中间（别把表情符号切成两半）
        static int Half(string s)
        {
            int best = -1; for (int i = 1; i < s.Length; i++) if (" ，。！？、；,.!?;~～".IndexOf(s[i - 1]) >= 0 && (best < 0 || Math.Abs(i - s.Length / 2) < Math.Abs(best - s.Length / 2))) best = i;
            if (best > 0 && Math.Abs(best - s.Length / 2) <= s.Length / 4 + 1) return best; int at = 0; int[] c = Points(s); for (int i = 0; i < c.Length; ) { int e = Cluster(c, i); if (e == i) e = i + 1; for (; i < e; i++) at += c[i] > 0xFFFF ? 2 : 1; if (at >= s.Length / 2f) break; } return Math.Min(at, s.Length - 1);
        }

        // ---------- 一句话里夹着表情符号 ----------
        // Windows 画字的那套东西不会给表情换字体，也不认识“看不见的符号”和拼起来的表情，直接画就是一排方框，还会连累旁边的字换字体。
        // 所以把一句话拆开：平常的字一段一段，用原来的字体；表情一个一个，用表情字体。每个表情先在一张小纸上试画一下：
        // 整个儿画出来是彩色的（Mac）就整个儿画；不是（Windows），就拆成单个的，画成跟字一样的金色；试出来是方框或者空白的，跳过
        class Bit { public string T; public Mark Mark; }
        class Mark { public string T; public int Fam; public float W, DY; public bool Color; }      // 能画的一个表情：用哪个字体、多宽、要往上挪多少才居中（都按字号 1 算）
        const float MarkK = .9f;      // 表情比字小一点才一般高
        static int[] Points(string s) { var o = new List<int>(); for (int i = 0; i < s.Length; i++) if (char.IsHighSurrogate(s[i]) && i + 1 < s.Length && char.IsLowSurrogate(s[i + 1])) { o.Add(char.ConvertToUtf32(s[i], s[i + 1])); i++; } else o.Add(s[i]); return o.ToArray(); }
        static string Str(int c) { return c >= 0xD800 && c <= 0xDFFF ? "" : char.ConvertFromUtf32(c); }
        static bool Picture(int c) { return c >= 0x1F000 && c <= 0x1FBFF || c >= 0x2600 && c <= 0x27BF || c >= 0x2B00 && c <= 0x2BFF || c >= 0x2300 && c <= 0x23FF; }
        static bool Tone(int c) { return c >= 0x1F3FB && c <= 0x1F3FF; }
        static bool Key(int c) { return c >= '0' && c <= '9' || c == '#' || c == '*'; }      // 后面跟个方框就是电话按键那种 1️⃣
        static bool Letter(int c) { return c >= 0x1F1E6 && c <= 0x1F1FF; }      // 两个拼成一面国旗
        // 自己不占地方的符号：换样子的、连字的、调方向的、半个字符……
        static bool Unseen(int c) { return c >= 0xFE00 && c <= 0xFE0F || c >= 0x200B && c <= 0x200F || c >= 0x202A && c <= 0x202E || c >= 0x2060 && c <= 0x206F || c == 0xFEFF || c == 0x20E3 || c >= 0xE0000 && c <= 0xE01EF || c >= 0xD800 && c <= 0xDFFF || c < 32; }
        // 从第 i 个开始的一整个表情到哪儿为止；不是表情就返回 i
        static int Cluster(int[] c, int i)
        {
            bool vs = i + 1 < c.Length && c[i + 1] == 0xFE0F; if (Key(c[i]) && i + (vs ? 2 : 1) < c.Length && c[i + (vs ? 2 : 1)] == 0x20E3) return i + (vs ? 3 : 2); if (!Picture(c[i]) && !(vs && c[i] > 0x7F && !Unseen(c[i]))) return i; int j = i + 1; if (Letter(c[i]) && j < c.Length && Letter(c[j])) j++;
            while (j < c.Length) { if (c[j] >= 0xFE00 && c[j] <= 0xFE0F || Tone(c[j]) || c[j] == 0x20E3 || c[j] >= 0xE0020 && c[j] <= 0xE007F) j++; else if (c[j] == 0x200D && j + 1 < c.Length && Picture(c[j + 1])) j += 2; else break; }
            return j;
        }
        static List<Bit> Bits(string s)
        {
            var o = new List<Bit>(); int[] c = Points(s); string run = ""; Action end = () => { if (run != "") { var q = new Bit(); q.T = run; o.Add(q); run = ""; } };
            for (int i = 0; i < c.Length; )
            {
                int e = Cluster(c, i); if (e == i) { bool join = (c[i] == 0x200C || c[i] == 0x200D) && i > 0 && c[i - 1] >= 0x600 && c[i - 1] < 0x1C00; if (join || !Unseen(c[i])) run += Str(c[i]); i++; continue; }      // 阿拉伯文、印地文里的连字符号要留着
                string t = ""; for (int j = i; j < e; j++) t += Str(c[j]); var got = Marks(t, c, i, e); if (Key(c[i]) && (got.Length == 0 || !got[0].Color)) { run += Str(c[i]); i = e; continue; } end(); foreach (var m in got) { var q = new Bit(); q.T = m.T; q.Mark = m; o.Add(q); } i = e;
            }
            end(); return o;
        }
        static readonly Dictionary<string, Mark[]> marks = new Dictionary<string, Mark[]>();
        static Mark[] Marks(string t, int[] c, int from, int to)
        {
            Mark[] got; if (marks.TryGetValue(t, out got)) return got; var o = new List<Mark>(); var one = Try("\U0001F600", 0); var m = Try(t, 0);
            if (m != null && m.Color && (one == null || m.W < one.W * 1.3f)) o.Add(m);
            else for (int i = from; i < to; i++)      // 拆开：肤色、男女记号不单独画
            {
                if (Unseen(c[i]) || i > from && (Tone(c[i]) || c[i] == 0x2640 || c[i] == 0x2642)) continue; for (int f = 0; f < 2; f++) { m = Try(Str(c[i]), f); if (m != null) { o.Add(m); break; } }
            }
            if (marks.Count > 300) marks.Clear(); return marks[t] = o.ToArray();
        }
        static FontFamily[] markFam;
        static Font MarkFont(int fam, float px)
        {
            if (markFam == null) markFam = new[] { Pick("Segoe UI Emoji", "Segoe UI Symbol"), Pick("Segoe UI Symbol", "Segoe UI Emoji") }; px = Math.Max(5, (float)Math.Round(px * 2) / 2); string key = "m" + fam + px; Font f; if (fonts.TryGetValue(key, out f)) return f;
            if (fonts.Count > 160) fonts.Clear(); f = new Font(markFam[fam], px, FontStyle.Regular, GraphicsUnit.Pixel); fonts[key] = f; return f;
        }
        // 用纯蓝色在一张小纸上试画一个。返回 null = 画不出来（空白，或者跟“没有这个字”的方框一模一样）
        const int TryW = 288, TryH = 144, TryPx = 64; static readonly Dictionary<int, ulong[]> boxes = new Dictionary<int, ulong[]>();
        public static void ForgetMarks() { marks.Clear(); boxes.Clear(); }
        static ulong Sum(int[] px) { ulong h = 14695981039346656037UL; foreach (int v in px) h = unchecked((h ^ (uint)v) * 1099511628211UL); return h; }
        static Mark Try(string t, int fam)
        {
            var f = MarkFont(fam, TryPx); ulong[] no; if (!boxes.TryGetValue(fam, out no)) boxes[fam] = no = new[] { Sum(Sheet("\U0001FFFD", f)), Sum(Sheet("\U0001F8FF", f)), Sum(Sheet("\u2FE3", f)) };      // 这几个号没有分配给任何字，画出来的一定是方框
            var px = Sheet(t, f); int top = TryH, bot = -1; bool color = false; for (int i = 0; i < px.Length; i++) { if (((uint)px[i] >> 24) < 40) continue; top = Math.Min(top, i / TryW); bot = Math.Max(bot, i / TryW); if (((px[i] >> 16) & 255) > 24 || ((px[i] >> 8) & 255) > 24) color = true; }
            if (bot < 0) return null; if (Array.IndexOf(no, Sum(px)) >= 0) return null;
            var m = new Mark(); m.T = t; m.Fam = fam; m.W = TextW(t, f) / TryPx; m.DY = ((top + bot + 1) / 2f - TryH / 2f) / TryPx; m.Color = color; return m;
        }
        static int[] Sheet(string t, Font f)
        {
            var px = new int[TryW * TryH]; var pin = GCHandle.Alloc(px, GCHandleType.Pinned); var old = g;
            try { using (var b = new Bitmap(TryW, TryH, TryW * 4, PixelFormat.Format32bppPArgb, pin.AddrOfPinnedObject())) using (var gg = Graphics.FromImage(b)) { g = gg; g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAlias; Text(t, f, H(0x0000FF), TryW / 2f, TryH / 2f); g.Flush(FlushIntention.Sync); } }
            finally { g = old; pin.Free(); } return px;
        }
        static Font BitFont(float px, bool en) { return en ? Serif(px) : F(px, true, true); }
        // 量宽度时两头的空格不算数，所以空格单独加
        static float BitW(Bit q, float px, bool en, out float lead)
        {
            lead = 0; if (q.Mark != null) return q.Mark.W * px * MarkK; var f = BitFont(px, en); string t = q.T.Trim(' '); float sp = q.T.Length == t.Length ? 0 : TextW("a a", f) - TextW("aa", f); lead = t == "" ? 0 : (q.T.Length - q.T.TrimStart(' ').Length) * sp; return (t == "" ? 0 : TextW(t, f)) + (q.T.Length - t.Length) * sp;
        }
        static float BitsW(List<Bit> all, float px, bool en) { float w = 0, l; foreach (var q in all) w += BitW(q, px, en, out l); return w; }
        static void PutBits(List<Bit> all, float px, bool en, Color c, float cx, float cy, bool shadow)
        {
            float x = cx - BitsW(all, px, en) / 2, lead; foreach (var q in all)
            {
                float w = BitW(q, px, en, out lead); if (q.Mark != null) { if (!shadow || !q.Mark.Color) Text(q.T, MarkFont(q.Mark.Fam, px * MarkK), c, x + w / 2, cy - q.Mark.DY * px * MarkK); }      // 彩色的不用垫影子
                else { string t = q.T.Trim(' '); var f = BitFont(px, en); if (t != "") Text(t, f, c, x + lead + TextW(t, f) / 2, cy); } x += w;
            }
        }
    }
}
