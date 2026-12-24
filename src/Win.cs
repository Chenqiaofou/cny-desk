// 除夕桌面 CnyDesk —— Windows 部分：透明窗口、声音、托盘、壁纸、开机自启
// 透明分层窗口 + 按显示器缩放 + 点击穿透的做法参考 kunmumu/desktop-snow (MIT)。C# 5 语法。
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace CnyDesk
{
    static class Native
    {
        public const int GWL_EXSTYLE = -20;
        public const int WS_POPUP = unchecked((int)0x80000000);
        public const int WS_EX_LAYERED = 0x80000, WS_EX_TRANSPARENT = 0x20, WS_EX_TOOLWINDOW = 0x80, WS_EX_TOPMOST = 0x8, WS_EX_NOACTIVATE = 0x8000000, WS_EX_APPWINDOW = 0x40000;

        [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
        [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X, Y; public POINT(int x, int y) { X = x; Y = y; } }
        [StructLayout(LayoutKind.Sequential)] public struct SIZE { public int CX, CY; public SIZE(int x, int y) { CX = x; CY = y; } }
        [StructLayout(LayoutKind.Sequential, Pack = 1)] public struct BLENDFUNCTION { public byte BlendOp, BlendFlags, SourceConstantAlpha, AlphaFormat; }
        [StructLayout(LayoutKind.Sequential)]
        public struct BITMAPINFOHEADER
        {
            public uint biSize; public int biWidth, biHeight; public ushort biPlanes, biBitCount;
            public uint biCompression, biSizeImage; public int biXPelsPerMeter, biYPelsPerMeter; public uint biClrUsed, biClrImportant;
        }
        [StructLayout(LayoutKind.Sequential)] public struct MONITORINFO { public int cbSize; public RECT rcMonitor, rcWork; public uint dwFlags; }

        public delegate bool EnumProc(IntPtr h, IntPtr l);
        [DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc cb, IntPtr l);
        [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] public static extern bool IsZoomed(IntPtr h);
        [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr h);
        // 系统窗口事件（最小化开始 / 隐藏 / 关掉 / 被虚拟桌面藏起来）：一发生就通知，不用等下一次扫描
        public delegate void WinEventProc(IntPtr hook, uint ev, IntPtr hwnd, int idObject, int idChild, uint thread, uint time);
        [DllImport("user32.dll")] public static extern IntPtr SetWinEventHook(uint min, uint max, IntPtr mod, WinEventProc proc, uint pid, uint tid, uint flags);
        [DllImport("user32.dll")] public static extern bool UnhookWinEvent(IntPtr h);
        [DllImport("winmm.dll")] public static extern uint timeBeginPeriod(uint ms);
        [DllImport("winmm.dll")] public static extern uint timeEndPeriod(uint ms);
        [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr h, int i);
        [DllImport("user32.dll")] public static extern int SetWindowLong(IntPtr h, int i, int v);
        [DllImport("user32.dll")] public static extern int GetWindowTextLength(IntPtr h);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetClassName(IntPtr h, StringBuilder sb, int max);
        [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string cls, string title);
        [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr h, int a, out RECT r, int size);
        [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr h, int a, out int v, int size);
        [DllImport("user32.dll")] public static extern IntPtr GetDC(IntPtr h);
        [DllImport("user32.dll")] public static extern int ReleaseDC(IntPtr h, IntPtr dc);
        [DllImport("gdi32.dll")] public static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll")] public static extern bool DeleteDC(IntPtr dc);
        [DllImport("gdi32.dll")] public static extern IntPtr SelectObject(IntPtr dc, IntPtr o);
        [DllImport("gdi32.dll")] public static extern bool DeleteObject(IntPtr o);
        [DllImport("gdi32.dll")] public static extern IntPtr CreateDIBSection(IntPtr dc, ref BITMAPINFOHEADER bmi, uint usage, out IntPtr bits, IntPtr sec, uint off);
        [DllImport("user32.dll")]
        public static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr hdcDst, ref POINT dst, ref SIZE size, IntPtr hdcSrc, ref POINT src, int key, ref BLENDFUNCTION blend, int flags);
        [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
        [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int cmd);
        [DllImport("user32.dll")] public static extern bool SetProcessDpiAwarenessContext(IntPtr ctx);
        [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
        [DllImport("user32.dll")] public static extern IntPtr SetThreadDpiAwarenessContext(IntPtr ctx);
        [DllImport("user32.dll")] public static extern bool GetCursorPos(out POINT p);
        [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int vk);
        [DllImport("user32.dll")] public static extern int GetSystemMetrics(int i);
        [DllImport("user32.dll")] public static extern IntPtr MonitorFromPoint(POINT pt, uint flags);
        [DllImport("user32.dll")] public static extern bool GetMonitorInfo(IntPtr hmon, ref MONITORINFO mi);
        [DllImport("shcore.dll")] public static extern int GetDpiForMonitor(IntPtr hmon, int type, out uint x, out uint y);
        [DllImport("user32.dll")] public static extern IntPtr SetCapture(IntPtr h);
        [DllImport("user32.dll")] public static extern bool ReleaseCapture();
        [DllImport("user32.dll")] public static extern IntPtr SetCursor(IntPtr c);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern bool SystemParametersInfo(uint a, uint p, string pv, uint f);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern bool SystemParametersInfo(uint a, uint p, StringBuilder pv, uint f);
        [DllImport("shell32.dll")] public static extern int SHQueryUserNotificationState(out int state);
    }

    // 盖住一个显示器的透明窗口。高缩放（如 200%）的屏幕用“不感知 DPI”的窗口画低分辨率、让系统放大，省很多 CPU。
    class Surface : NativeWindow
    {
        public Rectangle Phys, Log;
        public float Sx = 1f;
        public bool HiddenFull;     // 这块屏幕上有全屏程序，暂时藏起来
        public int FullVotes;       // 连续几次检查结果和现在的状态不一样（连续 2 次才真的藏/显示，防止来回闪）
        public IntPtr FullHwnd;     // 是哪个窗口全屏了（它还全屏着就一直藏，哪怕你去点了别的屏幕）
        public bool Scaled;
        IntPtr memDC, hBmp, oldBmp, bits;
        public Bitmap Pic;
        public Graphics G;
        public Canvas Cv; public Tiles Marks; public bool Dimmed;
        readonly Overlay owner;

        public Surface(Overlay owner, Rectangle phys, float scale)
        {
            this.owner = owner; Phys = phys; Log = phys;
            IntPtr old = IntPtr.Zero;
            Scaled = scale > 1.01f;
            if (Scaled)
            {
                try
                {
                    IntPtr hmon = Native.MonitorFromPoint(new Native.POINT(phys.Left + phys.Width / 2, phys.Top + phys.Height / 2), 2);
                    old = Native.SetThreadDpiAwarenessContext(new IntPtr(-1));
                    var mi = new Native.MONITORINFO(); mi.cbSize = Marshal.SizeOf(typeof(Native.MONITORINFO));
                    if (Native.GetMonitorInfo(hmon, ref mi)) Log = Rectangle.FromLTRB(mi.rcMonitor.Left, mi.rcMonitor.Top, mi.rcMonitor.Right, mi.rcMonitor.Bottom);
                    if (Log.Width >= phys.Width) Scaled = false;
                }
                catch { Scaled = false; }
                if (!Scaled)
                {
                    if (old != IntPtr.Zero) { Native.SetThreadDpiAwarenessContext(old); old = IntPtr.Zero; }
                    Log = phys;
                }
            }
            var cp = new CreateParams();
            cp.Caption = "CnyDesk";
            cp.Style = Native.WS_POPUP;
            cp.ExStyle = Native.WS_EX_LAYERED | Native.WS_EX_TRANSPARENT | Native.WS_EX_TOOLWINDOW | Native.WS_EX_TOPMOST | Native.WS_EX_NOACTIVATE;
            cp.X = Log.X; cp.Y = Log.Y; cp.Width = Log.Width; cp.Height = Log.Height;
            CreateHandle(cp);
            if (old != IntPtr.Zero) Native.SetThreadDpiAwarenessContext(old);
            Sx = (float)Log.Width / phys.Width;

            var bmi = new Native.BITMAPINFOHEADER();
            bmi.biSize = (uint)Marshal.SizeOf(typeof(Native.BITMAPINFOHEADER));
            bmi.biWidth = Log.Width; bmi.biHeight = -Log.Height; bmi.biPlanes = 1; bmi.biBitCount = 32;
            IntPtr screen = Native.GetDC(IntPtr.Zero);
            hBmp = Native.CreateDIBSection(screen, ref bmi, 0, out bits, IntPtr.Zero, 0);
            memDC = Native.CreateCompatibleDC(screen);
            oldBmp = Native.SelectObject(memDC, hBmp);
            Native.ReleaseDC(IntPtr.Zero, screen);
            Pic = new Bitmap(Log.Width, Log.Height, Log.Width * 4, PixelFormat.Format32bppPArgb, bits);
            G = Graphics.FromImage(Pic);
            Cv = new Canvas(); Cv.Bits = bits; Cv.W = Log.Width; Cv.H = Log.Height; Cv.K = Sx; Cv.OX = phys.X; Cv.OY = phys.Y;
            Marks = new Tiles(Log.Width, Log.Height);
        }

        public void Present()
        {
            G.Flush(FlushIntention.Sync);
            IntPtr old = IntPtr.Zero;
            if (Scaled) old = Native.SetThreadDpiAwarenessContext(new IntPtr(-1));
            var dst = new Native.POINT(Log.Left, Log.Top); var size = new Native.SIZE(Log.Width, Log.Height); var src = new Native.POINT(0, 0);
            var blend = new Native.BLENDFUNCTION(); blend.BlendOp = 0; blend.SourceConstantAlpha = 255; blend.AlphaFormat = 1;
            Native.UpdateLayeredWindow(Handle, IntPtr.Zero, ref dst, ref size, memDC, ref src, 0, ref blend, 2);
            if (Scaled) Native.SetThreadDpiAwarenessContext(old);
        }

        public void SetClickThrough(bool on)
        {
            int ex = Native.GetWindowLong(Handle, Native.GWL_EXSTYLE);
            ex = on ? (ex | Native.WS_EX_TRANSPARENT) : (ex & ~Native.WS_EX_TRANSPARENT);
            Native.SetWindowLong(Handle, Native.GWL_EXSTYLE, ex);
        }

        protected override void WndProc(ref Message m)
        {
            if (owner.SurfaceProc(this, ref m)) return;
            base.WndProc(ref m);
        }

        public void Destroy()
        {
            if (G != null) { G.Dispose(); G = null; }
            if (Pic != null) { Pic.Dispose(); Pic = null; }
            if (memDC != IntPtr.Zero) { Native.SelectObject(memDC, oldBmp); Native.DeleteDC(memDC); memDC = IntPtr.Zero; }
            if (hBmp != IntPtr.Zero) { Native.DeleteObject(hBmp); hBmp = IntPtr.Zero; }
            DestroyHandle();
        }
    }

    class Overlay
    {
        public readonly Sim Sim = new Sim();
        readonly List<Surface> surfaces = new List<Surface>();
        readonly HashSet<IntPtr> own = new HashSet<IntPtr>();
        readonly Control invoker = new Control();   // 帧节拍线程通过它把“画一帧”交回界面线程
        readonly FrameClock frames;
        readonly Stopwatch clock = Stopwatch.StartNew();
        readonly Native.EnumProc enumProc;
        readonly Native.WinEventProc winEventProc;
        readonly List<IntPtr> hooks = new List<IntPtr>();
        readonly List<IntPtr> enumResult = new List<IntPtr>();
        readonly List<WinInfo> wins = new List<WinInfo>();
        long lastTick, lastWinScan, lastHiddenPoll, lastLook; double lastFrameMs; int frame;
        // 流畅度自动调节：量每帧画图+上屏花多久（毫秒，平滑过的）
        readonly Pace pace = new Pace(false); bool wasLite, wasCap;
        bool paused, clickThrough = true, displayDirty;
        public bool LowPower, AutoBattery = true; bool onBattery;
        public int Volume; public Action OnSave, OnCard, OnMenu; public bool MenuOpen;      // 音量：0 关（默认）1 小 2 中 3 大
        // 设置：哪些屏幕不显示 / 全屏时自动藏 / 只下在桌面上（被窗口挡住） / 启动时是否隐藏
        public readonly HashSet<string> OffScreens = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public bool AutoHideFull = true, DesktopOnly, StartPaused;
        public bool Paused { get { return paused; } }

        public Overlay()
        {
            enumProc = (h, l) => { enumResult.Add(h); return true; };
            winEventProc = OnWinEvent;   // 存在字段里，防止被垃圾回收
            invoker.CreateControl(); var ih = invoker.Handle;
            frames = new FrameClock(invoker, Tick);
            SystemEvents.DisplaySettingsChanged += (s, e) => displayDirty = true;
            SystemEvents.UserPreferenceChanged += (s, e) => { if (e.Category == UserPreferenceCategory.Desktop) displayDirty = true; };      // 任务栏挪了地方、打开或关掉自动隐藏
            SystemEvents.SessionSwitch += (s, e) =>
            {
                if (e.Reason == SessionSwitchReason.SessionLock) { Sim.DropHeld(); frames.Stop(); }
                else if (e.Reason == SessionSwitchReason.SessionUnlock && !paused) { lastTick = 0; frames.Start(); }
            };
        }

        public void Start()
        {
            paused = StartPaused;
            BuildSurfaces(true);
            PlaceLayer();
            HookWindowEvents();
            if (!paused) frames.Start();
        }

        // 关窗口/最小化时碎红马上掉：以前要等下一次扫描窗口列表（最多 100 毫秒，最小化动画还会让它“晚一拍”），
        // 现在系统一说“这个窗口要最小化/隐藏/关掉了”就把它上面的碎红整片放下去
        void HookWindowEvents()
        {
            try
            {
                uint[,] ranges = { { 0x0016, 0x0016 }, { 0x8001, 0x8003 }, { 0x8017, 0x8017 } };   // MINIMIZESTART / DESTROY~HIDE / CLOAKED
                for (int i = 0; i < ranges.GetLength(0); i++)
                {
                    var h = Native.SetWinEventHook(ranges[i, 0], ranges[i, 1], IntPtr.Zero, winEventProc, 0, 0, 0x0002);   // OUTOFCONTEXT | SKIPOWNPROCESS
                    if (h != IntPtr.Zero) hooks.Add(h);
                }
            }
            catch (Exception ex) { Program.Log(ex); }
        }

        void OnWinEvent(IntPtr hook, uint ev, IntPtr hwnd, int idObject, int idChild, uint thread, uint time)
        {
            if (hwnd == IntPtr.Zero || idObject != 0 || idChild != 0 || ev == 0x8002) return;   // 只要整个窗口的事件；0x8002 是“显示”
            try { if (!paused) Sim.ReleaseWindow(hwnd.ToInt64()); } catch { }
        }

        // 改了屏幕选择 / 图层模式后调用
        public void ApplyScreens() { BuildSurfaces(true); PlaceLayer(); }
        public void ApplyLayer() { PlaceLayer(); }

        // 最上层（盖住所有窗口）或者只在桌面上（紧贴在桌面上面、被所有窗口挡住）
        void PlaceLayer()
        {
            const uint F = 0x0001 | 0x0002 | 0x0010;   // 不移动、不改大小、不激活
            if (!DesktopOnly)
            {
                foreach (var sf in surfaces) Native.SetWindowPos(sf.Handle, new IntPtr(-1), 0, 0, 0, 0, F);
                return;
            }
            enumResult.Clear();
            Native.EnumWindows(enumProc, IntPtr.Zero);
            IntPtr above = IntPtr.Zero; bool found = false;
            var sb = new StringBuilder(64);
            foreach (var h in enumResult)
            {
                if (own.Contains(h) || !Native.IsWindowVisible(h)) continue;
                sb.Length = 0; Native.GetClassName(h, sb, 64);
                string c = sb.ToString();
                if (c == "Progman" || c == "WorkerW") { found = true; break; }
                if ((Native.GetWindowLong(h, Native.GWL_EXSTYLE) & Native.WS_EX_TOPMOST) == 0) above = h;
            }
            foreach (var sf in surfaces)
            {
                Native.SetWindowPos(sf.Handle, new IntPtr(-2), 0, 0, 0, 0, F);                // 取消“总在最前”
                if (found) Native.SetWindowPos(sf.Handle, above, 0, 0, 0, 0, F);             // 放到桌面正上方
            }
        }

        // 除了任务栏以外能用的地方。直接问系统：Screen.WorkingArea 记着旧的，任务栏刚挪完、刚自动隐藏时会晚一拍
        static Rectangle WorkOf(Screen scr)
        {
            try
            {
                var b = scr.Bounds; var mi = new Native.MONITORINFO(); mi.cbSize = Marshal.SizeOf(typeof(Native.MONITORINFO));
                if (Native.GetMonitorInfo(Native.MonitorFromPoint(new Native.POINT(b.Left + b.Width / 2, b.Top + b.Height / 2), 2), ref mi) && mi.rcMonitor.Left == b.Left && mi.rcMonitor.Top == b.Top) return Rectangle.FromLTRB(mi.rcWork.Left, mi.rcWork.Top, mi.rcWork.Right, mi.rcWork.Bottom);
            }
            catch { }
            return scr.WorkingArea;
        }

        static float MonitorScale(Rectangle b)
        {
            try
            {
                IntPtr hmon = Native.MonitorFromPoint(new Native.POINT(b.Left + b.Width / 2, b.Top + b.Height / 2), 2);
                uint x, y;
                if (Native.GetDpiForMonitor(hmon, 0, out x, out y) == 0 && x > 0) return x / 96f;
            }
            catch { }
            return 1f;
        }

        string surfacesSig = "";

        // 返回 true = 真的重建了。force=false 时，屏幕配置（哪几块、位置、大小、任务栏、缩放）完全没变就什么都不做
        bool BuildSurfaces(bool force)
        {
            var all = Screen.AllScreens;
            bool anyOn = false;
            foreach (var scr in all) if (!OffScreens.Contains(scr.DeviceName)) anyOn = true;
            var sig = new StringBuilder();
            foreach (var scr in all)
            {
                bool on0 = anyOn ? !OffScreens.Contains(scr.DeviceName) : scr.Primary;
                sig.Append(scr.DeviceName).Append(on0 ? "+" : "-").Append(scr.Primary ? "*" : "").Append(scr.Bounds).Append(WorkOf(scr)).Append(MonitorScale(scr.Bounds)).Append('|');
            }
            if (!force && surfaces.Count > 0 && sig.ToString() == surfacesSig) return false;
            surfacesSig = sig.ToString();

            // 正拿着东西：先放下并释放鼠标捕获（清单 B03）
            Sim.DropHeld(); Native.ReleaseCapture();
            // 同一块屏幕原来因为全屏藏着：重建后接着藏（不然重建那一下会在全屏视频上闪出来）
            var wasHidden = new Dictionary<Rectangle, IntPtr>();
            foreach (var sf in surfaces) if (sf.HiddenFull) wasHidden[sf.Phys] = sf.FullHwnd;
            foreach (var sf in surfaces) sf.Destroy();
            surfaces.Clear(); own.Clear();
            var screens = new List<Rectangle>(); var works = new List<Rectangle>(); var scales = new List<float>();
            int primary = 0; float ps = 1f; bool gotPrimary = false;
            Rectangle vs = Rectangle.Empty;
            for (int i = 0; i < all.Length; i++)
            {
                var scr = all[i];
                bool on = anyOn ? !OffScreens.Contains(scr.DeviceName) : scr.Primary;   // 全关了就只用主屏
                if (!on) continue;
                float sc = MonitorScale(scr.Bounds);
                if (scr.Primary || !gotPrimary) { primary = screens.Count; ps = sc; gotPrimary = scr.Primary; }
                var wa = WorkOf(scr); screens.Add(Sim.Usable(scr.Bounds, wa)); works.Add(wa); scales.Add(sc);
                vs = vs.IsEmpty ? scr.Bounds : Rectangle.Union(vs, scr.Bounds);
                var sf = new Surface(this, scr.Bounds, sc);
                surfaces.Add(sf); own.Add(sf.Handle);
                if (!clickThrough) sf.SetClickThrough(false);
                IntPtr fh;
                if (AutoHideFull && wasHidden.TryGetValue(scr.Bounds, out fh)) { sf.HiddenFull = true; sf.FullHwnd = fh; }
                if (!paused && !sf.HiddenFull) Native.ShowWindow(sf.Handle, 4);
            }
            if (vs.IsEmpty) vs = SystemInformation.VirtualScreen;
            Sim.SetDisplay(vs, screens, works, primary, ps, scales);
            FsLog("重建显示层：" + screens.Count + " 块屏幕 " + vs);
            return true;
        }

        // ---- 鼠标 ----
        PointF CursorPos()
        {
            Native.POINT p; IntPtr old = IntPtr.Zero;
            try { old = Native.SetThreadDpiAwarenessContext(new IntPtr(-4)); } catch { }
            Native.GetCursorPos(out p);
            if (old != IntPtr.Zero) Native.SetThreadDpiAwarenessContext(old);
            return new PointF(p.X, p.Y);
        }

        void SetClickThrough(bool on)
        {
            if (on == clickThrough) return;
            foreach (var sf in surfaces) sf.SetClickThrough(on);
            clickThrough = on;
        }

        public bool SurfaceProc(Surface sf, ref Message m)
        {
            switch (m.Msg)
            {
                case 0x007E: case 0x001A: displayDirty = true; return false;          // WM_DISPLAYCHANGE、WM_SETTINGCHANGE（任务栏变了也走这里）
                case 0x0021: m.Result = (IntPtr)3; return true;                       // WM_MOUSEACTIVATE：不抢焦点
                case 0x0020: Native.SetCursor(Cursors.Hand.Handle); m.Result = (IntPtr)1; return true;
                case 0x0201:                                                          // WM_LBUTTONDOWN
                    Sim.MouseDown(CursorPos(), clock.ElapsedMilliseconds);
                    if (Sim.Holding) Native.SetCapture(sf.Handle);
                    m.Result = IntPtr.Zero; return true;
                case 0x0202:                                                          // WM_LBUTTONUP
                    Sim.MouseUp(clock.ElapsedMilliseconds); Native.ReleaseCapture();
                    m.Result = IntPtr.Zero; return true;
                case 0x0215: Sim.MouseUp(clock.ElapsedMilliseconds); return false;    // WM_CAPTURECHANGED
                case 0x0204: m.Result = IntPtr.Zero; return true;                     // WM_RBUTTONDOWN
                case 0x0205: if (!Sim.Holding && OnMenu != null) OnMenu(); m.Result = IntPtr.Zero; return true;      // 右键点小人：和托盘小灯笼一样的菜单，想藏起来、想退出，手边就有
            }
            return false;
        }

        // ---- 窗口列表（从上到下） ----
        static readonly HashSet<string> skip = new HashSet<string> { "Progman", "WorkerW", "Shell_TrayWnd", "Shell_SecondaryTrayWnd" };

        void RefreshWindows()
        {
            enumResult.Clear(); wins.Clear();
            Native.EnumWindows(enumProc, IntPtr.Zero);
            var sb = new StringBuilder(64);
            var scrs = Screen.AllScreens;
            foreach (var h in enumResult)
            {
                if (own.Contains(h) || !Native.IsWindowVisible(h) || Native.IsIconic(h)) continue;
                int cloaked;
                if (Native.DwmGetWindowAttribute(h, 14, out cloaked, 4) == 0 && cloaked != 0) continue;
                int ex = Native.GetWindowLong(h, Native.GWL_EXSTYLE);
                if ((ex & Native.WS_EX_TOOLWINDOW) != 0 && (ex & Native.WS_EX_APPWINDOW) == 0) continue;
                if ((ex & Native.WS_EX_TRANSPARENT) != 0 && (ex & Native.WS_EX_LAYERED) != 0) continue;
                if (Native.GetWindowTextLength(h) == 0) continue;
                sb.Length = 0; Native.GetClassName(h, sb, 64);
                if (skip.Contains(sb.ToString())) continue;
                Native.RECT r;
                if (Native.DwmGetWindowAttribute(h, 9, out r, 16) != 0) Native.GetWindowRect(h, out r);
                var rect = Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom);
                if (rect.Width < 80 || rect.Height < 40) continue;
                bool onShown = false;
                foreach (var sf in surfaces) { var ph = sf.Phys; if (ph.IntersectsWith(rect)) { onShown = true; break; } }
                if (!onShown) continue;
                bool holds = !Native.IsZoomed(h);
                if (holds) foreach (var s in scrs)
                        if (s.Bounds.Contains(rect.Left + rect.Width / 2, rect.Top + 1) && rect.Top <= s.Bounds.Top + 2) { holds = false; break; }
                var w = new WinInfo(); w.Id = h.ToInt64(); w.Rect = rect; w.Holds = holds; w.Max = Native.IsZoomed(h);
                wins.Add(w);
            }
            Sim.SetWindows(wins);

            // 正在用的窗口：它范围里的东西不抢鼠标（不影响点状态栏、滚动条）
            var act = Rectangle.Empty;
            IntPtr fgw = Native.GetForegroundWindow();
            if (fgw != IntPtr.Zero && !own.Contains(fgw) && !Native.IsIconic(fgw))
            {
                sb.Length = 0; Native.GetClassName(fgw, sb, 64);
                if (!skip.Contains(sb.ToString()))
                {
                    Native.RECT r;
                    if (Native.DwmGetWindowAttribute(fgw, 9, out r, 16) != 0) Native.GetWindowRect(fgw, out r);
                    act = Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom);
                }
            }
            Sim.ActiveRect = act;

            // 任务栏在哪：自动隐藏的弹出来时，正好盖在小人和烟花站的地方，点它要点得到
            Sim.Bars.Clear();
            for (int i = 0; i < 2; i++)
            {
                IntPtr t = IntPtr.Zero; for (int n = 0; n < 8; n++) { t = Native.FindWindowEx(IntPtr.Zero, t, i == 0 ? "Shell_TrayWnd" : "Shell_SecondaryTrayWnd", null); if (t == IntPtr.Zero) break; Native.RECT r; if (Native.IsWindowVisible(t) && Native.GetWindowRect(t, out r)) Sim.Bars.Add(Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom)); }
            }
        }

        // 全屏看视频/打游戏/放幻灯片时，把那块屏幕上的东西藏起来（别的屏幕照常）
        // 判断依据只看“前台窗口是不是盖满了整块屏幕”：
        //  · 不再用系统的“免打扰状态”（SHQueryUserNotificationState）当依据——它在桌面静止时也可能在“忙/可通知”之间跳，
        //    而且我们自己盖满屏幕的透明窗口也可能被它当成全屏程序，结果整层装扮一会儿藏一会儿显示（清单 F01）
        //  · 最大化的窗口（不管有没有标题栏）都不算全屏；桌面、任务栏、我们自己的窗口都不算
        //  · 连续 2 次检查结果一致才真的藏起来/显示出来；每次变化记到 fullscreen.log 方便查
        bool CoversAsFullscreen(IntPtr h, Rectangle ph, out string why)
        {
            why = "";
            if (h == IntPtr.Zero || own.Contains(h) || !Native.IsWindow(h) || !Native.IsWindowVisible(h) || Native.IsIconic(h)) return false;
            int cloaked;
            if (Native.DwmGetWindowAttribute(h, 14, out cloaked, 4) == 0 && cloaked != 0) return false;
            var sb = new StringBuilder(64); Native.GetClassName(h, sb, 64);
            string cls = sb.ToString();
            if (skip.Contains(cls)) return false;
            int ex = Native.GetWindowLong(h, Native.GWL_EXSTYLE);
            if ((ex & Native.WS_EX_TRANSPARENT) != 0 && (ex & Native.WS_EX_LAYERED) != 0) return false;   // 别的透明悬浮层
            if (Native.IsZoomed(h)) return false;                                                            // 最大化 ≠ 全屏
            Native.RECT r; Native.GetWindowRect(h, out r);
            var rect = Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom);
            if (!rect.Contains(ph)) return false;
            why = cls + " " + rect;
            return true;
        }

        void UpdateFullscreen()
        {
            IntPtr fg = IntPtr.Zero;
            if (AutoHideFull) try { fg = Native.GetForegroundWindow(); } catch { }
            foreach (var sf in surfaces)
            {
                bool want = false; string why = "";
                var ph = sf.Phys;
                if (AutoHideFull)
                {
                    try
                    {
                        if (CoversAsFullscreen(fg, ph, out why)) { want = true; if (!sf.HiddenFull) sf.FullHwnd = fg; }
                        else if (sf.HiddenFull && sf.FullHwnd != IntPtr.Zero && CoversAsFullscreen(sf.FullHwnd, ph, out why)) want = true;   // 去点了别的屏幕，这边的视频还全屏着
                    }
                    catch { want = false; }
                }
                if (want == sf.HiddenFull) { sf.FullVotes = 0; continue; }
                // 关掉“自动隐藏”时马上显示；其他情况连续 2 次一致才变
                if (AutoHideFull && ++sf.FullVotes < 2) continue;
                sf.FullVotes = 0;
                sf.HiddenFull = want;
                if (!want) sf.FullHwnd = IntPtr.Zero;
                if (!paused) Native.ShowWindow(sf.Handle, want ? 0 : 4);
                FsLog((want ? "藏起来 " : "显示 ") + ph + (want ? "  因为全屏窗口：" + why : ""));
            }
        }

        static void FsLog(string msg)
        {
            try
            {
                Directory.CreateDirectory(Settings.Dir);
                string f = Path.Combine(Settings.Dir, "fullscreen.log");
                if (File.Exists(f) && new FileInfo(f).Length > 200 * 1024) File.Delete(f);
                File.AppendAllText(f, DateTime.Now.ToString("MM-dd HH:mm:ss") + "  " + msg + Environment.NewLine);
            }
            catch { }
        }

        bool AllHidden { get { foreach (var sf in surfaces) if (!sf.HiddenFull) return false; return true; } }

        void ShowSurfaces(bool show) { foreach (var sf in surfaces) Native.ShowWindow(sf.Handle, show && !sf.HiddenFull ? 4 : 0); }

        void Tick()
        {
            if (paused) return;
            long now = clock.ElapsedMilliseconds;
            // 全部屏幕都因为全屏藏着：250 毫秒查一次就够了
            if (AllHidden && !displayDirty) { if (now - lastHiddenPoll < 250) return; lastHiddenPoll = now; }
            // 这一帧走多少：按实际过去的时间算；和 1 帧（或省电时 2 帧）差不到 2.5 毫秒就当正好，消掉计时的小抖动，动起来更匀
            double nowMs = clock.Elapsed.TotalMilliseconds;
            float dt = 1f;
            if (lastTick != 0)
            {
                double el = nowMs - lastFrameMs, ideal = 16.6667 * frames.Divider;
                dt = Math.Abs(el - ideal) < 2.5 ? frames.Divider : (float)Math.Min(3.0, el / 16.6667);
            }
            lastFrameMs = nowMs;
            lastTick = now; frame++;

            // 全部藏起来时每次都查（250 毫秒一次），退出全屏后马上回来
            // 显示器变了（插拔、改分辨率）先处理，哪怕现在全部屏幕都因为全屏藏着（不然新插的屏幕一直出不来）
            // 每 3 秒再自己核对一遍：任务栏的新位置系统有时晚一拍才报。没变就什么都不做
            if (now - lastLook > 3000) displayDirty = true;
            if (displayDirty) { displayDirty = false; lastLook = now; if (BuildSurfaces(false)) { PlaceLayer(); UpdateFullscreen(); } }
            if (frame % 30 == 0 || AllHidden) UpdateFullscreen();
            if (frame % 30 == 0)
            {
                try { onBattery = SystemInformation.PowerStatus.PowerLineStatus == PowerLineStatus.Offline; } catch { onBattery = false; }
            }
            if (AllHidden) return;
            if (now - lastWinScan >= 80) { lastWinScan = now; RefreshWindows(); }   // 按时间扫窗口（帧率变高也不会多扫）
            if (frame % (DesktopOnly ? 45 : 120) == 0 && !MenuOpen) PlaceLayer();      // 菜单开着时别把自己提到最前，会盖住菜单

            var cur = CursorPos();
            // 左键按在别的程序上（拖窗口、选文字）时灯笼不跟着晃；左右键对调过的话看右键
            int vkL = Native.GetSystemMetrics(23) != 0 ? 0x02 : 0x01;   // SM_SWAPBUTTON
            Sim.MouseBusy = !Sim.Holding && (Native.GetAsyncKeyState(vkL) & 0x8000) != 0;
            Sim.UpdateHeld(cur, now);
            SetClickThrough(MenuOpen || !Sim.WantsMouse(cur));
            Sim.Step(dt);
            if (Sim.Sounds.Count > 0) { if (Volume > 0) foreach (int id in Sim.Sounds) Speaker.Play(id); Sim.Sounds.Clear(); }
            if (Sim.SaveWanted) { Sim.SaveWanted = false; if (OnSave != null) OnSave(); }
            if (Sim.CardWanted) { Sim.CardWanted = false; if (OnCard != null) OnCard(); }

            // 稳定 60 帧；省电（或电脑实在画不过来）时稳定 30 帧
            bool low = LowPower || (AutoBattery && onBattery);
            frames.Divider = (low || pace.Cap) ? 2 : 1;
            Sim.Cap = (low ? 1200 : 2600) - (pace.Lite ? 700 : 0); Draw.Lite = low || pace.Lite;      // 用电池或画不过来：烟花的火星减半

            long r0 = clock.ElapsedTicks;
            foreach (var sf in surfaces)
            {
                if (sf.HiddenFull) continue;
                bool dm = sf.Dimmed, moved = Draw.Render(sf.G, sf.Cv, Sim, sf.Marks, ref dm); sf.Dimmed = dm;
                if (moved) sf.Present();
            }
            pace.Took((clock.ElapsedTicks - r0) * 1000.0 / Stopwatch.Frequency, frames.Divider);      // 画不过来就降一级，闲下来再升回去，规则在 Pace.cs
            if (pace.Lite != wasLite) { wasLite = pace.Lite; FsLog((wasLite ? "画面太忙：少画一点光" : "画得过来了：光恢复原样") + "（每帧 " + pace.Ms.ToString("0.0") + " 毫秒）"); }
            if (pace.Cap != wasCap) { wasCap = pace.Cap; FsLog((wasCap ? "还是画不过来：改成稳定 30 帧" : "画得过来了：恢复 60 帧") + "（每帧 " + pace.Ms.ToString("0.0") + " 毫秒）"); }
        }

        public void SetPaused(bool p)
        {
            paused = p;
            if (p) { Sim.DropHeld(); Native.ReleaseCapture(); SetClickThrough(true); frames.Stop(); ShowSurfaces(false); Speaker.Quiet(); }
            else { lastTick = 0; ShowSurfaces(true); PlaceLayer(); frames.Start(); }
        }

        public void Shutdown()
        {
            frames.Stop(); Speaker.Quiet();
            foreach (var h in hooks) try { Native.UnhookWinEvent(h); } catch { }
            hooks.Clear();
            foreach (var sf in surfaces) sf.Destroy(); surfaces.Clear();
        }
    }

    // ---- 帧节拍：稳定 60 帧 ----
    // WinForms 自带的计时器只能按 15.6 毫秒一格走，没法均匀地 60 帧（帧间隔会 15.6 / 31 毫秒来回跳，看着一顿一顿）。
    // 这里开一个后台线程，用 1 毫秒精度（timeBeginPeriod）按 16.67 毫秒一拍，每拍只是“通知”界面线程画一帧：
    // 所有逻辑和绘图仍在界面线程里，没有多线程问题；上一帧还没画完就跳过这一拍，不会越积越多。
    class FrameClock
    {
        readonly Control invoker;
        readonly Action tick;
        volatile bool running;
        volatile int gen;
        int pending;
        public volatile int Divider = 1;    // 2 = 每两拍画一帧（30 帧）

        public FrameClock(Control invoker, Action tick) { this.invoker = invoker; this.tick = tick; }

        public void Start()
        {
            if (running) return;
            running = true;
            int my = ++gen;
            var th = new Thread(() => Loop(my));
            th.IsBackground = true; th.Name = "CnyDesk frames"; th.Priority = ThreadPriority.AboveNormal;
            th.Start();
        }

        public void Stop() { running = false; gen++; }

        void Loop(int my)
        {
            try { Native.timeBeginPeriod(1); } catch { }
            try
            {
                var sw = Stopwatch.StartNew();
                const double period = 1000.0 / 60.0;
                double next = period;
                long beat = 0;
                while (running && my == gen)
                {
                    double wait = next - sw.Elapsed.TotalMilliseconds;
                    if (wait > 1.2) Thread.Sleep((int)(wait - 0.8));
                    while (sw.Elapsed.TotalMilliseconds < next) Thread.Yield();   // 最后不到 1 毫秒：让一让 CPU 等到点
                    next += period;
                    double late = sw.Elapsed.TotalMilliseconds - next;
                    if (late > period * 2) next = sw.Elapsed.TotalMilliseconds + period;   // 睡过头（休眠/卡住）就从现在重新算，不补帧
                    if (!(running && my == gen)) break;
                    if (++beat % Math.Max(1, Divider) != 0) continue;
                    if (Interlocked.CompareExchange(ref pending, 1, 0) != 0) continue;   // 上一帧还没画完
                    try { invoker.BeginInvoke(new MethodInvoker(RunTick)); }
                    catch { Interlocked.Exchange(ref pending, 0); if (invoker.IsDisposed) break; }
                }
            }
            finally { try { Native.timeEndPeriod(1); } catch { } }
        }

        void RunTick()
        {
            try { if (running) tick(); }
            catch (Exception ex) { Program.Log(ex); }
            finally { Interlocked.Exchange(ref pending, 0); }
        }
    }

    // ---- 放声音：波形是 Sound.cs 现算的，这里用系统的 waveOut 放出来。没声音可放时关掉声卡，出任何错都只是没声音 ----
    static class Speaker
    {
        [StructLayout(LayoutKind.Sequential, Pack = 1)] struct WAVEFORMATEX { public ushort wFormatTag, nChannels; public uint nSamplesPerSec, nAvgBytesPerSec; public ushort nBlockAlign, wBitsPerSample, cbSize; }
        [StructLayout(LayoutKind.Sequential)] struct WAVEHDR { public IntPtr lpData; public uint dwBufferLength, dwBytesRecorded; public IntPtr dwUser; public uint dwFlags, dwLoops; public IntPtr lpNext, reserved; }
        [DllImport("winmm.dll")] static extern int waveOutOpen(out IntPtr h, uint dev, ref WAVEFORMATEX f, IntPtr cb, IntPtr inst, uint flags);
        [DllImport("winmm.dll")] static extern int waveOutPrepareHeader(IntPtr h, IntPtr hdr, int size);
        [DllImport("winmm.dll")] static extern int waveOutUnprepareHeader(IntPtr h, IntPtr hdr, int size);
        [DllImport("winmm.dll")] static extern int waveOutWrite(IntPtr h, IntPtr hdr, int size);
        [DllImport("winmm.dll")] static extern int waveOutReset(IntPtr h);
        [DllImport("winmm.dll")] static extern int waveOutClose(IntPtr h);

        static readonly Mixer mixer = new Mixer(); static readonly AutoResetEvent wake = new AutoResetEvent(false); static Thread th; static volatile int fails, failAt;
        public static void SetVolume(int v) { mixer.Volume = v == 1 ? .28f : (v == 2 ? .55f : .95f); if (v == 0) mixer.Clear(); }
        public static void Quiet() { mixer.Clear(); }
        public static void Play(int id)
        {
            if (fails > 3 && unchecked(Environment.TickCount - failAt) < 30000) return; mixer.Play(id);      // 打不开声卡（没插音响、耳机拔了）：隔 30 秒再试，插上以后自己就有声音了
            if (th == null) { th = new Thread(Run); th.IsBackground = true; th.Name = "CnyDesk sound"; th.Start(); }
            wake.Set();
        }
        static void Run()
        {
            while (true) { wake.WaitOne(); try { Session(); fails = 0; } catch (Exception ex) { failAt = Environment.TickCount; if (++fails <= 3) Program.Log(ex); mixer.Clear(); } }
        }
        static void Session()
        {
            const int N = 768, Bufs = 4; var f = new WAVEFORMATEX(); f.wFormatTag = 1; f.nChannels = 1; f.nSamplesPerSec = Synth.Rate; f.wBitsPerSample = 16; f.nBlockAlign = 2; f.nAvgBytesPerSec = Synth.Rate * 2;
            IntPtr h; int rc = waveOutOpen(out h, 0xFFFFFFFF, ref f, IntPtr.Zero, IntPtr.Zero, 0); if (rc != 0) throw new Exception("打不开声音设备：" + rc);
            int hs = Marshal.SizeOf(typeof(WAVEHDR)); int off = (int)Marshal.OffsetOf(typeof(WAVEHDR), "dwFlags"); var hdr = new IntPtr[Bufs]; var data = new IntPtr[Bufs]; var tmp = new short[N];
            try
            {
                for (int i = 0; i < Bufs; i++) { data[i] = Marshal.AllocHGlobal(N * 2); hdr[i] = Marshal.AllocHGlobal(hs); var w = new WAVEHDR(); w.lpData = data[i]; w.dwBufferLength = N * 2; Marshal.StructureToPtr(w, hdr[i], false); waveOutPrepareHeader(h, hdr[i], hs); Marshal.WriteInt32(hdr[i], off, Marshal.ReadInt32(hdr[i], off) | 1); }
                int quiet = 0;
                while (quiet < 90)      // 大约 3 秒没声音就关掉
                {
                    for (int i = 0; i < Bufs; i++)
                    {
                        if ((Marshal.ReadInt32(hdr[i], off) & 1) == 0) continue;      // 还在放
                        quiet = mixer.Busy ? 0 : quiet + 1; mixer.Fill(tmp, N); Marshal.Copy(tmp, 0, data[i], N); Marshal.WriteInt32(hdr[i], off, Marshal.ReadInt32(hdr[i], off) & ~1);
                        rc = waveOutWrite(h, hdr[i], hs); if (rc != 0) throw new Exception("放不出声音：" + rc);
                    }
                    Thread.Sleep(8);
                }
            }
            finally
            {
                waveOutReset(h); for (int i = 0; i < Bufs; i++) { if (hdr[i] != IntPtr.Zero) { waveOutUnprepareHeader(h, hdr[i], hs); Marshal.FreeHGlobal(hdr[i]); } if (data[i] != IntPtr.Zero) Marshal.FreeHGlobal(data[i]); }
                waveOutClose(h);
            }
        }
    }

    // ---- 设置（%APPDATA%\CnyDesk\settings.ini） ----
    static class Settings
    {
        public static string Dir { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "CnyDesk"); } }
        static string FilePath { get { return Path.Combine(Dir, "settings.ini"); } }

        public static void Load(Sim s, Overlay o)
        {
            try
            {
                if (!File.Exists(FilePath)) return;
                foreach (var line in File.ReadAllLines(FilePath))
                {
                    int eq = line.IndexOf('='); if (eq <= 0) continue;
                    string k = line.Substring(0, eq).Trim(), v = line.Substring(eq + 1).Trim();
                    int n; bool isNum = int.TryParse(v, out n); bool b = v == "1";
                    switch (k)
                    {
                        case "lanterns": s.Lanterns = b; break;
                        case "winlanterns": s.WinLanterns = b; break;
                        case "couplet": s.CoupletOn = b; break;
                        case "coupletid": if (isNum) s.CoupletId = Math.Max(0, Math.Min(3, n)); break;
                        case "my1": s.MyCouplet[0] = v; break;
                        case "my2": s.MyCouplet[1] = v; break;
                        case "my3": s.MyCouplet[2] = v; break;
                        case "fu": s.FuOn = b; break;
                        case "cracker": s.CrackerOn = b; break;
                        case "table": s.ShowTable = b; break;
                        case "countdown": s.Countdown = b; break;
                        case "scraps": s.Scraps = b; break;
                        case "snow": s.Snow = b; break;
                        case "pets": if (isNum) s.PetLevel = Math.Max(0, Math.Min(3, n)); break;
                        case "petsize": if (isNum) s.PetSize = Math.Max(0, Math.Min(2, n)); break;
                        case "busy": if (isNum) s.Busy = Math.Max(0, Math.Min(2, n)); break;
                        case "goods": if (isNum) s.Stock = Math.Max(0, Math.Min(3, n)); break;
                        case "told": if (isNum) s.Told = n & 7; break;
                        case "aunt": s.AuntOn = b; break;
                        case "nianfed": if (isNum) s.NianFed = Math.Max(0, n); break;
                        case "niantame": s.NianTame = b; break;
                        case "midnight": if (isNum) s.MidnightYear = n; break;
                        case "volume": if (isNum) o.Volume = Math.Max(0, Math.Min(3, n)); break;
                        case "low": o.LowPower = b; break;
                        case "battery": o.AutoBattery = b; break;
                        case "shown": o.StartPaused = !b; break;
                        case "autohide": o.AutoHideFull = b; break;
                        case "desktoponly": o.DesktopOnly = b; break;
                        case "offscreens":
                            o.OffScreens.Clear();
                            foreach (var d in v.Split('|')) if (d.Trim() != "") o.OffScreens.Add(d.Trim());
                            break;
                    }
                }
                s.SyncPets(); Speaker.SetVolume(o.Volume);
            }
            catch { }
        }

        public static void Save(Sim s, Overlay o)
        {
            try
            {
                Directory.CreateDirectory(Dir);
                var sb = new StringBuilder();
                Action<string, bool> put = delegate(string k, bool v) { sb.AppendLine(k + "=" + (v ? 1 : 0)); };
                put("lanterns", s.Lanterns); put("winlanterns", s.WinLanterns); put("couplet", s.CoupletOn); sb.AppendLine("coupletid=" + s.CoupletId);
                for (int i = 0; i < 3; i++) sb.AppendLine("my" + (i + 1) + "=" + (s.MyCouplet[i] ?? "").Replace("\r", "").Replace("\n", ""));
                put("fu", s.FuOn); put("cracker", s.CrackerOn); put("table", s.ShowTable); put("countdown", s.Countdown); put("scraps", s.Scraps); put("snow", s.Snow);
                sb.AppendLine("pets=" + s.PetLevel); sb.AppendLine("petsize=" + s.PetSize); sb.AppendLine("busy=" + s.Busy); sb.AppendLine("goods=" + s.Stock); sb.AppendLine("told=" + s.Told); put("aunt", s.AuntOn);
                sb.AppendLine("nianfed=" + s.NianFed); put("niantame", s.NianTame); sb.AppendLine("midnight=" + s.MidnightYear); sb.AppendLine("volume=" + o.Volume);
                sb.AppendLine("low=" + (o.LowPower ? 1 : 0));
                sb.AppendLine("battery=" + (o.AutoBattery ? 1 : 0));
                sb.AppendLine("shown=" + (o.Paused ? 0 : 1));
                sb.AppendLine("autohide=" + (o.AutoHideFull ? 1 : 0));
                sb.AppendLine("desktoponly=" + (o.DesktopOnly ? 1 : 0));
                sb.AppendLine("offscreens=" + string.Join("|", new List<string>(o.OffScreens).ToArray()));
                // 先写到旁边再换过去：写到一半断电，原来的设置还在
                string tmp = FilePath + ".tmp"; File.WriteAllText(tmp, sb.ToString());
                try { if (File.Exists(FilePath)) File.Replace(tmp, FilePath, null); else File.Move(tmp, FilePath); }
                catch { File.WriteAllText(FilePath, sb.ToString()); }
            }
            catch { }
        }
    }

    // ---- 壁纸：先备份原来的，再换成现画的除夕夜；可以恢复 ----
    static class Wallpaper
    {
        const uint SPI_SET = 20, SPI_GET = 0x73, SPIF = 3;
        public static string AppDir { get { return AppDomain.CurrentDomain.BaseDirectory; } }
        public static string Ours { get { return Path.Combine(AppDir, "chuxi.jpg"); } }
        // 壁纸不是图片文件，是程序按主屏幕的大小现画的
        static bool Make()
        {
            var b = Screen.PrimaryScreen.Bounds; int w = Math.Max(1280, Math.Min(3840, b.Width)), h = Math.Max(720, Math.Min(2400, b.Height));
            using (var bmp = new Bitmap(w, h, PixelFormat.Format24bppRgb))
            {
                using (var g = Graphics.FromImage(bmp)) Draw.Night(g, w, h);
                ImageCodecInfo jpg = null; foreach (var c in ImageCodecInfo.GetImageEncoders()) if (c.MimeType == "image/jpeg") jpg = c;
                using (var ps = new EncoderParameters(1)) { ps.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 94L); bmp.Save(Ours, jpg, ps); }
            }
            return File.Exists(Ours);
        }
        public static string BackupDir
        {
            get
            {
                // 中英文系统各用各的名字；已经有备份的（以前装的，或者换过系统语言），接着用那个
                string pic = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), zh = Path.Combine(pic, "除夕桌面-原壁纸备份"), en = Path.Combine(pic, "CnyDesk original wallpaper");
                if (File.Exists(Path.Combine(zh, InfoZh))) return zh; if (File.Exists(Path.Combine(en, InfoEn))) return en; return Lang.Zh ? zh : en;
            }
        }
        const string InfoZh = "备份信息.txt", InfoEn = "backup info.txt";
        static string InfoFile { get { string d = BackupDir; return Path.Combine(d, d.EndsWith("wallpaper") ? InfoEn : InfoZh); } }

        public static string Current()
        {
            var sb = new StringBuilder(520);
            Native.SystemParametersInfo(SPI_GET, (uint)sb.Capacity, sb, 0);
            return sb.ToString();
        }
        // 在“设置”里换过壁纸后，系统报的常常是它自己的缓存文件（Themes\TranscodedWallpaper），不是原图。
        // 那个文件谁换壁纸谁就把它盖掉，所以：不能拿它当“原来的壁纸”去恢复；里面装的是不是我们的图，要看旁边记的来源
        static bool IsCache(string path) { return path != null && (path.IndexOf(@"\Themes\TranscodedWallpaper", StringComparison.OrdinalIgnoreCase) >= 0 || path.IndexOf(@"\Themes\CachedFiles\", StringComparison.OrdinalIgnoreCase) >= 0); }
        static bool CacheIsOurs()
        {
            try { using (var k = Registry.CurrentUser.OpenSubKey(@"Control Panel\Desktop")) { var b = k == null ? null : k.GetValue("TranscodedImageCache") as byte[]; return b != null && Encoding.Unicode.GetString(b).IndexOf(@"\CnyDesk\chuxi.jpg", StringComparison.OrdinalIgnoreCase) >= 0; } }
            catch { return false; }
        }

        static string RegGet(string name)
        {
            try { using (var k = Registry.CurrentUser.OpenSubKey(@"Control Panel\Desktop")) { object v = k == null ? null : k.GetValue(name); return v == null ? "" : v.ToString(); } }
            catch { return ""; }
        }
        static void RegSet(string name, string val)
        {
            try { using (var k = Registry.CurrentUser.OpenSubKey(@"Control Panel\Desktop", true)) { if (k != null) k.SetValue(name, val); } }
            catch { }
        }

        // 我们实际换上去的壁纸路径记在这里（设置文件夹），判断“是不是我们的壁纸”只认完整路径，不猜文件名（清单 B07）
        static string MarkFile { get { return Path.Combine(Settings.Dir, "applied_wallpaper.txt"); } }

        // 是不是我们换上的除夕壁纸
        static bool IsOurs(string path)
        {
            if (string.IsNullOrEmpty(path)) return false;
            if (SamePath(path, Ours) || (IsCache(path) && CacheIsOurs())) return true;
            if (SamePath(path, Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"CnyDesk\chuxi.jpg"))) return true;
            try
            {
                if (File.Exists(MarkFile))
                {
                    string m = File.ReadAllText(MarkFile, Encoding.UTF8).Trim();
                    if (m != "" && SamePath(path, m)) return true;
                }
            }
            catch { }
            return false;
        }

        public static bool OnNow() { try { return IsOurs(Current()); } catch { return false; } }

        // 每次换上我们的壁纸之前都看一眼现在的：是我们的就不动（保留上一次的备份）；不是，就把它记成“原来的”。
        // 这样换回去的总是用户最近自己选的那张
        public static void Backup()
        {
            string cur = Current();
            if (IsOurs(cur)) return;
            Directory.CreateDirectory(BackupDir);
            string copy = "";
            if (!string.IsNullOrEmpty(cur))
            {
                string src = cur;
                if (!File.Exists(src)) src = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Microsoft\Windows\Themes\TranscodedWallpaper");
                if (File.Exists(src))
                {
                    string ext = Path.GetExtension(src); if (string.IsNullOrEmpty(ext)) ext = ".jpg";
                    copy = Path.Combine(BackupDir, Lang.T("原来的壁纸", "original wallpaper") + ext);
                    if (!SamePath(src, copy)) File.Copy(src, copy, true);
                }
            }
            // cur 为空 = 原来是纯色背景，恢复时也恢复成纯色
            File.WriteAllLines(InfoFile, new[] { cur, copy, RegGet("WallpaperStyle"), RegGet("TileWallpaper") }, Encoding.UTF8);
        }

        static bool SamePath(string a, string b)
        {
            try { return string.Equals(Path.GetFullPath(a), Path.GetFullPath(b), StringComparison.OrdinalIgnoreCase); } catch { return false; }
        }

        public static bool ApplyOurs()
        {
            if (!Make()) return false;
            Backup();
            RegSet("WallpaperStyle", "10"); RegSet("TileWallpaper", "0");   // 填充
            bool ok = Native.SystemParametersInfo(SPI_SET, 0, Ours, SPIF);
            if (ok) try { Directory.CreateDirectory(Settings.Dir); File.WriteAllText(MarkFile, Ours, Encoding.UTF8); } catch { }
            return ok;
        }

        // 只有现在还是除夕壁纸时才换回去，用户自己换过的就不动。
        // 返回 false 时 why 说明原因；找不到原来的图片时不会乱改壁纸（清单 B06）
        public static bool Restore() { string why; return Restore(out why); }
        public static bool Restore(out string why)
        {
            why = "";
            if (!IsOurs(Current())) { why = Lang.T("现在用的就是你自己的壁纸", "You’re already using your own"); return true; }      // 现在不是除夕壁纸：不用动
            if (!File.Exists(InfoFile)) { why = Lang.T("没有找到原壁纸的备份记录", "There is no record of your old wallpaper."); return false; }
            var lines = File.ReadAllLines(InfoFile, Encoding.UTF8);
            if (lines.Length < 2) { why = Lang.T("备份记录不完整", "The backup record is incomplete."); return false; }
            string orig = lines[0].Trim(), copy = lines[1].Trim();
            string style = lines.Length > 2 ? lines[2] : "", tile = lines.Length > 3 ? lines[3] : "";
            string use;
            if (orig == "") use = "";                                                  // 原来就是纯色背景
            else if (!IsCache(orig) && File.Exists(orig) && !IsOurs(orig)) use = orig;
            else if (copy != "" && File.Exists(copy)) use = copy;
            else
            {
                why = Lang.T("原来的壁纸图片和备份都找不到了（可能被删掉或挪走了），壁纸先不动。可以在 Windows 设置里自己换一张。", "Your old wallpaper and its backup are both gone (moved or deleted?), so nothing was changed. You can pick a new one in Windows Settings.");
                return false;
            }
            if (style != "") RegSet("WallpaperStyle", style);
            if (tile != "") RegSet("TileWallpaper", tile);
            if (!Native.SystemParametersInfo(SPI_SET, 0, use, SPIF)) { why = Lang.T("Windows 没有接受换壁纸的请求", "Windows refused to change the wallpaper."); return false; }
            try { if (File.Exists(MarkFile)) File.Delete(MarkFile); } catch { }
            return true;
        }
    }

    static class Startup
    {
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run", Name = "CnyDesk";
        public static bool IsOn()
        {
            try { using (var k = Registry.CurrentUser.OpenSubKey(RunKey)) return k != null && k.GetValue(Name) != null; } catch { return false; }
        }
        // 返回 true = 设置后读回来确认成功
        public static bool Set(bool on)
        {
            try
            {
                using (var k = Registry.CurrentUser.CreateSubKey(RunKey))
                {
                    if (on) k.SetValue(Name, "\"" + Application.ExecutablePath + "\" --tray");   // 开机时只待在托盘里
                    else k.DeleteValue(Name, false);
                }
            }
            catch (Exception ex) { Program.Log(ex); }
            return IsOn() == on;
        }
    }

    // 桌面快捷方式“除夕桌面”：双击打开控制窗口
    static class Shortcut
    {
        static string Lnk(bool zh) { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), zh ? "除夕桌面.lnk" : "CnyDesk.lnk"); }
        static string LnkPath { get { return Lnk(Lang.Zh); } }

        // 直接用系统的快捷方式接口（带 W 的那套，认所有文字）。
        // WScript.Shell 会先把文件名转成系统编码：英文系统上“除夕桌面”变成 ????，存不下来
        [ComImport, Guid("00021401-0000-0000-C000-000000000046")] class ShellLink { }
        [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("000214F9-0000-0000-C000-000000000046")]
        interface IShellLinkW      // 顺序不能动，少一个都会错位
        {
            void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder file, int cch, IntPtr fd, uint flags);
            void GetIDList(out IntPtr pidl);
            void SetIDList(IntPtr pidl);
            void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder s, int cch);
            void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string s);
            void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder s, int cch);
            void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string s);
            void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder s, int cch);
            void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string s);
            void GetHotkey(out short key);
            void SetHotkey(short key);
            void GetShowCmd(out int cmd);
            void SetShowCmd(int cmd);
            void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder s, int cch, out int index);
            void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string s, int index);
            void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string s, uint reserved);
            void Resolve(IntPtr hwnd, uint flags);
            void SetPath([MarshalAs(UnmanagedType.LPWStr)] string s);
        }

        public static bool Create()
        {
            object o = null; string exe = Application.ExecutablePath;
            try
            {
                o = new ShellLink(); var l = (IShellLinkW)o;
                l.SetPath(exe); l.SetWorkingDirectory(Path.GetDirectoryName(exe)); l.SetDescription(Lang.T("除夕桌面 控制窗口", "CnyDesk control window")); l.SetIconLocation(exe, 0);
                ((System.Runtime.InteropServices.ComTypes.IPersistFile)o).Save(LnkPath, true);
            }
            catch (Exception ex) { Program.Log(ex); return false; }
            finally { if (o != null && Marshal.IsComObject(o)) Marshal.FinalReleaseComObject(o); }
            if (!File.Exists(LnkPath)) return false;
            try { if (File.Exists(Lnk(!Lang.Zh))) File.Delete(Lnk(!Lang.Zh)); } catch (Exception ex) { Program.Log(ex); }      // 以前装的是另一个名字：别留两个图标
            return true;
        }

        public static bool Remove()
        {
            foreach (bool zh in new[] { true, false }) try { if (File.Exists(Lnk(zh))) File.Delete(Lnk(zh)); } catch (Exception ex) { Program.Log(ex); }
            return !File.Exists(Lnk(true)) && !File.Exists(Lnk(false));
        }
    }

    class App : ApplicationContext
    {
        readonly Overlay overlay;
        readonly NotifyIcon tray = new NotifyIcon();
        readonly Control invoker = new Control();
        readonly Icon icon;
        ControlForm panel; CardForm card;
        ToolStripMenuItem miShow;
        bool trayTipShown;
        public bool Exiting;
        public Overlay Overlay { get { return overlay; } }
        Sim S { get { return overlay.Sim; } }

        public static string Name { get { return Lang.T("除夕桌面", "CnyDesk"); } }
        public void Save() { Settings.Save(S, overlay); }

        public App(bool welcome, bool showPanel, EventWaitHandle showEvent, EventWaitHandle quitEvent)
        {
            invoker.CreateControl();
            var hnd = invoker.Handle;
            overlay = new Overlay();
            Settings.Load(S, overlay); overlay.OnSave = Save; overlay.OnCard = OpenCard;
            if (welcome) overlay.StartPaused = false;
            overlay.Start();

            icon = MakeIcon();
            var menu = new ContextMenuStrip();
            var open = new ToolStripMenuItem(Lang.T("打开控制窗口", "Open control window"), null, (s, e) => ShowPanel());
            open.Font = new Font(open.Font, FontStyle.Bold);
            menu.Items.Add(open);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(Lang.T("放一场烟花", "Set off fireworks"), null, (s, e) => { if (overlay.Paused) SetShown(true); S.StartShow(false); });
            miShow = new ToolStripMenuItem(Lang.T("显示在桌面上", "Show on my desktop")); miShow.Click += (s, e) => SetShown(overlay.Paused);
            menu.Items.Add(miShow);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(Lang.T("退出", "Quit"), null, (s, e) => AskExit());
            menu.Opening += (s, e) => { miShow.Checked = !overlay.Paused; overlay.MenuOpen = true; };
            menu.Closed += (s, e) => { overlay.MenuOpen = false; };

            tray.Icon = icon;
            tray.Text = Lang.T("除夕桌面（双击打开控制窗口）", "CnyDesk (double-click to open)");
            tray.ContextMenuStrip = menu;
            overlay.OnMenu = delegate { try { Native.SetForegroundWindow(menu.Handle); menu.Show(Control.MousePosition); } catch (Exception ex) { Program.Log(ex); } };
            tray.DoubleClick += (s, e) => ShowPanel();
            tray.Visible = true;

            // 再双击一次快捷方式/程序：让已经在运行的这个打开控制窗口
            if (showEvent != null)
                ThreadPool.RegisterWaitForSingleObject(showEvent, (st, to) =>
                {
                    try { invoker.BeginInvoke(new MethodInvoker(ShowPanel)); } catch { }
                }, null, -1, false);

            // 安装/卸载时会叫正在运行的这个好好退出（托盘图标不会留个空壳）
            if (quitEvent != null)
                ThreadPool.RegisterWaitForSingleObject(quitEvent, (st, to) =>
                {
                    try { invoker.BeginInvoke(new MethodInvoker(ExitThread)); } catch { }
                }, null, -1, true);

            if (showPanel) ShowPanel();
            if (welcome) Balloon(Lang.T("装好啦，过年好！这个窗口可以调各种设置，关掉它会藏到右下角托盘里。", "All set. Happy New Year! Change things in this window. When you close it, it stays in the tray at the bottom right."));
        }

        public void ShowPanel()
        {
            if (Exiting) return;
            // 控制窗口按“系统 DPI”创建：拖到缩放比例不同的另一块屏幕上时由系统自动缩放，不会忽大忽小
            IntPtr oldCtx = IntPtr.Zero;
            try { oldCtx = Native.SetThreadDpiAwarenessContext(new IntPtr(-2)); } catch { }
            try
            {
                if (panel != null && !panel.IsDisposed && !panel.Fits()) { Save(); panel.Dispose(); }      // 换过分辨率：按新的屏幕重新开一个
                if (panel == null || panel.IsDisposed)
                {
                    Icon fi = null;
                    try { fi = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
                    panel = new ControlForm(this, fi ?? icon);
                }
                panel.SyncState();
                panel.Show();
                if (panel.WindowState == FormWindowState.Minimized) panel.WindowState = FormWindowState.Normal;
                panel.KeepInside(); panel.Activate(); panel.BringToFront();
            }
            catch (Exception ex) { Program.Log(ex); Balloon(Lang.T("控制窗口打不开，错误已记到 error.log。右键托盘图标还能用。", "The control window could not open. Details are in error.log. Right-clicking the tray icon still works.")); }
            finally { if (oldCtx != IntPtr.Zero) try { Native.SetThreadDpiAwarenessContext(oldCtx); } catch { } }
        }

        // 贺年图
        public void OpenCard()
        {
            if (Exiting) return;
            IntPtr oldCtx = IntPtr.Zero; try { oldCtx = Native.SetThreadDpiAwarenessContext(new IntPtr(-2)); } catch { }
            try
            {
                if (card == null || card.IsDisposed) { Icon fi = null; try { fi = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { } card = new CardForm(this, fi ?? icon, fi); card.FormClosed += delegate { if (!Exiting) try { invoker.BeginInvoke(new MethodInvoker(CardGone)); } catch (Exception ex) { Program.Log(ex); } }; }
                card.Show(); if (card.WindowState == FormWindowState.Minimized) card.WindowState = FormWindowState.Normal; card.Activate(); card.BringToFront();
            }
            catch (Exception ex) { Program.Log(ex); Balloon(Lang.T("贺年图打不开，错误已记到 error.log。", "The New Year card could not open. Details are in error.log.")); }
            finally { if (oldCtx != IntPtr.Zero) try { Native.SetThreadDpiAwarenessContext(oldCtx); } catch { } }
        }

        // 一张贺年图十几 MB，关了窗口系统不会马上收走，开开关关就越攒越多。等窗口拆完，主动收一次，把空出来的大块还给系统
        void CardGone()
        {
            try
            {
                if (card != null && card.IsDisposed) card = null;      // 自己不能攥着它，不然收不掉
                GC.Collect(); GC.WaitForPendingFinalizers(); System.Runtime.GCSettings.LargeObjectHeapCompactionMode = System.Runtime.GCLargeObjectHeapCompactionMode.CompactOnce; GC.Collect();
            }
            catch (Exception ex) { Program.Log(ex); }
        }

        public void PanelHidden()
        {
            if (trayTipShown) return;
            trayTipShown = true;
            Balloon(Lang.T("还在过年哦。小灯笼图标在右下角托盘里，双击它就能再打开这个窗口。", "Still here! Double-click the little lantern in the tray (bottom right) to open this window again."));
        }

        public void SetShown(bool on)
        {
            overlay.SetPaused(!on); Save();
            if (panel != null && !panel.IsDisposed) panel.SyncState();
        }

        public void AskExit()
        {
            var r = MessageBox.Show(
                Lang.T("要退出除夕桌面吗？\n\n“是”：退出，并把壁纸换回原来的\n“否”：只退出，壁纸先留着\n\n（只想暂时藏起来，关掉控制窗口最上面的“显示在桌面上”就行，不用退出）",
                    "Quit CnyDesk?\n\nYes: quit, and put your own wallpaper back\nNo: just quit, and keep the New Year wallpaper\n\n(Only want to hide it for a while? Turn off “Show on my desktop” at the top of the control window.)"),
                Lang.T("退出除夕桌面", "Quit CnyDesk"), MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
            if (r == DialogResult.Cancel) return;
            if (r == DialogResult.Yes)
            {
                string why = ""; bool ok = false;
                try { ok = Wallpaper.Restore(out why); } catch (Exception ex) { Program.Log(ex); why = Lang.T("出错了，详细信息记在 error.log", "Something went wrong. Details are in error.log."); }
                if (!ok) MessageBox.Show(Lang.T("壁纸没有换回：", "Your wallpaper was not put back. ") + why, Name, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            ExitThread();
        }

        public static bool SafeRun(Func<bool> f) { try { return f(); } catch (Exception ex) { Program.Log(ex); return false; } }
        public void Balloon(string text) { tray.ShowBalloonTip(3000, Name, text, ToolTipIcon.None); }

        public static void ShowHelp()
        {
            MessageBox.Show(Lang.T(
                "不用管它，小人自己会过年。想动手的话：\n\n" +
                "• 地上的烟花：小羊推着小车送来，散在地上。喷花、窜天猴、二踢脚、地老鼠、大盘鞭炮、烟花筒，点哪个放哪个\n" +
                "• 鞭炮：窗口边上挂着一串，点一下就响。碎红会落在窗口顶上，拖一下窗口就抖下来\n" +
                "• 摔炮：饭桌旁边的小红盒，按住拖出来一颗，甩出去就响。砸到小人，他会扔回来\n" +
                "• 小人：可以拎起来，从高处松手会撑开油纸伞飘下来。点一下会跟你拜年\n" +
                "• 年兽：想偷吃年夜饭。可以点鞭炮帮忙赶走，也可以点桌上的饺子喂它\n" +
                "• 财神：路过会撒红包和元宝，点开有吉祥话\n" +
                "• 灯笼会晃，福字能转，桌上的饺子能吃\n" +
                "• 想发给家里人：在“来热闹”最下面点“存一张贺年图”\n\n" +
                "除夕那天屏幕角上有倒计时，零点全屏放烟花。错过了、等不及，都可以点“零点烟花”。\n" +
                "看全屏视频、打游戏时会自动藏起来。声音默认是关的，在“其他”里打开。\n\n" +
                "想清静一会儿：右键点小人，去掉“显示在桌面上”的勾就全部藏起来，也能在那里退出。\n" +
                "关掉控制窗口不会退出，双击右下角托盘里的小灯笼可以再打开。",
                PanelUI.HelpEn + "Closing the control window doesn’t quit the app. Double-click the little lantern in the tray to open it again."),
                Lang.T("怎么玩", "How to play"), MessageBoxButtons.OK, MessageBoxIcon.None);
        }

        protected override void ExitThreadCore()
        {
            Exiting = true;
            Save();
            if (panel != null && !panel.IsDisposed) panel.Dispose();
            if (card != null && !card.IsDisposed) card.Dispose();
            tray.Visible = false; tray.Dispose();
            overlay.Shutdown();
            base.ExitThreadCore();
        }

        static Icon MakeIcon()
        {
            var bmp = new Bitmap(32, 32);
            using (var gr = Graphics.FromImage(bmp))
            {
                gr.SmoothingMode = SmoothingMode.AntiAlias;
                Draw.IconArt(gr, 32);
            }
            return Icon.FromHandle(bmp.GetHicon());
        }
    }

    static class Program
    {
        static int logged;
        public static void Log(Exception ex)
        {
            if (++logged > 200) return;
            try
            {
                Directory.CreateDirectory(Settings.Dir); string f = Path.Combine(Settings.Dir, "error.log");
                if (File.Exists(f) && new FileInfo(f).Length > 300 * 1024) File.Delete(f);      // 每一帧都出错时，别把硬盘写满
                File.AppendAllText(f, DateTime.Now + Environment.NewLine + ex + Environment.NewLine + Environment.NewLine);
            }
            catch { }
        }

        // 安装结果写给“一键安装 Install.bat”看（先写临时文件再改名，脚本不会读到写了一半的）
        static void WriteInstallResult(List<string> lines)
        {
            try
            {
                string f = Path.Combine(Wallpaper.AppDir, "install_result.txt"), tmp = f + ".tmp";
                File.WriteAllLines(tmp, lines.ToArray());
                if (File.Exists(f)) File.Delete(f);
                File.Move(tmp, f);
            }
            catch (Exception ex) { Log(ex); }
        }

        static int SinceStart() { try { using (var me = Process.GetCurrentProcess()) return (int)(DateTime.Now - me.StartTime).TotalMilliseconds; } catch { return -1; } }

        // 等壁纸画好再写安装结果（最多 25 秒）。t_ 开头的两行是各花了多少毫秒，只给测试看
        static void FinishInstall(Process painter, List<string> result)
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                bool ok = false;
                try { if (painter != null) { ok = painter.WaitForExit(25000) && painter.ExitCode == 0; painter.Dispose(); } } catch (Exception ex) { Log(ex); }
                result.Add("wallpaper=" + (ok ? "ok" : "fail")); result.Add("t_wallpaper=" + SinceStart()); WriteInstallResult(result);
            });
        }

        // 叫正在运行的那个退出，最多等 4 秒
        static void QuitRunning()
        {
            try { using (var ev = EventWaitHandle.OpenExisting("CnyDesk_Quit")) ev.Set(); }
            catch { return; }
            int me = Process.GetCurrentProcess().Id;
            for (int i = 0; i < 40; i++)
            {
                bool other = false;
                foreach (var pr in Process.GetProcessesByName("CnyDesk")) { if (pr.Id != me) other = true; pr.Dispose(); }
                if (!other) return;
                Thread.Sleep(100);
            }
        }

        [STAThread]
        static int Main(string[] args)
        {
            try { if (!Native.SetProcessDpiAwarenessContext(new IntPtr(-4))) Native.SetProcessDPIAware(); }
            catch { try { Native.SetProcessDPIAware(); } catch { } }

            string a0 = args.Length > 0 ? args[0].ToLowerInvariant() : "";
            if (a0 == "--restore-wallpaper") { try { Wallpaper.Restore(); } catch (Exception ex) { Log(ex); } return 0; }
            if (a0 == "--wallpaper") { try { return Wallpaper.ApplyOurs() ? 0 : 1; } catch (Exception ex) { Log(ex); return 1; } }
            if (a0 == "--quit") { QuitRunning(); return 0; }
            if (a0 == "--uninstall")
            {
                // 返回码按位：1 壁纸没换回  2 开机自启没取消  4 桌面图标没删掉（卸载脚本据此如实提示）
                int rc = 0;
                try { string why; if (!Wallpaper.Restore(out why)) { rc |= 1; Log(new Exception("卸载时换回壁纸失败：" + why)); } }
                catch (Exception ex) { Log(ex); rc |= 1; }
                if (!Startup.Set(false)) rc |= 2;
                if (!Shortcut.Remove()) rc |= 4;
                return rc;
            }

            bool created;
            using (var mutex = new Mutex(true, "CnyDesk_SingleInstance", out created))
            {
                if (!created)
                {
                    // 已经在运行了：叫它把控制窗口打开
                    if (a0 != "--tray") try { using (var ev = EventWaitHandle.OpenExisting("CnyDesk_ShowPanel")) ev.Set(); } catch { }
                    return 0;
                }
                EventWaitHandle showEvent = null, quitEvent = null;
                try { showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, "CnyDesk_ShowPanel"); } catch (Exception ex) { Log(ex); }
                try { quitEvent = new EventWaitHandle(false, EventResetMode.AutoReset, "CnyDesk_Quit"); } catch (Exception ex) { Log(ex); }
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                Application.ThreadException += (s, e) => Log(e.Exception);
                AppDomain.CurrentDomain.UnhandledException += (s, e) => { var ex = e.ExceptionObject as Exception; if (ex != null) Log(ex); };

                bool install = a0 == "--install";
                var result = new List<string>(); Process painter = null;
                if (install)
                {
                    // 壁纸要按屏幕大小现画，4K 屏得画好几秒。另开一个自己去画，这边先把灯笼和小人放出来，不让人干等
                    try { painter = Process.Start(new ProcessStartInfo(Application.ExecutablePath, "--wallpaper") { UseShellExecute = false }); } catch (Exception ex) { Log(ex); }
                    result.Add("startup=" + (Startup.Set(true) ? "ok" : "fail"));
                    result.Add("shortcut=" + (Shortcut.Create() ? "ok" : "fail"));
                }
                App app;
                try { app = new App(install, a0 != "--tray", showEvent, quitEvent); }
                catch (Exception ex)
                {
                    Log(ex);
                    if (install) { result.Add("app=fail"); WriteInstallResult(result); }
                    return 1;
                }
                if (install) { result.Add("app=ok"); result.Add("t_window=" + SinceStart()); FinishInstall(painter, result); }
                Application.Run(app);
            }
            return 0;
        }
    }
}
