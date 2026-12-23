// 费不费电：平静、一段剧情、零点三种，量每帧花多少毫秒；顺便把固定几帧的像素存下来，改之前改之后逐点比。
// ./run.sh power [秒数]            量
// ./run.sh golden <文件夹>          存样张（原始像素 + 看得见的 png）
// ./run.sh same <旧文件夹> <新文件夹>  逐点比
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;

namespace CnyDesk
{
    static partial class Test
    {
        static readonly string[] powerName = { "平静", "剧情（舞狮、财神、年兽）", "零点" };
        // 跟这台 Mac 一样：1280×832，两倍清晰度，三个窗口
        static Sim PowerSim(int kind, int seed, float S, int w, int h)
        {
            var s = new Sim(seed); double t0 = 0; var day = new DateTime(2027, 1, 10, 20, 0, 0); s.NowFunc = delegate { return day.AddSeconds(s.T - t0); }; s.AutoScenes = false; if (kind == 0) s.Stock = 0;
            var all = new Rectangle(0, 0, w, h); s.SetDisplay(all, new List<Rectangle> { all }, new List<Rectangle> { new Rectangle(0, (int)(25 * S), w, h - (int)(95 * S)) }, 0, S); return s;
        }
        static List<WinInfo> PowerWins(float S) { Func<float, int> z = v => (int)(v * S); return new List<WinInfo> { Win(1, z(230), z(120), z(820), z(540)), Win(2, z(60), z(200), z(500), z(420)), Win(3, z(760), z(260), z(460), z(400)) }; }
        static void PowerStep(Sim s, List<WinInfo> wins, int kind, int i, float dt)
        {
            if (i % 5 == 0) s.SetWindows(wins); s.Step(dt); if (kind == 0) return;
            if (kind == 1 && s.Scenes.Count == 0) { int k = (i / 60) % 3; if (k == 0) s.StartLion(); else if (k == 1) s.StartCaishen(); else s.StartNian(); }
            if (kind == 2 && Sc(s, "零点") == null) s.StartMidnight();
        }
        static int Power(string[] a)
        {
            int secs = a.Length > 1 ? int.Parse(a[1]) : 30; var me = Process.GetCurrentProcess();
            foreach (bool win in new[] { false, true }) for (int kind = 0; kind < 3; kind++)
            {
                float S = 1, K = win ? 1 : 2; int w = win ? 1920 : 1280, h = win ? 1080 : 832; var s = PowerSim(kind, 7, S, w, h); var wins = PowerWins(win ? 1.4f : 1);
                using (var b = new Board((int)(w * K), (int)(h * K), K, 0, 0))
                {
                    for (int i = 0; i < 60 * 12; i++) { PowerStep(s, wins, 0, i, 1); if (i > 600) b.Draw(s); }
                    double st = 0, dr = 0, top = 0; int n = secs * 60; var sw = new Stopwatch(); var c0 = me.TotalProcessorTime; long mem0 = GC.GetTotalAllocatedBytes(); int shown = 0;
                    for (int i = 0; i < n; i++) { sw.Restart(); PowerStep(s, wins, kind, i, 1); double t1 = sw.Elapsed.TotalMilliseconds; if (b.Draw(s)) shown++; double t2 = sw.Elapsed.TotalMilliseconds; st += t1; dr += t2 - t1; top = Math.Max(top, t2); }
                    me.Refresh(); Console.WriteLine((win ? "1920×1080 " : "1280×832@2x ") + powerName[kind] + "：每帧 模拟 " + (st / n).ToString("0.000") + " + 画 " + (dr / n).ToString("0.00") + " 毫秒 ≈ 一个核的 " + ((st + dr) / n * 6).ToString("0.0") + "%，最慢 " + top.ToString("0") + "，每帧新开 " + ((GC.GetTotalAllocatedBytes() - mem0) / n / 1024.0).ToString("0") + " KB，交了 " + shown + "/" + n + " 帧");
                }
            }
            return 0;
        }
        // 照常挂着：剧情自己来。分开记“什么都没演”和每一段剧情各花多少。power auto [分钟] [热闹程度]
        static int PowerAuto(string[] a)
        {
            int mins = a.Length > 2 ? int.Parse(a[2]) : 6, busy = a.Length > 3 ? int.Parse(a[3]) : 1; double all = 0; int cnt = 0; var by = new SortedDictionary<string, double[]>();
            for (int seed = 1; seed <= 3; seed++)
            {
                var s = PowerSim(1, seed, 1, 1280, 832); s.AutoScenes = true; s.Busy = busy; var wins = PowerWins(1);
                using (var b = new Board(2560, 1664, 2, 0, 0)) for (int i = 0; i < mins * 3600; i++)
                {
                    PowerStep(s, wins, 0, i, 1); if (i < 1200) { if (i > 1100) b.Draw(s); continue; }
                    long t = Stopwatch.GetTimestamp(); b.Draw(s); double ms = (Stopwatch.GetTimestamp() - t) * 1000.0 / Stopwatch.Frequency; all += ms; cnt++;
                    string k = ""; foreach (var q in s.Scenes) if (k.IndexOf(q.Name) < 0) k += (k == "" ? "" : "+") + q.Name; if (k == "") k = s.EmN > 40 ? "（没剧情，有火星）" : "（平静）"; double[] v; if (!by.TryGetValue(k, out v)) by[k] = v = new double[2]; v[0]++; v[1] += ms;
                }
            }
            Console.WriteLine("照常挂着，热闹程度 " + busy + "：平均每帧画 " + (all / cnt).ToString("0.00") + " 毫秒"); var o = new List<string>(by.Keys); o.Sort((x, y) => by[y][1].CompareTo(by[x][1])); foreach (var k in o) Console.WriteLine("  " + (by[k][0] * 100 / cnt).ToString("0.0").PadLeft(5) + "% 的时间，每帧 " + (by[k][1] / by[k][0]).ToString("0.00") + "，占 " + (by[k][1] * 100 / all).ToString("0") + "%  " + k); return 0;
        }
        // 固定几帧的像素。两种清晰度 × 三种场面
        static int Golden(string dir, int part)      // part 0～8：只做其中一份，好几份可以一起跑
        {
            Directory.CreateDirectory(dir); int k = 0, at = 0;
            foreach (float K in new[] { 2f, 1f, 1.5f }) for (int kind = 0; kind < 3; kind++) for (int seed = 1; seed <= 2; seed++)
            {
                if (part >= 0 && at++ / 2 != part) continue;
                int w = 1280, h = 832; var s = PowerSim(kind, seed, 1, w, h); var wins = PowerWins(1); if (seed == 2) s.Snow = true;
                using (var b = new Board((int)(w * K), (int)(h * K), K, 0, 0)) for (int i = 0; i < 60 * 40; i++)
                {
                    PowerStep(s, wins, i < 600 ? 0 : kind, i, 1); if (i == 1500) { wins[0] = Win(1, 330, 160, 700, 420); }
                    b.Draw(s); if (i % 397 != 390) continue;
                    var px = b.Pixels(); string name = "K" + K + "-" + new[] { "calm", "scene", "night" }[kind] + "-" + seed + "-" + i; var raw = new byte[px.Length * 4]; Buffer.BlockCopy(px, 0, raw, 0, raw.Length); using (var f = new System.IO.Compression.BrotliStream(File.Create(dir + "/" + name + ".br"), System.IO.Compression.CompressionLevel.Fastest)) f.Write(raw, 0, raw.Length);
                    File.WriteAllText(dir + "/" + name + ".txt", b.W + " " + b.H); if (i % 1191 < 397) Png.Write(dir + "/" + name + ".png", b.W, b.H, px, unchecked((int)0xFF35405A)); k++;
                }
            }
            Console.WriteLine("存了 " + k + " 张样张"); return 0;
        }
        // 留图的画面和全都直接画的画面，同一时刻逐点比：漏记了哪个数（样子变了图没跟着变）这里就会冒出来
        static int KeptCheck(string[] a)
        {
            int n = a.Length > 1 ? int.Parse(a[1]) : 6, seed0 = a.Length > 2 ? int.Parse(a[2]) : 1, bad = 0; long frames = 0; int worst = 0;
            for (int seed = seed0; seed < seed0 + n; seed++)
            {
                float K = new[] { 2f, 1f, 1.5f }[seed % 3]; int w = 1280, h = 832; var s = PowerSim(1, seed, 1, w, h); s.AutoScenes = true; s.Busy = 3; s.PetLevel = 3; s.PetSize = seed % 3; var wins = PowerWins(1); var rnd = new Random(seed); int told = 0;
                using (var b = new Board((int)(w * K), (int)(h * K), K, 0, 0)) using (var c = new Board((int)(w * K), (int)(h * K), K, 0, 0)) for (int i = 0; i < 60 * 100; i++)
                {
                    if (i % 5 == 0) { if (rnd.Next(80) == 0) wins[0] = Win(1, 230 + rnd.Next(-90, 90), 120 + rnd.Next(-40, 60), 820, 540); s.SetWindows(wins); } if (i % 700 == 650) { int q = rnd.Next(9); if (q == 0) s.StartLion(); if (q == 1) s.StartCaishen(); if (q == 2) s.StartNian(); if (q == 3) s.StartEat(); if (q == 4) s.StartAunt(); if (q == 5) s.StartSheep(); if (q == 6) s.StartSweep(); if (q == 7) s.StartCart(); if (q == 8) s.StartPlayToy(); }
                    if (rnd.Next(120) == 0) s.Cursor = new PointF(rnd.Next(w), rnd.Next(h)); s.Step(1); Draw.Fresh = false; b.Draw(s); if (i % 7 != 3) continue; Draw.Fresh = true; c.Draw(s); Draw.Fresh = false; frames++;
                    var p = b.Pixels(); var o = c.Pixels(); int x0 = 0, y0 = 0, cnt = 0, top = 0; for (int j = 0; j < p.Length; j++) if (p[j] != o[j]) { int d = 0; for (int sh = 0; sh < 32; sh += 8) d = Math.Max(d, Math.Abs(((p[j] >> sh) & 255) - ((o[j] >> sh) & 255))); if (d < 40) continue; d = Off(p, o, j, b.W, b.H); if (d > top) { top = d; x0 = j % b.W; y0 = j / b.W; } if (d > 60) cnt++; }
                    worst = Math.Max(worst, top); if (top > 100 && told++ < 4) { bad++; Console.WriteLine("种子 " + seed + " 第 " + i + " 帧：差得多的点 " + cnt + "，最多差 " + top + "，在 " + (x0 / K).ToString("0") + "," + (y0 / K).ToString("0") + "，最近的小人 " + Near(s, x0 / K, y0 / K)); Png.Write(Out + "/kept-" + seed + "-" + i + "-a.png", b.W, b.H, p, unchecked((int)0xFF35405A)); Png.Write(Out + "/kept-" + seed + "-" + i + "-b.png", b.W, b.H, o, unchecked((int)0xFF35405A)); }
                }
            }
            Console.WriteLine("比了 " + frames + " 帧，最多差 " + worst + "/255，" + (bad == 0 ? "没有哪张图过时" : bad + " 处对不上")); return bad == 0 ? 0 : 1;
        }
        // 这个点的颜色，在另一张图同一处周围一个像素以内找得到差不多的吗（东西挪了一点点不算错）：返回还差多少
        static int Off(int[] p, int[] o, int j, int w, int h)
        {
            int x = j % w, y = j / w, worst = 0; for (int sh = 0; sh < 32; sh += 8) { int lo = 255, hi = 0; for (int v = Math.Max(0, y - 1); v <= Math.Min(h - 1, y + 1); v++) for (int u = Math.Max(0, x - 1); u <= Math.Min(w - 1, x + 1); u++) { int c = (o[v * w + u] >> sh) & 255; lo = Math.Min(lo, c); hi = Math.Max(hi, c); } int q = (p[j] >> sh) & 255; worst = Math.Max(worst, Math.Max(lo - q, q - hi)); } return worst;
        }
        static string Near(Sim s, float x, float y) { Pet q = null; float d = 1e9f; foreach (var l in new[] { s.Pets, s.Guests }) foreach (var p in l) { float e = Sim.D2(p.X, p.Bottom - p.H / 2, x, y); if (e < d) { d = e; q = p; } } return q == null ? "没有" : q.Kind + " " + q.Act + " " + q.Prop + " 状态 " + q.State + " 远 " + Math.Sqrt(d).ToString("0"); }
        static int[] Raw(string f, out int w, out int h) { var q = File.ReadAllText(f + ".txt").Split(' '); w = int.Parse(q[0]); h = int.Parse(q[1]); var raw = new byte[w * h * 4]; using (var z = new System.IO.Compression.BrotliStream(File.OpenRead(f + ".br"), System.IO.Compression.CompressionMode.Decompress)) z.ReadExactly(raw); var px = new int[w * h]; Buffer.BlockCopy(raw, 0, px, 0, raw.Length); return px; }
        // 差得最多的那一块放大 8 倍：左边旧、右边新
        static void Zoom(string a, string b, string file, bool print)
        {
            int w, h; var p = Raw(a, out w, out h); var q = Raw(b, out w, out h); int top = -1, at = 0; for (int i = 0; i < p.Length; i++) { int d = 0; for (int sh = 0; sh < 32; sh += 8) d = Math.Max(d, Math.Abs(((p[i] >> sh) & 255) - ((q[i] >> sh) & 255))); if (d > top) { top = d; at = i; } }
            int cx = Math.Max(24, Math.Min(w - 25, at % w)), cy = Math.Max(24, Math.Min(h - 25, at / w)), z = 10, n = 48; var o = new int[(n * 2 + 1) * z * n * z]; int ow = (n * 2 + 1) * z;
            for (int y = 0; y < n * z; y++) for (int x = 0; x < ow; x++) { int gx = x / z, side = gx > n ? 1 : 0; if (gx == n) { o[y * ow + x] = -1; continue; } if (side == 1) gx -= n + 1; o[y * ow + x] = (side == 0 ? p : q)[(cy - n / 2 + y / z) * w + cx - n / 2 + gx]; }
            Png.Write(file, ow, n * z, o, unchecked((int)0xFF35405A)); if (print) Console.WriteLine("差得最多的点 " + at % w + "," + at / w + "，放大图 " + file);
        }
        static int Same(string a, string b)
        {
            int n = 0, clean = 0, worst = 0; double sumAll = 0; var worstName = "";
            foreach (var f in Directory.GetFiles(a, "*.br"))
            {
                string name = Path.GetFileNameWithoutExtension(f); int w, h, w2, h2; var p = Raw(a + "/" + name, out w, out h); var q = Raw(b + "/" + name, out w2, out h2); n++; int dif = 0, top = 0; long sum = 0, on = 0; int x0 = w, y0 = h, x1 = -1, y1 = -1;
                for (int i = 0; i < p.Length; i++) { if (p[i] != 0) on++; if (p[i] == q[i]) continue; int d = 0; for (int sh = 0; sh < 32; sh += 8) d = Math.Max(d, Math.Abs(((p[i] >> sh) & 255) - ((q[i] >> sh) & 255))); dif++; sum += d; top = Math.Max(top, d); if (d > 60) { x0 = Math.Min(x0, i % w); x1 = Math.Max(x1, i % w); y0 = Math.Min(y0, i / w); y1 = Math.Max(y1, i / w); } }
                if (dif == 0) clean++; sumAll += (double)sum / Math.Max(1, on); if (top > worst) { worst = top; worstName = name; }
                if (dif > 0) Console.WriteLine(name + "：不一样的点 " + dif + "（占画了东西的 " + (100.0 * dif / Math.Max(1, on)).ToString("0.00") + "%），最多差 " + top + "/255，平均差 " + ((double)sum / Math.Max(1, on)).ToString("0.000") + (x1 >= 0 ? "，差得多的在 " + x0 + "," + y0 + " ～ " + x1 + "," + y1 : ""));
            }
            if (worst > 0) Zoom(a + "/" + worstName, b + "/" + worstName, Out + "/zoom.png", true);
            Console.WriteLine(n + " 张，一点不差的 " + clean + " 张，最多差 " + worst + "/255 " + worstName + "，平均差 " + (sumAll / n).ToString("0.000")); return clean == n ? 0 : 1;
        }
    }
}
