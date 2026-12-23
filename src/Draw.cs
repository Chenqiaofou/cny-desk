// 除夕桌面 CnyDesk —— 画面：灯笼、春联、碎红、饭桌、烟花……全部用代码画，没有图片文件
// 分三层：1) GDI+ 画实物 2) 直接改像素画光（Px.cs） 3) GDI+ 画字。C# 5 语法。
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;

namespace CnyDesk
{
    public static partial class Draw
    {
        static Graphics g;
        static Tiles tiles;
        static Sim sim;
        static float S, vx0, vy0, vx1, vy1, CK, COX, COY;
        public static bool Lite;                 // 省电模式：少画一点光
        static readonly Dictionary<int, SolidBrush> brushes = new Dictionary<int, SolidBrush>();
        static readonly Dictionary<long, Pen> pens = new Dictionary<long, Pen>();

        // ---------- 小工具 ----------
        static SolidBrush B(int a, int r, int gg, int b)
        {
            a = Math.Max(0, Math.Min(255, a)); int key = (a << 24) | (r << 16) | (gg << 8) | b; SolidBrush br;
            if (!brushes.TryGetValue(key, out br)) { if (brushes.Count > 6000) brushes.Clear(); br = new SolidBrush(Color.FromArgb(a, r, gg, b)); brushes[key] = br; }
            return br;
        }
        static SolidBrush B(Color c) { return B(c.A, c.R, c.G, c.B); }
        static Pen P(Color c, float w)
        {
            w = Math.Max(0.4f, (float)Math.Round(w * 8) / 8f); long key = ((long)c.ToArgb() << 20) ^ (long)(w * 100); Pen p;
            if (!pens.TryGetValue(key, out p)) { if (pens.Count > 4000) pens.Clear(); p = new Pen(c, w); p.StartCap = LineCap.Round; p.EndCap = LineCap.Round; p.LineJoin = LineJoin.Round; pens[key] = p; }
            return p;
        }
        static void Ell(Brush b, float cx, float cy, float rx, float ry) { g.FillEllipse(b, cx - rx, cy - ry, rx * 2, ry * 2); }
        static void Poly(Brush b, params float[] xy) { g.FillPolygon(b, Pts(xy)); }
        static void Line(Pen p, float x1, float y1, float x2, float y2) { g.DrawLine(p, x1, y1, x2, y2); }
        static void Dirty(float x, float y, float r) { DirtyBox(x - r, y - r, x + r, y + r); }
        static void DirtyBox(float x0, float y0, float x1, float y1) { if (tiles != null) tiles.Mark((x0 - COX) * CK - 2, (y0 - COY) * CK - 2, (x1 - COX) * CK + 2, (y1 - COY) * CK + 2); }
        static bool Vis(float x, float y, float r) { return x + r >= vx0 && x - r <= vx1 && y + r >= vy0 && y - r <= vy1; }
        static float EaseOutBack(float t) { t = Sim.Clamp(t, 0, 1) - 1; return 1 + t * t * (2.7f * t + 1.7f); }
        static void RoundRect(GraphicsPath q, float x, float y, float w, float h, float r) { r = Math.Min(r, Math.Min(w, h) / 2); float d = r * 2; q.StartFigure(); q.AddArc(x, y, d, d, 180, 90); q.AddArc(x + w - d, y, d, d, 270, 90); q.AddArc(x + w - d, y + h - d, d, d, 0, 90); q.AddArc(x, y + h - d, d, d, 90, 90); q.CloseFigure(); }
        static void Rounded(Brush b, Pen o, float x, float y, float w, float h, float r) { gp.Reset(); gp.FillMode = FillMode.Winding; RoundRect(gp, x, y, w, h, r); if (b != null) g.FillPath(b, gp); if (o != null) g.DrawPath(o, gp); }
        static void Star(float x, float y, float r, float inner, int n, float rot, Brush b)
        {
            var p = new PointF[n * 2]; for (int i = 0; i < p.Length; i++) { double a = rot - Math.PI / 2 + i * Math.PI / n; float q = i % 2 == 0 ? r : r * inner; p[i] = new PointF(x + (float)Math.Cos(a) * q, y + (float)Math.Sin(a) * q); }
            g.FillPolygon(b, p);
        }

        // ---------- 字 ----------
        static readonly Dictionary<string, Font> fonts = new Dictionary<string, Font>();
        static readonly StringFormat mid = MakeMid();
        static StringFormat MakeMid() { var f = new StringFormat(StringFormat.GenericTypographic); f.Alignment = StringAlignment.Center; f.LineAlignment = StringAlignment.Center; f.FormatFlags = StringFormatFlags.NoWrap; return f; }
        static FontFamily uiFam, brushFam, serifFam;
        static FontFamily Pick(params string[] names) { foreach (var n in names) try { return new FontFamily(n); } catch (ArgumentException) { } return new FontFamily("Arial"); }
        // brush = 毛笔字（楷体），用在春联、福字、大字上；否则用系统的雅黑
        static Font F(float px, bool bold, bool brush)
        {
            px = Math.Max(5, (float)Math.Round(px * 2) / 2); string key = (brush ? "b" : "u") + px + bold; Font f; if (fonts.TryGetValue(key, out f)) return f;
            if (uiFam == null) { uiFam = Lang.Zh ? Pick("Microsoft YaHei UI", "Microsoft YaHei", "SimHei") : Pick("Segoe UI", "Microsoft YaHei UI"); brushFam = Pick("KaiTi", "STKaiti", "SimKai", "Microsoft YaHei UI"); }
            if (fonts.Count > 160) fonts.Clear();
            f = new Font(brush ? brushFam : uiFam, px, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel); fonts[key] = f; return f;
        }
        // 英文的大标题：毛笔字体里的英文字母又细又散，换一个端正的衬线体
        static Font Serif(float px) { px = Math.Max(5, (float)Math.Round(px * 2) / 2); string key = "s" + px; Font f; if (fonts.TryGetValue(key, out f)) return f; if (serifFam == null) serifFam = Pick("Georgia", "Times New Roman"); if (fonts.Count > 160) fonts.Clear(); f = new Font(serifFam, px, FontStyle.Bold, GraphicsUnit.Pixel); fonts[key] = f; return f; }
        // 烫金大字：深红描边、橙色厚度、浅金字面
        static void Gilded(string c, Font f, float z, float x, float y) { for (int k = 0; k < 8; k++) { double q = k * Math.PI / 4; Text(c, f, H(0xA8121E), x + (float)Math.Cos(q) * z * .045f, y + (float)Math.Sin(q) * z * .045f); } Text(c, f, H(0xE89A2A), x + z * .012f, y + z * .02f); Text(c, f, H(0xFFE9A6), x, y); }
        static bool Latin(string s) { foreach (char c in s) if (c > 0x2E7F) return false; return true; }
        static void Text(string s, Font f, Color c, float x, float y) { g.DrawString(s, f, B(c), x, y, mid); }
        static float TextW(string s, Font f) { return g.MeasureString(s, f, PointF.Empty, mid).Width; }

        // ---------- 把画好的东西存成小图，下次直接贴 ----------
        class Cached { public Sprite Sp; public string Key; }
        static readonly Dictionary<string, Cached> cache = new Dictionary<string, Cached>();
        // w、h 用世界单位；draw 里左上角是 (0,0)
        static Sprite Baked(string slot, string key, float w, float h, Action draw)
        {
            Cached c; slot = slot + "|" + CK.ToString("0.###") + "|" + S.ToString("0.###");      // 不同缩放的屏幕、控制窗口里的小场景各存各的
             if (cache.TryGetValue(slot, out c) && c.Key == key) return c.Sp;
            c = new Cached(); c.Key = key; var sp = new Sprite(); sp.W = Math.Max(1, (int)Math.Ceiling(w * CK)); sp.H = Math.Max(1, (int)Math.Ceiling(h * CK)); sp.P = new int[sp.W * sp.H]; c.Sp = sp;
            var pin = GCHandle.Alloc(sp.P, GCHandleType.Pinned); var old = g; var oldT = tiles;
            try
            {
                using (var bmp = new Bitmap(sp.W, sp.H, sp.W * 4, PixelFormat.Format32bppPArgb, pin.AddrOfPinnedObject()))
                using (var gg = Graphics.FromImage(bmp)) { g = gg; tiles = null; g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAlias; g.ScaleTransform(CK, CK); draw(); g.Flush(FlushIntention.Sync); }
            }
            finally { g = old; tiles = oldT; pin.Free(); }
            sp.Scan(); if (cache.Count > 140) cache.Clear(); cache[slot] = c; return sp;
        }

