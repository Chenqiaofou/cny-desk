// 除夕桌面 CnyDesk —— 挂的和贴的：灯笼串、春联、横批、福字、窗口边的鞭炮
// C# 5 语法；不依赖 Windows。
using System;
using System.Collections.Generic;
using System.Drawing;

namespace CnyDesk
{
    // 一只灯笼：灯身和穗子各是一个摆，穗子慢半拍
    public class Lantern { public float X, Y, Ang, AngV, TAng, TAngV, R, Ph, Touch; public int Color, Riddle = -1; public bool Vis; public object Pic; }
    public class LanternString
    {
        public long Id; public float X0, X1, Y0, K; public int Z; public bool Top; public float Show; public object Pic;      // Top = 挂在屏幕顶
        public readonly List<Lantern> L = new List<Lantern>();
    }
    // “大门”：最前面那个大窗口，两边贴春联
    public class Gate
    {
        public long Id; public Rectangle Win; public float T, FadeOut, W, Ht, LX, RX, Y; public bool Banner, Fu; public float FuX, FuY, FuS, BanX, BanY, BanW, BanH; public object Pic;
    }

    public partial class Sim
    {
        public bool Lanterns = true, WinLanterns = true, CoupletOn = true, FuOn = true, CrackerOn = true;
        public int CoupletId;                       // 0 1 2 自带三副，3 自己写的
        public string[] MyCouplet = { "", "", "" };  // 上联、下联、横批
        // Windows 和 Mac 不一样的地方：关闭按钮一个在右上角、一个在左上角，灯笼要让开；死机一个蓝屏、一个转彩圈
#if MAC
        public const string Crash = "永不转圈"; const float MaxL = 84, MaxR = 8, BtnL = 82;
#else
        public const string Crash = "永不蓝屏"; const float MaxL = 6, MaxR = 175, BtnL = 4;
#endif
        public static readonly string[][] Couplets =
        {
            new[] { "窗外烟花迎岁至", "桌前灯火候人归", "羊年大吉" },
            new[] { "一键敲开新岁月", "满屏绽放好烟花", "开机大吉" },
            new[] { "代码无虫千事顺", "电源常满一年安", Crash },
        };
        // 英文界面里点到哪一副，就用一句话说说写的是什么
#if MAC
        const string CrashEn = "no spinning wheel";
#else
        const string CrashEn = "no blue screen";
#endif
        public static readonly string[] CoupletsEn = { "“Fireworks greet the year, lights await you home”", "“One key opens the year, fireworks fill the screen”", "“No bugs, a full battery, and " + CrashEn + "”" };
        public readonly List<LanternString> Strings = new List<LanternString>();
        public Gate Door, OldDoor;
        public float FuAng, FuTo;                    // 福字转到多少度
        long candId; float candT;

        // 现在贴的是哪一副。横批里的“羊年大吉”每年自动换生肖
        // 拆成一个一个的字。表情符号占两个 char，直接按 char 拆会变成两个方块
        public static string[] Glyphs(string s) { var o = new List<string>(); var e = System.Globalization.StringInfo.GetTextElementEnumerator(s ?? ""); while (e.MoveNext()) o.Add(e.GetTextElement()); return o.ToArray(); }
        public string[] CurCouplet()
        {
            if (CoupletId != 3) return Preset(CoupletId);
            var d = Preset(0); for (int i = 0; i < 3; i++) if (!string.IsNullOrWhiteSpace(MyCouplet[i])) d[i] = MyCouplet[i]; return d;      // 自己写：哪一行没写，那一行就用默认的（输入框里灰字提示的那句）
        }
        public string[] Preset(int id)
        {
            var c = Couplets[Math.Max(0, Math.Min(2, id))];
            if (id == 0) { int y = Clock.Year < 2000 ? 2027 : Lunar.NextNewYear(Clock).Year; if (Lunar.Offset(Clock) >= 0 && Lunar.Offset(Clock) < 60) y = Clock.Year; return new[] { c[0], c[1], Lunar.Animal(y) + "年大吉" }; }
            return c;
        }

        bool MaxOn(Rectangle scr) { foreach (var w in Wins) if (scr.IntersectsWith(w.Rect)) return w.Max; return false; }

