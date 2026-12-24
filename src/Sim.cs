// 除夕桌面 CnyDesk —— 模拟：屏幕、窗口、鞭炮碎红、鼠标（不依赖 Windows，可以单独测试）
// 从圣诞桌面（同一作者）改来；写法参考 kunmumu/desktop-snow (MIT)、zeyu-snowtale/SnowTale (MIT)
// 注意：Windows 自带的 csc 只支持 C# 5，这里不要用 $"", ?. , => 成员, nameof 等新语法。
using System;
using System.Collections.Generic;
using System.Drawing;

namespace CnyDesk
{
    // 飘在空中的小东西：0 鞭炮碎红（会落下来堆积） 1 小雪 2 彩纸 3 金币 4 羊毛/灰（不堆积）
    public class Bit { public float X, Y, VX, VY, R, Rot, VR, Ph, Fall, Life; public int Kind, Color; public bool Slow; }

    // 一条能堆碎红的边：任务栏上沿（Ground）或某个窗口的上沿
    public class Ledge
    {
        public long Id; public Rectangle Rect; public bool Ground; public int Z; public float Max; public bool Seen;
        public float[] H; public bool[] Vis;
        public int Stamp; public bool Any;      // Stamp：高度每变一次 +1（画图那边据此决定要不要重画缓存的小图）
        public object Cache;
        public Ledge(long id, Rectangle r, bool ground, float max) { Id = id; Ground = ground; Max = max; Reset(r); }
        public void Reset(Rectangle r)
        {
            bool same = H != null && r.Width == Rect.Width;
            Rect = r; Stamp++; Any = false;
            if (same) { Array.Clear(H, 0, H.Length); return; }
            int n = Math.Max(1, r.Width);
            H = new float[n]; Vis = new bool[n];
            for (int i = 0; i < n; i++) Vis[i] = true;
        }
        public int Idx(float x) { return (int)Math.Floor(x) - Rect.Left; }
        public bool In(int i) { return i >= 0 && i < H.Length; }
    }

    public class WinInfo { public long Id; public Rectangle Rect; public bool Holds, Max; }   // Holds = 顶上能站人、能堆碎红；Max = 最大化

    // 摔炮。State: 0 空中 2 鼠标拿着
    public class Popper { public float X, Y, VX, VY, Rot, Age, ScreenAge; public int State; public bool Dead; public Pet Owner; }

    // 0 啪的爆炸星 1 冲击圈 2 落地收起的伞 3 汗珠 4 一圈烟 5 速度线 6 问号 7 音符 8 饭菜香的小爱心 9 灰尘
    public class Fx { public int Kind, Color; public float X, Y, VX, VY, R, Rot, Life, Max; }
    public class Sparkle { public float X, Y, Life, Size, VY; public int Kind; }   // 0 星光 1 爱心 2 金粉

    // 对话框 / 小纸条。Who 有值就跟着它走
    public class Bubble { public string Text; public Pet Who; public float X, Y, T, Life; public int Style; }   // Style 0 白气泡 1 红底金字吉祥话 2 飘起来的小字

    public partial class Sim
    {
        public readonly Random Rnd;
        public Rectangle VS = new Rectangle(0, 0, 1920, 1080);
        public float S = 1f;
        public float T;                      // 总时间（秒）
        public float Wind, WindTarget;

        public readonly List<Bit> Bits = new List<Bit>();
        public readonly List<Popper> Poppers = new List<Popper>();
        public readonly List<Sparkle> Sparkles = new List<Sparkle>();
        public readonly List<Fx> Fxs = new List<Fx>();
        public readonly List<Bubble> Bubbles = new List<Bubble>();

        public readonly List<Ledge> Grounds = new List<Ledge>();
        public readonly List<Ledge> Active = new List<Ledge>();
        public readonly Dictionary<long, Ledge> WinLedges = new Dictionary<long, Ledge>();
        public readonly List<WinInfo> Wins = new List<WinInfo>();
        public readonly List<Rectangle> Screens = new List<Rectangle>();
        public int PrimaryGround;

        // ---- 设置 ----
        public bool Play = true;             // 可以用鼠标玩
        public bool Scraps = true;           // 碎红会堆起来
        public bool Snow;                    // 顺便下点小雪
        public const int MaxBits = 1100, MaxPoppers = 16;

        public Sim() { Rnd = new Random(); }
        public Sim(int seed) { Rnd = new Random(seed); }

        public float G { get { return 0.55f * S; } }
        public float R01() { return (float)Rnd.NextDouble(); }
        public float RR(float a, float b) { return a + (b - a) * (float)Rnd.NextDouble(); }
        public float Sgn() { return Rnd.Next(2) == 0 ? -1f : 1f; }
        public static float Clamp(float v, float lo, float hi) { return v < lo ? lo : (v > hi ? hi : v); }
        public static float Lerp(float a, float b, float t) { return a + (b - a) * t; }
        public static float Smooth(float t) { t = Clamp(t, 0, 1); return t * t * (3 - 2 * t); }
        public static float D2(float ax, float ay, float bx, float by) { float dx = ax - bx, dy = ay - by; return dx * dx + dy * dy; }
        static float SegD2(float x0, float y0, float x1, float y1, float cx, float cy)
        {
            float dx = x1 - x0, dy = y1 - y0, len = dx * dx + dy * dy;
            float t = len < 1e-4f ? 0 : Clamp(((cx - x0) * dx + (cy - y0) * dy) / len, 0, 1);
            return D2(x0 + dx * t, y0 + dy * t, cx, cy);
        }
        static float NormAngle(float a) { return (float)Math.Atan2(Math.Sin(a), Math.Cos(a)); }

