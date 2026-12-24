// 头一分钟的规矩、各种屏幕：两块大小和缩放不同的屏、副屏在左边或上面、中途拔掉、4K 200%、144 Hz、任务栏在四边或自动隐藏
using System;
using System.Collections.Generic;
using System.Drawing;

namespace CnyDesk
{
    static partial class Test
    {
        // 真的开场：控制窗口开着，按规则放好，跑 secs 秒。each 每帧叫一次
        static Sim Opening(Desk d, int seed, float secs, int told, Action<Sim, float> each)
        {
            var s = new Sim(seed); var t0 = new DateTime(2026, 12, 23, 20, 0, 0); s.NowFunc = delegate { return t0.AddSeconds(s.T); }; s.Told = told;
            var scr = new Rectangle(0, 0, d.W, d.H); s.SetDisplay(scr, new List<Rectangle> { scr }, new List<Rectangle> { d.Work }, 0, d.S); var wins = new List<WinInfo> { Win(77, d.Panel.X, d.Panel.Y, d.Panel.Width, d.Panel.Height) }; s.ActiveRect = d.Panel;
            for (int f = 0; f < secs * 60; f++) { if (f % 5 == 0) s.SetWindows(wins); s.Step(1); s.Sounds.Clear(); if (each != null) each(s, f / 60f); } return s;
        }
        static int Said(HashSet<string> h, string zh, string en) { return h.Contains(Lang.T(zh, en)) ? 1 : 0; }

        static void FirstCheck()
        {
            Console.WriteLine("== 头一分钟");
            foreach (string name in new[] { "win", "mac", "hd150" })
            {
                var d = DeskOf(name); int soon = 0, all = 0, reach = 0, hint = 0, lit = 0; const int N = 12;
                for (int k = 0; k < N; k++)
                {
                    float first = 99; var said = new HashSet<string>(); int n = 0, no = 0; bool looked = false, demo = false;
                    Opening(d, 900 + k, 45, 0, delegate(Sim s, float t)
                    {
                        if (s.BurstCount > 0 && first > 90) first = t; foreach (var b in s.Bubbles) said.Add(b.Text); if (s.SceneOn("点着玩") && t < 35) demo = true;
                        if (!looked && t > 12 && s.TheCart == null && !s.SceneOn("送年货")) { looked = true; foreach (var q in s.Toys) if (q.State == 1) { n++; if (!s.WantsMouse(new PointF(q.X, q.Y - 10 * d.S))) no++; } foreach (var q in s.Tubes) if (q.Stay && q.State == 1) { n++; if (!s.WantsMouse(new PointF(q.X, q.Y - 10 * d.S))) no++; } }
                    });
                    if (first < 3.5f) soon++; if (looked && n >= 5) all++; if (no == 0) reach++; hint += Said(said, "点一下就能放哦～", "Click one to light it~"); if (demo) lit++;
                }
                Ok(soon == N, name + "：每次 3.5 秒内就有烟花炸开（" + soon + "/" + N + "）"); Ok(all == N && reach >= N - 1, name + "：地上的烟花都点得到，没压在控制窗口后面（" + reach + "/" + N + "）"); Ok(hint == N && lit >= N - 2, name + "：小羊都会告诉你点一下就能放，小人 35 秒内会示范一次（" + lit + "/" + N + "）");
            }
            var w = DeskOf("win");
            { var said = new HashSet<string>(); var s = Opening(w, 940, 90, 7, delegate(Sim q, float t) { foreach (var b in q.Bubbles) said.Add(b.Text); var p = q.Pets.Find(z => z.State == 1 && z.Scene == null); if (p != null) q.UpdateHeld(new PointF(p.X, p.Bottom - p.H / 2), (long)(t * 1000)); }); Ok(Said(said, "点一下就能放哦～", "Click one to light it~") + Said(said, "把我拎起来试试～", "Try picking me up~") == 0, "都说过了：以后一句也不再提"); }
            { int n = 0; bool was = false, save = false; string line = Lang.T("把我拎起来试试～", "Try picking me up~"); var s = Opening(w, 941, 120, 0, delegate(Sim q, float t) { bool on = q.Bubbles.Exists(b => b.Text == line); if (on && !was) { n++; save = q.SaveWanted; } was = on; if (t > 20) { var p = q.Pets.Find(z => z.State == 1 && z.Scene == null); if (p != null) q.UpdateHeld(new PointF(p.X, p.Bottom - p.H / 2), (long)(t * 1000)); } }); Ok(n == 1 && save && (s.Told & 2) != 0, "鼠标停在小人旁边：说一次“把我拎起来试试”，记住了，两分钟里不再说（说了 " + n + " 次）"); }
            { int n = 0; string line = Lang.T("把我拎起来试试～", "Try picking me up~"); Opening(w, 942, 60, 0, delegate(Sim q, float t) { q.UpdateHeld(new PointF(w.Panel.X + 200, w.Panel.Y + 300), (long)(t * 1000)); if (q.Bubbles.Exists(b => b.Text == line)) n++; }); Ok(n == 0, "手在控制窗口里忙着：不来打扰"); }
            { var s = Opening(w, 943, 25, 0, null); var p = s.Pets.Find(z => z.State == 1); s.Told = 0; var at = new PointF(p.X, p.Bottom - p.H / 2); s.UpdateHeld(at, 0); s.MouseDown(at, 0); s.UpdateHeld(new PointF(at.X + 60, at.Y - 200), 50); bool a = (s.Told & 2) != 0; s.MouseUp(60); var q = s.Toys.Find(z => z.State == 1); if (q != null) Click(s, q.X, q.Y - 10); Ok(a && (s.Told & 1) != 0, "自己先玩过的：那句话就不用说了"); }
            { var s = Quiet(944, new DateTime(2027, 1, 10, 20, 0, 0), true); s.AutoScenes = true; s.Told = 3; string line = Lang.T("点一下就响", "Click to set it off"); int n = 0; for (int i = 0; i < 60 * 30; i++) { var c = s.Crackers.Find(z => z.Vis && z.State == 0 && z.Pole == null); if (c != null) { var f = c.FuseTip(s.S); s.UpdateHeld(new PointF(f.X + 40, f.Y), i * 16); } s.SetWindows(wins1); s.Step(1); if (s.Bubbles.Exists(b => b.Text == line)) n++; } Ok(n > 60 && n < 400, "鼠标停在窗口的鞭炮旁边：提示一次“点一下就响”"); }
            { var s = new Sim(945); s.NowFunc = delegate { return new DateTime(2026, 12, 23, 20, 0, 0); }; s.Busy = 0; var r = new Rectangle(0, 0, 1920, 1080); s.SetDisplay(r, new List<Rectangle> { r }, new List<Rectangle> { new Rectangle(0, 0, 1920, 1032) }, 0, 1); for (int i = 0; i < 600; i++) s.Step(1); Ok(s.BurstCount == 0, "选了“安静”：开场不放烟花"); }
        }