        // ---------- 微微动的东西：留着上次画好的图 ----------
        // 灯笼、站着的小人、鞭炮、福字平时只是轻轻地晃：每样东西自己留一张图（跟着它走，它没了图也就没了），
        // 跟画那张图的时候相比，动得还看不出来（Tiny）就直接贴，不然就重画。一直在大幅度动的不留图，照旧直接画。
        // 用法：KeyStart → 把决定样子的每个数用 Key 记下来 → Look 问该怎么办 → 0 已经贴好了；1 先 BakeStart 画一遍再 BakeEnd；2 直接画
        class Kept { public float[] Key = new float[40]; public int N, Same, PX, PY; public float AX, AY; public bool Ready; public Sprite Sp = new Sprite(); public Halo[] Halos; }
        public static bool Fresh;       // 测试用：不留图，全都直接画，好跟留图的画面比
        public static float Tiny = .15f;      // 动了这么一点点（一个点 = 普通屏的一个像素）还看不出来
        static readonly float[] kb = new float[40], kt = new float[40]; static int kn; static float kax, kay;
        static void KeyStart(float ax, float ay) { kax = ax; kay = ay; kn = 0; Key(CK, 0); Key(S, 0); }      // (ax, ay) = 这样东西的一个定点，整张图跟着它走
        static void Key(float v, float slack) { kb[kn] = v; kt[kn++] = slack; }      // slack = 这个数差多少以内还看不出来
        static int Look(ref object pic)
        {
            if (Fresh) return 2; var k = pic as Kept; if (k == null) pic = k = new Kept(); bool same = k.N == kn; for (int i = 0; same && i < kn; i++) same = Math.Abs(k.Key[i] - kb[i]) <= kt[i];
            float ax = (kax - COX) * CK, ay = (kay - COY) * CK, mx = (float)Math.Round(ax - k.AX), my = (float)Math.Round(ay - k.AY), near = Tiny * CK; same = same && Math.Abs(ax - k.AX - mx) <= near && Math.Abs(ay - k.AY - my) <= near;      // 整个儿挪了整数个像素：图还能用
            if (same && k.Ready)
            {
                k.Same++; g.Flush(FlushIntention.Sync); Px.BlitAt(k.Sp, k.PX + (int)mx, k.PY + (int)my, 1, k.Sp.H, null); if (k.Halos != null) foreach (var h in k.Halos) AddHalo(h.X + kax, h.Y + kay, h.R, h.Rgb, h.Pw, h.Star); return 0;
            }
            bool slow = same || k.Same >= 3; Array.Copy(kb, k.Key, kn); k.N = kn; k.AX = ax; k.AY = ay; k.Same = 0; k.Ready = false; return slow ? 1 : 2;      // 跟上一帧差得多，之前也没消停过：正在大动，留了也用不上
        }
        static partial void LikeDesk(Graphics paper, Graphics desk);      // Mac 上字有两种画法，草稿纸要跟桌面用同一种（mac/Gdi.cs 里写）；Windows 上没有这回事
        static int[] room; static Bitmap roomBmp; static Graphics roomG, bakeOld; static GCHandle roomPin; static Tiles bakeTiles; static int roomW, roomH, bakeX, bakeY, bakeW, bakeH, bakeHalo; static GraphicsState bakeSt;
        static void BakeStart(float x0, float y0, float x1, float y1)      // 世界坐标的范围，宁大勿小：多出来的空白存的时候会裁掉
        {
            bakeX = (int)Math.Floor((x0 - COX) * CK) - 1; bakeY = (int)Math.Floor((y0 - COY) * CK) - 1; bakeW = (int)Math.Ceiling((x1 - COX) * CK) + 1 - bakeX; bakeH = (int)Math.Ceiling((y1 - COY) * CK) + 1 - bakeY;
            if (room == null || roomW < bakeW || roomH < bakeH)      // 公用的草稿纸，只会越换越大
            {
                if (roomG != null) { roomG.Dispose(); roomBmp.Dispose(); roomPin.Free(); } roomW = Math.Max(roomW, bakeW + 15) / 16 * 16; roomH = Math.Max(roomH, bakeH); room = new int[roomW * roomH]; roomPin = GCHandle.Alloc(room, GCHandleType.Pinned);
                roomBmp = new Bitmap(roomW, roomH, roomW * 4, PixelFormat.Format32bppPArgb, roomPin.AddrOfPinnedObject()); roomG = Graphics.FromImage(roomBmp);
            }
            for (int y = 0; y < bakeH; y++) Array.Clear(room, y * roomW, bakeW);
            bakeOld = g; bakeTiles = tiles; bakeHalo = halos.Count; LikeDesk(roomG, g); g = roomG; tiles = null; g.ResetTransform(); bakeSt = g.Save(); g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAlias; g.TranslateTransform(-bakeX, -bakeY); g.ScaleTransform(CK, CK); g.TranslateTransform(-COX, -COY);
        }
        static void BakeEnd(object pic)
        {
            var k = (Kept)pic; g.Flush(FlushIntention.Sync); g.Restore(bakeSt); g = bakeOld; tiles = bakeTiles;
            int l = bakeW, r = 0, t = -1, b = 0; for (int y = 0; y < bakeH; y++) { int a = y * roomW, i = 0, j = bakeW; while (i < bakeW && room[a + i] == 0) i++; if (i == bakeW) continue; while (room[a + j - 1] == 0) j--; if (i < l) l = i; if (j > r) r = j; if (t < 0) t = y; b = y + 1; }
            var sp = k.Sp; if (t < 0) { l = 0; r = 1; t = 0; b = 1; } sp.W = r - l; sp.H = b - t; int n = sp.W * sp.H; if (sp.P == null || sp.P.Length < n || sp.P.Length > n * 2 + 4096) sp.P = new int[n + n / 16]; for (int y = 0; y < sp.H; y++) Array.Copy(room, (y + t) * roomW + l, sp.P, y * sp.W, sp.W); sp.Scan();
            k.PX = bakeX + l; k.PY = bakeY + t; k.Ready = true; k.Halos = null;
            if (halos.Count > bakeHalo) { k.Halos = halos.GetRange(bakeHalo, halos.Count - bakeHalo).ToArray(); for (int i = 0; i < k.Halos.Length; i++) { k.Halos[i].X -= kax; k.Halos[i].Y -= kay; } }
            g.Flush(FlushIntention.Sync); Px.BlitAt(sp, k.PX, k.PY, 1, sp.H, null);
        }

        // 攒着等第二层再画的光
        struct Halo { public float X, Y, R, Pw; public int Rgb; public bool Star; }
        static readonly List<Halo> halos = new List<Halo>();
        static void AddHalo(float x, float y, float r, int rgb, float pw, bool star) { var h = new Halo(); h.X = x; h.Y = y; h.R = r; h.Rgb = rgb; h.Pw = pw; h.Star = star; halos.Add(h); }

        // ================= 入口：画一个显示器 =================
        // t 记着上一帧画过哪些小格；dimmed 记着上一帧是不是整屏压暗过
        // 返回 false = 这块屏幕上一帧和这一帧都是空的，不用再交给系统显示一遍
        public static bool Render(Graphics gr, Canvas cv, Sim s, Tiles t, ref bool dimmed)
        {
            g = gr; g.ResetTransform(); g.ResetClip();      // 上一帧要是半路出错，别把歪掉的坐标带过来
            sim = s; S = s.S; tiles = t; CK = cv.K; COX = cv.OX; COY = cv.OY; vx0 = cv.OX; vy0 = cv.OY; vx1 = cv.OX + cv.W / cv.K; vy1 = cv.OY + cv.H / cv.K; halos.Clear();
            bool had = dimmed || t.Any(); Px.Bind(cv); int dim = (int)(s.DimNow * 255); bool full = dim > 2;
            int bg = full ? (dim << 24) | (int)(dim * .05f) << 16 | (int)(dim * .03f) << 8 | (int)(dim * .13f) : 0; Px.Clear(t, bg, full || dimmed); dimmed = full;
            var st = g.Save(); g.ScaleTransform(cv.K, cv.K); g.TranslateTransform(-cv.OX, -cv.OY); g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAlias;

            // 第一层：实物
            if (s.OldDoor != null) DrawGate(s.OldDoor, s.OldDoor.FadeOut); if (s.Door != null) DrawGate(s.Door, 1);
            foreach (var q in s.Strings) DrawString(q);
            foreach (var c in s.Crackers) if (c.Vis && c.Pole == null) DrawCracker(c);
            foreach (var l in s.Grounds) DrawPile(l); foreach (var l in s.Active) DrawPile(l);
            foreach (var p in s.Pets) if (p.Behind) DrawPet(p, s);
            if (s.ShowTable && s.MainGround != null) DrawTable();
            if (!float.IsNaN(s.FenceX) && s.FenceA > 0) DrawFence();
            foreach (var tb in s.Tubes) if (tb.State != 0 && Vis(tb.X, tb.Y - 20 * S, 60 * S)) DrawTube(tb);
            // 客人和推车从主屏幕的边上进出：旁边还有一块屏幕时，别在那块上凭空冒出来
            var mainScr = s.Main; float midX = (vx0 + vx1) / 2, midY = (vy0 + vy1) / 2; bool guests = s.Screens.Count < 2 || (midX >= mainScr.Left && midX < mainScr.Right && midY >= mainScr.Top && midY < mainScr.Bottom);
            DrawToys(); if (guests) DrawCart();
            foreach (var k in s.Packets) if (Vis(k.X, k.Y, 40 * S)) DrawPacket(k);
            if (guests) foreach (var p in s.Guests) DrawPet(p, s);
            foreach (var p in s.Pets) if (!p.Behind && p.State != 2 && p.Scene == null) DrawPet(p, s);
            foreach (var p in s.Pets) if (!p.Behind && p.State != 2 && p.Scene != null) DrawPet(p, s);      // 正在演戏的画在前面
            foreach (var p in s.Pets) if (p.State == 2) DrawPet(p, s);
            foreach (var c in s.Crackers) if (c.Vis && c.Pole != null) DrawCracker(c);
            if (s.ScrollT >= 0 && s.ScrollWho != null) DrawScroll();
            foreach (var b in s.Poppers) if (Vis(b.X, b.Y, 20 * S)) DrawPopper(b);
            foreach (var f in s.Flies) if (Vis(f.X, f.Y, 40 * S)) DrawFly(f);
            foreach (var f in s.Fxs) if (Vis(f.X, f.Y, f.R * 2 + 40 * S)) DrawFx(f);
            foreach (var sp in s.Sparkles) if (Vis(sp.X, sp.Y, sp.Size + 4)) DrawSparkle(sp);

            // 第二层：光
            g.Flush(FlushIntention.Sync); Px.LightUp(t, s.Flashes, bg); EdgeLight(s); Light(s);

            // 第三层：字
            if (s.CountText != null && s.CountNum < 0) DrawCount();
            foreach (var b in s.Bubbles) DrawBubble(b); if (s.CardT >= 0) DrawCardBtn();
            if (s.CountNum > 0) DrawBigNum(); if (s.BigTextT >= 0) DrawBigText();
            g.Restore(st); g = null; return had || full || t.Any();
        }