        // ================= 显示器 / 窗口 =================
        // 任务栏在屏幕顶上时，“屏幕顶”从任务栏下面算起，灯笼不挂在它上面
        public static Rectangle Usable(Rectangle b, Rectangle work) { return work.Top > b.Top && work.Top < b.Bottom ? Rectangle.FromLTRB(b.Left, work.Top, b.Right, b.Bottom) : b; }
        readonly List<float> scrK = new List<float>();      // 每块屏幕的缩放是主屏幕的几倍：主屏 200%、副屏 100% 时，副屏上的灯笼只画一半大
        float KOf(int i) { return i >= 0 && i < scrK.Count ? scrK[i] : 1; }
        float KAt(Rectangle w) { int x = w.Left + w.Width / 2, y = w.Top + 4; for (int i = 0; i < Screens.Count; i++) if (Screens[i].Contains(x, y)) return KOf(i); return 1; }
        // scales = 每块屏幕的缩放（1.5 = 150%），不给就当都一样
        public void SetDisplay(Rectangle vs, List<Rectangle> screens, List<Rectangle> workAreas, int primary, float s, List<float> scales = null)
        {
            // 正拿着东西时显示器变了（改分辨率、插拔屏幕）：先轻轻放下，免得又“被拿着”又在往下掉
            if (held != null) { hist.Clear(); moved = true; MouseUp(0); }
            bool first = Grounds.Count == 0;
            VS = vs; S = Math.Max(0.5f, s);
            Screens.Clear(); Screens.AddRange(screens); scrK.Clear(); for (int i = 0; i < screens.Count; i++) scrK.Add(scales == null || i >= scales.Count ? 1 : Clamp(scales[i] / S, .4f, 2.5f));
            Grounds.Clear();
            for (int i = 0; i < workAreas.Count; i++)
            {
                var wa = workAreas[i];
                Grounds.Add(new Ledge(-(i + 1), new Rectangle(wa.Left, wa.Bottom, wa.Width, 0), true, 20f * S));
            }
            PrimaryGround = Math.Max(0, Math.Min(Grounds.Count - 1, primary));
            if (MainGround != null) MoveGoods(MainGround.Rect);      // 要在收场之前挪：推车被打断会往新的地面上撒货
            EndScenes();
            foreach (var p in Pets) { p.On = null; p.State = 0; p.VX = 0; p.VY = 0; p.Umb = false; if (!OnSomeScreen(p.X, p.Bottom - p.H)) { p.X = Main.Left + Main.Width * RR(0.2f, 0.8f); p.Bottom = Main.Top + 60 * S; } float fl = FloorAt(p.X, p.Bottom - p.H); if (p.Bottom > fl) p.Bottom = fl; }
            // 关掉的屏幕上留下的东西：直接去掉（不然会卡在看不见的地方）
            Poppers.RemoveAll(b => !OnSomeScreen(b.X, b.Y));
            Packets.RemoveAll(g => !OnSomeScreen(g.X, g.Y));
            foreach (var g in Packets) g.On = null;
            Bubbles.Clear();
            SyncPets(); ApplyPetSize();
            if (first && Grounds.Count > 0) StartScraps();
        }

        // 一打开就有几小片碎红（像刚放过一挂），马上就能用鼠标拨着玩
        void StartScraps()
        {
            var L = Grounds[PrimaryGround];
            for (int k = 0; k < 4; k++)
            {
                float cx = L.Rect.Width * RR(0.08f, 0.8f), w = RR(70, 150) * S, h = RR(3f, 6f) * S;
                for (int j = 0; j < L.H.Length; j++) { float d = (j - cx) / w; if (d > -1 && d < 1) L.H[j] = Math.Max(L.H[j], h * (1 - d * d) * (0.75f + 0.25f * (float)Math.Sin(j * 0.21f / S + k))); }
            }
            L.Any = true; L.Stamp++;
        }

        public Rectangle Main { get { return Screens.Count > 0 ? Screens[Math.Max(0, Math.Min(PrimaryGround, Screens.Count - 1))] : VS; } }
        public Ledge MainGround { get { return Grounds.Count > 0 ? Grounds[PrimaryGround] : null; } }

        public bool OnSomeScreen(float x, float y)
        {
            foreach (var r in Screens) if (x >= r.Left && x < r.Right && y >= r.Top - 400 * S && y < r.Bottom) return true;
            return false;
        }
        public Rectangle ScreenAt(float x, float y)
        {
            Rectangle best = Main; float bd = float.MaxValue;
            foreach (var r in Screens)
            {
                float dx = x < r.Left ? r.Left - x : (x >= r.Right ? x - r.Right + 1 : 0), dy = y < r.Top ? r.Top - y : (y >= r.Bottom ? y - r.Bottom + 1 : 0), d = dx * dx + dy * dy;
                if (d < bd) { bd = d; best = r; }
            }
            return best;
        }