        // 摆位置：窗口一动就重新算（灯笼的摆动状态保留，所以拖窗口时灯笼会跟着晃）
        void LayoutDecor()
        {
            foreach (var s in Strings) s.Z = -1;
            if (Lanterns)
                for (int i = 0; i < Screens.Count; i++)
                {
                    var r = Screens[i]; bool mx = MaxOn(r); float q = KOf(i), k = (mx ? 0.62f : 1f) * q, z = S * q; int l = r.Left, e = r.Right; if (i < Grounds.Count) { l = Math.Max(l, Grounds[i].Rect.Left); e = Math.Min(e, Grounds[i].Rect.Right); }      // 任务栏在左边、右边时让开它
                    Lay(-(i + 1), l + (mx ? MaxL : 6) * z, e - (mx ? MaxR : 8) * z, r.Top - 2 * z, k, Math.Max(3, (int)((e - l) / (z * (mx ? 210 : 172)))), true, 0);      // 最大化时让开窗口角上的三个按钮
                }
            // 大门：先看最前面的窗口合不合适
            Gate g = CoupletOn ? FindGate() : null;
            if (g == null) { if (Door != null) { OldDoor = Door; OldDoor.FadeOut = 1; Door = null; } if (candT > 0 && !CandAlive()) { candId = 0; candT = 0; } }
            else
            {
                if (Door != null && Door.Id == g.Id) { g.T = Door.T; Door = g; }
                else { if (Door != null) { OldDoor = Door; OldDoor.FadeOut = 1; Door = null; } if (candId != g.Id) { candId = g.Id; candT = 0.001f; } else if (candT > 1.2f) { Door = g; FuAng = FuTo = 0; } }
            }
            if (Lanterns && WinLanterns)
            {
                int n = 0;
                foreach (var l in Active)
                {
                    var w = Wins[l.Z]; float q = KAt(w.Rect), z = S * q; if (w.Max || n >= 4 || w.Rect.Width < 260 * z) continue; n++;
                    bool door = Door != null && Door.Id == w.Id;
                    Lay(w.Id, w.Rect.Left + BtnL * z, w.Rect.Right - 4 * z, w.Rect.Top, (door ? 0.74f : 0.52f) * q, door ? 2 : Math.Max(3, Math.Min(9, (int)(w.Rect.Width / (z * 118)))), false, l.Z);
                }
            }
            Strings.RemoveAll(s => s.Z < 0);
            foreach (var s in Strings) foreach (var a in s.L) a.Vis = s.Top || !Occluded(a.X, s.Y0 + 12 * S * s.K, s.Z);
            LayoutCrackers();
        }
        bool CandAlive() { foreach (var w in Wins) if (w.Id == candId) return true; return false; }

        void Lay(long id, float x0, float x1, float y, float k, int n, bool top, int z)
        {
            var s = Strings.Find(q => q.Id == id);
            if (s == null) { s = new LanternString(); s.Id = id; Strings.Add(s); s.X0 = x0; s.Y0 = y; }
            float dx = x0 - s.X0, dy = y - s.Y0; bool corner = n == 2 && !top;
            s.X0 = x0; s.X1 = x1; s.Y0 = y; s.K = k; s.Z = z; s.Top = top;
            if (s.L.Count != n)
            {
                s.L.Clear();
                for (int i = 0; i < n; i++) { var a = new Lantern(); a.Color = i % 4 == 2 ? 1 : 0; a.Ph = i * 1.7f; a.Ang = RR(-.15f, .15f); s.L.Add(a); }
                s.Show = Math.Min(s.Show, 0.3f); dx = 0; dy = 0;
            }
            for (int i = 0; i < n; i++)
            {
                var a = s.L[i]; float f = corner ? i : (i + .5f) / n; a.X = corner ? (i == 0 ? x0 + 20 * S * k : x1 - 20 * S * k) : x0 + (x1 - x0) * f;
                a.Y = y + (corner ? 0 : Sag(s, f, S)); a.R = (top ? (i % 2 == 0 ? 17f : 13.5f) : 15.5f) * S * k;
                if (Math.Abs(dx) < 500 * S) a.AngV += Clamp(-dx * 0.006f / S, -0.12f, 0.12f) + Clamp(dy * 0.002f / S, -0.05f, 0.05f) * (i % 2 == 0 ? 1 : -1);      // 拖窗口：灯笼往后甩
            }
        }
        // 绳子垂下来的样子：两只灯笼之间一段一段地垂
        public static float Sag(LanternString s, float f, float S)
        {
            int n = s.L.Count; float seg = f * n - .5f, q = seg - (float)Math.Floor(seg); if (f * n < .5f) q = 0.5f + f * n; if (f * n > n - .5f) q = f * n - (n - .5f);
            return (s.Top ? 9f : 3.5f) * S * s.K * 4 * q * (1 - q) * .55f + (s.Top ? 7f : 2f) * S * s.K;
        }

