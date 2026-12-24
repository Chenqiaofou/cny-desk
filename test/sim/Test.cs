// 测试：在 Mac 上跑模拟、出图、查错。不会打包。
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace CnyDesk
{
    // 一块假屏幕：和 Windows 那边一样的像素画布
    public class Board : IDisposable
    {
        public readonly Bitmap Bmp; public readonly Graphics G; public Canvas Cv; public readonly Tiles T; public bool Dimmed; readonly IntPtr bits; public readonly int W, H;
        public Board(int w, int h, float k, float ox, float oy)
        {
            W = w; H = h; bits = Marshal.AllocHGlobal(w * h * 4); Marshal.Copy(new int[w * h], 0, bits, w * h); Bmp = new Bitmap(w, h, w * 4, PixelFormat.Format32bppPArgb, bits); G = Graphics.FromImage(Bmp); G.Outline = true;
            Cv = new Canvas { Bits = bits, W = w, H = h, K = k, OX = ox, OY = oy }; T = new Tiles(w, h);
        }
        public bool Draw(Sim s) { return CnyDesk.Draw.Render(G, Cv, s, T, ref Dimmed); }
        public int[] Pixels() { var a = new int[W * H]; Marshal.Copy(bits, a, 0, a.Length); return a; }
        public void Dispose() { G.Dispose(); Marshal.FreeHGlobal(bits); }
    }

    static partial class Test
    {
        public static string Out = "out";
        static int Main(string[] a)
        {
            System.IO.Directory.CreateDirectory(Out); string m = a.Length > 0 ? a[0] : "cast"; if (m == "check") Lang.Zh = true; if (m == "en") Lang.Zh = false;      // 这两个各查各的语言，不看系统
            if (m == "cast") Cast();
            if (m == "wall") { var bm = new Bitmap(1920, 1080, PixelFormat.Format32bppPArgb); var g = Graphics.FromImage(bm); Draw.Night(g, 1920, 1080); bm.SavePng(Out + "/wall.png", unchecked((int)0xFF000000)); }
            if (m == "film") Film(a);
            if (m == "panel") PanelShots(); if (m == "first") return First(a); if (m == "screens") ScreenShots(); if (m == "screencheck") { FirstCheck(); ScreenCheck(); return bad == 0 ? 0 : 1; }
            if (m == "sound") SoundTest();
            if (m == "icon") IconShot();
            if (m == "soak") return Soak(a.Length > 1 ? int.Parse(a[1]) : 60, a.Length > 2 ? int.Parse(a[2]) : 1);
            if (m == "check") return Check();
            if (m == "en") return En();
            if (m == "card") Cards(a);
            if (m == "cardcheck") { CardCheck(); EmojiCheck(); }
            if (m == "power" && a.Length > 1 && a[1] == "auto") return PowerAuto(a); if (m == "power") return Power(a);
            if (m == "kept") return KeptCheck(a);
            if (m == "golden") return Golden(a[1], a.Length > 2 ? int.Parse(a[2]) : -1);
            if (m == "same") return Same(a[1], a[2]);
            if (m == "perf") return Perf();
            if (m == "fire") FireSheet();
            if (m == "shots") Shots();
            if (m == "macicon") MacIcon();
            if (m == "macmem") MacMem(a.Length > 1 && a[1] == "auto", a.Length > 2 ? int.Parse(a[2]) : 40000);
            if (m == "macidle") MacIdle(a.Length > 1 ? float.Parse(a[1]) : 2, a.Length > 2 ? int.Parse(a[2]) : 0);
            if (m == "macperf") MacPerf();
            if (m == "pano") Pano(a.Length > 1 ? int.Parse(a[1]) : 3);
            return 0;
        }
        public static Sim New(int seed, int w, int h, float s)
        {
            var sim = new Sim(seed); sim.NowFunc = delegate { return new DateTime(2027, 1, 10, 20, 0, 0); };
            sim.SetDisplay(new Rectangle(0, 0, w, h), new List<Rectangle> { new Rectangle(0, 0, w, h) }, new List<Rectangle> { new Rectangle(0, 0, w, h - (int)(48 * s)) }, 0, s); return sim;
        }
        public static int[] Last; static int[] wall; static int wallW, wallH;
        // 把画面叠到壁纸 + 几个假窗口上，存成图。看起来就跟真桌面一样
        public static void Compose(Sim sim, Board b, string file, bool light)
        {
            if (wall == null || wallW != b.W || wallH != b.H) { var bm = new Bitmap(b.W, b.H, PixelFormat.Format32bppPArgb); var g = Graphics.FromImage(bm); CnyDesk.Draw.Night(g, b.W, b.H); wall = new int[b.W * b.H]; Marshal.Copy(bm.Bits, wall, 0, wall.Length); wallW = b.W; wallH = b.H; }
            var px = (int[])wall.Clone(); float K = b.Cv.K;
            for (int z = sim.Wins.Count - 1; z >= 0; z--)
            {
                var r = sim.Wins[z].Rect; int x0 = (int)((r.Left - b.Cv.OX) * K), x1 = (int)((r.Right - b.Cv.OX) * K), y0 = (int)((r.Top - b.Cv.OY) * K), y1 = (int)((r.Bottom - b.Cv.OY) * K);
                for (int y = Math.Max(0, y0); y < Math.Min(b.H, y1); y++) for (int x = Math.Max(0, x0); x < Math.Min(b.W, x1); x++)
                    { int c = y - y0 < 34 * K ? (light ? 0xE9ECF2 : 0x2B2F3A) : (light ? 0xFAFBFD : 0x1E222B); if (y - y0 > 60 * K && (y - y0) % (int)(26 * K) < 8 * K && x - x0 > 30 * K && x - x0 < (x1 - x0) * (.45 + .35 * Math.Abs(Math.Sin((y - y0) / (int)(26 * K) * 1.7)))) c = light ? 0xD9DEE8 : 0x343A48; if (x == x0 || x == x1 - 1 || y == y0 || y == y1 - 1) c = light ? 0xC2C8D4 : 0x454C5C; if (y - y0 < 34 * K && x > x1 - 110 * K && (x1 - x) % (int)(34 * K) > 12 * K && (x1 - x) % (int)(34 * K) < 22 * K && Math.Abs(y - y0 - 17 * K) < 5 * K) c = light ? 0x8890A0 : 0x8088A0; px[y * b.W + x] = c; }
            }
            foreach (var gd in sim.Grounds) { int gy = (int)((gd.Rect.Top - b.Cv.OY) * K), gb = Math.Min(b.H, gy + (int)(48 * sim.S * K)); for (int y = Math.Max(0, gy); y < gb; y++) for (int x = Math.Max(0, (int)((gd.Rect.Left - b.Cv.OX) * K)); x < Math.Min(b.W, (gd.Rect.Right - b.Cv.OX) * K); x++) { int c = 0x232838; int q = (int)(x / K) - gd.Rect.Left - gd.Rect.Width / 2; if (Math.Abs(q) < 200 && Math.Abs(q) % 50 > 11 && Math.Abs(q) % 50 < 39 && Math.Abs(y - gy - 24 * K * sim.S) < 14 * K) c = new[] { 0x4F8DF7, 0xF2B54A, 0x57C28A, 0xE36A6A }[Math.Abs(q) / 50 % 4]; px[y * b.W + x] = c; } }
            var o = b.Pixels();
            for (int i = 0; i < px.Length; i++) { int s = o[i], a = 255 - (int)((uint)s >> 24), d = px[i]; px[i] = unchecked((int)0xFF000000) | (Math.Min(255, ((s >> 16) & 255) + ((d >> 16) & 255) * a / 255) << 16) | (Math.Min(255, ((s >> 8) & 255) + ((d >> 8) & 255) * a / 255) << 8) | Math.Min(255, (s & 255) + (d & 255) * a / 255); }
            Last = px; if (file != null) Png.Write(file, b.W, b.H, px, unchecked((int)0xFF000000));
        }
        public static WinInfo Win(long id, int x, int y, int w, int h) { return new WinInfo { Id = id, Rect = new Rectangle(x, y, w, h), Holds = true }; }
        // 各种烟花放在一起看
        static void FireSheet()
        {
            var sim = New(5, 2000, 1000, 1); sim.AutoScenes = false; sim.Pets.Clear(); sim.Lanterns = false; sim.ShowTable = false; sim.Dim = false;
            using (var b = new Board(2000, 1000, 1, 0, 0)) { int[] col = { 0, 1, 1, 6, 0, 1, 1, 0, 2, 4 }; sim.Cap = 2600 * 2; Array.Resize(ref sim.Em, 5200); for (int i = 0; i < 10; i++) { sim.Burst(i, 200 + i % 5 * 400, 230 + i / 5 * 460, 165, col[i]); } sim.Flashes.Clear(); for (int i = 0; i < 26; i++) sim.Step(1); b.Draw(sim); b.Bmp.SavePng(Out + "/fire1.png", unchecked((int)0xFF10142C)); for (int i = 0; i < 40; i++) sim.Step(1); b.Draw(sim); b.Bmp.SavePng(Out + "/fire2.png", unchecked((int)0xFF10142C)); }
        }
        // 除夕夜全景
        static void Pano(int seed)
        {
            var sim = New(seed, 1920, 1080, 1); sim.NowFunc = delegate { return new DateTime(2027, 2, 5, 20, 18, 9); }; sim.AutoScenes = false; var wins = new List<WinInfo> { Win(1, 610, 300, 760, 520), Win(2, 120, 470, 420, 300) };
            using (var b = new Board(1920, 1080, 1, 0, 0))
            {
                for (int i = 0; i < 60 * 9; i++) { sim.SetWindows(wins); sim.Step(1); }
                foreach (var l in sim.Active) for (int i = 0; i < l.H.Length; i++) l.H[i] = Math.Max(0, (5 + 4 * (float)Math.Sin(i * .02) + 3 * (float)Math.Sin(i * .07))); foreach (var l in sim.Active) { l.Any = true; l.Stamp++; } for (int i = 0; i < sim.MainGround.H.Length; i++) sim.MainGround.H[i] = Math.Max(sim.MainGround.H[i], 3 + 3 * (float)Math.Sin(i * .011) + 2 * (float)Math.Sin(i * .05)); sim.MainGround.Any = true;
                sim.ForceDud = 2; sim.StartFireworkScene(true); int cai = 0;
                for (int i = 0; i < 60 * 22; i++) { sim.SetWindows(wins); sim.Step(1); if (sim.EmN > 0 && cai == 0 && sim.BurstCount > 0) { cai = 1; } if (sim.BurstCount >= 1 && i % 7 == 0 && sim.BurstCount < 4) { b.Draw(sim); } if (sim.BurstCount >= 2 && sim.T - sim.LastBurstT > .28f && sim.T - sim.LastBurstT < .32f) break; }
                sim.Burst(Sim.FwSheep, 1610, 300, 165, 1); sim.Burst(Sim.FwWillow, 700, 150, 120, 1); sim.StartCaishen(); for (int i = 0; i < 34; i++) sim.Step(1); sim.Burst(Sim.FwPeony, 980, 150, 130, 0); sim.LightCracker(sim.Crackers[0]); for (int i = 0; i < 14; i++) sim.Step(1); sim.Crackers[0].State = 2; for (int i = 0; i < 14; i++) { sim.Step(1); b.Draw(sim); }
                Compose(sim, b, Out + "/pano.png", false); Console.WriteLine("火星 " + sim.EmN + " 灯笼串 " + sim.Strings.Count + " 春联 " + (sim.Door != null));
            }
        }
        [System.Runtime.InteropServices.DllImport("/usr/lib/libproc.dylib")] static extern int proc_pid_rusage(int pid, int flavor, long[] buf);
        static long Foot() { var b = new long[64]; proc_pid_rusage(System.Environment.ProcessId, 2, b); return b[9] / 1024 / 1024; }      // phys_footprint，和活动监视器里的“内存”一样
        // 快进很久，看内存停不停得下来
        static void MacMem(bool auto, int frames)
        {
            const float K = 2; var sim = new Sim(5); sim.AutoScenes = auto; sim.Busy = 2; var t0 = new DateTime(2027, 1, 10, 20, 0, 0); long fr = 0; sim.NowFunc = delegate { return t0.AddSeconds(fr / 60.0); };
            sim.SetDisplay(new Rectangle(0, 0, 1280, 832), new List<Rectangle> { new Rectangle(0, 29, 1280, 803) }, new List<Rectangle> { new Rectangle(0, 29, 1280, 803) }, 0, 1); sim.SyncPets();
            using (var b = new Board((int)(1280 * K), (int)(832 * K), K, 0, 0))
                for (int i = 0; i <= frames; i++) { fr = i; sim.Step(1); sim.Sounds.Clear(); if (i % 2 == 0) b.Draw(sim); if (i % (frames / 10) == 0) Console.WriteLine((auto ? "有剧情 " : "没剧情 ") + (i / 3600.0).ToString("0.0") + " 分钟：内存 " + Foot() + " MB，C# 的 " + GC.GetTotalMemory(false) / 1024 / 1024 + " MB"); }
        }
        // 平时每帧的时间花在哪：一样一样关掉再量。gap = 每帧之间歇几毫秒（跟真 App 一样断断续续地画）
        static void MacIdle(float K, int gap)
        {
            string[] nm = { "全开", "没灯笼", "没饭桌", "没小人", "没碎红", "只剩清屏" };
            for (int mode = 0; mode < nm.Length; mode++)
            {
                var sim = new Sim(5); sim.AutoScenes = false; sim.NowFunc = delegate { return new DateTime(2027, 1, 10, 20, 0, 0); }; bool all = mode == 5; if (mode == 1 || all) sim.Lanterns = false; if (mode == 2 || all) sim.ShowTable = false; if (mode == 3 || all) sim.PetLevel = 0; if (mode == 4 || all) sim.Scraps = false;
                sim.SetDisplay(new Rectangle(0, 0, 1280, 832), new List<Rectangle> { new Rectangle(0, 29, 1280, 803) }, new List<Rectangle> { new Rectangle(0, 29, 1280, 803) }, 0, 1); if (mode == 4 || all) sim.ClearScraps(); sim.SyncPets(); if (all) { sim.CrackerOn = false; }
                using (var b = new Board((int)(1280 * K), (int)(832 * K), K, 0, 0))
                {
                    for (int i = 0; i < 500; i++) { sim.Step(1); if (i > 200) b.Draw(sim); }
                    var sw = new System.Diagnostics.Stopwatch(); double t = 0; int n = gap > 0 ? 120 : 400; for (int i = 0; i < n; i++) { sim.Step(1); if (gap > 0) System.Threading.Thread.Sleep(gap); sw.Restart(); b.Draw(sim); t += sw.Elapsed.TotalMilliseconds; }
                    int used = 0; foreach (var q in b.T.M) if (q != 0) used++; Console.WriteLine(nm[mode] + "：" + (t / n).ToString("0.00") + " 毫秒，画图命令 " + b.G.Calls / (n + 299) + " 次，动过的格子 " + used + "/" + b.T.M.Length);
                }
            }
        }
        // Mac 版 App 图标：深蓝夜空圆角方块 + 大红灯笼
        static void MacIcon()
        {
            var b = new Bitmap(1024, 1024, PixelFormat.Format32bppPArgb); var g = Graphics.FromImage(b); g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias; const float x = 100, w = 824, r = 186, k = r * 1.0f;
            Func<float, System.Drawing.Drawing2D.GraphicsPath> box = d => { var p = new System.Drawing.Drawing2D.GraphicsPath(); float a = x + d, e = w - d * 2, q = k - d; p.AddArc(a, a, q * 2, q * 2, 180, 90); p.AddArc(a + e - q * 2, a, q * 2, q * 2, 270, 90); p.AddArc(a + e - q * 2, a + e - q * 2, q * 2, q * 2, 0, 90); p.AddArc(a, a + e - q * 2, q * 2, q * 2, 90, 90); p.CloseFigure(); return p; };
            g.FillPath(new System.Drawing.Drawing2D.LinearGradientBrush(new RectangleF(x, x, w, w), Color.FromArgb(0x16, 0x1B, 0x4A), Color.FromArgb(0x4A, 0x2B, 0x5E), 90), box(0));
            var rn = new Random(3); for (int i = 0; i < 26; i++) { float s = 2 + (float)rn.NextDouble() * 4; g.FillEllipse(new SolidBrush(Color.FromArgb(150, 255, 255, 255)), 170 + (float)rn.NextDouble() * 680, 160 + (float)rn.NextDouble() * 420, s, s); }
            for (int i = 0; i < 44; i++) { float q = 372 - i * 6; g.FillEllipse(new SolidBrush(Color.FromArgb(5, 255, 150, 70)), 512 - q, 500 - q, q * 2, q * 2); }
            g.TranslateTransform(212, 208); CnyDesk.Draw.IconArt(g, 600); b.SavePng(Out + "/macicon.png", 0); Console.WriteLine("ok");
        }
        // 1280×832 的 Retina 屏：按 1 倍、1.5 倍、2 倍清晰度各量一遍
        static void MacPerf()
        {
            foreach (float K in new[] { 1f, 1.5f, 2f }) foreach (int mode in new[] { 0, 1 })
            {
                var sim = new Sim(5); sim.NowFunc = delegate { return new DateTime(2027, 1, 10, 20, 0, 0); }; sim.SetDisplay(new Rectangle(0, 0, 1280, 832), new List<Rectangle> { new Rectangle(0, 29, 1280, 803) }, new List<Rectangle> { new Rectangle(0, 29, 1280, 803) }, 0, 1);
                var wins = new List<WinInfo> { Win(1, 193, 81, 1006, 640), Win(2, 60, 300, 420, 300) };
                using (var b = new Board((int)(1280 * K), (int)(832 * K), K, 0, 0))
                {
                    for (int i = 0; i < 400; i++) { sim.SetWindows(wins); sim.Step(1); b.Draw(sim); } if (mode == 1) { sim.StartMidnight(); for (int i = 0; i < 240; i++) { sim.Step(1); b.Draw(sim); } }
                    var sw = new System.Diagnostics.Stopwatch(); double all = 0, worst = 0; int n = 600; var cpu0 = System.Diagnostics.Process.GetCurrentProcess().TotalProcessorTime;
                    for (int i = 0; i < n; i++) { sim.Step(1); sw.Restart(); b.Draw(sim); double t = sw.Elapsed.TotalMilliseconds; all += t; worst = Math.Max(worst, t); }
                    Console.WriteLine((mode == 0 ? "平时" : "零点") + " " + K + " 倍：画 " + (all / n).ToString("0.00") + " 毫秒，最慢 " + worst.ToString("0.0"));
                }
            }
        }
        // 整屏图：零点、年兽。跟真桌面一样叠在壁纸和窗口上，隔几秒出一张，挑好的用
        static void Shots()
        {
            for (int kind = 0; kind < 2; kind++)
            {
                var sim = New(5, 1920, 1080, 1); sim.NowFunc = delegate { return new DateTime(2027, 2, 5, 20, 18, 9); }; sim.AutoScenes = false; var wins = new List<WinInfo> { Win(1, 610, 300, 760, 520), Win(2, 120, 470, 420, 300) };
                using (var b = new Board(1920, 1080, 1, 0, 0))
                {
                    for (int i = 0; i < 60 * 9; i++) { sim.SetWindows(wins); sim.Step(1); }
                    if (kind == 0) sim.StartMidnight(); else sim.StartNian(); int n = 0;
                    for (int i = 1; i < (kind == 0 ? 60 * 36 : 1440); i++)
                    {
                        sim.SetWindows(wins); sim.Step(1); b.Draw(sim);
                        if (kind == 0 ? i % 180 == 0 : i > 960 && i < 1440 && i % 40 == 0) Compose(sim, b, Out + "/" + (kind == 0 ? "mid" : "nian") + (n++).ToString("00") + ".png", false);
                    }
                }
            }
            Console.WriteLine("ok");
        }
        // 角色图鉴
        static void Cast()
        {
            var sim = New(1, 1500, 900, 1); sim.AutoScenes = false; sim.Pets.Clear(); sim.Strings.Clear(); sim.ShowTable = false; sim.ClearScraps(); sim.Lanterns = false;
            Act[] row1 = { Act.None, Act.Cheer, Act.Ears, Act.Light, Act.Bow, Act.Laugh, Act.Peek, Act.Sit, Act.Carry, Act.Clap, Act.Boom };
            using (var b = new Board(1500, 900, 1f, 0, 0))
            {
                Action<int, int, float, float, Act, float, Prop> put = delegate(int kind, int v, float x, float y, Act act, float k, Prop pr)
                {
                    var p = sim.NewPet(kind, x, y); p.Var = v; p.Dir = 1; p.Turn = 1; p.U = k; p.H = Rig.H[kind] * k; p.W = Rig.W[kind] * k; p.State = 1; p.Do(act); p.ActT = act == Act.Cheer ? .1f : .7f; p.Prop = pr; p.On = null; if (act == Act.Boom) p.Soot = 1;
                    for (int i = 0; i < 60; i++) { Pose t = sim.TestPose(p); p.Cur.Mix(ref t, .3f, .3f); } if (kind == 4) p.State = 3; sim.Guests.Add(p);
                };
                for (int i = 0; i < row1.Length; i++) { Prop pr = row1[i] == Act.Light ? Prop.Incense : (row1[i] == Act.Carry ? Prop.Tube : Prop.None); put(0, 0, 70 + i * 132, 150, row1[i], 2.1f, pr); put(1, 0, 70 + i * 132, 310, row1[i], 2.1f, pr); put(2, 0, 70 + i * 132, 470, row1[i], 2.1f, pr); }
                put(3, 0, 120, 700, Act.None, 1.9f, Prop.None); put(3, 0, 330, 700, Act.Sneak, 1.9f, Prop.None); put(3, 0, 540, 700, Act.Roar, 1.9f, Prop.None); put(3, 0, 750, 700, Act.Ears, 1.9f, Prop.None);
                put(4, 0, 980, 680, Act.Bow, 1.9f, Prop.None); put(5, 0, 1130, 700, Act.None, 1.9f, Prop.None); put(6, 0, 1250, 700, Act.Crack, 1.9f, Prop.Seeds); put(7, 0, 1390, 700, Act.Sweep, 1.9f, Prop.Broom); put(8, 0, 180, 880, Act.None, 1.7f, Prop.None); put(8, 0, 480, 880, Act.Proud, 1.7f, Prop.None);
                var tn = sim.NewPet(3, 0, 0); put(3, 0, 750, 885, Act.Sit, 1.5f, Prop.None); sim.Guests[sim.Guests.Count - 1].Tame = true; put(1, 1, 900, 885, Act.Sparkler, 2, Prop.Sparkler); put(2, 1, 1010, 885, Act.Lantern, 2, Prop.Lantern); put(1, 0, 1140, 885, Act.Pole, 2, Prop.Pole); put(0, 1, 1290, 885, Act.None, 2, Prop.None); sim.Guests[sim.Guests.Count - 1].Umb = true; sim.Guests[sim.Guests.Count - 1].UmbT = 1; put(2, 0, 1410, 885, Act.Eat, 2, Prop.Dumpling);
                b.Draw(sim); b.Bmp.SavePng(Out + "/cast.png", unchecked((int)0xFF2A3350));
            }
            Console.WriteLine("ok");
        }
    }
    public partial class Sim { public Pose TestPose(Pet p) { return PoseOf(p); } }
}