        // wins：从最上层到最下层
        public void SetWindows(List<WinInfo> wins)
        {
            Wins.Clear(); Active.Clear();
            foreach (var l in WinLedges.Values) l.Seen = false;
            for (int z = 0; z < wins.Count; z++)
            {
                var w = wins[z];
                Wins.Add(w);
                Ledge led;
                bool known = WinLedges.TryGetValue(w.Id, out led);
                if (!w.Holds || RecentlyReleased(w.Id))   // 刚收到“最小化/关掉”通知的窗口：动画放完之前别再堆
                {
                    if (known) { ShakeOff(led, false); Detach(led); WinLedges.Remove(w.Id); }
                    continue;
                }
                if (!known) { led = new Ledge(w.Id, w.Rect, false, 14f * S); WinLedges[w.Id] = led; }
                else if (led.Rect != w.Rect)
                {
                    int dx = w.Rect.Left - led.Rect.Left, dy = w.Rect.Top - led.Rect.Top;
                    bool sameWidth = w.Rect.Width == led.Rect.Width;
                    ShakeOff(led, false);                   // 一拖窗口，上面的碎红就哗地掉下来
                    if (sameWidth) CarryAlong(led, dx, dy); // 站在上面的小人跟着窗口走
                    else Detach(led);
                    led.Reset(w.Rect);
                }
                led.Z = z; led.Seen = true;
                Active.Add(led);
            }
            var gone = new List<long>();
            foreach (var kv in WinLedges) if (!kv.Value.Seen) { ShakeOff(kv.Value, true); Detach(kv.Value); gone.Add(kv.Key); }
            foreach (var id in gone) WinLedges.Remove(id);
            if (releasedUntil.Count > 40) { gone.Clear(); foreach (var kv in releasedUntil) if (kv.Value < T) gone.Add(kv.Key); foreach (var id in gone) releasedUntil.Remove(id); }      // 早就关掉的窗口，别一直记着

            // 被上层窗口挡住的那一段不显示、不堆
            foreach (var l in Active)
            {
                for (int i = 0; i < l.Vis.Length; i++) l.Vis[i] = true;
                int y = l.Rect.Top - 1;
                for (int k = 0; k < l.Z && k < Wins.Count; k++)
                {
                    var o = Wins[k].Rect;
                    if (y < o.Top || y >= o.Bottom) continue;
                    int a = Math.Max(o.Left, l.Rect.Left) - l.Rect.Left, b = Math.Min(o.Right, l.Rect.Right) - l.Rect.Left;
                    for (int i = Math.Max(0, a); i < b && i < l.Vis.Length; i++) l.Vis[i] = false;
                }
            }
            LayoutDecor();
        }

        public bool Occluded(float x, float y, int z)
        {
            for (int k = 0; k < z && k < Wins.Count; k++)
            {
                var o = Wins[k].Rect;
                if (x >= o.Left && x < o.Right && y >= o.Top && y < o.Bottom) return true;
            }
            return false;
        }

        void CarryAlong(Ledge l, int dx, int dy)
        {
            foreach (var p in Pets) if (p.On == l && p.State == 1) { p.X += dx; p.Bottom += dy; }
            foreach (var g in Packets) if (g.On == l && g.State == 1) { g.X += dx; g.Y += dy; }
            foreach (var t in Tubes) if (t.On == l) { t.X += dx; t.Y += dy; }
        }
        void Detach(Ledge l)
        {
            foreach (var p in Pets) if (p.On == l) p.On = null;
            foreach (var g in Packets) if (g.On == l) g.On = null;
            foreach (var t in Tubes) if (t.On == l) DropTube(t);
        }

        // ---- 关窗口/最小化：碎红马上掉下来，不等下一次扫描 ----
        readonly Dictionary<long, float> releasedUntil = new Dictionary<long, float>();
        public void ReleaseWindow(long id)
        {
            Ledge led;
            if (!WinLedges.TryGetValue(id, out led)) return;      // 不认识的窗口（提示框、菜单等）不管
            releasedUntil[id] = T + 0.9f;
            ShakeOff(led, true); Detach(led);
            WinLedges.Remove(id); Active.Remove(led);
            DecorGone(id);
        }
        bool RecentlyReleased(long id)
        {
            float until;
            if (!releasedUntil.TryGetValue(id, out until)) return false;
            if (T < until) return true;
            releasedUntil.Remove(id);
            return false;
        }

        // x 处、fromY 往下最近的能站的面
        public float SurfaceUnder(float x, float fromY, out Ledge best)
        {
            best = null;
            float bs = float.MaxValue;
            for (int pass = 0; pass < 2; pass++)
                foreach (var L in pass == 0 ? Grounds : Active)
                {
                    int idx = L.Idx(x);
                    if (!L.In(idx)) continue;
                    if (!L.Ground && !L.Vis[idx]) continue;
                    float s = L.Rect.Top - L.H[idx] * 0.35f;      // 碎红很松，踩上去会陷进去一大半
                    if (s < fromY || s >= bs) continue;
                    bs = s; best = L;
                }
            return bs;
        }

        // (x, y) 所在那块屏幕的地面高度。上下排列的两块屏幕横坐标一样，所以必须看 y
        public float FloorAt(float x, float y) { var L = GroundAt(x, y); return L == null ? VS.Bottom : L.Rect.Top; }
        public Ledge GroundAt(float x, float y)
        {
            Ledge best = null; float bestD = float.MaxValue;
            for (int i = 0; i < Grounds.Count; i++)
            {
                var G0 = Grounds[i];
                Rectangle scr = i < Screens.Count ? Screens[i] : G0.Rect;
                float dx = x < scr.Left ? scr.Left - x : (x >= scr.Right ? x - scr.Right + 1 : 0);
                float dy = y < scr.Top ? scr.Top - y : (y >= scr.Bottom ? y - scr.Bottom + 1 : 0);
                float d = dx * dx + dy * dy;
                if (d < bestD) { bestD = d; best = G0; }
            }
            return best;
        }