        static void Light(Sim s)
        {
            foreach (var h in halos) { if (!Vis(h.X, h.Y, h.R)) continue; Px.Mark(tiles, h.X, h.Y, h.R); Px.Glow(h.X, h.Y, h.R, h.Rgb, h.Pw, h.Star); }
            foreach (var p in s.Puffs)
            {
                if (!Vis(p.X, p.Y, p.R)) continue; float q = p.Life / p.Max, a = p.A * q * Math.Min(1, (1 - q) * 6); Px.Mark(tiles, p.X, p.Y, p.R); Px.Smoke(p.X, p.Y, p.R, p.Rgb, a);
            }
            if (s.ShowTable && s.MainGround != null) Steam(s);
            foreach (var b in s.Bits)
            {
                if (!Vis(b.X, b.Y, 8 * S)) continue; float a = Math.Min(1, b.Life * 2); Px.Mark(tiles, b.X, b.Y, b.R * 2 + 2);
                if (b.Kind == 0) Px.Chip(b.X, b.Y, b.R, b.R * (.25f + .4f * Math.Abs((float)Math.Sin(b.Ph * 1.3f))), b.Rot, Px.Reds[b.Color % 12], a);
                else if (b.Kind == 1) { Px.Smoke(b.X, b.Y, b.R * 1.9f, 0xFFFFFF, .95f); }
                else if (b.Kind == 2) Px.Chip(b.X, b.Y, b.R * 1.3f, b.R * (.2f + .6f * Math.Abs((float)Math.Sin(b.Ph * 1.7f))), b.Rot, Sim.FireColors[b.Color % 8], a);
                else if (b.Kind == 3) { float w = Math.Abs((float)Math.Cos(b.Ph * 1.4f)); Px.Chip(b.X, b.Y, b.R * Math.Max(.2f, w), b.R, 0, w > .5f ? 0xFFD452 : 0xE0A02E, a); Px.Glow(b.X, b.Y, b.R * 2.2f, 0xFFC040, .35f * a, false); }
                else { int c = b.Color == 99 ? 0x3A343C : (b.Color == 98 ? 0x3A3230 : 0xFFF8EC); Px.Smoke(b.X, b.Y, b.R * 1.6f, c, .95f * a); }
            }
            foreach (var gl in s.Glows) { float q = gl.Life / gl.Max, r = gl.R * (1.35f - .45f * q * q); if (Vis(gl.X, gl.Y, r)) { Px.Mark(tiles, gl.X, gl.Y, r); Px.Glow(gl.X, gl.Y, r, gl.Rgb, gl.Power * q * q, false); } }      // 一朵烟花整体的光晕
            foreach (var r in s.Rockets) { if (!Vis(r.X, r.Y, 30 * S)) continue; Px.Mark(tiles, r.X, r.Y, 26 * S); Px.Streak(r.X, r.Y, r.X - r.VX * 2.4f, r.Y - r.VY * 2.4f, 1.9f * S, 0xFFD48A, .95f, 0); Px.Glow(r.X, r.Y, 9 * S, 0xFFE2B0, 1f, true); }
            var em = s.Em; int n = s.EmN;
            for (int i = 0; i < n; i++)
            {
                float x = em[i].X, y = em[i].Y, q = em[i].Life / em[i].Max, sz = em[i].Size; if (!Vis(x, y, 60 * S)) continue;
                int k = em[i].Kind; float age = 1 - q, a = q < .45f ? q / .45f : 1; int rgb = age < .42f ? em[i].Rgb : em[i].Rgb2;
                if (k == 3) { a *= Math.Sin(em[i].Ph + s.T * 31) > 0 ? 1.1f : .12f; }
                if (k == 1)
                {
                    float r = Math.Max(Math.Abs(x - em[i].TX), Math.Abs(y - em[i].TY)) + sz * 2 + 2; Px.Mark(tiles, (x + em[i].TX) / 2, (y + em[i].TY) / 2, r * .6f + 2);
                    Px.Streak(x, y, em[i].MX, em[i].MY, sz * .62f, rgb, .95f * a, .5f * a); Px.Streak(em[i].MX, em[i].MY, em[i].TX, em[i].TY, sz * .5f, em[i].Rgb2, .5f * a, 0); Px.Glow(x, y, sz * 1.5f, Lt(rgb, .45f), a, true); continue;
                }
                if (k == 2 || k == 5) { float l = k == 2 ? 1.6f : 0; if (l > 0) Px.Streak(x, y, x - em[i].VX * l, y - em[i].VY * l, sz * .55f, rgb, a, 0); Px.Mark(tiles, x, y, sz * 2 + 6 * S); Px.Glow(x, y, sz * 1.4f, rgb, a, true); continue; }
                Px.Mark(tiles, x, y, sz * 2.2f + 9 * S);
                if (age < .62f && !Lite) { float l = 5.5f; Px.Streak(x, y, x - em[i].VX * l, y - em[i].VY * l, sz * .5f, rgb, .75f * (1 - age / .62f), 0); Px.Mark(tiles, x - em[i].VX * l * .5f, y - em[i].VY * l * .5f, sz + Math.Max(Math.Abs(em[i].VX), Math.Abs(em[i].VY)) * l * .5f + 2); }
                Px.Glow(x, y, sz * (age < .12f ? 2.1f : 1.75f), age < .16f ? Lt(rgb, .6f) : rgb, a * 1.12f, true);
            }
            foreach (var f in s.Flashes) if (f.Life > f.Max * .72f && f.R > 260 * S) { float r = f.R * .24f; if (Vis(f.X, f.Y, r)) { Px.Mark(tiles, f.X, f.Y, r); Px.Glow(f.X, f.Y, r, Lt(f.Rgb, .5f), .75f * f.Now, false); } }
        }
        // 附近有烟花炸开：窗口上边沿也亮一下
        static void EdgeLight(Sim s)
        {
            if (s.Flashes.Count == 0 || Lite) return;
            foreach (var l in s.Active)
            {
                float y = l.Rect.Top - .5f; if (y < vy0 || y > vy1) continue; float step = 40 * S, r, gg, b, pr = 0, pg = 0, pb = 0;
                for (float x = l.Rect.Left; x < l.Rect.Right; x += step)
                {
                    float x1 = Math.Min(l.Rect.Right, x + step); Px.LightAt(s.Flashes, x1, y, out r, out gg, out b); int i = l.Idx((x + x1) / 2); float m = Math.Max(r, Math.Max(gg, b)), pm = Math.Max(pr, Math.Max(pg, pb));
                    if (l.In(i) && l.Vis[i] && Math.Max(m, pm) > 8) { float k = 255 / Math.Max(m, pm); int c = ((int)Math.Min(255, Math.Max(r, pr) * k) << 16) | ((int)Math.Min(255, Math.Max(gg, pg) * k) << 8) | (int)Math.Min(255, Math.Max(b, pb) * k); Px.Mark(tiles, (x + x1) / 2, y, step * .55f); Px.Streak(x, y, x1, y, 2.2f * S, c, pm / 255 * .8f, m / 255 * .8f); }
                    pr = r; pg = gg; pb = b;
                }
            }
        }

        // ================= 碎红 =================
        class PileCache { public Sprite Sp; public int Stamp = -1; public float T = -9, K; }
        static void DrawPile(Ledge l)
        {
            if (!l.Any || l.Rect.Right < vx0 || l.Rect.Left > vx1 || l.Rect.Top < vy0 - 2 || l.Rect.Top - l.Max > vy1) return;
            var c = l.Cache as PileCache; if (c == null || c.K != CK || c.Sp.W != (int)Math.Ceiling(l.Rect.Width * CK)) { c = new PileCache(); c.K = CK; c.Sp = new Sprite(); c.Sp.W = Math.Max(1, (int)Math.Ceiling(l.Rect.Width * CK)); c.Sp.H = (int)((l.Max + 5 * S) * CK) + 1; c.Sp.P = new int[c.Sp.W * c.Sp.H]; l.Cache = c; }
            if (c.Stamp != l.Stamp && (sim.T - c.T > .07f || sim.T < c.T)) { Px.Pile(c.Sp, l.H, CK, S); c.Sp.Scan(); c.Stamp = l.Stamp; c.T = sim.T; }
            float y = l.Rect.Top - c.Sp.H / CK; DirtyBox(l.Rect.Left, y, l.Rect.Right, l.Rect.Top); g.Flush(FlushIntention.Sync); Px.Blit(c.Sp, l.Rect.Left, y, 1, c.Sp.H, l.Ground ? null : l.Vis);
        }

