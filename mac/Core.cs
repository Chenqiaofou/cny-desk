// 除夕桌面 Mac 版 —— 连接 Swift 外壳（Shell.swift）和共用代码（../src）的那一层。
// Swift 管窗口、鼠标、菜单栏、声卡；这里管小人、烟花、画图、设置。Swift 直接按函数指针调下面 Bridge 里的方法。
// 除了 AudioFill（声音线程），全部在主线程调用。出任何错都只记到 error.log，不让 App 崩。
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace CnyDesk
{
    // 和 Shell.swift 里同名的结构一一对应，字段顺序不能乱
    [StructLayout(LayoutKind.Sequential)] public struct ScreenRec { public int Id, Main; public float X, Y, W, H, VX, VY, VW, VH; }     // V = 去掉菜单栏和程序坞的部分
    [StructLayout(LayoutKind.Sequential)] public struct WinRec { public long Id; public float X, Y, W, H; public int Front, Pad; }
    [StructLayout(LayoutKind.Sequential)] public struct TickIn { public double Ms; public float MX, MY; public int Buttons, Battery; }
    [StructLayout(LayoutKind.Sequential)] public struct TickOut { public int WantsMouse, Divider, Lo, SoundOn; }

    // 要 Swift 去做的事。编号和 Shell.swift 里的 Ask 一一对应
    public enum Ask { Shown = 1, DesktopOnly, AutoHide, StartupSet, StartupGet, WallpaperOn, WallpaperOff, Help, Quit, ScreensChanged, ScreenCount, InDock, Card, CardSave, WallpaperGet }

    class MacHost : IHost
    {
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] public delegate int AskFn(int what, int arg);
        public AskFn Fn; public Sim Sim; public PanelUI UI; public string Dir = ".";
        public readonly HashSet<int> Off = new HashSet<int>(); public ScreenRec[] Scr = new ScreenRec[0];
        public bool shown = true, desktopOnly, autoHide = true, lowPower, autoBattery = true, startup, inDock = true; int volume;
        public int Go(Ask a, int v) { return Fn == null ? 0 : Fn((int)a, v); }

        public bool Shown { get { return shown; } set { if (shown == value) return; shown = value; if (!value) Sim.DropHeld(); Go(Ask.Shown, value ? 1 : 0); Changed(); } }
        public bool DesktopOnly { get { return desktopOnly; } set { if (desktopOnly == value) return; desktopOnly = value; Go(Ask.DesktopOnly, value ? 1 : 0); } }
        public bool AutoHide { get { return autoHide; } set { if (autoHide == value) return; autoHide = value; Go(Ask.AutoHide, value ? 1 : 0); } }
        public bool InDock { get { return inDock; } set { if (inDock == value) return; inDock = value; Go(Ask.InDock, value ? 1 : 0); if (!value) UI.Say(Lang.T("以后点屏幕右上角的小灯笼打开", "Use the little lantern in the menu bar")); } }
        public bool LowPower { get { return lowPower; } set { lowPower = value; } }
        public bool AutoBattery { get { return autoBattery; } set { autoBattery = value; } }
        public bool Startup { get { return startup; } set { int r = Go(Ask.StartupSet, value ? 1 : 0); startup = Go(Ask.StartupGet, 0) == 1; if (r == 2) UI.Say(Lang.T("要在系统设置的“登录项”里允许一下", "Allow it in System Settings → Login Items")); else if (r != 1) UI.Say(Lang.T("没改成", "That didn’t work")); } }
        public int Volume { get { return volume; } set { volume = Math.Max(0, Math.Min(3, value)); Bridge.Mix.Volume = volume == 1 ? .28f : (volume == 2 ? .55f : .95f); if (volume == 0) Bridge.Mix.Clear(); else if (!Loading) { Bridge.Mix.Play(4); Bridge.SoundOn = true; } } }
        public bool Loading;

        public string[] Screens { get { var o = new string[Scr.Length]; for (int i = 0; i < o.Length; i++) o[i] = o.Length > 3 ? (i + 1).ToString() : Lang.T("屏幕 ", "Display ") + (i + 1) + (Scr[i].Main == 1 && o.Length > 1 ? Lang.T("（主）", " (main)") : ""); return o; } }
        bool AnyOn() { foreach (var s in Scr) if (!Off.Contains(s.Id)) return true; return false; }
        public bool ScreenOn(int i) { if (i < 0 || i >= Scr.Length) return false; return AnyOn() ? !Off.Contains(Scr[i].Id) : Scr[i].Main == 1; }
        public void SetScreen(int i, bool on)
        {
            if (i < 0 || i >= Scr.Length) return; var want = new bool[Scr.Length]; int n = 0; for (int j = 0; j < want.Length; j++) { want[j] = j == i ? on : ScreenOn(j); if (want[j]) n++; }
            if (n == 0) { UI.Say(Lang.T("至少要留一块屏幕", "Keep at least one display on")); return; } for (int j = 0; j < want.Length; j++) if (want[j]) Off.Remove(Scr[j].Id); else Off.Add(Scr[j].Id); Go(Ask.ScreensChanged, 0);
        }
        public void Changed() { Save(); }
        bool wallOn; int wallAt = -1; public bool WallOn { get { int now = Environment.TickCount & int.MaxValue; if (wallAt < 0 || now < wallAt || now - wallAt > 3000) { wallAt = now; wallOn = Go(Ask.WallpaperGet, 0) == 1; } return wallOn; } }
        public void SetWallpaper() { wallAt = -1; UI.Say(Go(Ask.WallpaperOn, 0) == 1 ? Lang.T("换好了", "Done") : Lang.T("没换成", "That didn’t work")); }
        public void RestoreWallpaper() { wallAt = -1; int r = Go(Ask.WallpaperOff, 0); UI.Say(r == 1 ? Lang.T("换回来了", "Your wallpaper is back") : (r == 2 ? Lang.T("现在用的就是你自己的壁纸", "You’re already using your own") : Lang.T("原来那张图找不到了，没有动", "Can’t find your old picture, so nothing changed"))); }
        public void Help() { Go(Ask.Help, 0); }
        public void Quit() { Go(Ask.Quit, 0); }
        public void Card() { Go(Ask.Card, 0); }

        // ---- 设置：~/Library/Application Support/CnyDesk/settings.ini，格式和 Windows 版一样 ----
        string FilePath { get { return Path.Combine(Dir, "settings.ini"); } }
        public void Load()
        {
            Loading = true; var s = Sim;
            try
            {
                if (File.Exists(FilePath)) foreach (var line in File.ReadAllLines(FilePath))
                {
                    int eq = line.IndexOf('='); if (eq <= 0) continue; string k = line.Substring(0, eq).Trim(), v = line.Substring(eq + 1).Trim(); int n; bool num = int.TryParse(v, out n), b = v == "1";
                    switch (k)
                    {
                        case "lanterns": s.Lanterns = b; break; case "winlanterns": s.WinLanterns = b; break; case "couplet": s.CoupletOn = b; break;
                        case "coupletid": if (num) s.CoupletId = Math.Max(0, Math.Min(3, n)); break;
                        case "my1": s.MyCouplet[0] = v; break; case "my2": s.MyCouplet[1] = v; break; case "my3": s.MyCouplet[2] = v; break;
                        case "fu": s.FuOn = b; break; case "cracker": s.CrackerOn = b; break; case "table": s.ShowTable = b; break; case "countdown": s.Countdown = b; break;
                        case "scraps": s.Scraps = b; break; case "snow": s.Snow = b; break; case "goods": if (num) s.Stock = Math.Max(0, Math.Min(3, n)); break; case "told": if (num) s.Told = n & 7; break;
                        case "pets": if (num) s.PetLevel = Math.Max(0, Math.Min(3, n)); break; case "petsize": if (num) s.PetSize = Math.Max(0, Math.Min(2, n)); break; case "busy": if (num) s.Busy = Math.Max(0, Math.Min(2, n)); break;
                        case "aunt": s.AuntOn = b; break; case "nianfed": if (num) s.NianFed = Math.Max(0, n); break; case "niantame": s.NianTame = b; break; case "midnight": if (num) s.MidnightYear = n; break;
                        case "volume": if (num) Volume = n; break; case "low": lowPower = b; break; case "battery": autoBattery = b; break; case "shown": shown = b; break; case "autohide": autoHide = b; break; case "desktoponly": desktopOnly = b; break; case "dock": inDock = b; break;
                        case "offscreens": Off.Clear(); foreach (var d in v.Split('|')) if (int.TryParse(d, out n)) Off.Add(n); break;
                    }
                }
            }
            catch (Exception ex) { Bridge.Log(ex); }
            Loading = false;
        }
        public void Save()
        {
            try
            {
                Directory.CreateDirectory(Dir); var s = Sim; var sb = new StringBuilder(); Action<string, bool> put = (k, v) => sb.Append(k).Append('=').Append(v ? 1 : 0).Append('\n'); Action<string, int> num = (k, v) => sb.Append(k).Append('=').Append(v).Append('\n');
                put("lanterns", s.Lanterns); put("winlanterns", s.WinLanterns); put("couplet", s.CoupletOn); num("coupletid", s.CoupletId);
                for (int i = 0; i < 3; i++) sb.Append("my" + (i + 1) + "=" + (s.MyCouplet[i] ?? "").Replace("\r", "").Replace("\n", "") + "\n");
                put("fu", s.FuOn); put("cracker", s.CrackerOn); put("table", s.ShowTable); put("countdown", s.Countdown); put("scraps", s.Scraps); put("snow", s.Snow);
                num("pets", s.PetLevel); num("petsize", s.PetSize); num("busy", s.Busy); num("goods", s.Stock); num("told", s.Told); put("aunt", s.AuntOn); num("nianfed", s.NianFed); put("niantame", s.NianTame); num("midnight", s.MidnightYear); num("volume", volume);
                put("low", lowPower); put("battery", autoBattery); put("shown", shown); put("autohide", autoHide); put("desktoponly", desktopOnly); put("dock", inDock); sb.Append("offscreens=" + string.Join("|", Off) + "\n");
                string tmp = FilePath + ".tmp"; File.WriteAllText(tmp, sb.ToString()); File.Move(tmp, FilePath, true);
            }
            catch (Exception ex) { Bridge.Log(ex); }
        }
    }

    // 一张画布。同一块屏幕有两三张轮流用，每张各自记着上次画过哪些格子
    class Board
    {
        public IntPtr Bits; public Bitmap Bmp; public Graphics G; public Canvas Cv; public Tiles T; public bool Dimmed;
        public Board(IntPtr bits, int w, int h, float k, float ox, float oy)
        {
            Bits = bits; Bmp = new Bitmap(w, h, w * 4, PixelFormat.Format32bppPArgb, bits); G = Graphics.FromImage(Bmp); Cv = new Canvas { Bits = bits, W = w, H = h, K = k, OX = ox, OY = oy }; T = new Tiles(w, h);
            for (int i = 0; i < T.M.Length; i++) T.M[i] = 1;      // 第一次用：整张擦一遍
        }
        public void Free() { G.Dispose(); Bmp.Dispose(); }
    }

    public static class Bridge
    {
        static readonly Sim sim = new Sim(); static readonly MacHost host = new MacHost(); static readonly Dictionary<int, Board> boards = new Dictionary<int, Board>();
        public static readonly Mixer Mix = new Mixer(); public static bool SoundOn;
        static double lastMs; static int logged; static bool low; static int div0 = 1; static readonly Pace pace = new Pace(true);

        public static void Log(Exception ex)
        {
            if (++logged > 60) return;
            try { Directory.CreateDirectory(host.Dir); string f = Path.Combine(host.Dir, "error.log"); if (File.Exists(f) && new FileInfo(f).Length > 200 * 1024) File.Delete(f); File.AppendAllText(f, DateTime.Now + "\n" + ex + "\n\n"); } catch { }
        }

        public static int Init(IntPtr dir, IntPtr ask)
        {
            try
            {
                host.Sim = sim; host.UI = new PanelUI(sim, host); host.Dir = Marshal.PtrToStringUTF8(dir); host.Fn = Marshal.GetDelegateForFunctionPointer<MacHost.AskFn>(ask); host.Load(); return 1;
            }
            catch (Exception ex) { Log(ex); return 0; }
        }
        // 0 显示 1 只在桌面上 2 全屏自动藏 3 音量
        public static int Flag(int what) { return what == 0 ? (host.shown ? 1 : 0) : what == 1 ? (host.desktopOnly ? 1 : 0) : what == 2 ? (host.autoHide ? 1 : 0) : what == 4 ? (host.inDock ? 1 : 0) : host.Volume; }
        public static void SetShown(int on) { try { host.Shown = on == 1; } catch (Exception ex) { Log(ex); } }
        public static void Save() { host.Save(); }

        // ---- 屏幕和窗口。坐标都是“点”，左上角往下数 ----
        public static unsafe void SetScreens(ScreenRec* r, int n)
        {
            try
            {
                host.Scr = new ScreenRec[n]; for (int i = 0; i < n; i++) host.Scr[i] = r[i];
                var scr = new List<Rectangle>(); var work = new List<Rectangle>(); var vs = Rectangle.Empty; int main = 0;
                for (int i = 0; i < n; i++)
                {
                    if (!host.ScreenOn(i)) continue; var q = r[i]; int x = (int)q.X, y = (int)q.Y, b = (int)(q.Y + q.H), top = (int)q.VY; if (q.Main == 1) main = scr.Count;
                    var a = new Rectangle(x, top, (int)q.W, b - top); scr.Add(a); work.Add(Rectangle.FromLTRB((int)q.VX, top, (int)(q.VX + q.VW), (int)(q.VY + q.VH))); vs = vs.IsEmpty ? a : Rectangle.Union(vs, a);
                }
                if (scr.Count > 0) sim.SetDisplay(vs, scr, work, main, 1);
            }
            catch (Exception ex) { Log(ex); }
        }
        public static int ScreenOn(int i) { return host.ScreenOn(i) ? 1 : 0; }

        static readonly List<WinInfo> wins = new List<WinInfo>();
        public static unsafe void SetWindows(WinRec* r, int n)
        {
            try
            {
                wins.Clear(); var act = Rectangle.Empty;
                for (int i = 0; i < n; i++)
                {
                    var w = new WinInfo { Id = r[i].Id, Rect = new Rectangle((int)r[i].X, (int)r[i].Y, (int)r[i].W, (int)r[i].H), Holds = true };
                    foreach (var s in host.Scr)
                        if (w.Rect.X + w.Rect.Width / 2 >= s.X && w.Rect.X + w.Rect.Width / 2 < s.X + s.W && w.Rect.Y >= s.Y - 2 && w.Rect.Y < s.Y + s.H)
                        { if (w.Rect.Y <= s.VY + 3) w.Holds = false; if (w.Rect.Y <= s.VY + 3 && w.Rect.Width >= s.VW - 6 && w.Rect.Bottom >= s.VY + s.VH - 24) w.Max = true; }
                    if (r[i].Front == 1 && act.IsEmpty) act = w.Rect; wins.Add(w);
                }
                sim.SetWindows(wins); sim.ActiveRect = act;
            }
            catch (Exception ex) { Log(ex); }
        }

        // ---- 一帧 ----
        public static unsafe void Tick(TickIn* i, TickOut* o)
        {
            try
            {
                low = host.lowPower || (host.autoBattery && i->Battery == 1); int div = div0; float dt = div;
                if (lastMs > 0) { double el = i->Ms - lastMs, ideal = 16.6667 * div; dt = Math.Abs(el - ideal) < 4 ? div : (float)Math.Max(.2, Math.Min(3, el / 16.6667)); }
                lastMs = i->Ms; var cur = new PointF(i->MX, i->MY); long ms = (long)i->Ms;
                sim.MouseBusy = !sim.Holding && (i->Buttons & 1) != 0; sim.UpdateHeld(cur, ms); o->WantsMouse = sim.WantsMouse(cur) ? 1 : 0;
                sim.Step(dt);
                if (sim.Sounds.Count > 0) { if (host.Volume > 0) { foreach (int id in sim.Sounds) Mix.Play(id); SoundOn = true; } sim.Sounds.Clear(); }
                if (sim.SaveWanted) { sim.SaveWanted = false; host.Save(); } if (sim.CardWanted) { sim.CardWanted = false; host.Card(); }
                div0 = div = low || pace.Cap ? 2 : 1; sim.Cap = (low ? 1200 : 2600) - (pace.Lite ? 700 : 0); Draw.Lite = low || pace.Lite;
                o->Divider = div; o->Lo = pace.Lo ? 1 : 0; o->SoundOn = SoundOn ? 1 : 0; SoundOn = false;
            }
            catch (Exception ex) { Log(ex); }
        }
        public static void Resume() { lastMs = 0; }
        public static void Down(float x, float y, double ms) { try { sim.MouseDown(new PointF(x, y), (long)ms); } catch (Exception ex) { Log(ex); } }
        public static void Up(double ms) { try { sim.MouseUp((long)ms); } catch (Exception ex) { Log(ex); } }
        public static void Drop() { try { sim.DropHeld(); } catch (Exception ex) { Log(ex); } }

        static Board Get(int slot, IntPtr bits, int w, int h, float k, float ox, float oy)
        {
            Board b; if (boards.TryGetValue(slot, out b)) { if (b.Bits == bits && b.Cv.W == w && b.Cv.H == h && b.Cv.K == k) { b.Cv.OX = ox; b.Cv.OY = oy; return b; } b.Free(); }
            b = new Board(bits, w, h, k, ox, oy); boards[slot] = b; return b;
        }
        // used：把屏幕切成 cols × rows 个边长 cell 像素的方块，画完告诉 Swift 哪些块里有东西（没东西的块不用显示，省电）
        public static unsafe void Render(int slot, IntPtr bits, int w, int h, float k, float ox, float oy, byte* used, int cols, int rows, int cell)
        {
            try
            {
                var b = Get(slot, bits, w, h, k, ox, oy); b.G.Outline = true; Draw.Render(b.G, b.Cv, sim, b.T, ref b.Dimmed); var t = b.T; int n = cols * rows; for (int i = 0; i < n; i++) used[i] = b.Dimmed ? (byte)1 : (byte)0; if (b.Dimmed) return;
                for (int y = 0; y < t.CH; y++) { int r = Math.Min(rows - 1, y * Tiles.Cell / cell), r2 = Math.Min(rows - 1, ((y + 1) * Tiles.Cell - 1) / cell); for (int x = 0; x < t.CW; x++) if (t.M[y * t.CW + x] != 0) { int c = Math.Min(cols - 1, x * Tiles.Cell / cell), c2 = Math.Min(cols - 1, ((x + 1) * Tiles.Cell - 1) / cell); used[r * cols + c] = 1; used[r * cols + c2] = 1; used[r2 * cols + c] = 1; used[r2 * cols + c2] = 1; } }
            }
            catch (Exception ex) { Log(ex); }
        }
        public static void Forget(int from, int to) { for (int i = from; i < to; i++) { Board b; if (boards.TryGetValue(i, out b)) { b.Free(); boards.Remove(i); } } }

        public static void Took(double ms) { pace.Took(ms, div0); }      // 画得慢就降一级，闲下来再升回去，规则在 Pace.cs

        // ---- 声音：在声音线程里调 ----
        static readonly short[] tmp = new short[8192];
        public static unsafe int AudioFill(float* o, int n)
        {
            try { int at = 0; while (at < n) { int m = Math.Min(tmp.Length, n - at); Mix.Fill(tmp, m); for (int i = 0; i < m; i++) o[at + i] = tmp[i] / 32768f; at += m; } return Mix.Busy ? 1 : 0; }
            catch { for (int i = 0; i < n; i++) o[i] = 0; return 0; }
        }
        public static void Quiet() { Mix.Clear(); }

        // ---- 控制窗口 ----
        static MiniScene mini; static int beat;
        public static void PanelDark(int on) { host.UI.Dark = on == 1; host.startup = host.Go(Ask.StartupGet, 0) == 1; }
        public static unsafe void PanelPaint(int slot, IntPtr bits, int w, int h, float k, float sec)
        {
            try
            {
                int bh = (int)(PanelUI.BannerH * k); if (mini == null || mini.W != w || mini.H != bh) { if (mini != null) mini.Free(); mini = new MiniScene(w, bh, k); }
                for (float left = Math.Min(sec * 60, 12); left > .01f; left -= 2) mini.Step(Math.Min(2, left)); mini.Paint(); host.UI.Tick(sec); beat++;
                var b = Get(slot, bits, w, h, k, 0, 0); int* p = (int*)bits; Marshal.Copy(mini.Out, 0, bits, w * bh); new Span<int>(p + w * bh, w * (h - bh)).Clear();
                b.G.ResetTransform(); b.G.ResetClip(); Draw.PaintPanel(b.G, host.UI, k);
            }
            catch (Exception ex) { Log(ex); }
        }
        public static int PanelMove(float x, float y) { try { return host.UI.Move(x, y) ? 1 : 0; } catch { return 0; } }
        public static void PanelLeave() { host.UI.Hot = ""; }
        public static void PanelDown(float x, float y) { try { host.UI.Press(x, y); } catch (Exception ex) { Log(ex); } }
        public static void PanelUp(float x, float y) { try { host.UI.Release(x, y); } catch (Exception ex) { Log(ex); host.UI.Say(Lang.T("出了点错，已经记下来了", "Something went wrong. It’s in the log")); } }
        // 三个春联输入框的位置；返回 1 = 正在显示
        public static unsafe int PanelEdits(float* r) { for (int i = 0; i < 3; i++) { var q = host.UI.Edits[i]; r[i * 4] = q.X; r[i * 4 + 1] = q.Y; r[i * 4 + 2] = q.Width; r[i * 4 + 3] = q.Height; } return host.UI.EditsOn ? 1 : 0; }
        public static void SetCouplet(int i, IntPtr s) { sim.MyCouplet[i] = (Marshal.PtrToStringUTF8(s) ?? "").Trim(); }
        // 0 1 2 = 自己写的三行；3 4 5 = 没写时用的默认那三行（输入框里的灰字提示）
        public static unsafe int GetCouplet(int i, byte* o, int n) { var b = Encoding.UTF8.GetBytes((i < 3 ? sim.MyCouplet[i] : sim.Preset(0)[i - 3]) ?? ""); int m = Math.Min(n - 1, b.Length); for (int j = 0; j < m; j++) o[j] = b[j]; o[m] = 0; return m; }

        // ---- 贺年图的窗口 ----
        static CardUI card;
        // room = 屏幕放得下多高；out：窗口宽、高、输入框 x y w h（都是设计单位）
        public static unsafe int CardOpen(float room, float k, float* o)
        {
            try { card = new CardUI(sim); card.Save = delegate { host.Go(Ask.CardSave, 0); }; card.Fit(room, k); o[0] = card.FullW; o[1] = card.FullH; o[2] = 30; o[3] = 20 + card.IH + 14; o[4] = card.FullW - 40 - 96 - 20; o[5] = 34; return 1; }
            catch (Exception ex) { Log(ex); card = null; return 0; }
        }
        // 一张图约 12 MB，关了窗口就马上还给系统；不主动收的话，开关十次会多占 120 MB 一直不还
        public static void CardClose()
        {
            card = null; Forget(910, 914);
            System.Runtime.GCSettings.LargeObjectHeapCompactionMode = System.Runtime.GCLargeObjectHeapCompactionMode.CompactOnce; GC.Collect(2, GCCollectionMode.Aggressive, true, true);
        }
        public static unsafe void CardPaint(int slot, IntPtr bits, int w, int h, float k, float sec, int dark)
        {
            if (card == null) return;
            try
            {
                var u = card; u.Dark = dark == 1; u.Tick(sec); var b = Get(slot, bits, w, h, k, 0, 0); b.G.ResetTransform(); b.G.ResetClip(); var at = u.PicAt;
                Draw.PaintCard(b.G, u, k, delegate { for (int y = 0; y < u.SH && at.Y + y < h; y++) Marshal.Copy(u.Small, y * u.SW, bits + ((at.Y + y) * w + at.X) * 4, Math.Min(u.SW, w - at.X)); });
            }
            catch (Exception ex) { Log(ex); }
        }
        public static int CardMove(float x, float y) { return card != null && card.Move(x, y) ? 1 : 0; }
        public static void CardLeave() { if (card != null) card.Hot = ""; }
        public static void CardDown(float x, float y) { if (card != null) card.Press(x, y); }
        public static void CardUp(float x, float y) { try { if (card != null) card.Release(x, y); } catch (Exception ex) { Log(ex); } }
        public static void CardText(IntPtr s) { try { if (card != null) card.Words = Marshal.PtrToStringUTF8(s) ?? ""; } catch (Exception ex) { Log(ex); } }
        // 0 = 没写时用的那句（灰字提示） 1 = 存的时候默认叫什么
        public static unsafe int CardName(int i, byte* o, int n) { var b = Encoding.UTF8.GetBytes(i == 0 ? GreetCard.Default : GreetCard.FileName); int m = Math.Min(n - 1, b.Length); for (int j = 0; j < m; j++) o[j] = b[j]; o[m] = 0; return m; }
        public static void CardPixels(IntPtr bits) { if (card != null) Marshal.Copy(card.Card.Out, 0, bits, card.Card.Out.Length); }
        public static void CardSaved(int ok) { if (card != null) card.Saved(ok == 1); }

        // ---- 壁纸、图标、菜单里的“放一场烟花” ----
        public static void Wallpaper(IntPtr bits, int w, int h) { try { using (var b = new Bitmap(w, h, w * 4, PixelFormat.Format32bppPArgb, bits)) using (var g = Graphics.FromImage(b)) Draw.Night(g, w, h); } catch (Exception ex) { Log(ex); } }
        public static void Icon(IntPtr bits, int n) { try { using (var b = new Bitmap(n, n, n * 4, PixelFormat.Format32bppPArgb, bits)) using (var g = Graphics.FromImage(b)) { g.SmoothingMode = SmoothingMode.AntiAlias; Draw.IconArt(g, n); } } catch (Exception ex) { Log(ex); } }
        // 1 烟花 2 年兽 3 财神 4 舞狮 5 扫地 6 零点 7 吃饭 8 数羊 9 大姨 10 小人放烟花 11 推车送货 12 小人点地上的
        public static int Play(int what)
        {
            try
            {
                switch (what) { case 20: sim.AutoScenes = false; sim.SetStock(0); return 1; case 1: sim.StartShow(false); return 1; case 2: return sim.StartNian() ? 1 : 0; case 3: return sim.StartCaishen() ? 1 : 0; case 4: return sim.StartLion() ? 1 : 0; case 5: return sim.StartSweep() ? 1 : 0; case 6: sim.StartMidnight(); return 1; case 7: return sim.StartEat() ? 1 : 0; case 8: return sim.StartSheep() ? 1 : 0; case 9: return sim.StartAunt() ? 1 : 0; case 10: return sim.StartFireworkScene(true) ? 1 : 0; case 11: return sim.StartCart() ? 1 : 0; case 12: return sim.StartPlayToy() ? 1 : 0; }
            }
            catch (Exception ex) { Log(ex); }
            return 0;
        }
        // 自检用：报一下现在的状态
        public static unsafe int Stats(byte* o, int n)
        {
            var asm = new List<string>(); foreach (var a in AppDomain.CurrentDomain.GetAssemblies()) asm.Add(a.GetName().Name);
            string s = "画一帧 " + pace.Ms.ToString("0.00") + " 毫秒 降清晰度=" + pace.Lo + " 少光=" + pace.Lite + " 30帧=" + (div0 == 2) + " 小人=" + sim.Pets.Count + " 客人=" + sim.Guests.Count + " 火星=" + sim.EmN + " 灯笼串=" + sim.Strings.Count + " 窗口=" + sim.Wins.Count + " 春联=" + (sim.Door != null) + " 手里=" + sim.Holding + " 摔炮=" + string.Join(" ", sim.Poppers.ConvertAll(p => p.State + ":" + (int)p.X + "," + (int)p.Y + " 速度 " + p.VX.ToString("0.0") + "," + p.VY.ToString("0.0"))) + " 第一个窗口=" + (sim.Wins.Count > 0 ? sim.Wins[0].Rect.ToString() : "无") + " 小人在=" + string.Join(" ", sim.Pets.ConvertAll(p => (int)p.X + "," + (int)(p.Bottom - p.H / 2))) + " 托管内存=" + GC.GetTotalMemory(false) / 1024 / 1024 + "MB GC=" + GC.CollectionCount(0) + " 出错=" + logged + " 程序集=" + string.Join(",", asm);
            var b = Encoding.UTF8.GetBytes(s); int m = Math.Min(n - 1, b.Length); for (int j = 0; j < m; j++) o[j] = b[j]; o[m] = 0; return m;
        }
    }
}