        // ================= 碎红 / 小雪 =================
        public Bit AddBit(int kind, float x, float y, float vx, float vy)
        {
            if (Bits.Count >= MaxBits) return null;
            var b = new Bit(); b.Kind = kind; b.X = x; b.Y = y; b.VX = vx; b.VY = vy;
            b.Rot = R01() * 6.28f; b.VR = RR(-0.22f, 0.22f); b.Ph = R01() * 6.28f; b.Life = 60;
            b.R = kind == 1 ? RR(0.7f, 1.5f) * S : (kind == 3 ? RR(3.2f, 4.6f) * S : (kind == 4 ? RR(1.6f, 3.4f) * S : RR(1.6f, 2.9f) * S));
            b.Fall = (kind == 1 ? RR(0.7f, 1.3f) : (kind == 3 ? 9f : (kind == 4 ? RR(1.2f, 2f) : RR(1.5f, 2.8f)))) * S;
            b.Color = Rnd.Next(12); b.Slow = kind == 1;
            Bits.Add(b);
            return b;
        }

        // 炸开的碎红
        public void PaperBurst(float x, float y, int n, float sp)
        {
            for (int i = 0; i < n; i++)
            {
                double a = Rnd.NextDouble() * Math.PI * 2; float v = RR(0.25f, 1f) * sp * S;
                if (AddBit(0, x, y, (float)Math.Cos(a) * v, (float)Math.Sin(a) * v - 0.8f * S) == null) return;
            }
        }

        void Deposit(Ledge l, int i, float r)
        {
            int rad = Math.Max(1, (int)(r * 1.5f));
            for (int d = -rad; d <= rad; d++)
            {
                int j = i + d; if (!l.In(j)) continue;
                float t = (float)d / (rad + 1);
                l.H[j] = Math.Min(l.Max, l.H[j] + (1 - t * t) * r * 0.55f);
            }
            l.Any = true; l.Stamp++;
        }

        // release = 窗口没了：先往上一弹再落下
        public void ShakeOff(Ledge l, bool release)
        {
            if (!l.Any) return;
            int total = 0, step = Math.Max(2, (int)(4 * S));
            for (int j = 0; j < l.H.Length; j += step) if (l.H[j] >= 0.5f * S) total += 1 + (int)(l.H[j] / (4 * S));
            float keep = Math.Min(1f, 420f / Math.Max(1, total));
            for (int j = 0; j < l.H.Length; j += step)
            {
                if (l.H[j] < 0.5f * S) continue;
                int n = 1 + (int)(l.H[j] / (4 * S));
                for (int k = 0; k < n; k++)
                {
                    if (R01() > keep) continue;
                    var b = AddBit(0, l.Rect.Left + j, l.Rect.Top - R01() * l.H[j], RR(-1.4f, 1.4f) * S, release ? -RR(0.6f, 3f) * S : RR(-0.6f, 0.4f) * S);
                    if (b != null) b.Fall = RR(3.2f, 6.5f) * S;      // 被抖下来的是“哗”地掉，不是飘
                }
            }
            Array.Clear(l.H, 0, l.H.Length); l.Any = false; l.Stamp++;
        }

        static void Settle(Ledge l, bool forward, float S)
        {
            if (!l.Any) return;
            var h = l.H; int n = h.Length; if (n < 2) return;
            float slope = 0.9f * S; bool any = false, ch = false;
            if (h[0] > slope) { h[0] *= 0.8f; ch = true; } if (h[n - 1] > slope) { h[n - 1] *= 0.8f; ch = true; }
            int start = forward ? 0 : n - 2, end = forward ? n - 1 : -1, step = forward ? 1 : -1;
            for (int j = start; j != end; j += step)
            {
                float d = h[j] - h[j + 1];
                if (d > slope) { float t = (d - slope) * 0.5f; h[j] -= t; h[j + 1] += t; ch = true; }
                else if (d < -slope) { float t = (-d - slope) * 0.5f; h[j] += t; h[j + 1] -= t; ch = true; }
                if (h[j] > 0.2f) any = true;
            }
            l.Any = any || h[n - 1] > 0.2f || h[0] > 0.2f; if (ch) l.Stamp++;
        }

        // 从 x 附近拿走一些碎红，返回拿走的量
        public float TakeScraps(Ledge L, float x, float halfW, float per)
        {
            if (L == null || !L.Any) return 0;
            int c0 = Math.Max(0, L.Idx(x - halfW)), c1 = Math.Min(L.H.Length - 1, L.Idx(x + halfW)); float taken = 0;
            for (int c = c0; c <= c1; c++) { float t = Math.Min(L.H[c], per); L.H[c] -= t; taken += t; }
            if (taken > 0) L.Stamp++;
            return taken;
        }