        // ================= 灯笼 =================
        // (x, y) = 挂的那个点；r = 灯笼半径
        static void LanternArt(float x, float y, float r, float ang, float tang, int color, float lit)
        {
            int c0 = color == 0 ? 0xC41E28 : 0xE8862A, c1 = color == 0 ? 0xE23A2F : 0xF7A63A, c2 = color == 0 ? 0xFF7748 : 0xFFD070; float px = Math.Max(.8f, r * .07f);
            g.TranslateTransform(x, y); g.RotateTransform(-ang * 57.3f); Line(P(H(0xC99A3E), px * 1.2f), 0, 0, 0, r * .6f);
            Oval(Bh(c0), P(HA(Dk(c0, .5f), .9f), px * 1.7f), 0, r * 1.42f, r * 1.08f, r * .86f); Ell(Bh(c1), 0, r * 1.42f, r * .82f, r * .82f); Ell(Bh(c2), 0, r * 1.44f, r * .46f, r * .72f);
            var rib = P(HA(Dk(c0, .7f), .55f), px); g.DrawEllipse(rib, -r * .8f, r * .57f, r * 1.6f, r * 1.7f); g.DrawEllipse(rib, -r * .4f, r * .57f, r * .8f, r * 1.7f);
            g.FillRectangle(Bh(0xF3C04C), -r * .46f, r * .48f, r * .92f, r * .2f); g.FillRectangle(Bh(0xF3C04C), -r * .4f, r * 2.18f, r * .8f, r * .18f); Ell(B(70, 255, 255, 255), -r * .48f, r * 1.12f, r * .2f, r * .28f);
            g.TranslateTransform(0, r * 2.36f); g.RotateTransform(-(tang - ang) * 57.3f * 1.5f); var ts = P(H(0xE8453A), px * 1.25f); Line(P(H(0xF3C04C), px * 1.2f), 0, 0, 0, r * .3f); Ell(Bh(0xF3C04C), 0, r * .36f, r * .15f, r * .15f);
            float cu = (tang - ang) * r * .8f; for (int i = -1; i <= 1; i++) Line(ts, i * r * .05f, r * .46f, i * r * .2f + cu, r * 1.5f); g.RotateTransform((tang - ang) * 57.3f * 1.5f); g.TranslateTransform(0, -r * 2.36f);
            g.RotateTransform(ang * 57.3f); g.TranslateTransform(-x, -y);
        }
        static void DrawString(LanternString q)
        {
            float S0 = S, h = 100 * S * q.K; if (q.Y0 > vy1 || q.Y0 + h < vy0 || q.X1 < vx0 || q.X0 > vx1) return; int n = q.L.Count;
            if (n != 2 || q.Top)      // 绳子：不会动，存一张
            {
                KeyStart(q.X0, q.Y0); Key(q.X1 - q.X0, .05f); Key(q.K, .001f); Key(n, 0); int bits = 0; for (int i = 0; i < n; i++) if (q.L[i].Vis) bits |= 1 << (i & 31); Key(bits, 0); int how = Look(ref q.Pic); if (how == 1) BakeStart(q.X0 - 3 * S, q.Y0 - 3 * S, q.X1 + 3 * S, q.Y0 + 26 * S * q.K + 3 * S);
                if (how > 0) {
                var pt = new List<PointF>(); int m = n * 8; for (int i = 0; i <= m; i++) { float f = i / (float)m; pt.Add(new PointF(q.X0 + (q.X1 - q.X0) * f, q.Y0 + Sim.Sag(q, f, S))); }
                for (int i = 0; i < m; i++) { int li = Math.Min(n - 1, i / 8); if (!q.L[li].Vis) continue; Line(P(H(0x7E2A22), Math.Max(1.2f, 2.2f * S * q.K)), pt[i].X, pt[i].Y, pt[i + 1].X, pt[i + 1].Y); }
                }
                if (how == 1) BakeEnd(q.Pic); DirtyBox(q.X0, q.Y0 - 2 * S, q.X1, q.Y0 + 24 * S * q.K);
            }
            foreach (var a in q.L)
            {
                if (!a.Vis) continue; float grow = EaseOutBack(Sim.Clamp(q.Show * 1.4f - .1f * (a.Ph % 3) / 3, .01f, 1)), r = a.R * grow; if (!Vis(a.X, a.Y + r * 2, r * 5)) continue;
                float bx = a.X + (float)Math.Sin(a.Ang) * r * 1.42f, by = a.Y + (float)Math.Cos(a.Ang) * r * 1.42f; Dirty(a.X + (float)Math.Sin(a.Ang) * r * 2, a.Y + r * 2, r * 2.5f);
                KeyStart(a.X, a.Y); Key(a.Color, 0); Key(r, Tiny * .25f); Key(a.Ang, Tiny / (r * 3.9f)); Key(a.TAng, Tiny / (r * 3.1f)); int how = Look(ref a.Pic); if (how == 1) BakeStart(a.X - r * 5, a.Y - r * 5, a.X + r * 5, a.Y + r * 5); if (how > 0) LanternArt(a.X, a.Y, r, a.Ang, a.TAng, a.Color, 1); if (how == 1) BakeEnd(a.Pic);
                float fl = .86f + .08f * (float)Math.Sin(sim.T * 1.7f + a.Ph) + .05f * (float)Math.Sin(sim.T * 4.3f + a.Ph * 2) + a.Touch * .3f + sim.LanternBoost * .7f; int gc = a.Color == 0 ? 0xFF6A32 : 0xFFA03C;
                if (!Lite || q.Top) AddHalo(bx, by, r * (2.7f + sim.LanternBoost * .9f), gc, (.20f + a.Touch * .08f + sim.LanternBoost * .14f) * fl, false); AddHalo(bx, by, r * .95f, 0xFFB060, .34f * fl, false);
                if (sim.DayOff == 14 && q.Top) { float ry = a.Y + r * 3.1f; Rounded(Bh(0xFFF3D0), P(H(0xD9A03C), .8f * S), a.X - 9 * S, ry, 18 * S, 13 * S, 2 * S); Text("谜", F(9.5f * S, true, false), H(0xC02830), a.X, ry + 6.6f * S); Dirty(a.X, ry + 6 * S, 12 * S); }
            }
        }

        // ================= 春联、福 =================
        static void Paper(float w, float h, int seed)       // 洒金红纸
        {
            g.FillRectangle(Bh(0xC2202A), 0, 0, w, h); using (var lg = new LinearGradientBrush(new RectangleF(0, 0, w, h), Color.FromArgb(70, 255, 90, 70), Color.FromArgb(0, 255, 60, 60), 90)) g.FillRectangle(lg, 0, 0, w, h);
            var rnd = new Random(seed); int n = (int)(w * h / (34 * S * S)); for (int i = 0; i < n; i++) { float x = (float)rnd.NextDouble() * w, y = (float)rnd.NextDouble() * h, r = (.35f + (float)rnd.NextDouble() * .75f) * S; g.FillRectangle(B(rnd.Next(70, 170), 255, 206, 96), x, y, r * 1.3f, r); }
            float m = 2.6f * S; var p = P(H(0xF2C25A), Math.Max(1, 1.1f * S)); g.DrawPolygon(p, Pts(new[] { m, m, w - m, m, w - m, h - m, m, h - m }));
        }
        static void Gold(string s, float px, float x, float y) { var f = F(px, true, true); Text(s, f, HA(0x7A0F18, .75f), x + px * .035f, y + px * .045f); Text(s, f, H(0xFFDC86), x, y); }
        static void DrawGate(Gate d, float fade)
        {
            if (!Vis(d.Win.Left + d.Win.Width / 2f, d.Win.Top + d.Win.Height / 2f, Math.Max(d.Win.Width, d.Win.Height))) return;
            var c = sim.CurCouplet(); float w = d.W, h = d.Ht, op = Sim.Smooth(d.T / .85f);
            for (int k = 0; k < 2; k++)
            {
                string s = c[k]; float x = k == 0 ? d.LX : d.RX; if (s.Length == 0) continue; int kk = k;
                var sp = Baked("couplet" + k, s + w.ToString("0.0") + "x" + h.ToString("0"), w, h, delegate { Paper(w, h, 7 + kk); var ch = Sim.Glyphs(s); float gap = (h - w * .5f) / ch.Length, px = Math.Min(w * .84f, gap * .98f); for (int i = 0; i < ch.Length; i++) Gold(ch[i], px, w / 2, w * .25f + gap * (i + .5f)); });
                float hh = h * op; DirtyBox(x - 5 * S, d.Y - 3 * S, x + w + 5 * S, d.Y + hh + 8 * S); g.Flush(FlushIntention.Sync); Px.Blit(sp, x, d.Y, fade, (int)(hh * CK), null);
                if (op < .995f) { float y = d.Y + hh; Rounded(Bh(0xA81822), Out(0xA81822, 1.2f * S), x - 2 * S, y - 3 * S, w + 4 * S, 7 * S, 3 * S); Ell(Bh(0xF2C25A), x - 2 * S, y + .5f * S, 2.4f * S, 3 * S); Ell(Bh(0xF2C25A), x + w + 2 * S, y + .5f * S, 2.4f * S, 3 * S); }      // 还在往下展开：底下有个卷轴
            }
            if (d.Banner && op > .2f)
            {
                string s = c[2]; float bw = d.BanW, bh = d.BanH, pop = fade * Math.Min(1, (op - .2f) * 3);
                var sp = Baked("banner", s + bw.ToString("0.0"), bw, bh, delegate { Paper(bw, bh, 21); var ch = Sim.Glyphs(s); float gap = (bw - bh * .4f) / ch.Length; for (int i = 0; i < ch.Length; i++) Gold(ch[i], Math.Min(bh * .84f, gap), bh * .2f + gap * (i + .5f), bh / 2); });
                DirtyBox(d.BanX, d.BanY, d.BanX + bw, d.BanY + bh); g.Flush(FlushIntention.Sync); Px.Blit(sp, d.BanX, d.BanY, pop, sp.H, null);
            }
            if (d.Fu && op > .6f && fade > .5f)
            {
                float k = EaseOutBack((op - .6f) / .4f), r = d.FuS * .5f; Dirty(d.FuX, d.FuY, d.FuS * .78f); KeyStart(d.FuX, d.FuY); Key(k, .002f); Key(sim.FuAng, .1f); Key(d.FuS, .05f); int how = Look(ref d.Pic); if (how == 0) return; if (how == 1) BakeStart(d.FuX - d.FuS, d.FuY - d.FuS, d.FuX + d.FuS, d.FuY + d.FuS); var st = g.Save(); g.TranslateTransform(d.FuX, d.FuY); float a = sim.FuAng; g.RotateTransform(a); float wob = 1 + .12f * (float)Math.Sin(Math.PI * ((a % 180) / 180)); g.ScaleTransform(k * wob, k * wob);
                g.RotateTransform(45); g.FillRectangle(Bh(0xC2202A), -r, -r, r * 2, r * 2); float m = r * .86f; g.DrawPolygon(P(H(0xF2C25A), Math.Max(1, 1.2f * S)), Pts(new[] { -m, -m, m, -m, m, m, -m, m })); g.RotateTransform(-45); Gold("福", r * 1.42f, 0, r * .02f); g.Restore(st); if (how == 1) BakeEnd(d.Pic);
            }
        }

