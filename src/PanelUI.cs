// 除夕桌面 CnyDesk —— 控制窗口的画面和点按：全部自己画，不依赖 Windows（所以在 Mac 上也能出图检查）。C# 5 语法。
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace CnyDesk
{
    // 控制窗口要用到、但得由 Windows 那边来做的事
    public interface IHost
    {
        bool Shown { get; set; } bool DesktopOnly { get; set; } bool AutoHide { get; set; } bool LowPower { get; set; } bool AutoBattery { get; set; } bool Startup { get; set; }
        int Volume { get; set; }      // 0 关 1 小 2 中 3 大
        string[] Screens { get; } bool ScreenOn(int i); void SetScreen(int i, bool on);
#if MAC
        bool InDock { get; set; }
#endif
        void Changed(); void SetWallpaper(); void RestoreWallpaper(); void Help(); void Quit();
    }

    public class PanelUI
    {
        public const int W = 440, H = 702, BannerH = 142;
#if MAC
        public const int TitleDY = 11;      // 给左上角的红绿灯按钮让地方
#else
        public const int TitleDY = 0;
#endif
        // 屏幕矮就整体缩小，保证整个窗口（frame = 标题栏和边框）放得进工作区；Inside = 把窗口挪回工作区里，放不下时先保证看得到左上角
        public static float Fit(int workH, int frame, float dpi) { return Math.Max(.5f, Math.Min(dpi, (workH - frame - 12 * dpi) / H)); }
        public static Point Inside(Rectangle work, Size s, Point p) { return new Point(Math.Max(work.Left, Math.Min(work.Right - s.Width, p.X)), Math.Max(work.Top, Math.Min(work.Bottom - s.Height, p.Y))); }
        public readonly Sim S; public readonly IHost Host; public int Page; public float T; public bool Dark; public string Tip = ""; public float TipT;
        public class Hit { public RectangleF R; public Action Go; public string Id; }
        public readonly List<Hit> Hits = new List<Hit>(); public string Hot = "", Down = ""; public readonly Dictionary<string, float> Anim = new Dictionary<string, float>();
        public readonly RectangleF[] Edits = new RectangleF[3]; public bool EditsOn;
        public Pet[] Icons;
        public PanelUI(Sim s, IHost h) { S = s; Host = h; }

        // 动画往目标靠一点；返回 true = 画面还在变，要接着重画
        public bool Tick(float dt) { T += dt; if (TipT > 0) TipT -= dt; return true; }
        public float To(string id, float want) { float v; if (!Anim.TryGetValue(id, out v)) v = want; v += (want - v) * .3f; if (Math.Abs(v - want) < .004f) v = want; Anim[id] = v; return v; }
        Hit At(float x, float y) { for (int i = Hits.Count - 1; i >= 0; i--) if (Hits[i].R.Contains(x, y)) return Hits[i]; return null; }
        public bool Move(float x, float y) { var h = At(x, y); Hot = h == null ? "" : h.Id; return h != null; }
        public void Press(float x, float y) { var h = At(x, y); Down = h == null ? "" : h.Id; }
        public void Release(float x, float y) { var h = At(x, y); string d = Down; Down = ""; if (h != null && h.Id == d && d != "") h.Go(); }
        public void Say(string s) { Tip = s; TipT = 2.6f; }
        // 点“来一段”：没显示就先显示出来
        public void Run(Func<bool> f, string ok, string busy) { if (!Host.Shown) Host.Shown = true; Say(f() ? ok : busy); }
    }

    // 控制窗口顶上那一条：一个迷你的除夕夜，小人在里面自己走来走去放烟花
    public class MiniScene
    {
        public readonly Sim Sim = new Sim(); public readonly int W, H; public readonly int[] Out; readonly int[] bg, px; public readonly float K; readonly Tiles tiles; bool dimmed; float next = 1.5f;
        readonly System.Runtime.InteropServices.GCHandle pin; readonly Bitmap bmp; readonly Graphics g; Canvas cv;
        public MiniScene(int w, int h, float k)
        {
            W = w; H = h; K = k; Out = new int[w * h]; bg = new int[w * h]; px = new int[w * h]; tiles = new Tiles(w, h);
            var p2 = System.Runtime.InteropServices.GCHandle.Alloc(bg, System.Runtime.InteropServices.GCHandleType.Pinned);
            try { using (var b = new Bitmap(w, h, w * 4, System.Drawing.Imaging.PixelFormat.Format32bppPArgb, p2.AddrOfPinnedObject())) using (var q = Graphics.FromImage(b)) Draw.Night(q, w, h, false); } finally { p2.Free(); }
            pin = System.Runtime.InteropServices.GCHandle.Alloc(px, System.Runtime.InteropServices.GCHandleType.Pinned); bmp = new Bitmap(w, h, w * 4, System.Drawing.Imaging.PixelFormat.Format32bppPArgb, pin.AddrOfPinnedObject()); g = Graphics.FromImage(bmp);
            cv = new Canvas(); cv.Bits = pin.AddrOfPinnedObject(); cv.W = w; cv.H = h; cv.K = k; cv.OX = 0; cv.OY = 0;
            int lw = (int)(w / k), lh = (int)(h / k); var r = new Rectangle(0, 0, lw, lh); Sim.AutoScenes = false; Sim.ShowTable = false; Sim.Countdown = false; Sim.WinLanterns = false; Sim.CoupletOn = false; Sim.Dim = false; Sim.Cap = 700; Sim.PetSize = 0; Sim.PetLevel = 1; Sim.MidnightYear = 9999; Sim.NowFunc = delegate { return new DateTime(2027, 1, 20, 20, 0, 0); };
            Sim.SetDisplay(r, new List<Rectangle> { r }, new List<Rectangle> { new Rectangle(0, 0, lw, lh - 5) }, 0, .8f); Sim.ClearScraps();
        }
        public void Step(float dt)
        {
            Sim.Step(dt); next -= dt / 60;
            if (next <= 0) { next = 1.6f + (float)Sim.Rnd.NextDouble() * 2.4f; float x = (.08f + .84f * (float)Sim.Rnd.NextDouble()) * W / K, y = (.26f + .2f * (float)Sim.Rnd.NextDouble()) * H / K; Sim.Launch(x, H / K * .9f, x + 6, y, new[] { 0, 1, 4, 5, 8, 0 }[Sim.Rnd.Next(6)], 21 + Sim.Rnd.Next(9), Sim.Rnd.Next(8)); }
            Sim.Sounds.Clear();
        }
        public void Paint()
        {
            Draw.Render(g, cv, Sim, tiles, ref dimmed); g.Flush(FlushIntention.Sync);
            for (int i = 0; i < px.Length; i++)
            {
                int s = px[i], d = bg[i] | unchecked((int)0xFF000000); if (s == 0) { Out[i] = d; continue; } int a = 255 - (int)((uint)s >> 24);
                Out[i] = unchecked((int)0xFF000000) | Math.Min(255, ((s >> 16) & 255) + ((d >> 16) & 255) * a / 255) << 16 | Math.Min(255, ((s >> 8) & 255) + ((d >> 8) & 255) * a / 255) << 8 | Math.Min(255, (s & 255) + (d & 255) * a / 255);
            }
        }
        public void Free() { g.Dispose(); bmp.Dispose(); if (pin.IsAllocated) pin.Free(); }
    }

    public static partial class Draw
    {
#if MAC
        const string WallNote = "换之前会先记住原来的壁纸，随时能换回来";
#else
        const string WallNote = "换之前会先把原来的壁纸备份到“图片”文件夹";
#endif
        static PanelUI ui; static int cBg, cCard, cText, cSub, cLine, cSeg, cSegOn; const int Accent = 0xD9363E;
        static void TextL(string s, float px, bool bold, Color c, float x, float y) { var f = F(px, bold, false); Text(s, f, c, x + TextW(s, f) / 2, y); }
        static void TextR(string s, float px, bool bold, Color c, float x, float y) { var f = F(px, bold, false); Text(s, f, c, x - TextW(s, f) / 2, y); }
        static void HitBox(string id, float x, float y, float w, float h, Action go) { var q = new PanelUI.Hit(); q.Id = id; q.R = new RectangleF(x, y, w, h); q.Go = go; ui.Hits.Add(q); }
        static int Mix(int a, int b, float t) { int r = (int)(((a >> 16) & 255) * (1 - t) + ((b >> 16) & 255) * t), gg = (int)(((a >> 8) & 255) * (1 - t) + ((b >> 8) & 255) * t), bl = (int)((a & 255) * (1 - t) + (b & 255) * t); return r << 16 | gg << 8 | bl; }
        static void Card(float x, float y, float w, float h) { Rounded(B(HA(0x000000, .05f)), null, x, y + 1.2f, w, h, 12); Rounded(Bh(cCard), null, x, y, w, h, 12); }
        static void Head(string s, float y) { TextL(s, 12, true, H(cSub), 28, y); }

        // 开关：整行都能点
        static void Switch(string id, string label, string sub, float x, float y, float w, float h, bool on, Action<bool> set)
        {
            float t = ui.To(id, on ? 1 : 0); if (ui.Hot == id) Rounded(B(HA(cText, .04f)), null, x + 4, y + 3, w - 8, h - 6, 8);
            if (sub == null) TextL(label, 13.5f, false, H(cText), x + 14, y + h / 2); else { TextL(label, 13.5f, false, H(cText), x + 14, y + h / 2 - 8); TextL(sub, 11, false, H(cSub), x + 14, y + h / 2 + 9); }
            float sx = x + w - 14 - 38, sy = y + h / 2 - 11; Rounded(Bh(Mix(cSeg, Accent, t)), null, sx, sy, 38, 22, 11); float kx = sx + 11 + 16 * t; Ell(B(HA(0x000000, .14f)), kx, sy + 12, 9.4f, 9.4f); Ell(Bh(0xFFFFFF), kx, sy + 11, 9, 9);
            HitBox(id, x, y, w, h, delegate { set(!on); ui.Host.Changed(); });
        }
        // 几选一
        static void Seg(string id, float x, float y, float w, string[] names, int cur, Action<int> set)
        {
            float cw = w / names.Length, t = ui.To(id, cur); Rounded(Bh(cSeg), null, x, y, w, 28, 8); float px = x + 2 + t * cw; Rounded(B(HA(0x000000, .10f)), null, px, y + 3, cw - 4, 24, 6.5f); Rounded(Bh(cSegOn), null, px, y + 2, cw - 4, 24, 6.5f);
            for (int i = 0; i < names.Length; i++) { int k = i; Text(names[i], F(12.5f, i == cur, false), H(i == cur ? cText : cSub), x + cw * i + cw / 2, y + 14); HitBox(id + i, x + cw * i, y, cw, 28, delegate { set(k); ui.Host.Changed(); }); }
        }
        static void Btn(string id, string label, float x, float y, float w, float h, bool main, Action go)
        {
            float d = ui.Down == id ? .12f : (ui.Hot == id ? .06f : 0); Rounded(Bh(Mix(main ? Accent : cSeg, ui.Dark ? 0xFFFFFF : 0x000000, d)), null, x, y, w, h, 8); Text(label, F(13, main, false), H(main ? 0xFFFFFF : cText), x + w / 2, y + h / 2); HitBox(id, x, y, w, h, go);
        }
        // 带小图的大按钮
        static void Tile(string id, string label, float x, float y, float w, float h, Action art, Action go)
        {
            bool hot = ui.Hot == id, dn = ui.Down == id; float t = ui.To(id, hot ? 1 : 0); Card(x, y, w, h); if (t > .01f) Rounded(B(HA(Accent, .07f * t + (dn ? .06f : 0))), null, x, y, w, h, 12); var st = g.Save(); g.TranslateTransform(x + w / 2, y + h - 30 - 2.5f * t + (dn ? 1.5f : 0)); art(); g.Restore(st); Text(label, F(12.5f, true, false), H(cText), x + w / 2, y + h - 15); HitBox(id, x, y, w, h, go);
        }
        static void PetIcon(int i, int kind, Act act, Prop pr, float k)
        {
            if (ui.Icons == null) ui.Icons = new Pet[8]; var p = ui.Icons[i]; if (p == null) { p = ui.Icons[i] = ui.S.NewPet(kind, 0, 0); p.Dir = 1; p.Turn = 1; p.U = k; p.H = Rig.H[kind] * k; p.W = Rig.W[kind] * k; p.State = kind == 4 ? 3 : 1; p.On = null; p.Do(act); p.Prop = pr; }
            p.X = 0; p.Bottom = 0; p.ActT += 1f / 30; p.Blink = 0; p.Cur = ui.S.PoseFor(p, p.Cur); float oS = S; var os = sim; S = 1; DrawPet(p, ui.S); S = oS; sim = os; halos.Clear();
        }

        // k = 缩放（150% 的屏幕传 1.5）。横幅那一块由外面贴图，这里只压上字
        public static void PaintPanel(Graphics gr, PanelUI u, float k)
        {
            var og = g; var ot = tiles; var os = sim; float oS = S, oK = CK; g = gr; tiles = null; ui = u; sim = u.S; S = 1; CK = 1; u.Hits.Clear(); u.EditsOn = false; var h = u.Host; var s = u.S;
            cBg = u.Dark ? 0x1C1C1E : 0xF5F5F7; cCard = u.Dark ? 0x2C2C2E : 0xFFFFFF; cText = u.Dark ? 0xF5F5F7 : 0x1D1D1F; cSub = u.Dark ? 0x9A9AA0 : 0x76767B; cLine = u.Dark ? 0x3A3A3C : 0xE8E8ED; cSeg = u.Dark ? 0x48484A : 0xE6E6EB; cSegOn = u.Dark ? 0x6C6C70 : 0xFFFFFF;
            var st0 = g.Save(); g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAlias; g.ScaleTransform(k, k); const int W = PanelUI.W, HH = PanelUI.H, BH = PanelUI.BannerH;
            // 横幅上的字
            using (var lg = new LinearGradientBrush(new RectangleF(0, -1, W, 92), Color.FromArgb(150, 8, 10, 34), Color.FromArgb(0, 8, 10, 34), 90f)) g.FillRectangle(lg, 0, 0, W, 90);
            Text("除夕桌面", F(27, true, true), HA(0x5A0E14, .8f), 20 + 56, 35 + PanelUI.TitleDY); Text("除夕桌面", F(27, true, true), H(0xFFDC86), 20 + 55, 34 + PanelUI.TitleDY); TextL(Lunar.Say(s.NowFunc()), 13, false, HA(0xFFFFFF, .92f), 22, 62 + PanelUI.TitleDY);
            g.FillRectangle(Bh(cBg), 0, BH, W, HH - BH);
            // 总开关
            float y = BH + 12; Card(16, y, W - 32, 48); Switch("shown", "显示在桌面上", h.Shown ? "小人、灯笼和烟花都在" : "全部藏起来了，程序还在", 16, y, W - 32, 48, h.Shown, v => h.Shown = v); y += 60;
            Seg("page", 16, y, W - 32, new[] { "来热闹", "布置", "其他" }, u.Page, v => u.Page = v); y += 40;
            if (u.Page == 0)
            {
                Head("马上来一段", y + 6); y += 20; float tw = (W - 32 - 24) / 4f, th = 92; const string busy = "正忙着呢，等一下下";
                Tile("t0", "放烟花", 16, y, tw, th, delegate { TubeArt(0, 0, 1.25f, 0, true, 0, 1); for (int i = 0; i < 9; i++) { double a = i * .7 + u.T * .4; float r = 13 + (i % 3) * 3.5f; Star((float)Math.Cos(a) * r, -48 + (float)Math.Sin(a) * r * .6f, 2.6f - i % 3 * .5f, .4f, 4, (float)a, Bh(new[] { 0xFFB02E, 0xFF5F5F, 0x5FA8FF }[i % 3])); } }, delegate { u.Run(delegate { s.StartShow(false); return true; }, "抬头看！", busy); });
                Tile("t6", "推车送货", 16 + tw + 8, y, tw, th, delegate { CartIcon(u.T); }, delegate { u.Run(s.StartCart, "推车从左边来了", s.TheCart != null ? "小车已经在路上了" : s.GoodsLeft() > 6 ? "地上还有好多，先放几个吧" : busy); });
                Tile("t1", "年兽来了", 16 + (tw + 8) * 2, y, tw, th, delegate { PetIcon(0, 3, Act.None, Prop.None, .62f); }, delegate { u.Run(s.StartNian, "看屏幕左下角……", s.Pets.Count == 0 ? "得有小人才行，先把小伙伴打开" : busy); });
                Tile("t2", "请财神", 16 + (tw + 8) * 3, y, tw, th, delegate { g.TranslateTransform(6, -3); PetIcon(1, 4, Act.Bow, Prop.None, .58f); }, delegate { u.Run(s.StartCaishen, "财神从右边来了", "财神已经在路上了"); }); y += th + 8;
                Tile("t3", "叫舞狮", 16, y, tw, th, delegate { PetIcon(2, 8, Act.None, Prop.None, .6f); }, delegate { u.Run(s.StartLion, "咚咚锵！", busy); });
                Tile("t4", "奶奶扫地", 16 + tw + 8, y, tw, th, delegate { PetIcon(3, 7, Act.None, Prop.Broom, .88f); }, delegate { u.Run(s.StartSweep, "奶奶来了", busy); });
                Tile("t5", "重看零点", 16 + (tw + 8) * 2, y, tw, th, delegate { float a = u.T * .8f; Ell(Bh(0xD8262E), 0, -29, 24, 24); Ell(Bh(0xFFF4DC), 0, -29, 20, 20); for (int i = 0; i < 12; i++) { double q = i * Math.PI / 6; Ell(Bh(i % 3 == 0 ? 0xD8262E : 0xD9B98A), (float)Math.Cos(q) * 16.5f, -29 + (float)Math.Sin(q) * 16.5f, i % 3 == 0 ? 1.7f : 1.1f, i % 3 == 0 ? 1.7f : 1.1f); } Line(P(H(0x3A2A36), 2.6f), 0, -29, (float)Math.Sin(-.12) * 9, -29 - 9.5f); Line(P(H(0x3A2A36), 1.9f), 0, -29, 0, -43); Ell(Bh(0xD8262E), 0, -29, 2.4f, 2.4f); }, delegate { u.Run(delegate { s.StartMidnight(); return true; }, "新年快乐！", busy); });
                Tile("t7", "开饭啦", 16 + (tw + 8) * 3, y, tw, th, delegate { float hop = (float)Math.Abs(Math.Sin(u.T * 2.4f)) * 2; Oval(Bh(0xF6F1EA), Out(0xD8CFC4, 1.6f), 0, -13, 26, 8); Oval(Bh(0xE4DBD0), null, 0, -14, 19, 5); DumplingArt(-11, -19, 1.05f, -.1f); DumplingArt(11, -19, 1.05f, .1f); DumplingArt(0, -16, 1.05f, 0); DumplingArt(0, -28 - hop, 1.05f, 0); for (int i = -1; i <= 1; i++) { float q = (float)Math.Sin(u.T * 3 + i) * 1.6f; Curve(P(HA(cSub, .55f), 1.6f), i * 9 + q, -40, i * 9 - q, -45, i * 9 + q, -50); } }, delegate { u.Run(s.StartEat, "开饭啦，去饭桌看看", s.ShowTable ? busy : "先在“布置”里把饭桌打开"); }); y += th + 12;
                Card(16, y, W - 32, 162); TextL("小伙伴", 13.5f, false, H(cText), 30, y + 24); Seg("lv", 116, y + 10, W - 32 - 114, new[] { "不要", "少", "正常", "多" }, s.PetLevel, v => { s.PetLevel = v; s.SyncPets(); });
                TextL("个头", 13.5f, false, H(cText), 30, y + 62); Seg("sz", 116, y + 48, W - 32 - 114, new[] { "小", "正常", "大" }, s.PetSize, v => { s.PetSize = v; s.SyncPets(); }); TextL("多久来一次", 13.5f, false, H(cText), 30, y + 100); Seg("busy", 116, y + 86, W - 32 - 114, new[] { "安静", "正常", "热闹" }, s.Busy, v => s.Busy = v);
                TextL("地上的烟花", 13.5f, false, H(cText), 30, y + 138); Seg("goods", 116, y + 124, W - 32 - 114, new[] { "不要", "少", "正常", "多" }, s.Stock, v => s.SetStock(v)); y += 162;
            }
            else if (u.Page == 1)
            {
                float cw = (W - 32) / 2f; Card(16, y, W - 32, 40 * 4 + 8); y += 4; Switch("d0", "屏幕顶的灯笼", null, 16, y, cw, 40, s.Lanterns, v => s.Lanterns = v); Switch("d1", "窗口上的灯笼", null, 16 + cw, y, cw, 40, s.WinLanterns, v => s.WinLanterns = v); y += 40;
                Switch("d2", "福字", null, 16, y, cw, 40, s.FuOn, v => s.FuOn = v); Switch("d3", "挂着的鞭炮", null, 16 + cw, y, cw, 40, s.CrackerOn, v => s.CrackerOn = v); y += 40;
                Switch("d4", "年夜饭圆桌", null, 16, y, cw, 40, s.ShowTable, v => s.ShowTable = v); Switch("d5", "除夕倒计时", null, 16 + cw, y, cw, 40, s.Countdown, v => s.Countdown = v); y += 40;
                Switch("d6", "碎红堆起来", null, 16, y, cw, 40, s.Scraps, v => { s.Scraps = v; if (!v) s.ClearScraps(); }); Switch("d7", "飘点小雪", null, 16 + cw, y, cw, 40, s.Snow, v => s.Snow = v); y += 56;
                bool mine = s.CoupletId == 3; float ch = 40 + 38 + (mine ? 108 : 62); Card(16, y, W - 32, ch); Switch("cp", "贴春联", null, 16, y, W - 32, 42, s.CoupletOn, v => s.CoupletOn = v); Seg("cid", 30, y + 44, W - 60, new[] { "窗外烟花", "开机大吉", Sim.Crash, "自己写" }, s.CoupletId, v => s.CoupletId = v);
                if (mine) { u.EditsOn = true; string[] nm = { "上联", "下联", "横批" }; for (int i = 0; i < 3; i++) { float ey = y + 80 + i * 34; TextL(nm[i], 12.5f, false, H(cSub), 30, ey + 14); Rounded(Bh(cSeg), null, 70, ey, W - 32 - 68, 28, 7); u.Edits[i] = new RectangleF(78, ey + 5, W - 32 - 84, 18); } }
                else { var c = s.CurCouplet(); string[] sh = { c[0], c[1], c[2] }; for (int i = 0; i < 2; i++) { float px = 30 + i * 146; Rounded(Bh(0xC8202A), null, px, y + 88, 138, 34, 3); Text(sh[i], F(16, true, true), H(0xFFDC86), px + 69, y + 105); } Rounded(Bh(0xC8202A), null, 322, y + 88, 88, 34, 3); Text(sh[2], F(16, true, true), H(0xFFDC86), 366, y + 105); }
                y += ch + 12; Btn("w0", "换成除夕夜壁纸", 16, y, (W - 42) * .5f, 34, true, h.SetWallpaper); Btn("w1", "换回我原来的壁纸", 26 + (W - 42) * .5f, y, (W - 42) * .5f, 34, false, h.RestoreWallpaper); y += 44; TextL(WallNote, 11, false, H(cSub), 20, y + 2);
            }
            else
            {
                var scr = h.Screens; Card(16, y, W - 32, 48); TextL("声音", 13.5f, false, H(cText), 30, y + 24); Seg("vol", 116, y + 10, W - 32 - 114, new[] { "关", "小", "中", "大" }, h.Volume, v => h.Volume = v); y += 58;
                Card(16, y, W - 32, 48 + 48); TextL("显示位置", 13.5f, false, H(cText), 30, y + 24); Seg("pos", 116, y + 10, W - 32 - 114, new[] { "窗口上面", "只在桌面上" }, h.DesktopOnly ? 1 : 0, v => h.DesktopOnly = v == 1); Switch("ah", "看全屏视频、打游戏时自动藏起来", null, 16, y + 48, W - 32, 44, h.AutoHide, v => h.AutoHide = v); y += 106;
                if (scr.Length > 1) { Card(16, y, W - 32, 48); TextL("显示屏幕", 13.5f, false, H(cText), 30, y + 24); float bw = (W - 32 - 114) / (float)scr.Length; for (int i = 0; i < scr.Length; i++) { int q = i; bool on = h.ScreenOn(i); Btn("sc" + i, scr[i], 116 + bw * i, y + 10, bw - 6, 28, on, delegate { h.SetScreen(q, !on); h.Changed(); }); } y += 58; }
                Card(16, y, W - 32, 40 * 4 + 8); y += 4; Switch("o0", "大姨来串门", null, 16, y, W - 32, 40, s.AuntOn, v => { s.AuntOn = v; if (!v) s.EndScene("大姨"); }); y += 40; Switch("o1", "用电池时自动省电", null, 16, y, W - 32, 40, h.AutoBattery, v => h.AutoBattery = v); y += 40; Switch("o2", "一直省电（30 帧、烟花少一点）", null, 16, y, W - 32, 40, h.LowPower, v => h.LowPower = v); y += 40;
#if MAC
                Switch("o3", "开机自动启动", null, 16, y, (W - 32) / 2f, 40, h.Startup, v => h.Startup = v); Switch("o4", "显示在程序坞", null, 16 + (W - 32) / 2f, y, (W - 32) / 2f, 40, h.InDock, v => h.InDock = v); y += 56;
#else
                Switch("o3", "开机自动启动", null, 16, y, W - 32, 40, h.Startup, v => h.Startup = v); y += 56;
#endif
                Btn("help", "怎么玩", 16, y, (W - 42) * .5f, 34, false, h.Help); Btn("quit", "退出程序", 26 + (W - 42) * .5f, y, (W - 42) * .5f, 34, false, h.Quit);
            }
            if (u.TipT > 0) { float a = Math.Min(1, u.TipT * 3); var f = F(13, true, false); float tw2 = TextW(u.Tip, f) + 32; Rounded(B(HA(u.Dark ? 0x636366 : 0x1D1D1F, .94f * a)), null, W / 2f - tw2 / 2, HH - 46, tw2, 32, 16); Text(u.Tip, f, HA(0xFFFFFF, a), W / 2f, HH - 30); }
            g.Restore(st0); g = og; tiles = ot; sim = os; S = oS; CK = oK;
        }
    }
    public partial class Sim { public Pose PoseFor(Pet p, Pose cur) { var t = PoseOf(p); cur.Mix(ref t, .3f, .3f); return cur; } }
}