        Gate FindGate()
        {
            for (int z = 0; z < Wins.Count; z++)
            {
                var w = Wins[z]; if (w.Max) return null;
                var r = w.Rect; if (r.Width < 420 * S || r.Height < 330 * S) { if (z < 2) continue; return null; }       // 前面有个小提示框不算
                if (!w.Holds) return null;
                var scr = ScreenAt(r.Left + r.Width / 2, r.Top + r.Height / 2); float floor = FloorAt(r.Left + r.Width / 2, r.Top + r.Height / 2);
                float bottom = Math.Min(r.Bottom, floor - 6 * S), avail = bottom - r.Top; var c = CurCouplet(); int len = Math.Max(1, Math.Max(Glyphs(c[0]).Length, Glyphs(c[1]).Length));
                float room = Math.Min(r.Left - scr.Left, scr.Right - r.Right), cw = Math.Min(42 * S, room - 10 * S); if (cw < 27 * S || avail < 250 * S) return null;
                float h = Math.Min(avail * .76f, (len * 1.13f + .85f) * cw); if (h < (len * 1.13f + .85f) * cw - 1) cw = Math.Max(24 * S, h / (len * 1.13f + .85f));
                var g = new Gate(); g.Id = w.Id; g.Win = r; g.W = cw; g.Ht = h; g.LX = r.Left - 7 * S - cw; g.RX = r.Right + 7 * S; g.Y = r.Top + 12 * S;
                for (int k = 0; k < z; k++) { var o = Wins[k].Rect; if (o.IntersectsWith(Rectangle.FromLTRB((int)g.LX, r.Top, (int)(g.RX + cw), r.Bottom))) return null; }
                g.BanH = cw * 1.02f; g.BanW = Math.Max(1, Glyphs(c[2]).Length) * cw * 1.05f + cw * .5f; g.BanX = r.Left + r.Width / 2f - g.BanW / 2; g.BanY = r.Top - 7 * S - g.BanH; g.Banner = c[2].Length > 0 && g.BanY > scr.Top + 34 * S && g.BanW < r.Width * .7f;
                g.FuS = (cw + 11 * S) / 1.414f; g.FuX = g.LX + cw / 2; g.FuY = g.Y + h + g.FuS * .78f; g.Fu = FuOn && g.FuY + g.FuS * .72f < floor - 4 * S && g.FuX - g.FuS * .72f > scr.Left;
                return g;
            }
            return null;
        }
        void DecorGone(long id)
        {
            Strings.RemoveAll(s => s.Id == id); if (Door != null && Door.Id == id) { OldDoor = Door; OldDoor.FadeOut = 1; Door = null; }
            foreach (var c in Crackers) if (c.WinId == id && c.Pole == null) c.Vis = false;
        }

        // 窗口边挂的鞭炮：有春联就挂在下联底下；没有合适的窗口就挂在屏幕左上角的灯笼绳上
        void LayoutCrackers()
        {
            var c = Crackers.Find(q => q.Pole == null); float x = 0, y = 0, len = 0; long id = 0; int z = 0;
            if (CrackerOn && Grounds.Count > 0)
            {
                if (Door != null) { id = Door.Id; x = Door.RX + Door.W / 2; y = Door.Y + Door.Ht + 5 * S; len = Math.Min(128 * S, FloorAt(x, y) - 66 * S - y); }
                else if (candT <= 0 && !MaxOn(Main)) { x = Math.Max(Main.Left, MainGround.Rect.Left) + 38 * S; y = Main.Top + 12 * S; len = 150 * S; }
            }
            if (len < 58 * S) { if (c != null) { c.Vis = false; if (c.State != 2) { c.State = 3; c.T = Math.Max(c.T, 44); } } return; }
            if (c == null) { c = new Cracker(); c.Ang = .1f; Crackers.Add(c); }
            if (c.State != 2) c.N = Math.Max(6, (int)(len / (8.2f * S)));
            float dx = x - c.X; if (c.WinId == id && Math.Abs(dx) < 400 * S) c.AngV += Clamp(-dx * .004f / S, -.08f, .08f); else c.Show = 0;
            c.WinId = id; c.X = x; c.Y = y; c.Len = len; c.Vis = true; c.Z = z;
        }

        bool FuHit(PointF p) { return Door != null && Door.Fu && Door.T > .9f && Math.Abs(p.X - Door.FuX) + Math.Abs(p.Y - Door.FuY) < Door.FuS * .72f; }
        void TapFu()
        {
            FuTo += 180; bool down = ((int)(FuTo / 180) & 1) == 1; Glitter(Door.FuX, Door.FuY, Door.FuS * .6f, 10);
            Note(Door.FuX + 34 * S, Door.FuY - Door.FuS * .8f, down ? Lang.T("福到了！", "Luck has arrived!") : Lang.T("福气满满", "Full of luck"), 1, 2f);
        }