        // ================= 鞭炮 =================
        static void DrawCracker(Cracker c)
        {
            if (c.State == 3 || c.N <= 0) return; if (!Vis(c.X, c.Y + c.Len / 2, c.Len)) return; int left = c.Left; float ease = c.State == 0 ? EaseOutBack(c.Show) : 1, u = S * (c.Pole != null ? sim.PetK : 1);
            var a = c.At(0); var e = c.At(Math.Max(1, left)); DirtyBox(Math.Min(a.X, e.X) - 16 * u, a.Y - 8 * u, Math.Max(a.X, e.X) + 18 * u, e.Y + 22 * u);
            int how = 2; if (c.State == 0 && c.Pole == null)      // 挂着没点：跟灯笼一样留图
            {
                KeyStart(c.X, c.Y); Key(ease, .002f); Key(left, 0); Key(c.N, 0); Key(u, .001f); Key(c.Len, .05f); Key(c.Ang, Tiny / (c.Len * 1.2f + 1)); how = Look(ref c.Pic); if (how == 0) return;
                if (how == 1) BakeStart(c.X - c.Len - 30 * u, c.Y - 20 * u, c.X + c.Len + 30 * u, c.Y + c.Len + 40 * u);
            }
            Line(P(H(0x6E1A1A), 1.6f * u), a.X, a.Y - 3 * u, e.X, e.Y);
            int show = (int)(left * ease);
            for (int i = 0; i < show; i++)
            {
                var q = c.At(i + .5f); for (int k = -1; k <= 1; k += 2)
                {
                    float dx = k * 7.4f * u, dy = 5.6f * u, x1 = q.X + k * 1.2f * u, y1 = q.Y, x2 = x1 + dx, y2 = y1 + dy; int col = (i + (k > 0 ? 1 : 0)) % 5 == 3 ? 0xE8A02E : ((i + k) % 2 == 0 ? 0xDB2A30 : 0xC01E28);
                    Line(P(HA(Dk(col, .5f), .95f), 6f * u), x1, y1, x2, y2); Line(P(H(col), 4.6f * u), x1, y1, x2, y2); Line(P(H(0xFFD56A), 4.2f * u), x2 - dx * .08f, y2 - dy * .08f, x2, y2);
                }
            }
            Ell(Bh(0xF2C25A), a.X, a.Y - 1 * u, 3.6f * u, 3.6f * u); Star(a.X, a.Y - 1 * u, 7 * u, .5f, 4, .4f, Bh(0xDB2A30)); Ell(Bh(0xF2C25A), a.X, a.Y - 1 * u, 2.4f * u, 2.4f * u);
            if (c.State <= 1 && ease >= .99f)
            {
                var f = c.FuseTip(S); var b = c.At(c.N); float k = c.State == 1 ? Math.Min(1, c.T / .8f) : 0, fx = f.X + (b.X - f.X) * k, fy = f.Y + (b.Y - f.Y) * k; Curve(P(H(0xCFC3B2), 1.5f * u), b.X, b.Y, (b.X + fx) / 2 + 3 * u * (1 - k), (b.Y + fy) / 2, fx, fy);
                if (c.State == 1) AddHalo(fx, fy, 11 * S, 0xFFD890, 1, true);
            }
            if (how == 1) BakeEnd(c.Pic);
        }

        // ================= 烟花筒 =================
        static readonly int[] tubeCol = { 0xDB2F36, 0x2F63C4, 0x7A3FB8, 0x159A86 };
        static void TubeArt(float x, float y, float u, int kind, bool fuse, float burn, float alpha)       // 底边中点
        {
            int c = tubeCol[kind & 3]; float w = 8.6f * u, h = 28 * u; Rounded(B(HA(c, alpha)), P(HA(Dk(c, .5f), alpha), 1.8f * u), x - w, y - h, w * 2, h, 2 * u); g.FillRectangle(B(HA(Lt(c, .35f), .55f * alpha)), x - w * .72f, y - h + 3 * u, w * .4f, h - 6 * u);
            g.FillRectangle(B(HA(0xFFD056, alpha)), x - w, y - h + 5 * u, w * 2, 2.2f * u); g.FillRectangle(B(HA(0xFFD056, alpha)), x - w, y - 7 * u, w * 2, 2.2f * u); Star(x + .5f * u, y - 14.2f * u, 5.4f * u, .46f, 5, 0, B(HA(0xFFE27E, alpha))); Ell(B(HA(0xFFFFFF, alpha)), x - 5 * u, y - 19.6f * u, 1 * u, 1 * u); Ell(B(HA(0xFFFFFF, alpha)), x + 5.4f * u, y - 9 * u, 1 * u, 1 * u);
            g.FillEllipse(B(HA(Dk(c, .6f), alpha)), x - w, y - h - 2.6f * u, w * 2, 5.4f * u); g.FillEllipse(B(HA(0x2A1C22, alpha)), x - w * .72f, y - h - 1.7f * u, w * 1.44f, 3.6f * u);
            if (fuse && burn < 1) { float tx = x + 7 * u, ty = y - h + 10 * u * burn; Curve(P(HA(0xD8CBB8, alpha), 1.5f * u), x + 8 * u, y - h + 13 * u, x + 11.5f * u, y - h + 7 * u + 5 * u * burn, tx, ty); }
        }
        static void DrawTube(Tube t)
        {
            float k = t.Kick, st0 = t.State == 6 ? 1.05f : 1; Dirty(t.X, t.Y - 20 * S, 32 * S); var st = g.Save(); g.TranslateTransform(t.X, t.Y); g.ScaleTransform(1 + .16f * k, (1 - .2f * k) * st0); if (t.State == 3) g.RotateTransform((float)Math.Sin(t.T * 60) * 1.2f * (k + .2f));
            TubeArt(0, 0, S * sim.PetK, t.Kind, t.State == 1 || t.State == 2, t.State == 2 ? t.T / Tube.FuseLen : 0, Sim.Clamp(t.Fade, 0, 1)); g.Restore(st); float u = S * sim.PetK;
            if (t.State == 2) AddHalo(t.X + 7 * u, t.Y - 28 * u + 10 * u * t.T / Tube.FuseLen, 14 * S, 0xFFE0A0, 1.1f, true); if (k > .3f && t.State == 3) AddHalo(t.X, t.Y - 32 * u, 46 * S, 0xFFC878, k, true);
        }