        class Rig2 { public Sim S; public List<Rectangle> Scr = new List<Rectangle>(), Work = new List<Rectangle>(); public List<float> K = new List<float>(); public Rectangle VS; public int Main; }
        static void Show(Rig2 r) { r.VS = r.Scr[0]; foreach (var q in r.Scr) r.VS = Rectangle.Union(r.VS, q); var us = new List<Rectangle>(); for (int i = 0; i < r.Scr.Count; i++) us.Add(Sim.Usable(r.Scr[i], r.Work[i])); r.S.SetDisplay(r.VS, us, r.Work, r.Main, r.K[r.Main], r.K); }
        static Rig2 Screens(int seed, int main, params object[] q) { var r = new Rig2(); r.S = new Sim(seed); var day = new DateTime(2027, 1, 10, 20, 0, 0); r.S.NowFunc = delegate { return day.AddSeconds(r.S.T); }; r.Main = main; for (int i = 0; i < q.Length; i += 3) { r.Scr.Add((Rectangle)q[i]); r.Work.Add((Rectangle)q[i + 1]); r.K.Add((float)q[i + 2]); } Show(r); return r; }
        static Rectangle Rc(int x, int y, int w, int h) { return new Rectangle(x, y, w, h); }
        // 跑 secs 秒，每样剧情都来一遍；画出来，留意跑没跑出屏幕
        static string Tour(Rig2 r, float secs, float[] beat, Action<int> each)
        {
            var s = r.S; var boards = new List<Board>(); foreach (var q in r.Scr) boards.Add(new Board(q.Width / 4, q.Height / 4, .25f, q.X, q.Y)); string bad = null; var wins = new List<WinInfo>(); var seen = new HashSet<string>(); int n = (int)(secs * 60);
            for (int i = 0; i < r.Scr.Count; i++) { var w = r.Work[i]; wins.Add(Win(10 + i, w.X + w.Width / 5, w.Y + w.Height / 4, w.Width / 2, w.Height / 2)); }
            for (int f = 0; f < n && bad == null; f++)
            {
                if (f % 5 == 0) s.SetWindows(wins); if (f % 900 == 600) { int k = f / 900 % 7; if (k == 0) s.StartNian(); if (k == 1) s.StartCaishen(); if (k == 2) s.StartLion(); if (k == 3) s.StartEat(); if (k == 4) s.StartFireworkScene(true); if (k == 5) s.StartSweep(); if (k == 6) s.StartMidnight(); }
                float dt = beat == null ? 1 : beat[f % beat.Length]; s.Step(dt); foreach (var sc in s.Scenes) seen.Add(sc.Name); s.Sounds.Clear(); bad = Broken(s, dt / 60); if (f % 40 == 0) foreach (var b in boards) b.Draw(s); if (each != null) each(f);
                foreach (var p in s.Pets) if (p.State == 1 && p.On != null && p.On.Ground && Math.Abs(p.Bottom - p.On.Rect.Top) > 6 * s.S) bad = "小人没站在任务栏上";
            }
            foreach (var b in boards) b.Dispose(); return bad == null && seen.Count < 5 ? "只演了 " + seen.Count + " 种" : bad;
        }
        static float TopR(Sim s, Rectangle scr) { float m = 0; foreach (var q in s.Strings) if (q.Top && q.X0 >= scr.Left - 9 && q.X1 <= scr.Right + 9 && Math.Abs(q.Y0 - scr.Top) < 60) foreach (var l in q.L) m = Math.Max(m, l.R); return m; }