        // 元宵：灯笼上挂灯谜，点一下出谜面，再点一下出谜底
        static readonly Lines Riddles = new Lines(new[] { "麻屋子，红帐子，里头住着白胖子|花生", "千条线，万条线，掉到水里看不见|雨", "五个兄弟，住在一起，名字不同，高矮不齐|手指", "有面没有口，有脚没有手|桌子", "上边毛，下边毛，中间一颗黑葡萄|眼睛", "身穿绿衣裳，肚里水汪汪|西瓜", "你哭它也哭，你笑它也笑|镜子", "半个朋友没了|月", "一口咬掉牛尾巴|告" }, new[] { "What has hands but can’t clap?|A clock", "What gets wetter the more it dries?|A towel", "What has keys but opens no doors?|A piano", "The more you take, the more you leave behind|Footsteps", "What has a neck but no head?|A bottle", "Full of holes, but it holds water|A sponge", "What goes up and never comes down?|Your age", "What has teeth but can’t bite?|A comb", "What can you catch but never throw?|A cold" });
        public Lantern RiddleAt(PointF p)
        {
            if (DayOff != 14) return null;
            foreach (var s in Strings) if (s.Top) foreach (var a in s.L) if (Math.Abs(p.X - a.X) < a.R * 1.2f && Math.Abs(p.Y - a.Y - a.R * 1.6f) < a.R * 1.5f) return a;
            return null;
        }
        void TapRiddle(Lantern a)
        {
            a.AngV += .05f; int k = a.Riddle; if (k < 0) k = Rnd.Next(Riddles.Length); var q = Riddles[k].Split('|');
            Bubbles.RemoveAll(b => b.Style == 1); float x = Clamp(a.X, Main.Left + 150 * S, Main.Right - 150 * S);
            if (a.Riddle < 0) { a.Riddle = k; Note(x, a.Y + a.R * 5, q[0], 1, 9f); } else { a.Riddle = -1; Note(x, a.Y + a.R * 5, Lang.T("谜底：", "Answer: ") + q[1], 1, 3f); Glitter(a.X, a.Y + a.R * 1.5f, a.R, 10); }
        }

        void StepDecor(float dt)
        {
            float sec = dt / 60f; if (candT > 0) candT += sec;
            if (Door != null) Door.T = Math.Min(1, Door.T + sec / 0.9f); if (OldDoor != null) { OldDoor.FadeOut -= sec * 4; if (OldDoor.FadeOut <= 0) OldDoor = null; }
            if (candT > 1.2f && Door == null && CoupletOn) { var g = FindGate(); if (g != null && g.Id == candId) { Door = g; FuAng = FuTo = 0; LayoutCrackers(); } }
            FuAng += (FuTo - FuAng) * Math.Min(1, .14f * dt); if (FuTo >= 360 && FuAng > 359.5f) { FuTo -= 360; FuAng -= 360; }
            foreach (var s in Strings)
            {
                s.Show = Math.Min(1, s.Show + sec * 1.6f); float gk = .011f;
                foreach (var a in s.L)
                {
                    float want = Wind * .06f + (float)Math.Sin(T * .9f + a.Ph) * .035f;
                    if (Play && Math.Abs(CurVX) > 1.2f * S && Math.Abs(CurVX) < 700 * S && Cursor.Y > a.Y - 4 * S && Cursor.Y < a.Y + a.R * 4.4f)      // 鼠标划过：晃一下，穗子跟着甩
                    {
                        float lx = a.X + (float)Math.Sin(a.Ang) * a.R * 1.6f, d = Math.Abs(Cursor.X - CurVX * .5f - lx); if (d < a.R * 1.1f + Math.Abs(CurVX) * .5f) { a.AngV += Clamp(CurVX * .0022f / S, -.05f, .05f); a.Touch = 1; }
                    }
                    a.AngV += (want - a.Ang) * gk * (17 * S / Math.Max(6 * S, a.R)) * dt; a.AngV *= 1 - .022f * dt; a.Ang += a.AngV * dt; if (a.Ang > 1.1f) { a.Ang = 1.1f; a.AngV *= -.3f; } if (a.Ang < -1.1f) { a.Ang = -1.1f; a.AngV *= -.3f; }
                    a.TAngV += (a.Ang - a.TAng) * .05f * dt; a.TAngV *= 1 - .07f * dt; a.TAng += a.TAngV * dt; a.Touch = Math.Max(0, a.Touch - sec * .8f);
                }
            }
        }
        public void RelayDecor() { Strings.Clear(); Door = null; OldDoor = null; candT = 0; candId = 0; Crackers.RemoveAll(c => c.Pole == null); LayoutDecor(); }
    }
}