        // ================= 小东西 =================
        static void Envelope(float cx, float cy, float w, float h, float rot, float a)
        {
            g.TranslateTransform(cx, cy); g.RotateTransform(rot * 57.3f); Rounded(B(HA(0xD8262E, a)), P(HA(0x8E1420, a), Math.Max(.7f, w * .09f)), -w / 2, -h / 2, w, h, w * .14f); Poly(B(HA(0xB91C26, a)), -w / 2, -h / 2 + w * .05f, w / 2, -h / 2 + w * .05f, 0, -h * .08f);
            Ell(B(HA(0xFFCF5A, a)), 0, -h * .06f, w * .2f, w * .2f); Line(P(HA(0xFFCF5A, a), w * .06f), -w * .3f, h * .3f, w * .3f, h * .3f); g.RotateTransform(-rot * 57.3f); g.TranslateTransform(-cx, -cy);
        }
        static void IngotArt(float x, float y, float k)
        {
            Blob(Bh(0xFFC63E), Out(0xE09A2A, 1.4f * k), x - 10 * k, y - 4 * k, x - 4.6f * k, y - 1 * k, x + 4.6f * k, y - 1 * k, x + 10 * k, y - 4 * k, x + 7 * k, y + 4.6f * k, x, y + 5.6f * k, x - 7 * k, y + 4.6f * k); Oval(Bh(0xFFE08A), null, x, y - 1.6f * k, 5.2f * k, 3.6f * k); Oval(B(170, 255, 255, 255), null, x - 1.6f * k, y - 3 * k, 1.8f * k, 1 * k);
        }
        static void DumplingArt(float x, float y, float k, float rot)
        {
            g.TranslateTransform(x, y); g.RotateTransform(rot * 57.3f); Blob(Bh(0xFFF6E6), Out(0xE0BE92, 1.3f * k), -9 * k, 2.6f * k, -6 * k, -3.4f * k, 0, -5.8f * k, 6 * k, -3.4f * k, 9 * k, 2.6f * k, 0, 5 * k); var p = P(H(0xDDBB90), .9f * k); for (int i = -2; i <= 2; i++) Line(p, i * 2.9f * k, -4.4f * k + Math.Abs(i) * 1.2f * k, i * 2.3f * k, -1.6f * k + Math.Abs(i) * .8f * k); g.RotateTransform(-rot * 57.3f); g.TranslateTransform(-x, -y);
        }
        static void DrawPacket(Packet p)
        {
            Dirty(p.X, p.Y, p.H * 1.9f); float op = p.State == 2 ? Math.Min(1, p.T / .25f) : 0, a = p.State == 2 ? Sim.Clamp((.9f - p.T) * 3, 0, 1) : 1, hop = p.State == 2 ? (float)Math.Sin(Math.Min(1, p.T / .3f) * Math.PI) * 9 * S : 0;
            if (p.Kind == 1) { var st = g.Save(); g.TranslateTransform(p.X, p.Y - hop); g.RotateTransform(p.Rot * 57.3f); if (a > .4f) IngotArt(0, 0, S * (.98f + op * .15f)); g.Restore(st); if (p.State == 1) AddHalo(p.X + 3 * S, p.Y - 3 * S, 9 * S, 0xFFE9A0, .4f + .4f * (float)Math.Max(0, Math.Sin(sim.T * 2.4f + p.X)), true); return; }
            if (op > 0 && a > .05f) { float up = op * p.H * .62f; Rounded(B(HA(0xFFE9A8, a)), P(HA(0xD9A03C, a), S), p.X - p.W * .38f, p.Y - hop - p.H * .5f - up, p.W * .76f, p.H * .8f, 2 * S); Ell(B(HA(0xF2B23A, a)), p.X, p.Y - hop - p.H * .32f - up, p.W * .17f, p.W * .17f); }
            Envelope(p.X, p.Y - hop, p.W, p.H, p.Rot, a); if (op > 0) Poly(B(HA(0xE8453A, a)), p.X - p.W / 2, p.Y - hop - p.H / 2, p.X + p.W / 2, p.Y - hop - p.H / 2, p.X, p.Y - hop - p.H * (.5f + .36f * op));
            if (p.State == 1) AddHalo(p.X + p.W * .3f, p.Y - p.H * .3f, 7 * S, 0xFFE9A0, .7f * (float)Math.Max(0, Math.Sin(sim.T * 2 + p.X)), true);
        }
        static void DrawPopper(Popper b) { Dirty(b.X, b.Y, 16 * S * (b.ScreenAge > 0 ? 1 + b.Age / b.ScreenAge * 2 : 1)); float k = S * 1.25f * (b.ScreenAge > 0 ? 1 + b.Age / b.ScreenAge * 2.2f : 1); g.TranslateTransform(b.X, b.Y); g.RotateTransform(b.Rot * 57.3f); Oval(Bh(0xF8ECDC), Out(0xE0B98C, 1.1f * k), 0, 1 * k, 3.1f * k, 3.5f * k); Poly(Bh(0xE85A4A), -1.6f * k, -2 * k, 1.6f * k, -2 * k, 2.6f * k, -6.4f * k, 0, -5 * k, -2.6f * k, -6.4f * k); g.RotateTransform(-b.Rot * 57.3f); g.TranslateTransform(-b.X, -b.Y); }
        static void DrawFly(Fly f)
        {
            Dirty(f.X, f.Y, 34 * S); if (f.Kind <= 1) { float k = f.Kind == 0 ? (f.Taken ? Math.Max(0, 1 - (f.T - .55f) * 3) : 1.35f) : 1.3f; if (k > .05f) DumplingArt(f.X, f.Y, S * k, f.Rot); }
            else if (f.Kind == 4) SkyLantern(f.X, f.Y, S * sim.PetK * Sim.Clamp((f.Life - f.T) * .5f, .1f, 1), 0);
            else if (f.Kind == 2) { float bob = f.To == null ? (float)Math.Sin(f.T * 3) * 3 * S : 0; Envelope(f.X, f.Y + bob, 22 * S, 30 * S, f.To == null ? (float)Math.Sin(f.T * 2) * .06f : f.Rot, 1); AddHalo(f.X, f.Y + bob, 40 * S, 0xFFC860, .3f, false); }
        }
        // 孔明灯。(x, y) = 灯口的中点
        static void SkyLantern(float x, float y, float k, float tilt)
        {
            float f = .8f + .2f * (float)Math.Sin(sim.T * 9 + x * .02f); Blob(Bh(0xFFC97A), Out(0xE09A4A, 1.5f * k), x - 13 * k, y, x - 20 * k, y - 24 * k, x - 15 * k, y - 42 * k, x, y - 47 * k, x + 15 * k, y - 42 * k, x + 20 * k, y - 24 * k, x + 13 * k, y, x, y + 2 * k); Blob(Bh(0xFFE3A6), null, x - 9 * k, y - 2 * k, x - 12.6f * k, y - 20 * k, x, y - 33 * k, x + 12.6f * k, y - 20 * k, x + 9 * k, y - 2 * k); Curve(P(HA(0xD98A3A, .6f), 1 * k), x - 7 * k, y - 45 * k, x - 9 * k, y - 24 * k, x - 6 * k, y); Curve(P(HA(0xD98A3A, .6f), 1 * k), x + 7 * k, y - 45 * k, x + 9 * k, y - 24 * k, x + 6 * k, y);
            Text("福", F(15 * k, true, true), HA(0xC02830, .85f), x, y - 25 * k); g.DrawEllipse(P(H(0xA8682E), 1.6f * k), x - 13 * k, y - 2 * k, 26 * k, 5 * k); Ell(Bh(0xFF8A2E), x, y - 2 * k, 2.6f * k, 4 * k * f); Ell(Bh(0xFFF0B0), x, y - 1.4f * k, 1.4f * k, 2.4f * k * f); Dirty(x, y - 22 * k, 34 * k); AddHalo(x, y - 18 * k, 62 * k, 0xFF9A40, .30f * f, false);
        }
        static void HeartArt(float x, float y, float r, Brush b) { gp.Reset(); gp.FillMode = FillMode.Winding; gp.AddBezier(x, y + r * .8f, x - r * 1.5f, y - r * .2f, x - r * .7f, y - r * 1.25f, x, y - r * .35f); gp.AddBezier(x, y - r * .35f, x + r * .7f, y - r * 1.25f, x + r * 1.5f, y - r * .2f, x, y + r * .8f); gp.CloseFigure(); g.FillPath(b, gp); }
        static void DrawSparkle(Sparkle p)
        {
            float a = Math.Min(1, p.Life * 1.6f), r = p.Size * (p.Kind == 1 ? .8f + .2f * (float)Math.Sin(p.Life * 9) : (float)Math.Sin(Math.Min(1, p.Life) * Math.PI)); if (r < .4f) return; Dirty(p.X, p.Y, p.Size * 1.6f);
            if (p.Kind == 1) { HeartArt(p.X, p.Y, r * 1.18f, B(HA(0x9C1F38, a * .8f))); HeartArt(p.X, p.Y, r, B(HA(0xFF5C74, a))); } else { Star(p.X, p.Y, r, .26f, 4, p.Life, B(HA(p.Kind == 0 ? 0xFFF6DA : 0xFFCB52, a))); AddHalo(p.X, p.Y, r * 1.3f, 0xFFD070, .45f * a, false); }
        }
        static void DrawFx(Fx f)
        {
            float q = f.Life / f.Max, k = 1 - q; Dirty(f.X, f.Y, f.R * 1.7f + 20 * S);
            switch (f.Kind)
            {
                case 0: Star(f.X, f.Y, f.R * (.6f + .5f * k), .46f, 9, f.Rot, B(HA(0xFFB02E, q))); Star(f.X, f.Y, f.R * (.38f + .3f * k), .5f, 8, f.Rot + .3f, B(HA(0xFFF6D6, q))); break;
                case 1: g.DrawEllipse(P(HA(0xFFE3A8, q * .8f), 3 * S * q + .6f), f.X - f.R * k, f.Y - f.R * k, f.R * 2 * k, f.R * 2 * k); break;
                case 2: { float w = f.R * 1.2f * (1 - Sim.Smooth(k * 2.2f) * .84f), y = f.Y + k * 16 * S; if (q > .05f) { Line(P(HA(0x6B4526, q), 1.6f * S), f.X, y, f.X, y + 34 * S); CanopyArt(f.X, y, Math.Max(3, w), 15 * S * (1 + k * 1.1f), f.Color, Math.Min(1, q * 1.7f)); } break; }
                case 5: Text("Z", F(f.R * (1 + k), true, false), HA(0xFFFFFF, Math.Min(1, q * 2)), f.X, f.Y); break;
                case 6: { float pop = EaseOutBack(Math.Min(1, k * 5)), y = f.Y - 8 * S * pop; string m = f.Color == 1 ? "！" : "？"; var fn = F(f.R * 2.3f, true, false); var c = HA(f.Color == 1 ? 0xFF5A3C : 0xFFC23C, Math.Min(1, q * 4)); for (int i = 0; i < 4; i++) Text(m, fn, HA(0xFFFFFF, Math.Min(1, q * 4) * .9f), f.X + (i % 2 * 2 - 1) * 1.3f * S, y + (i / 2 * 2 - 1) * 1.3f * S); Text(m, fn, c, f.X, y); break; }
                case 7: Text("♪", F(f.R * 2, true, false), HA(0xFFF0C0, Math.Min(1, q * 2)), f.X + (float)Math.Sin(k * 9) * 4 * S, f.Y); break;
                default: Ell(B(HA(0xEDE6DE, q * .5f)), f.X, f.Y, f.R * (.5f + k), f.R * (.4f + k * .8f)); break;
            }
        }