        // 鼠标（不用按）飞快划过碎红：扬起一片
        float lastCX, lastCY; bool curInit;
        public float CurVX, CurVY;
        void SweepScraps()
        {
            if (!curInit) { lastCX = Cursor.X; lastCY = Cursor.Y; curInit = true; }
            CurVX = Cursor.X - lastCX; CurVY = Cursor.Y - lastCY; lastCX = Cursor.X; lastCY = Cursor.Y;
            if (!Play || MouseBusy || held != null) return;
            float sp = Math.Abs(CurVX); if (sp < 3f * S || sp > 600 * S) return;
            for (int pass = 0; pass < 2; pass++)
                foreach (var L in pass == 0 ? Active : Grounds)
                {
                    int i = L.Idx(Cursor.X); if (!L.Any || !L.In(i) || (!L.Ground && !L.Vis[i])) continue;
                    if (Cursor.Y > L.Rect.Top + 6 * S || Cursor.Y < L.Rect.Top - L.H[i] - 14 * S) continue;
                    float half = Math.Min(60 * S, sp * 0.5f + 5 * S), got = TakeScraps(L, Cursor.X - CurVX * 0.5f, half, 1.6f * S);
                    int n = (int)Math.Min(14, got / (9 * S * S) + (got > 1 ? 1 : 0));
                    for (int k = 0; k < n; k++)
                    {
                        float bx = Cursor.X - CurVX * R01();
                        AddBit(0, bx, L.Rect.Top - 3 * S, Math.Sign(CurVX) * RR(0.5f, 1f) * Math.Min(7f, sp * 0.25f / S) * S, -RR(1.2f, 4.6f) * S);
                    }
                    if (n > 0) return;
                }
        }

        void StepBits(float dt)
        {
            float sec = dt / 60f;
            // 小雪：只飘，不堆
            if (Snow)
            {
                int want = Math.Min(180, (int)(VS.Width * (long)VS.Height / (S * S) / 22000)), have = 0;
                foreach (var b in Bits) if (b.Kind == 1) have++;
                for (int k = 0; have < want && k < 2; k++, have++) AddBit(1, VS.Left + R01() * VS.Width, VS.Top - RR(2, 40) * S, 0, 1f * S);
            }
            float damp = 1 - 0.035f * dt;
            for (int i = Bits.Count - 1; i >= 0; i--)
            {
                var b = Bits[i];
                b.Ph += (b.Kind == 1 ? 0.025f : 0.11f) * dt; b.Rot += b.VR * dt; b.Life -= sec;
                float grav = b.Kind == 3 ? 0.42f : (b.Kind == 1 ? 0.05f : 0.16f);
                b.VX *= damp; b.VY += grav * S * dt; if (b.VY > b.Fall) b.VY += (b.Fall - b.VY) * Math.Min(1, 0.25f * dt);
                float sway = b.Kind == 3 ? 0 : (float)Math.Sin(b.Ph) * (b.Kind == 1 ? 0.35f : 0.75f) * S, w = b.Kind == 3 ? 0 : Wind * 0.45f * S;
                float nx = b.X + (b.VX + sway + w) * dt, ny = b.Y + b.VY * dt;
                bool dead = b.Life <= 0 || ny > VS.Bottom + 20 * S || nx < VS.Left - 60 * S || nx > VS.Right + 60 * S;
                if (!dead && b.VY > 0) dead = LandBit(Grounds, b, nx, ny) || LandBit(Active, b, nx, ny);
                b.X = nx; b.Y = ny;
                if (dead) { Bits[i] = Bits[Bits.Count - 1]; Bits.RemoveAt(Bits.Count - 1); }
            }
        }

        bool LandBit(List<Ledge> ledges, Bit b, float nx, float ny)
        {
            foreach (var l in ledges)
            {
                int idx = l.Idx(nx); if (!l.In(idx)) continue;
                float top = l.Rect.Top - l.H[idx];
                if (b.Y > top + 1 || ny < top) continue;
                if (!l.Ground && !l.Vis[idx]) continue;
                if (b.Kind == 3 && b.VY > 2.2f * S) { b.VY = -b.VY * 0.42f; b.VX *= 0.7f; b.Life = Math.Min(b.Life, 1.2f); return false; }   // 金币弹两下
                if (b.Kind == 0 && Scraps) Deposit(l, idx, b.R);
                return b.Kind != 3 || b.Life < 0.05f || b.VY > 0;
            }
            return false;
        }

        // ================= 小特效 =================
        public void Spark(float x, float y, float size, int kind)
        {
            if (Sparkles.Count > 260) return;
            var sp = new Sparkle(); sp.X = x; sp.Y = y; sp.Size = size; sp.Life = 1f; sp.Kind = kind;
            sp.VY = kind == 1 ? -0.9f * S : (kind == 2 ? 0.6f * S : -0.25f * S);
            Sparkles.Add(sp);
        }
        public void Hearts(float x, float y, int n) { for (int i = 0; i < n; i++) Spark(x + RR(-16, 16) * S, y + RR(-10, 6) * S, RR(6, 10) * S, 1); }
        public void Glitter(float x, float y, float r, int n) { for (int i = 0; i < n; i++) Spark(x + RR(-r, r), y + RR(-r, r), RR(3, 7) * S, Rnd.Next(3) == 0 ? 0 : 2); }

        public Fx AddFx(int kind, float x, float y, float r, float life)
        {
            if (Fxs.Count > 160) return null;
            var f = new Fx(); f.Kind = kind; f.X = x; f.Y = y; f.R = r; f.Life = life; f.Max = life; f.Rot = R01() * 3.14f;
            Fxs.Add(f);
            return f;
        }
        void StepFx(float dt)
        {
            float sec = dt / 60f;
            for (int i = Fxs.Count - 1; i >= 0; i--)
            {
                var f = Fxs[i]; f.Life -= sec;
                if (f.Kind == 3) f.VY += G * 0.45f * dt;
                if (f.Kind == 3 || f.Kind >= 6) { f.X += f.VX * dt; f.Y += f.VY * dt; }
                if (f.Life <= 0) Fxs.RemoveAt(i);
            }
            for (int i = Sparkles.Count - 1; i >= 0; i--)
            {
                var sp = Sparkles[i]; sp.Life -= sec * (sp.Kind == 2 ? 0.9f : 1.3f); sp.Y += sp.VY * dt;
                if (sp.Life <= 0) Sparkles.RemoveAt(i);
            }
            for (int i = Bubbles.Count - 1; i >= 0; i--)
            {
                var b = Bubbles[i]; b.T += sec;
                if (b.T >= b.Life || (b.Who != null && !Alive(b.Who))) Bubbles.RemoveAt(i);
            }
        }