        static void ScreenCheck()
        {
            Console.WriteLine("== 各种屏幕（模拟）"); Func<string, string> ok = e => e == null ? "" : "：" + e;
            var A = Rc(0, 0, 1920, 1080); var Aw = Rc(0, 0, 1920, 1032);
            { var r = Screens(950, 0, Rc(0, 0, 3840, 2160), Rc(0, 0, 3840, 2064), 2f, Rc(3840, 0, 1920, 1080), Rc(3840, 0, 1920, 1040), 1f); string e = Tour(r, 100, null, null); float a = TopR(r.S, r.Scr[0]), b = TopR(r.S, r.Scr[1]); Ok(e == null, "主屏 4K 200%，右边 1080p 100%" + ok(e)); Ok(a > 30 && Math.Abs(a / b - 2) < .1f, "副屏上的灯笼按副屏自己的缩放画（主 " + a.ToString("0") + "，副 " + b.ToString("0") + "）"); }
            { var r = Screens(951, 0, A, Aw, 1f, Rc(-1366, 200, 1366, 768), Rc(-1366, 200, 1366, 728), 1.25f); string e = Tour(r, 100, null, null); Ok(e == null && TopR(r.S, r.Scr[1]) > 0, "副屏在左边、矮一截" + ok(e)); }
            { var r = Screens(952, 1, Rc(0, -1440, 2560, 1440), Rc(0, -1440, 2560, 1440), 1f, Rc(300, 0, 1920, 1080), Rc(300, 0, 1920, 1008), 1.5f); string e = Tour(r, 100, null, null); Ok(e == null && TopR(r.S, r.Scr[0]) > 0, "副屏在上面、没有任务栏" + ok(e)); }
            {
                int fine = 0; string e = null; for (int k = 0; k < 8 && e == null; k++) { var r = Screens(960 + k, k % 2, A, Aw, 1f, Rc(1920, 0, 2560, 1440), Rc(1920, 0, 2560, 1380), 1.25f); e = Tour(r, 11 + k * 1.7f, null, null); if (e != null && e.StartsWith("只演了")) e = null; if (e != null) break; if (k % 3 == 0) r.S.StartCart(); r.Scr.RemoveAt(1); r.Work.RemoveAt(1); r.K.RemoveAt(1); r.Main = 0; Show(r); for (int i = 0; i < 60 * 25 && e == null; i++) { r.S.Step(1); e = Broken(r.S, 1 / 60f); } if (e == null && r.S.Pets.TrueForAll(p => p.X > 0 && p.X < 1920) && r.S.Toys.TrueForAll(t => t.X > 0 && t.X < 1920)) fine++; }
                Ok(fine == 8, "演到一半拔掉一块（有时拔的是主屏）：小人和烟花都回到剩下那块（" + fine + "/8）" + ok(e));
            }
            { var r = Screens(970, 0, Rc(0, 0, 3840, 2160), Rc(0, 0, 3840, 2064), 2f); string e = Tour(r, 100, null, null); Ok(e == null, "4K 200%" + ok(e)); }
            foreach (var t in new[] { new { N = "左边", W = Rc(80, 0, 1840, 1080), B = Rc(0, 0, 80, 1080) }, new { N = "右边", W = Rc(0, 0, 1840, 1080), B = Rc(1840, 0, 80, 1080) }, new { N = "上面", W = Rc(0, 48, 1920, 1032), B = Rc(0, 0, 1920, 48) } })
            {
                var r = Screens(971, 0, A, t.W, 1f); r.S.Bars.Add(t.B); int stolen = 0; string e = Tour(r, 60, null, null); float l = 1e9f, h = 0, top = 1e9f; foreach (var q in r.S.Strings) if (q.Top) { l = Math.Min(l, q.X0); h = Math.Max(h, q.X1); top = Math.Min(top, q.Y0); }
                for (int x = t.B.X + 2; x < t.B.Right; x += 9) for (int y = t.B.Y + 2; y < t.B.Bottom; y += 9) if (r.S.WantsMouse(new PointF(x, y))) stolen++; Ok(e == null && l >= t.W.Left - 1 && h <= t.W.Right + 1 && top >= t.W.Top - 4 && stolen == 0, "任务栏在" + t.N + "：灯笼让开它，点它不会被抢" + ok(e));
            }
            {
                var r = Screens(972, 0, A, A, 1f); var s = r.S; string e = Tour(r, 40, null, null); int on = 0, off = 0; Action<bool> look = delegate(bool up) { s.Bars.Clear(); s.Bars.Add(up ? Rc(0, 1032, 1920, 48) : Rc(0, 1078, 1920, 48)); foreach (var q in s.Toys) if (q.State == 1) { if (s.WantsMouse(new PointF(q.X, q.Y - 10))) { if (up) on++; else off++; } } }; if (s.Toys.Count < 2) { s.StartCart(); for (int i = 0; i < 60 * 24; i++) s.Step(1); } s.ActiveRect = Rectangle.Empty; look(false); look(true);
                Ok(e == null && off >= 2 && on == 0 && !s.WantsMouse(new PointF(900, 1079)), "任务栏自动隐藏：收着时烟花点得到，弹出来就让给它，屏幕最底边也不挡" + ok(e));
            }
            { var r = Screens(973, 0, A, A, 1f); Tour(r, 20, null, null); r.Work[0] = Aw; Show(r); for (int i = 0; i < 60 * 12; i++) r.S.Step(1); Ok(r.S.Pets.TrueForAll(p => p.State != 1 || !p.On.Ground || Math.Abs(p.Bottom - 1032) < 3) && r.S.Toys.TrueForAll(t => t.State != 1 || Math.Abs(t.Y - 1032) < 3), "关掉自动隐藏：都挪到任务栏上面站好"); }
            {
                // 144 Hz：我们每秒画 60 次，落在 6.94 毫秒一格的刷新上，实际间隔是 13.9、20.8 毫秒交替
                float a = 13.889f / 16.667f, b = 20.833f / 16.667f; var pat = new[] { a, b, a, a, b }; float sum = 0; foreach (float q in pat) sum += q; for (int i = 0; i < pat.Length; i++) pat[i] *= pat.Length / sum; var r = Screens(974, 0, Rc(0, 0, 2560, 1440), Rc(0, 0, 2560, 1392), 1f); string e = Tour(r, 100, pat, null); float x = 0, y = 0;
                for (int i = 0; i < 4; i++) { var day = new DateTime(2027, 1, 10, 20, 0, 0); var s = Quiet(300 + i, day, false); s.StartCaishen(); x += Until(s, () => Sc(s, "财神") == null, 150, 1); s = Quiet(300 + i, day, false); s.StartCaishen(); int f = 0; float t = 0; while (Sc(s, "财神") != null && t < 150) { float dt = pat[f++ % 5]; s.SetWindows(wins1); s.Step(dt); t += dt / 60; } y += t; }
                Ok(e == null && Math.Abs(x - y) < x * .15f, "144 Hz 屏幕：节奏不匀也一样快（" + (x / 4).ToString("0.0") + " 秒，" + (y / 4).ToString("0.0") + " 秒）" + ok(e));
            }
        }

        // 拼一张图看：主屏 200% + 副屏 100%，任务栏在左边
        static void ScreenShots()
        {
            var r = Screens(980, 0, Rc(0, 0, 2560, 1440), Rc(0, 0, 2560, 1344), 2f, Rc(2560, 180, 1920, 1080), Rc(2640, 180, 1840, 1080), 1f); var wins = new List<WinInfo> { Win(1, 700, 400, 1200, 700), Win(2, 3000, 520, 900, 480) }; for (int i = 0; i < 60 * 13; i++) { if (i % 5 == 0) r.S.SetWindows(wins); r.S.Step(1); }
            for (int i = 0; i < 2; i++) { var q = r.Scr[i]; using (var b = new Board(q.Width / 2, q.Height / 2, .5f, q.X, q.Y)) { b.Draw(r.S); b.Bmp.SavePng(Out + "/screen" + i + ".png", unchecked((int)0xFF35506E)); } } Console.WriteLine("ok");
        }
    }
}