        // ================= 年夜饭圆桌 + 摔炮盒 =================
        static void DrawTable()
        {
            float x = sim.TableX, y = sim.TableY; if (!Vis(x, y - 40 * S, 140 * S)) return; int n = sim.Dumplings; bool yx = sim.DayOff == 14; float w = 200 * S, h = 96 * S, ox = 100 * S, hop = (float)Math.Sin(sim.TableHop * Math.PI) * 3 * S;
            var sp = Baked("table", n + (yx ? "y" : "d"), w, h, delegate { g.ScaleTransform(S, S); g.TranslateTransform(100, 94); TableArt(n, yx); }); DirtyBox(x - ox, y - 98 * S - hop, x + w - ox, y + 2); g.Flush(FlushIntention.Sync); Px.Blit(sp, x - ox, y - 94 * S - hop, 1, sp.H, null);
            AddHalo(x + 41 * S, y - 60 * S, 26 * S, 0xFF9A3C, .16f + .04f * (float)Math.Sin(sim.T * 9), false);
        }
        static void TableArt(int n, bool yx)      // 设计单位，桌脚中点 = (0,0)
        {
            // 摔炮盒
            Rounded(Bh(0xF5B52E), Out(0xE09A2A, 1.6f), -91, -17, 26, 17, 2); g.FillRectangle(Bh(0xD8262E), -91, -12.6f, 26, 8.6f); Text("摔炮", F(7.6f, true, false), H(0xFFF0C8), -78, -8.2f); for (int i = 0; i < 5; i++) { float px = -87.4f + i * 4.7f; Oval(Bh(0xF8ECDC), Out(0xE0B98C, .8f), px, -18.6f, 2.1f, 2.4f); Line(P(H(0xE85A4A), 1.5f), px, -20.6f, px + .5f - (i % 2), -23.4f); }
            // 桌布
            Blob(Bh(0xC2222C), Out(0xC2222C, 2), -58, -46, -60, -30, -62, -9, -46, -5.6f, -31, -9, -16, -4.6f, 0, -8.6f, 16, -4.6f, 31, -9, 46, -5.6f, 62, -9, 60, -30, 58, -46); for (int i = 0; i < 5; i++) { float fx = -46 + i * 23; Curve(P(HA(0x8E1420, .55f), 2), fx, -36, fx + (i - 2) * 1.4f, -20, fx + (i - 2) * 2, -7.6f); }
            Curve(P(H(0xF2C25A), 2f), -61, -13, -46, -9.6f, -31, -13, -16, -8.6f, 0, -12.6f, 16, -8.6f, 31, -13, 46, -9.6f, 61, -13); for (int i = 0; i < 3; i++) Star(-34 + i * 34, -26, 4.6f, .5f, 4, 0, Bh(0xF2C25A));
            Oval(Bh(0xD8363C), Out(0xA81822, 1.8f), 0, -46, 60, 10.4f); Oval(Bh(0xE85850), null, 0, -47, 54, 8.2f);
            // 鱼
            Oval(Bh(0xFFFFFF), Out(0xC9B8B0, 1.1f), -36, -48.6f, 17, 4.6f); Blob(Bh(0xE8833A), Out(0xB8561E, 1.2f), -50, -51.4f, -42, -56, -31, -54.6f, -25, -51.4f, -20, -55, -19.4f, -48.6f, -25, -50.4f, -32, -48.6f, -43, -48.4f); Oval(Bh(0xFFFFFF), null, -45.6f, -52.4f, 1.5f, 1.5f); Oval(Bh(Ink), null, -45.6f, -52.4f, .8f, .8f); for (int i = 0; i < 3; i++) Line(P(H(0xB8561E), 1), -39 + i * 4, -54, -38 + i * 4, -50.4f); for (int i = 0; i < 4; i++) Line(P(H(0x4CA85A), 1.5f), -44 + i * 6, -47.4f + (i % 2), -41 + i * 6, -48.6f + (i % 2));
            // 火锅
            Blob(Bh(0xD98A34), Out(0xB06A20, 1.4f), 27, -56, 55, -56, 52, -47.6f, 41, -45.4f, 30, -47.6f); Oval(Bh(0xF0B45A), Out(0xB06A20, 1.1f), 41, -56.6f, 14.4f, 3.6f); Oval(Bh(0xD9482E), null, 41, -56.8f, 12, 2.5f); Oval(Bh(0xFFE9C8), null, 36, -57.2f, 2.6f, 1.2f); Oval(Bh(0x5CB860), null, 45.6f, -57.2f, 2.8f, 1.1f); Blob(Bh(0xD98A34), Out(0xB06A20, 1.1f), 38, -57, 39, -65, 43, -65, 44, -57); 
            // 橘子、小酒杯
            for (int i = 0; i < 3; i++) { float ox = 15 + (i % 2) * 5 - (i == 2 ? 0 : 0), oy = -51 - (i == 2 ? 4.6f : 0); if (i == 2) ox = 17.6f; Oval(Bh(0xF9973A), Out(0xD06E1E, 1), ox + 2, oy, 3.2f, 3); Oval(Bh(0x4CA85A), null, ox + 2.4f, oy - 2.8f, 1.2f, .7f); }
            Blob(Bh(0xFFFFFF), Out(0xC9B8B0, .9f), -20, -46, -15, -46, -16, -42.4f, -19, -42.4f); Blob(Bh(0xFFFFFF), Out(0xC9B8B0, .9f), 22, -43.6f, 27, -43.6f, 26, -40, 23, -40);
            // 饺子（元宵那天是汤圆）
            Oval(Bh(0xFFFFFF), Out(0xC9B8B0, 1.2f), -1, -48, 17.6f, 5); Oval(Bh(0xE8EEF6), null, -1, -48.4f, 14, 3.4f); int[] row = { 4, 3, 2 }; int left = n;
            for (int r = 0; r < 3; r++) { int m = Math.Min(left, row[r]); left -= m; for (int i = 0; i < m; i++) { float dx = -1 + (i - (row[r] - 1) / 2f) * 7.4f, dy = -51 - r * 5; if (yx) { Oval(Bh(0xFFFDF6), Out(0xD9C6B0, 1), dx, dy, 3.9f, 3.7f); Oval(B(255, 255, 255, 255), null, dx - 1, dy - 1.2f, 1, .8f); } else DumplingArt(dx, dy, .62f, (i % 2 == 0 ? -.08f : .1f)); } }
            Line(P(H(0x8A4A2A), 1.3f), 6, -42.4f, 19, -45.6f); Line(P(H(0x8A4A2A), 1.3f), 7.6f, -41, 20.6f, -44.4f);
        }
        static void Steam(Sim s)
        {
            float x = s.TableX, y = s.TableY; if (!Vis(x, y - 80 * S, 90 * S)) return;
            for (int i = 0; i < (Lite ? 5 : 9); i++) { float sp = .2f + (i % 3) * .035f, q = (s.T * sp + i * .37f) % 1, bx = i % 3 == 0 ? 41 : (i % 3 == 1 ? 0 : -34), px = x + (bx + (float)Math.Sin(s.T * 1.3f + i * 2.1f + q * 5) * 5 * q + Wx(s) * q * 14) * S, py = y - (60 + q * 44) * S, r = (6 + q * 13) * S, a = .2f * (float)Math.Sin(q * Math.PI); Px.Mark(tiles, px, py, r); Px.Smoke(px, py, r, 0xFFFFFF, a); }
        }
        static float Wx(Sim s) { return s.Wind; }
        static void DrawFence()
        {
            float x = sim.FenceX, y = sim.MainGround.Rect.Top, k = EaseOutBack(sim.FenceA), h = 25 * S * k; if (!Vis(x, y, 60 * S)) return; Dirty(x, y - 14 * S, 34 * S); var o = P(H(0x9A8468), 1.6f * S); var w = Bh(0xFFF8EC);
            for (int i = 0; i < 2; i++) { g.FillRectangle(w, x - 19 * S, y - h * (.44f + i * .34f), 38 * S, 4 * S); Line(P(HA(0x9A8468, .8f), 1 * S), x - 19 * S, y - h * (.44f + i * .34f) + 4 * S, x + 19 * S, y - h * (.44f + i * .34f) + 4 * S); }
            for (int i = -1; i <= 1; i++) { float px = x + i * 12 * S; var pt = Pts(new[] { px - 3.6f * S, y, px - 3.6f * S, y - h, px, y - h - 5 * S * k, px + 3.6f * S, y - h, px + 3.6f * S, y }); g.DrawPolygon(o, pt); g.FillPolygon(w, pt); }
        }
        static void DrawScroll()
        {
            var l = sim.ScrollWho; float k = Sim.Smooth(Math.Min(1, sim.ScrollT / .5f)), fade = sim.ScrollT > 3.6f ? Math.Max(0, 1 - (sim.ScrollT - 3.6f)) : 1, u = l.U, x = l.X + l.Dir * 62 * u, y = l.Bottom - 50 * u, w = 134 * u, h = 34 * u;
            var sp = Baked("scroll", "恭喜发财" + u, w, h, delegate { Paper(w, h, 5); for (int i = 0; i < 4; i++) Gold("恭喜发财"[i].ToString(), h * .8f, w * (.14f + i * .24f), h * .5f); });
            float ww = w * k, x0 = l.Dir > 0 ? x : x - ww; DirtyBox(x0 - 8 * S, y - 6 * S, x0 + ww + 8 * S, y + h + 6 * S); g.Flush(FlushIntention.Sync); Px.Blit(sp, x0, y, fade, sp.H, k > .99f ? null : Cols((int)Math.Ceiling(w) + 2, (int)ww)); if (fade > .5f) for (int i = 0; i < 2; i++) { float bx = x0 + ww * i; Rounded(Bh(0xE8B04A), Out(0xB87A2A, 1.2f * u), bx - 2.4f * u, y - 4 * u, 4.8f * u, h + 8 * u, 2 * u); }
        }
        static bool[] Cols(int n, int on) { var v = new bool[n]; for (int i = 0; i < n && i < on; i++) v[i] = true; return v; }