        // 彩纸
        public void Confetti(float x, float y, int n)
        {
            for (int i = 0; i < n; i++)
            {
                double a = -Math.PI * (0.05 + Rnd.NextDouble() * 0.9); float v = RR(2.5f, 7f) * S;
                var b = AddBit(2, x, y, (float)Math.Cos(a) * v, (float)Math.Sin(a) * v - 2 * S); if (b == null) return;
                b.Life = RR(1.8f, 3f);
            }
        }
        public void Coins(float x, float y, int n)
        {
            for (int i = 0; i < n; i++)
            {
                double a = -Math.PI * (0.15 + Rnd.NextDouble() * 0.7); float v = RR(5f, 11f) * S;
                var b = AddBit(3, x, y, (float)Math.Cos(a) * v, (float)Math.Sin(a) * v); if (b == null) return;
                b.Life = RR(2f, 3f);
            }
        }

        // 说话。同一个人的上一句会被换掉
        public Bubble Say(Pet who, string text, float life)
        {
            Bubbles.RemoveAll(b => b.Who == who && b.Style == 0);
            var u = new Bubble(); u.Who = who; u.Text = text; u.Life = life + (Lang.Zh ? 0 : Math.Max(0, text.Length - 12) * .045f); u.X = who.X; u.Y = who.Bottom - who.H; Bubbles.Add(u);
            return u;
        }
        public Bubble Note(float x, float y, string text, int style, float life)
        {
            var u = new Bubble(); u.Text = text; u.X = x; u.Y = y; u.Style = style; u.Life = life; Bubbles.Add(u);
            return u;
        }

        // ================= 鼠标 =================
        object held;
        float holdDX, holdDY, heldPrevX;
        PointF downPos;
        bool moved;
        readonly List<KeyValuePair<long, PointF>> hist = new List<KeyValuePair<long, PointF>>();
        public PointF Cursor = new PointF(-9999, -9999);
        public bool MouseBusy;                   // 鼠标左键正按在别的程序上（拖窗口、选文字）
        public bool Holding { get { return held != null; } }
        public object Held { get { return held; } }
        public Rectangle ActiveRect;             // 当前正在用的窗口：桌子之类挡在它上面时不抢鼠标
        public readonly List<Rectangle> Bars = new List<Rectangle>();      // 任务栏：点在它上面的一律归它

        public static readonly object TableTok = new object(), DumplingTok = new object(), PopperBoxTok = new object(), FuTok = new object();

        // 从 list 里找鼠标下面最靠前的那个人
        static Pet PetAt(List<Pet> list, PointF p, Func<Pet, bool> ok)
        {
            for (int i = list.Count - 1; i >= 0; i--)
            {
                var pt = list[i]; if (pt.Ghost || !ok(pt)) continue;
                if (Math.Abs(p.X - pt.X) < pt.W * 0.55f && Math.Abs(p.Y - (pt.Bottom - pt.H * 0.5f)) < pt.H * 0.56f) return pt;
            }
            return null;
        }
        // 鼠标点的是谁。次序和 Draw.Render 里画的次序正好相反：看着在最前面的先认
        public object HitObject(PointF p)
        {
            if (CardHit(p)) return CardTok;
            bool onMain = p.X >= Main.Left && p.X < Main.Right;      // 客人和推车只在主屏幕上出现
            object who = PetAt(Pets, p, q => !q.Behind && q.Scene != null) ?? PetAt(Pets, p, q => !q.Behind && q.Scene == null) ?? (onMain ? PetAt(Guests, p, q => true) : null); if (who != null) return who;
            for (int i = Packets.Count - 1; i >= 0; i--)
            {
                var g = Packets[i]; if (g.State >= 2) continue;
                if (Math.Abs(p.X - g.X) < Math.Max(13 * S, g.W * 0.75f) && Math.Abs(p.Y - g.Y) < Math.Max(13 * S, g.H * 0.7f)) return g;
            }
            if (onMain && CartHit(p)) return CartTok; var toy = ToyAt(p); if (toy != null) return toy;
            for (int i = Tubes.Count - 1; i >= 0; i--) { var t = Tubes[i]; if ((t.State == 1 || t.State == 5) && Math.Abs(p.X - t.X) < 15 * S && p.Y < t.Y + 2 * S && p.Y > t.Y - 42 * S) return t; }
            var tb = TableHit(p); if (tb != null) return tb;
            who = PetAt(Pets, p, q => q.Behind); if (who != null) return who;
            foreach (var c in Crackers) if (c.State == 0 && c.Vis && c.HitFuse(p, S)) return c;
            if (FuHit(p)) return FuTok;
            return RiddleAt(p);
        }

        // 鼠标在这个位置时要不要“接住”点击（否则点击穿透到下面的窗口）
        public bool WantsMouse(PointF p)
        {
            if (!Play) return false;
            if (held != null) return true;
            foreach (var b in Bars) if (b.Contains((int)p.X, (int)p.Y)) return false;
            var o = HitObject(p);
            if (o == null) return false;
            // 桌子、地上的烟花挡在正在用的窗口上时不抢点击（比如最大化窗口的底边）
            bool fixedThing = o == TableTok || o == DumplingTok || o == PopperBoxTok || o is Toy || (o is Tube && ((Tube)o).Stay);
            return !(fixedThing && !ActiveRect.IsEmpty && ActiveRect.Contains((int)p.X, (int)p.Y));
        }

