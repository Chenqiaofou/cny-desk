// 连环画：跑一段剧情，隔一会儿截一格，拼成一张图，用来检查动作穿不穿帮。
// 用法：./run.sh film 剧情 种子 从第几秒 每格隔几秒 [格数] [宽] [高]
using System;
using System.Collections.Generic;
using System.Drawing;

namespace CnyDesk
{
    static partial class Test
    {
        static float F(string[] a, int i, float d) { return a.Length > i ? float.Parse(a[i]) : d; }
        static void Film(string[] a)
        {
            string what = a[1]; int seed = (int)F(a, 2, 1), n = (int)F(a, 5, 20), cw = (int)F(a, 6, 480), ch = (int)F(a, 7, 270); float t0 = F(a, 3, 0), step = F(a, 4, .5f);
            var sim = New(seed, 1920, 1080, 1); sim.AutoScenes = false; var wins = new List<WinInfo> { Win(1, 560, 330, 800, 520) };
            Func<Pet> who = null; float fixX = -1, fixY = -1; DateTime start = new DateTime(2027, 1, 10, 20, 0, 0); if (what == "sweep1") start = new DateTime(2027, 2, 6, 14, 0, 0); if (what == "midnight") start = new DateTime(2027, 2, 5, 23, 59, 47); if (what == "lantern") start = new DateTime(2027, 2, 20, 20, 0, 0);
            sim.NowFunc = delegate { return start.AddSeconds(sim.T); };
            if (what != "midnight") for (int i = 0; i < 60 * 6; i++) { sim.SetWindows(wins); sim.Step(1); }
            if (what == "eat" || what == "lift") for (int i = 0; i < 60 * 60 && !sim.Pets.Exists(q => q.State == 1 && q.On == sim.MainGround && q.Kind != 3 && q.Scene == null); i++) { sim.SetWindows(wins); sim.Step(1); }
            Scene sc = null; Func<string, Scene> get = nm => sim.Scenes.Find(q => q.Name == nm); sim.ForceDud = 2;
            if (what == "fire" || what == "dud") { sim.ForceDud = what == "dud" ? 1 : 2; sim.StartFireworkScene(true); sc = get("放烟花"); who = () => sc.Cast[0]; }
            if (what == "nian" || what == "feed") { sim.StartNian(); sc = get("年兽来了"); who = () => sc.Cast[0]; }
            if (what == "cai") { sim.StartCaishen(); sc = get("财神"); who = () => sc.Cast.Count > 0 ? sc.Cast[0] : null; }
            if (what == "mom") { sim.StartMom(900, sim.MainGround.Rect.Top - 30); sc = get("压岁钱"); fixX = 900; }
            if (what == "aunt" || what == "aunt2") { sim.StartAunt(); sc = get("大姨"); who = () => sc.Cast.Count > 0 ? sc.Cast[0] : null; }
            if (what == "sheep") { sim.StartSheep(); sc = get("数羊"); fixX = 880; }
            if (what == "lion") { sim.StartLion(); sc = get("舞狮"); who = () => sc.Cast.Count > 0 ? sc.Cast[0] : null; }
            if (what.StartsWith("sweep")) { for (int j = 0; j < 4; j++) for (int i = 0; i < 40; i++) sim.PaperBurst(300 + j * 260, sim.MainGround.Rect.Top - 60, 4, 1); for (int i = 0; i < 200; i++) sim.Step(1); sim.StartSweep(); sc = get("扫地"); who = () => sc.Cast.Count > 0 ? sc.Cast[0] : null; }
            if (what == "cart") { foreach (var q in sim.Pets) if (q.On != null && !q.On.Ground) { } sim.StartCart(); fixX = cw / 2; fixY = 1080; if (cw < 1900) { fixX = -1; who = () => sim.Guests.Count > 0 ? sim.Guests[0] : null; } }
            if (what.StartsWith("toy")) { int kd = what[3] - '0'; var ty = new Toy(); ty.Kind = kd; ty.Color = seed % 4; ty.Style = seed; ty.State = 1; ty.X = 700; ty.Y = sim.MainGround.Rect.Top; sim.Toys.Add(ty); sim.LightToy(ty); fixX = 700; }
            if (what == "play") { for (int j = 0; j < 5; j++) { var ty = new Toy(); ty.Kind = j; ty.State = 1; ty.X = 300 + j * 190; ty.Y = sim.MainGround.Rect.Top; sim.Toys.Add(ty); } bool okp = false; for (int j = 0; j < 60 * 60 && !(okp = sim.StartPlayToy()); j++) { sim.SetWindows(wins); sim.Step(1); } Console.WriteLine("小人点 " + okp); sc = get("点着玩"); who = () => sc.Cast[0]; }
            if (what == "eat") { Console.WriteLine("吃饭 " + sim.StartEat()); fixX = sim.TableX - 40; }
            if (what == "umb") { foreach (var p in sim.Pets) if (p.On != null && !p.On.Ground) { who = () => p; p.Go(p.On.Rect.Left - 26, 0); break; } }
            if (what == "lift") { foreach (var p in sim.Pets) if (p.State == 1 && p.On == sim.MainGround && p.Kind != 3) { var q = p; if (sim.StartLift(q)) { who = () => q; break; } } }
            if (what == "midnight") { fixX = cw / 2; fixY = ch; }
            if (what == "idle") { var p = sim.Pets[seed % sim.Pets.Count]; who = () => p; }
            if (who != null) { var w0 = who; Pet keep = null; who = delegate { if (keep == null || !(sim.Pets.Contains(keep) || sim.Guests.Contains(keep))) { try { keep = w0(); } catch (ArgumentOutOfRangeException) { } } return keep; }; who(); }
            bool full = cw >= 1920; if (full) { cw = 640; ch = 360; } int cols = 1920 / cw, rows = (n + cols - 1) / cols; var sheet = new int[cols * cw * rows * ch]; float cx = 960;
            using (var b = new Board(1920, 1080, 1, 0, 0))
            {
                int f = 0, k = 0, next = (int)(t0 * 60);
                while (k < n && f < 60 * 400)
                {
                    sim.SetWindows(wins); if (what == "feed" && (f == 60 * 9 || f == 60 * 9 + 30)) sim.TakeDumpling(); if (what == "aunt2" && f == 60 * 14 && sc.Cast.Count > 0) { var au = sc.Cast[0]; sim.MouseDown(new PointF(au.X, au.Bottom - au.H * .5f), 0); sim.MouseUp(10); } sim.Step(1); f++;
                    if (what == "eat" && f % 60 == 0) foreach (var p in sim.Pets) if (p.Scene != null) Console.WriteLine(f / 60 + " " + p.Kind + " " + p.Scene.Name + " x=" + p.X + " goal=" + p.Goal + " state=" + p.State + " ground=" + sim.OnMain(p) + " v=" + p.Speed + " act=" + p.Act);
                    if (f < next) continue; next += (int)Math.Round(step * 60); b.Draw(sim); Compose(sim, b, null, false); float y1 = 1080; var w = who == null ? null : who(); if (w != null) { cx = w.X; y1 = Math.Min(1080, w.Bottom + 50); } if (fixX >= 0) cx = fixX; if (fixY >= 0) y1 = fixY;
                    int x0 = (int)Math.Max(0, Math.Min(1920 - cw, cx - cw / 2)), y0 = (int)Math.Max(0, y1 - ch); int gx = k % cols * cw, gy = k / cols * ch;
                    if (full) { for (int y = 0; y < ch; y++) for (int x = 0; x < cw; x++) { int r = 0, g = 0, bl = 0; for (int j = 0; j < 9; j++) { int c = Last[(y * 3 + j / 3) * 1920 + x * 3 + j % 3]; r += (c >> 16) & 255; g += (c >> 8) & 255; bl += c & 255; } sheet[(gy + y) * 1920 + gx + x] = unchecked((int)0xFF000000) | r / 9 << 16 | g / 9 << 8 | bl / 9; } k++; continue; }
                    for (int y = 0; y < ch; y++) for (int x = 0; x < cw; x++) sheet[(gy + y) * cols * cw + gx + x] = x == 0 || y == 0 ? unchecked((int)0xFFFFFFFF) : Last[(y0 + y) * 1920 + x0 + x]; k++;
                }
                Console.WriteLine("结束于 " + (f / 60f).ToString("0.0") + " 秒；还在演：" + string.Join(",", sim.Scenes.ConvertAll(q => q.Name).ToArray()));
            }
            Png.Write(Out + "/film.png", cols * cw, rows * ch, sheet, unchecked((int)0xFF000000));
        }
    }
}