        // ================= 对话框、大字、倒计时 =================
        static void DrawBubble(Bubble b)
        {
            float a = Math.Min(1, Math.Min(b.T * 8, (b.Life - b.T) * 4)), pop = EaseOutBack(Math.Min(1, b.T * 5)), x = b.X, y = b.Y; if (b.Who != null) { x = b.Who.X; y = b.Who.HeadTopY - 5 * S - (b.Who.Umb ? 20 * S : 0); } if (a <= 0 || !Vis(x, y, 400 * S)) return;
            bool red = b.Style == 1; float px = (b.Style == 2 ? 13.5f : (red ? 17f : 14f)) * S; var f = F(px, red || b.Style == 2, false); float tw = TextW(b.Text, f), w = tw + (b.Style == 2 ? 16 : 22) * S, h = px * 1.32f + (red ? 13 : 11) * S; if (b.Style != 0) y -= Sim.Smooth(b.T / b.Life) * 20 * S; float cy = y - h / 2 - 7 * S;
            Rectangle scr = sim.ScreenAt(x, y); float cx = Sim.Clamp(x, scr.Left + w / 2 + 6 * S, scr.Right - w / 2 - 6 * S); cy = Math.Max(cy, scr.Top + h / 2 + 6 * S); DirtyBox(cx - w / 2 - 6 * S, cy - h / 2 - 6 * S, cx + w / 2 + 6 * S, cy + h / 2 + 16 * S);
            var st = g.Save(); g.TranslateTransform(cx, cy); g.ScaleTransform(.6f + .4f * pop, .6f + .4f * pop); Color bg = red ? HA(0xC8222C, .97f * a) : (b.Style == 2 ? HA(0x1E1A28, .78f * a) : HA(0xFFFFFF, .97f * a)), fg = red ? HA(0xFFE29A, a) : (b.Style == 2 ? HA(0xFFFFFF, a) : HA(0x2A2230, a));
            Rounded(B(HA(0x000000, .13f * a)), null, -w / 2 - 1 * S, -h / 2 + 1.5f * S, w + 2 * S, h + 1.5f * S, h * .5f); if (b.Style == 0) { float tx = Sim.Clamp(x - cx, -w / 2 + 14 * S, w / 2 - 14 * S); Poly(B(bg), tx - 6 * S, h / 2 - 1.5f * S, tx + 6 * S, h / 2 - 1.5f * S, tx, h / 2 + 7 * S); }
            Rounded(B(bg), red ? P(HA(0xF2C25A, a), 1.4f * S) : null, -w / 2, -h / 2, w, h, h * .46f); Text(b.Text, f, fg, 0, 0); g.Restore(st);
        }
        static void DrawBigText()
        {
            Rectangle m = sim.Main; if (!Vis(m.Left + m.Width / 2, m.Top + m.Height / 2, m.Width / 2)) return; float t = sim.BigTextT, a = Math.Min(1, Math.Min(t * 1.4f, (sim.BigTextLife - t) * 1.1f)); if (a <= 0) return; float px = Math.Min(118 * S, m.Width * .095f), cx = m.Left + m.Width / 2f, cy = m.Top + m.Height * .47f;
            for (int row = 0; row < 2; row++)
            {
                string s = row == 0 ? sim.BigText1 : sim.BigText2; bool en = Latin(s); float z = row == 0 ? px : px * (en ? .35f : .62f), w = en ? TextW(s, Serif(z)) + z : z * (s.Length + .5f) * 1.06f, h = z * 1.5f;
                var sp = Baked("big" + row, s + z, w, h, delegate { if (en) { Gilded(s, Serif(z), z, w / 2, h / 2); return; } float gap = z * 1.06f; for (int i = 0; i < s.Length; i++) Gilded(s[i].ToString(), F(z, true, true), z, w / 2 + (i - (s.Length - 1) / 2f) * gap, h / 2); });
                float a2 = Sim.Clamp(a * 1.2f - row * .25f + (t > .8f ? .25f : 0), 0, 1), yy = cy + (row == 0 ? -h * .62f : h * (en ? .5f : .28f)) + (1 - Sim.Smooth(t * 1.2f - row * .3f)) * 26 * S; DirtyBox(cx - w / 2, yy, cx + w / 2, yy + h); g.Flush(FlushIntention.Sync); Px.Glow(cx, yy + h / 2, w * .5f, 0xFF7A2A, .16f * a2, false); Px.Mark(tiles, cx, yy + h / 2, w * .5f); Px.Blit(sp, cx - w / 2, yy, a2, sp.H, null);
            }
        }
        static void DrawCount()      // 除夕当天角上的小倒计时
        {
            Rectangle m = sim.Main; int ny = Lunar.NextNewYear(sim.Clock).Year; string head = Lang.Zh ? "离" + Lunar.Animal(ny) + "年" : "Year of the " + Lunar.AnimalEn(ny) + " in"; float w = Lang.Zh ? 176 * S : TextW(head, F(13 * S, false, false)) + 128 * S, h = 34 * S, x = m.Right - w - 16 * S, y = m.Top + 80 * S; if (!Vis(x + w / 2, y, w)) return; DirtyBox(x - 4 * S, y - 4 * S, x + w + 4 * S, y + h + 6 * S);
            Rounded(B(HA(0x1A1424, .78f)), P(HA(0xF2C25A, .55f), 1 * S), x, y, w, h, h / 2); Text(head, F(13 * S, false, false), H(0xFFD98A), Lang.Zh ? x + 42 * S : x + 18 * S + (w - 128 * S) / 2, y + h / 2); Text(sim.CountText, F(17 * S, true, false), H(0xFFFFFF), x + w - 60 * S, y + h / 2);
        }
        static void DrawBigNum()
        {
            Rectangle m = sim.Main; float cx = m.Left + m.Width / 2f, cy = m.Top + m.Height * .42f; if (!Vis(cx, cy, 300 * S)) return; float q = sim.CountPhase, z = 210 * S * (1 + .34f * (1 - EaseOutBack(Math.Min(1, q * 4)))), a = q > .8f ? 1 - (q - .8f) * 3.4f : 1; Dirty(cx, cy, 230 * S); string s = sim.CountNum.ToString();
            g.Flush(FlushIntention.Sync); Px.Mark(tiles, cx, cy, 300 * S); Px.Glow(cx, cy, 290 * S, 0xE0342A, .42f * a, false); g.DrawEllipse(P(HA(0xF2C25A, .3f), 5 * S), cx - 168 * S, cy - 168 * S, 336 * S, 336 * S); gp.Reset(); gp.AddArc(cx - 168 * S, cy - 168 * S, 336 * S, 336 * S, -90, 360 * (1 - q)); g.DrawPath(P(H(0xFFD56A), 7 * S), gp);
            var f = F(z, true, false); Text(s, f, HA(0x8E1420, a), cx + 4 * S, cy + 6 * S); Text(s, f, HA(0xFFEFC0, a), cx, cy);
        }
    }
}