        // ================= 怎么玩：该说的时候小人自己说一句，一辈子只说一次 =================
        public int Told;      // 说过哪几句（存盘）：1 点地上的烟花 2 拎小人 4 点鞭炮。自己先玩过的就不说了
        float tellGap = 9, near; object nearWho;
        void Tell(int bit) { if ((Told & bit) == 0) { Told |= bit; SaveWanted = true; } tellGap = 7; }
        // 鼠标在小人、鞭炮旁边停一下，才告诉他这个能玩
        void StepTell(float sec)
        {
            tellGap -= sec; if ((Told & 6) == 6 || tellGap > 0 || !Play || MouseBusy || held != null || BigOn || BlockedAt(Cursor) || ((Told & 1) == 0 && SceneOn("送年货"))) { near = 0; return; }
            object who = null; float best = 95 * S;
            if ((Told & 2) == 0) foreach (var p in Pets) { if (p.State != 1 || p.Scene != null || p.Kind == 3 || p.Behind || p.FluffT > 0) continue; float d = (float)Math.Sqrt(D2(Cursor.X, Cursor.Y, p.X, p.Bottom - p.H * .5f)); if (d < best) { best = d; who = p; } }
            if (who == null && (Told & 4) == 0) foreach (var c in Crackers) { if (c.State != 0 || !c.Vis || c.Pole != null) continue; var q = c.FuseTip(S); float d = (float)Math.Sqrt(D2(Cursor.X, Cursor.Y, q.X, q.Y)); if (d < best) { best = d; who = c; } }
            if (who == null || who != nearWho) { nearWho = who; near = 0; return; } if ((near += sec) < .45f) return; near = 0;
            var pet = who as Pet;
            if (pet != null) { Tell(2); pet.Stop(); pet.Prop = Prop.None; pet.Think = 3.2f; pet.Face(Cursor.X); pet.LookAt(Cursor.X, Cursor.Y, 3); pet.HappyT = 3; pet.Do(Act.Cheer, 1.6f); Say(pet, Lang.T("把我拎起来试试～", "Try picking me up~"), 3); }
            else { Tell(4); var q = ((Cracker)who).FuseTip(S); Note(q.X, q.Y + 34 * S, Lang.T("点一下就响", "Click to set it off"), 2, 3); }
        }
        bool BlockedAt(PointF p) { return !ActiveRect.IsEmpty && ActiveRect.Contains((int)p.X, (int)p.Y); }

        public void MouseDown(PointF p, long ms)
        {
            if (!Play || held != null) return;
            downPos = p; moved = false; Cursor = p;
            hist.Clear(); hist.Add(new KeyValuePair<long, PointF>(ms, p));
            var o = HitObject(p);
            if (o == CardTok) { CardWanted = true; NoCard(); return; }
            var pet = o as Pet; var pk = o as Packet; var tube = o as Tube; var cr = o as Cracker;
            if (pet != null)
            {
                if (Guests.Contains(pet)) { GuestClicked(pet); return; }
                LeaveScene(pet); DropCarry(pet);
                if (pet.Umb) AddFx(4, pet.X, pet.Bottom - pet.H * 1.6f, pet.H * 0.8f, 0.4f);
                held = pet; pet.State = 2; pet.Umb = false; pet.On = null; pet.CoverT = 0;
                pet.AlarmT = 0.9f; pet.HeldT = 0; pet.SpinV = 0; pet.Tilt = NormAngle(pet.Tilt) * 0.3f;
                holdDX = pet.X - p.X; holdDY = pet.Bottom - p.Y; heldPrevX = p.X;
                return;
            }
            if (pk != null) { OpenPacket(pk, null); return; }
            if (tube != null) { Tell(1); LightTube(tube); return; }
            if (o is Toy) { Tell(1); LightToy((Toy)o); return; }
            if (o == CartTok) { if (TheCart != null) { TheCart.HopV = 3 * ToyU; TheCart.Hop = Math.Max(TheCart.Hop, .01f); } return; }      // 点车：颠一下
            if (cr != null) { Tell(4); LightCracker(cr); return; }
            if (o == FuTok) { TapFu(); return; }
            if (o is Lantern) { TapRiddle((Lantern)o); return; }
            if (o == DumplingTok) { TakeDumpling(); return; }
            if (o == TableTok) { TapTable(); return; }
            if (o == PopperBoxTok && Poppers.Count < MaxPoppers)
            {
                var b = new Popper(); b.X = p.X; b.Y = p.Y; b.State = 2; Poppers.Add(b); held = b; holdDX = 0; holdDY = 0;
            }
        }

        PointF Velocity()
        {
            if (hist.Count < 2) return PointF.Empty;
            var last = hist[hist.Count - 1]; var first = hist[0];
            for (int i = hist.Count - 1; i >= 0; i--) { first = hist[i]; if (last.Key - hist[i].Key >= 70) break; }
            float dtm = Math.Max(1, last.Key - first.Key);
            return new PointF((last.Value.X - first.Value.X) / dtm * 16.67f, (last.Value.Y - first.Value.Y) / dtm * 16.67f);
        }

