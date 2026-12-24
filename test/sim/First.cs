// 头一分钟：当自己是第一次打开的人。按真的开场走一遍（控制窗口开着），记下每件事第几秒发生，再隔几秒截一张整屏图拼起来。
// 用法：run.sh first [win|mac|hd150] [种子] [光标做什么：none|near|pick] —— none = 手没碰鼠标
using System;
using System.Collections.Generic;
using System.Drawing;

namespace CnyDesk
{
    static partial class Test
    {
        class Desk { public string Name; public int W, H; public float S, K; public Rectangle Work; public Rectangle Panel; }
        static Desk DeskOf(string n)
        {
            var d = new Desk { Name = n }; Rectangle full;
            if (n == "mac") { d.W = 1280; d.H = 832; d.S = 1; d.K = 1; full = new Rectangle(0, 29, 1280, 803); d.Work = new Rectangle(0, 29, 1280, 733); }
            else if (n == "hd150") { d.W = 1920; d.H = 1080; d.S = 1.5f; d.K = 1; d.Work = new Rectangle(0, 0, 1920, 1080 - 72); }
            else { d.W = 1920; d.H = 1080; d.S = 1; d.K = 1; d.Work = new Rectangle(0, 0, 1920, 1032); }
            int frame = n == "mac" ? 0 : (int)(31 * d.S); float k = PanelUI.Fit(d.Work.Height, frame, d.S), see = PanelUI.SeeH(d.Work.Height, frame, d.S); var sz = new Size((int)(PanelUI.W * k), (int)(see * k) + frame);
#if OLD
            d.Panel = new Rectangle(new Point(d.Work.X + (d.Work.Width - sz.Width) / 2, d.Work.Y + (d.Work.Height - sz.Height) / 2), sz); return d;
#else
            d.Panel = new Rectangle(PanelUI.Start(d.Work, sz, d.S), sz); return d;
#endif
        }
        static int First(string[] a)
        {
            var d = DeskOf(a.Length > 1 ? a[1] : "win"); int seed = a.Length > 2 ? int.Parse(a[2]) : 1; string mouse = a.Length > 3 ? a[3] : "none"; bool mac = d.Name == "mac";
            var sim = new Sim(seed); var t0 = new DateTime(2026, 12, 23, 20, 0, 0); double at = 0; sim.NowFunc = delegate { return t0.AddSeconds(at); };
            var scr = mac ? new Rectangle(0, 29, d.W, d.H - 29) : new Rectangle(0, 0, d.W, d.H); sim.SetDisplay(scr, new List<Rectangle> { scr }, new List<Rectangle> { d.Work }, 0, d.S);
            var pw = Win(77, d.Panel.X, d.Panel.Y, d.Panel.Width, d.Panel.Height); var wins = new List<WinInfo> { pw }; float[] shots = { 1, 3, 6, 9, 12, 15, 18, 22, 27, 33, 40, 50 };
            const int cw = 640; int ch = cw * d.H / d.W, cols = 3, rows = (shots.Length + 2) / 3, k = 0; var sheet = new int[cols * cw * rows * ch]; var seen = new HashSet<string>(); int lit = 0, blocked = 0, goods = 0;
            var host = new FakeHost { Shown = true, AutoHide = true, AutoBattery = true, Startup = true }; float pk = d.Panel.Width / (float)PanelUI.W; var ui = new PanelUI(sim, host); var mini = new MiniScene(d.Panel.Width, (int)(PanelUI.BannerH * pk), pk);
            using (var b = new Board(d.W, d.H, d.K, 0, 0))
                for (int f = 1; f <= 60 * 60; f++)
                {
                    at = f / 60.0; if (f % 5 == 1) sim.SetWindows(wins); sim.ActiveRect = d.Panel; var cur = new PointF(d.Panel.X + 200, d.Panel.Y + 300);
                    if (mouse != "none" && at > 12) { var q = sim.Pets.Find(p => p.State == 1 && p.On != null && p.On.Ground && p.Scene == null); if (q != null) cur = new PointF(q.X, q.Bottom - q.H * .5f); }
                    sim.UpdateHeld(cur, f * 17); sim.Step(1); sim.Sounds.Clear(); mini.Step(1);
                    foreach (var s in sim.Scenes) if (seen.Add("剧" + s.Name)) Console.WriteLine(at.ToString("0.0").PadLeft(5) + " 秒  剧情：" + s.Name);
                    foreach (var u in sim.Bubbles) if (seen.Add("话" + u.Text)) Console.WriteLine(at.ToString("0.0").PadLeft(5) + " 秒  " + (u.Who == null ? "字" : "说") + "：" + u.Text);
                    if (sim.BurstCount > lit) { if (lit == 0) Console.WriteLine(at.ToString("0.0").PadLeft(5) + " 秒  第一朵烟花炸开"); lit = sim.BurstCount; } if (sim.GoodsLeft() > 0 && goods == 0) { goods = 1; Console.WriteLine(at.ToString("0.0").PadLeft(5) + " 秒  第一件烟花落地"); } if (sim.Pets.Exists(p => p.State == 1) && seen.Add("落地")) Console.WriteLine(at.ToString("0.0").PadLeft(5) + " 秒  第一个小人落地");
                    if (sim.Toys.Count > 0 && sim.Scenes.TrueForAll(s => s.Name != "送年货") && blocked == 0 && sim.TheCart == null && at > 8) { blocked = 1; int no = 0, all = 0; foreach (var t in sim.Toys) if (t.State == 1) { all++; if (!sim.WantsMouse(new PointF(t.X, t.Y - 10 * d.S))) no++; } foreach (var t in sim.Tubes) if (t.Stay && t.State == 1) { all++; if (!sim.WantsMouse(new PointF(t.X, t.Y - 10 * d.S))) no++; } Console.WriteLine(at.ToString("0.0").PadLeft(5) + " 秒  地上 " + all + " 件，点了没反应的 " + no + " 件（挡在控制窗口上）"); }
                    if (k < shots.Length && at >= shots[k])
                    {
                        b.Draw(sim); Compose(sim, b, null, false); mini.Paint(); for (int j = 0; j < 3; j++) ui.Tick(.033f); PasteFull(d, ui, mini, pk, b);
                        int gx = k % cols * cw, gy = k / cols * ch; float q = d.W / (float)cw; for (int y = 0; y < ch; y++) for (int x = 0; x < cw; x++) { int r = 0, g = 0, bl = 0, n = 0; for (int yy = (int)(y * q); yy < (int)((y + 1) * q) && yy < d.H; yy++) for (int xx = (int)(x * q); xx < (int)((x + 1) * q); xx++) { int c = Last[yy * d.W + xx]; r += (c >> 16) & 255; g += (c >> 8) & 255; bl += c & 255; n++; } sheet[(gy + y) * cols * cw + gx + x] = x == 0 || y == 0 ? -1 : unchecked((int)0xFF000000) | r / n << 16 | g / n << 8 | bl / n; }
                        if (a.Length > 4) Png.Write(Out + "/first-" + d.Name + "-" + Lang.T("zh", "en") + "-" + shots[k] + ".png", d.W, d.H, Last, unchecked((int)0xFF000000)); k++;
                    }
                }
            string file = Out + "/first-" + d.Name + "-" + Lang.T("zh", "en") + ".png"; Png.Write(file, cols * cw, rows * ch, sheet, unchecked((int)0xFF000000)); Console.WriteLine(file + "  截图时刻（秒）：" + string.Join(" ", shots)); return 0;
        }
        // 把控制窗口贴到它在桌面上的位置，再把小人那一层盖上去（和真的一样：小人在窗口前面）
        static void PasteFull(Desk d, PanelUI ui, MiniScene mini, float pk, Board b)
        {
            int w = mini.W, h = (int)(PanelUI.H * pk), top = d.Panel.Bottom - Math.Min(h, d.Panel.Height); if (d.Name != "mac") top = d.Panel.Y + (int)(31 * d.S); var bm = new Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppPArgb); var g = Graphics.FromImage(bm); ui.View = Math.Min(PanelUI.H, (d.Panel.Bottom - top) / pk); Draw.PaintPanel(g, ui, pk); g.Flush(System.Drawing.Drawing2D.FlushIntention.Sync);
            var px = new int[w * h]; System.Runtime.InteropServices.Marshal.Copy(bm.Bits, px, 0, px.Length); var o = b.Pixels();
            for (int y = 0; y < h && top + y < d.Panel.Bottom; y++) for (int x = 0; x < w; x++)
                {
                    int s = px[y * w + x], q = 255 - (int)((uint)s >> 24), m = y < mini.H && x < mini.W ? mini.Out[y * mini.W + x] : 0, c = Over(s, m, q); int gi = (top + y) * d.W + d.Panel.X + x; if (gi >= o.Length || d.Panel.X + x >= d.W) continue; int t = o[gi]; Last[gi] = unchecked((int)0xFF000000) | Over(t, c, 255 - (int)((uint)t >> 24));
                }
        }
        static int Over(int s, int d, int a) { return Math.Min(255, ((s >> 16) & 255) + ((d >> 16) & 255) * a / 255) << 16 | Math.Min(255, ((s >> 8) & 255) + ((d >> 8) & 255) * a / 255) << 8 | Math.Min(255, (s & 255) + (d & 255) * a / 255); }
    }
}