        public void MouseUp(long ms)
        {
            if (held == null) return;
            var v = Velocity();
            float sp = (float)Math.Sqrt(v.X * v.X + v.Y * v.Y), cap = 45f * S;
            if (sp > cap) v = new PointF(v.X * cap / sp, v.Y * cap / sp);
            var b = held as Popper; var pet = held as Pet;
            held = null;
            if (b != null) { b.State = 0; b.VX = v.X; b.VY = v.Y; b.Owner = null; b.Age = 0; if (!moved) { b.VX = -2.5f * S; b.VY = -6f * S; } }   // 只点一下：它自己往外蹦一颗
            else if (pet != null)
            {
                pet.State = 0;
                if (!moved) PetClicked(pet);
                else { pet.VX = v.X * 0.8f; pet.VY = v.Y * 0.8f; }
            }
        }

        public void UpdateHeld(PointF p, long ms)
        {
            Cursor = p;
            if (held == null) return;
            hist.Add(new KeyValuePair<long, PointF>(ms, p));
            while (hist.Count > 2 && ms - hist[0].Key > 250) hist.RemoveAt(0);
            if (!moved && D2(p.X, p.Y, downPos.X, downPos.Y) > 25f * S * S) { moved = true; if (held is Pet) Tell(2); }
            var b = held as Popper; var pet = held as Pet;
            if (b != null) { b.X = p.X; b.Y = Math.Min(p.Y, FloorAt(p.X, p.Y) - 4 * S); b.Rot += 0.08f; }
            else if (pet != null)
            {
                float dx = p.X - heldPrevX; heldPrevX = p.X;
                float oldBottom = pet.Bottom;
                pet.X = p.X + holdDX; pet.Bottom = p.Y + holdDY;
                float floor = FloorAt(pet.X, pet.Bottom - pet.H * 0.5f);
                if (pet.Bottom > floor) pet.Bottom = floor;
                pet.Tilt = pet.Tilt * 0.75f + Clamp(dx * 0.04f / S, -0.6f, 0.6f) * 0.25f;
                pet.VX = dx; pet.VY = pet.Bottom - oldBottom;
                Ledge under;
                float sfc = SurfaceUnder(pet.X, pet.Bottom - 4f * S, out under);
                pet.Air = under == null ? 0 : Math.Max(0, sfc - pet.Bottom);
            }
        }

        // 外面要暂停/隐藏时：把手里拿着的东西放下
        public void DropHeld() { if (held == null) return; hist.Clear(); moved = true; MouseUp(0); }

        // ================= 摔炮 =================
        void StepPoppers(float dt)
        {
            foreach (var b in Poppers)
            {
                if (b.Dead || b.State == 2) continue;
                b.Age += dt;
                float px = b.X, py = b.Y;
                b.VY += G * 0.8f * dt; b.X += b.VX * dt; b.Y += b.VY * dt; b.Rot += 0.2f * dt;
                if (b.ScreenAge > 0)      // 小人朝你扔回来的：到了就在屏幕上啪一声
                {
                    if (b.Age >= b.ScreenAge) { b.Dead = true; AddFx(0, b.X, b.Y, 46 * S, 0.4f); PopAt(b.X, b.Y, 2.2f); }
                    continue;
                }
                if (b.X < VS.Left || b.X > VS.Right) { b.X = Clamp(b.X, VS.Left, VS.Right); b.Dead = true; PopAt(b.X, b.Y, 1); continue; }
                if (HitByPopper(b, px, py)) { b.Dead = true; continue; }
                Ledge L; float s = SurfaceUnder(b.X, Math.Min(py, b.Y) - 4 * S, out L);
                if ((L != null && b.Y >= s) || b.Y > FloorAt(b.X, b.Y)) { b.Y = L != null ? s : FloorAt(b.X, b.Y); b.Dead = true; PopAt(b.X, b.Y - 3 * S, 1); }
            }
            Poppers.RemoveAll(x => x.Dead);
        }

        // 啪！小火花、一点碎红、附近的人吓一跳
        public void PopAt(float x, float y, float k)
        {
            GroundSparks(x, y, (int)(14 * k), 4.2f * (float)Math.Sqrt(k), 0xFFE9B0);
            PaperBurst(x, y, (int)(5 * k), 2.6f);
            AddFlash(x, y, 130 * S * k, 0xFFD090, 0.55f, 0.16f);
            AddPuff(x, y - 4 * S, 7 * S * k, 0.4f);
            Noise(x, y, 90 * S); Sound(2);
        }

        // ================= 每一帧 =================
        public void Step(float dt)
        {
            float sec = dt / 60f;
            T += sec;
            if (R01() < 0.004f * dt) WindTarget = RR(-1f, 1f);
            Wind += (WindTarget - Wind) * 0.01f * dt;
            SweepScraps();
            StepBits(dt);
            StepFire(dt);
            StepPoppers(dt);
            StepDecor(dt);
            StepPets(dt);
            StepPackets(dt);
            StepGoods(dt);
            StepFest(dt); if (AutoScenes) StepTell(sec);
            StepFx(dt);
            bool fwd = ((int)(T * 60) & 1) == 0;
            foreach (var l in Grounds) Settle(l, fwd, S);
            foreach (var l in Active) Settle(l, fwd, S);
        }

        public void ClearScraps()
        {
            foreach (var l in Grounds) { Array.Clear(l.H, 0, l.H.Length); l.Any = false; l.Stamp++; }
            foreach (var l in Active) { Array.Clear(l.H, 0, l.H.Length); l.Any = false; l.Stamp++; }
        }
        public void ShakeAll() { foreach (var l in Active) ShakeOff(l, true); }
    }
}
