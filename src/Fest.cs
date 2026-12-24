// 除夕桌面 CnyDesk —— 过年：农历日期、年夜饭、红包、各段剧情（放烟花、年兽、财神、妈妈、大姨、数羊、舞狮、扫地、零点）
// C# 5 语法；不依赖 Windows。
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;

namespace CnyDesk
{
    // 红包 / 元宝。State: 0 往下掉 1 躺着 2 正在打开 3 没了
    public class Packet { public int Kind, State; public float X, Y, VX, VY, W, H, Rot, VR, T; public Ledge On; public string Text; public bool Money; }
    // 飞来飞去的小东西。Kind: 0 从盘子里跳起来的饺子 1 飞去喂年兽的饺子 2 压岁钱 4 飞走的孔明灯
    public class Fly { public int Kind; public float X, Y, X0, Y0, T, Life, Rot; public Pet To; public string Text; public bool Taken; }

    // 农历。用系统自带的 ChineseLunisolarCalendar；除夕写成“初一的前一天”，因为有的年份没有年三十
    public static class Lunar
    {
        static readonly ChineseLunisolarCalendar cal = new ChineseLunisolarCalendar();
        static readonly Dictionary<int, DateTime> cache = new Dictionary<int, DateTime>();
        public static readonly string[] Animals = { "鼠", "牛", "虎", "兔", "龙", "蛇", "马", "羊", "猴", "鸡", "狗", "猪" };
        public static DateTime NewYear(int y)          // 公历 y 年的正月初一
        {
            DateTime d; if (cache.TryGetValue(y, out d)) return d;
            try { d = cal.ToDateTime(y, 1, 1, 0, 0, 0, 0).Date; } catch (ArgumentOutOfRangeException) { d = new DateTime(y, 2, 5); }
            cache[y] = d; return d;
        }
        // 距离这一年正月初一几天：-1 除夕，0 初一，4 初五，14 元宵
        public static int Offset(DateTime d) { return (int)(d.Date - NewYear(d.Year)).TotalDays; }
        public static DateTime NextNewYear(DateTime now) { var a = NewYear(now.Year); return now < a ? a : NewYear(now.Year + 1); }
        public static readonly string[] AnimalsEn = { "Rat", "Ox", "Tiger", "Rabbit", "Dragon", "Snake", "Horse", "Sheep", "Monkey", "Rooster", "Dog", "Pig" };
        public static string AnimalEn(int y) { return AnimalsEn[((y - 4) % 12 + 12) % 12]; }
        public static string Animal(int y) { return Animals[((y - 4) % 12 + 12) % 12]; }
        // 今天是什么日子（给控制窗口看的一句话）
        public static string Say(DateTime now)
        {
            int o = Offset(now), left = (int)(NextNewYear(now).Date.AddDays(-1) - now.Date).TotalDays; string an = Animal(now.Year);
            if (!Lang.Zh)
            {
                if (o == -1) return "It’s Chinese New Year’s Eve!"; if (o == 0) return "Happy New Year! It’s the Year of the " + AnimalEn(now.Year); if (o == 4) return "Day 5: the God of Wealth visits"; if (o == 14) return "Happy Lantern Festival!";
                if (o > 0 && o < 14) return "Day " + (o + 1) + " of the New Year"; return left + (left == 1 ? " day" : " days") + " to Chinese New Year’s Eve";
            }
            if (o == -1) return "今天是除夕"; if (o == 0) return "大年初一，" + an + "年大吉"; if (o == 4) return "初五，迎财神"; if (o == 14) return "元宵节快乐";
            if (o > 0 && o < 14) return (o < 10 ? "正月初" + "一二三四五六七八九十"[o] : "正月十" + "一二三四"[o - 10]) + "，过年好";
            return "离除夕还有 " + left + " 天";
        }
    }

    public partial class Sim
    {
        // ---- 时间：外面可以换成假的时间来测试 ----
        public Func<DateTime> NowFunc = delegate { return DateTime.Now; };
        public DateTime Clock;
        public int DayOff = 999;                  // 离正月初一几天
        public bool Countdown = true, AuntOn = true, ShowTable = true, AutoScenes = true;
        public int Busy = 1;                      // 0 安静 1 正常 2 热闹
        public int MidnightYear;                  // 哪一年的零点已经放过了
        public int NianFed;
        public bool SaveWanted;                   // 告诉外面：有东西要存盘

        public readonly List<Packet> Packets = new List<Packet>();
        public readonly List<Fly> Flies = new List<Fly>();
        public string BigText1, BigText2; public float BigTextT = -1, BigTextLife;
        public float LanternBoost;                // 灯笼特别亮（零点）
        public int CountNum = -1; public float CountPhase; public string CountText;     // 倒计时
        public float TableHop; public int Dumplings = 9; float dumplingBack;
        int nianScared;

        float tFire = 32, tNian = 210, tCai = 95, tAunt = 420, tSheep = 200, tLion = 620, tSweep = 300, tEat = 45;
        float BusyK { get { return Busy == 0 ? 2f : (Busy == 2 ? 0.55f : 1f); } }

        // ================= 年夜饭圆桌 =================
        public float TableX { get { var L = MainGround; return L == null ? VS.Right - 95 * S : L.Rect.Right - 100 * S; } }
        public float TableY { get { var L = MainGround; return L == null ? VS.Bottom : L.Rect.Top; } }
        public float BoxX { get { return TableX - 78 * S; } }
        object TableHit(PointF p)
        {
            if (!ShowTable || MainGround == null) return null;
            float x = p.X - TableX, y = p.Y - TableY;
            if (Math.Abs(p.X - BoxX) < 14 * S && y > -24 * S && y < 0) return PopperBoxTok;
            if (Math.Abs(x) < 21 * S && y > -74 * S && y < -46 * S) return DumplingTok;
            if (Math.Abs(x) < 60 * S && y > -56 * S && y < 0) return TableTok;
            return null;
        }
        static readonly Lines Fillings = new Lines(new[] { "猪肉大葱馅", "韭菜鸡蛋馅", "三鲜馅，鲜！", "玉米虾仁馅", "白菜粉条馅", "酸菜馅，开胃", "荠菜馅", "香菇鸡肉馅", "是糖馅的！" }, new[] { "Pork and scallion", "Chive and egg", "Pork and shrimp, so good!", "Shrimp and corn", "Cabbage and noodles", "Pickled cabbage, tangy", "Spring greens", "Chicken and mushroom", "This one’s candy!" });
        static readonly Lines Yuan = new Lines(new[] { "黑芝麻馅", "花生馅", "豆沙馅", "团团圆圆", "玫瑰馅，香！" }, new[] { "Black sesame", "Peanut", "Red bean", "Round like a full moon", "Rose, smells great!" });
        public void TakeDumpling()
        {
            TableHop = 1; float x = TableX, y = TableY - 60 * S;
            var nian = Guests.Find(g => g.Kind == 3 && !g.Leaving);
            Dumplings = Math.Max(0, Dumplings - 1); dumplingBack = 6; if (Dumplings == 0) { Dumplings = 9; }
            var f = new Fly(); f.X = f.X0 = x + RR(-10, 10) * S; f.Y = f.Y0 = y; Flies.Add(f);
            if (nian != null) { f.Kind = 1; f.To = nian; f.Life = 0.75f; return; }
            f.Kind = 0; f.Life = 1.5f;
            if (DayOff == 14) { f.Text = Yuan[Rnd.Next(Yuan.Length)]; return; }
            f.Text = Rnd.Next(8) == 0 ? "$" : Fillings[Rnd.Next(Fillings.Length)];
        }
        // 一打开先放三朵烟花：不用等小人慢慢准备，两秒钟就知道这是干什么的
        bool showed; int hello; float tHello = .7f;
        void StepHello(float sec)
        {
            if (hello >= 3 || (tHello -= sec) > 0 || MainGround == null) return; if (BigOn || Busy == 0) { hello = 3; return; }
            float lo = Main.Left + Main.Width * .12f, hi = Main.Right - Main.Width * .12f, x = lo + (hi - lo) * (hello == 0 ? .28f : (hello == 1 ? .12f : .46f)); if (Blocked(x, 70 * S)) for (int i = 0; i < 20 && Blocked(x, 70 * S); i++) x = RR(lo, hi);
            Launch(x, MainGround.Rect.Top, x + RR(-40, 40) * S, Main.Top + Main.Height * (hello == 1 ? .34f : .26f), hello == 0 ? FwPeony : (hello == 1 ? FwMum : FwSheep), (hello == 2 ? 150 : 128) * S, hello == 0 ? 0 : 1); hello++; tHello = .75f;
        }
        // 这个位置被正在用的窗口占着吗（压着地面、点不到）
        bool Blocked(float x, float pad) { var a = ActiveRect; return MainGround != null && !a.IsEmpty && a.Bottom > MainGround.Rect.Top - 60 * S && a.Top < Main.Bottom && x > a.Left - pad && x < a.Right + pad; }

        void TapTable() { TableHop = 1; for (int i = 0; i < 3; i++) AddPuff(TableX + RR(-30, 30) * S, TableY - 58 * S, 7 * S, 0.3f); if (!BigOn && !SceneOn("吃年夜饭")) Book("吃年夜饭", StartEat); }

        void StepFlies(float sec)
        {
            for (int i = Flies.Count - 1; i >= 0; i--)
            {
                var f = Flies[i]; f.T += sec; float k = Clamp(f.T / f.Life, 0, 1);
                if (f.Kind == 0)
                {
                    f.Y = f.Y0 - 46 * S * (1 - (1 - Math.Min(1, f.T / 0.45f)) * (1 - Math.Min(1, f.T / 0.45f))); f.Rot = (float)Math.Sin(f.T * 9) * 0.2f * (1 - k);
                    if (f.T > 0.55f && !f.Taken)
                    {
                        f.Taken = true;
                        if (f.Text == "$") { Coins(f.X, f.Y, 16); Glitter(f.X, f.Y, 26 * S, 12); Note(f.X, f.Y - 20 * S, Lang.T("吃到硬币啦！今年发大财", "A coin! You’ll be rich this year"), 1, 3f); Sound(6); foreach (var p in FreePets(true)) { p.HappyT = 2.5f; p.Do(Act.Cheer, 2f); } }
                        else Note(f.X, f.Y - 18 * S, f.Text, 2, 1.8f);
                    }
                }
                else if ((f.Kind == 1 || f.Kind == 2) && f.To != null)
                {
                    float tx = f.To.X + f.To.Dir * f.To.W * 0.2f, ty = f.To.Bottom - f.To.H * (f.Kind == 1 ? 0.5f : 0.42f);
                    f.X = Lerp(f.X0, tx, Smooth(k)); f.Y = Lerp(f.Y0, ty, k) - (float)Math.Sin(k * Math.PI) * 60 * S; f.Rot += 0.12f;
                }
                else if (f.Kind == 4) { f.Y -= (1.2f + f.T * .12f) * S * sec * 60; f.X += ((float)Math.Sin(f.T * 1.1f) * .4f + Wind * .4f) * S * sec * 60; }
                if (f.T >= f.Life) { if (f.Kind == 1 && f.To != null && Alive(f.To)) FedNian(f.To); Flies.RemoveAt(i); }
            }
        }

        // ================= 红包 =================
        static readonly Lines Wishes = new Lines(new[] { "恭喜发财", "万事如意", "代码无虫", "考试全过", "好运连连", "早睡早起", "心想事成", "岁岁平安", "大吉大利", "天天开心", "年年有余", "身体健康", "不掉头发", "逢考必过" }, new[] { "May you prosper", "May it all go your way", "Zero bugs", "Straight A’s", "Luck, luck, luck", "Good sleep all year", "May your wish come true", "Peace all year round", "Good luck ahead", "Happy every day", "Always a little extra", "Good health", "No bad hair days", "Pass every test" });
        static string Riches { get { return Lang.T("招财进宝", "Riches ahead"); } }
        public Packet DropPacket(float x, float y, int kind)
        {
            if (Packets.Count >= 26) return null;
            var g = new Packet(); g.Kind = kind; g.X = x; g.Y = y; g.W = (kind == 0 ? 15 : 20) * S; g.H = (kind == 0 ? 21 : 14) * S; g.VX = RR(-1.2f, 1.2f) * S; g.VY = RR(-2, 0) * S; g.VR = RR(-0.07f, 0.07f); Packets.Add(g);
            return g;
        }
        public void OpenPacket(Packet g, Pet by)
        {
            if (g.State >= 2) return;
            g.State = 2; g.T = 0; g.Rot = 0; Glitter(g.X, g.Y, 18 * S, 10); Sound(6);
            if (g.Kind == 1) { Coins(g.X, g.Y, 9); Note(g.X, g.Y - 26 * S, Riches, 1, 2f); return; }
            bool money = by == null && !g.Money && !SceneOn("压岁钱") && !BigOn && !AllMine && Rnd.Next(5) == 0;
            if (money || g.Money) { Hand(delegate { StartMom(g.X, g.Y); return true; }); return; }
            Note(g.X, g.Y - 26 * S, Wishes[Rnd.Next(Wishes.Length)], 1, 2.3f);
            for (int i = 0; i < 8; i++) AddBit(2, g.X, g.Y - 6 * S, RR(-3, 3) * S, -RR(2, 5) * S);
        }
        void StepPackets(float dt)
        {
            float sec = dt / 60f;
            for (int i = Packets.Count - 1; i >= 0; i--)
            {
                var g = Packets[i]; g.T += sec;
                if (g.State == 0)
                {
                    float py = g.Y; g.VY += 0.16f * S * dt; if (g.VY > 3.6f * S) g.VY = 3.6f * S; g.VX *= 1 - 0.01f * dt; g.X += (g.VX + (float)Math.Sin(g.T * 4) * 0.6f * S) * dt; g.Y += g.VY * dt; g.Rot += g.VR * dt;
                    if (g.X < VS.Left + 10 * S || g.X > VS.Right - 10 * S) { g.X = Clamp(g.X, VS.Left + 10 * S, VS.Right - 10 * S); g.VX = -g.VX; }
                    Ledge L; float s = SurfaceUnder(g.X, py + g.H * 0.5f - 6 * S, out L), fl = FloorAt(g.X, py); if (L == null && g.Y + g.H * 0.5f >= fl) { L = GroundAt(g.X, py); s = fl; }
                    if (L != null && g.Y + g.H * 0.5f >= s) { g.Y = s - g.H * 0.5f; g.State = 1; g.On = L; g.T = 0; g.Rot = NormAngle(g.Rot) * 0.25f; AddPuff(g.X, s, 4 * S, 0.2f); }
                }
                else if (g.State == 1)
                {
                    int ix = g.On == null ? -1 : g.On.Idx(g.X);
                    if (g.On == null || !g.On.In(ix) || (!g.On.Ground && !g.On.Vis[ix])) { g.State = 0; g.On = null; g.VY = 0; g.VR = RR(-0.05f, 0.05f); }
                    else { g.Y = g.On.Rect.Top - g.On.H[ix] * 0.35f - g.H * 0.5f; g.Rot *= 1 - 0.1f * dt; if (g.T > 100) g.State = 3; }
                }
                else if (g.State == 2 && g.T > 0.9f) g.State = 3;
                if (g.State == 3) Packets.RemoveAt(i);
            }
        }
        bool PickNearPacket(Pet p)
        {
            foreach (var g in Packets)
                if (g.State == 1 && g.On == p.On && g.T > 2 && Math.Abs(g.X - p.X) < 420 * S) { var sc = Begin("捡红包", false, p); sc.It = PickRun(sc, p, g); return true; }
            return false;
        }
        IEnumerator<float> PickRun(Scene sc, Pet p, Packet g)
        {
            p.HappyT = 3; p.LookAt(g.X, g.Y, 2); Fx f = AddFx(6, p.X, p.HeadTopY, 8 * S, .6f); if (f != null) f.Color = 1; yield return .25f;
            foreach (float w in WalkTo(sc, p, g.X - (g.X > p.X ? 1 : -1) * 15 * p.U, 1)) { if (g.State != 1) yield break; yield return w; }
            if (!Here(sc, p) || g.State != 1) yield break;
            p.Face(g.X); p.Again(Act.Pick, 1.6f); yield return .42f;
            if (g.State != 1) yield break;
            g.State = 3; p.Prop = g.Kind == 0 ? Prop.Packet : Prop.Ingot; yield return .9f;
            if (!Here(sc, p)) yield break;
            Note(p.X, p.HeadTopY - 8 * S, g.Kind == 0 ? Wishes[Rnd.Next(Wishes.Length)] : Riches, 1, 1.9f); Glitter(p.X, p.HeadTopY, 14 * S, 6); p.Do(Act.Cheer, 1.2f); yield return 1.2f;
        }

        // ================= 小人放烟花（重头戏一） =================
        public bool StartFireworkScene(bool force)
        {
            if (SceneOn("放烟花") || MainGround == null) return false;
            var free = FreePets(true); if (free.Count == 0) free = FreePets(false); if (force && free.Count == 0) { foreach (var p in Pets) if (p.State == 1 && p.Kind != 3 && Main.Contains((int)p.X, Main.Top + 5)) { LeaveScene(p); free.Add(p); } }
            Pet a = null; foreach (var p in free) if (p.Kind == 1 || p.Kind == 2) { if (a == null || Rnd.Next(2) == 0) a = p; }
            if (a == null) foreach (var p in free) if (p.Kind == 0) { a = p; break; }
            if (a == null) return false;
                        var sc = Begin("放烟花", false, a); sc.It = FireworkRun(sc, a, a.X, ForceDud == 1 || (ForceDud == 0 && Rnd.Next(5) == 0));
            return true;
        }
        public int ForceDud;            // 测试用：1 一定哑火，2 一定不哑火

        // 旁边的人都来看：先捂耳朵，响了以后抬头、拍手、跳
        void Watchers(Scene sc, float x, bool scared)
        {
            foreach (var p in Pets)
            {
                if (p.Scene != null || p.State != 1 || !OnMain(p) || Math.Abs(p.X - x) > 620 * S || p.Kind == 3) continue;
                p.Face(x); p.LookAt(x, TableY - 40 * S, 1.2f); p.Think = 2;
                if (scared) { if (p.Prop != Prop.None) p.Prop = Prop.None; if (Math.Abs(p.X - x) < 150 * S) { p.Go(p.X + (p.X > x ? 1 : -1) * 90 * S, 1); } p.Do(Act.Ears, 1.0f); }
            }
        }
        static readonly Lines FireLines = new Lines(new[] { "放烟花咯！", "看我的！", "嘿嘿，来一个", "都让开让开～" }, new[] { "Fireworks time!", "Watch this!", "Hehe, here goes", "Stand back, everyone~" });
        IEnumerator<float> FireworkRun(Scene sc, Pet a, float spot, bool dud)
        {
            // 1. 想到主意，从背后摸出一筒烟花（在窗口上的先跳下来）
            if (!OnMain(a)) { foreach (float w in ComeDown(sc, a)) yield return w; if (!Here(sc, a) || !OnMain(a)) yield break; }
            var g0 = MainGround.Rect; float lo = g0.Left + 200 * S, hi = Math.Max(lo + 10 * S, TableX - 240 * S); spot = Clamp(a.X + Sgn() * RR(120, 260) * S, lo, hi); if (Math.Abs(spot - a.X) < 70 * S) spot = Clamp(a.X + (a.X < (lo + hi) / 2 ? 1 : -1) * 170 * S, lo, hi);
            a.LookT = 0; a.Do(Act.Think); yield return .7f; if (!Here(sc, a)) yield break;
            var ex = AddFx(6, a.X, a.HeadTopY - 4 * S, 9 * S, .8f); if (ex != null) ex.Color = 1; a.HappyT = 2; yield return .35f;
            a.Do(Act.Pull); yield return .6f; if (!Here(sc, a)) yield break;
            var t = NewTube(a.X, a.Bottom, 0); t.Owner = a; t.Dud = dud; sc.Tubes.Add(t); a.Prop = Prop.Tube; a.Do(Act.Carry); a.HopV = 1.6f * a.U; a.HopY = .01f;
            Say(a, FireLines[Rnd.Next(FireLines.Length)], 1.5f); yield return .55f;
            // 2. 抱着走过去，蹲下放好
            float side = spot > a.X ? 1 : -1; foreach (float w in WalkTo(sc, a, spot - side * 21 * a.U, 0)) yield return w;
            if (!Here(sc, a)) yield break;
            a.Face(spot); a.Do(Act.Put); yield return .42f; if (!Here(sc, a)) yield break;
            t.State = 1; t.T = 0; t.Owner = null; t.X = spot; t.Y = a.Bottom; t.Kick = .5f; a.Prop = Prop.None; AddPuff(spot, a.Bottom, 5 * S, .2f); yield return .3f;
            // 3. 退后，掏出一根香，伸长胳膊去点：试一下、缩回来、再点
            a.Do(Act.None); a.Go(spot - side * 48 * a.U, 3); while (Here(sc, a) && !a.Arrived) yield return 0;
            if (!Here(sc, a)) yield break;
            Func<bool> cold = delegate { return t.State == 1; };      // 你要是先把它点着了，他就不装模作样了，直接跑
            if (cold()) { a.Do(Act.Pull); foreach (float w in HoldFor(sc, a, .35f, cold)) yield return w; if (!Here(sc, a)) yield break; }
            if (cold()) { a.Prop = Prop.Incense; a.PropT = 0; a.Do(Act.Hold); foreach (float w in HoldFor(sc, a, .55f, cold)) yield return w; if (!Here(sc, a)) yield break; }
            Watchers(sc, spot, false);
            if (cold()) { a.LookAt(spot, a.Bottom - 30 * S, 6); a.Go(spot - side * 41 * a.U, 2); a.Do(Act.Light); a.Sweat = 1; foreach (float w in HoldFor(sc, a, .85f, cold)) yield return w; if (!Here(sc, a)) yield break; }
            if (cold()) { a.Again(Act.Poke, 0); a.HopV = 1.8f * a.U; a.HopY = .01f; foreach (float w in HoldFor(sc, a, .45f, cold)) yield return w; if (!Here(sc, a)) yield break; }
            if (cold()) { a.Again(Act.Light, 0); a.Go(spot - side * 39 * a.U, 2); foreach (float w in HoldFor(sc, a, .8f, cold)) yield return w; if (!Here(sc, a)) yield break; }
            if (t.State == 1) { t.State = 2; t.T = 0; }
            // 4. 着了！捂着耳朵往回跑，旁边的人也躲
            a.LookT = 0; a.Prop = Prop.None; a.HopV = 3f * a.U; a.HopY = .01f; a.Do(Act.Ears); yield return .12f; if (!Here(sc, a)) yield break;
            var gr = MainGround.Rect; float away = -side; if (spot + away * 175 * S < gr.Left + 30 * S || spot + away * 175 * S > gr.Right - 30 * S) away = side;
            a.Go(spot + away * 165 * S, 1); Watchers(sc, spot, true);
            float wait = 0; while (t.State == 2 && wait < 4) { wait += Sec; if (Here(sc, a) && a.Arrived && a.Dir != Math.Sign(spot - a.X)) { a.Face(spot); a.Do(Act.Ears); } yield return 0; }
            if (!Here(sc, a)) yield break;
            // 5. 哑火了：歪头、踮着脚回去凑近看……突然响了，熏成一张黑脸
            if (t.State == 5)
            {
                a.Face(spot); a.Do(Act.Ears); yield return .9f; if (!Here(sc, a)) yield break;
                a.Do(Act.Think); a.LookAt(spot, a.Bottom - 20 * S, 3); AddFx(6, a.X, a.HeadTopY - 4 * S, 9 * S, 1.1f); yield return 1.1f; if (!Here(sc, a)) yield break;
                if (t.State == 5)
                {
                    a.Do(Act.None); foreach (float w in WalkTo(sc, a, spot + away * 27 * a.U, 2)) { if (t.State != 5) break; yield return w; }
                    if (!Here(sc, a)) yield break;
                    a.Face(spot); a.Do(Act.Peek); a.LookAt(spot, a.Bottom - 34 * S, 3); float pk = 0; while (pk < 1.35f && t.State == 5) { pk += Sec; yield return 0; }
                    if (!Here(sc, a)) yield break;
                }
                bool close = Math.Abs(a.X - spot) < 60 * a.U; if (t.State == 5 || t.State == 2) { t.State = 3; t.T = 0; t.ShotT = 0; }
                yield return .03f; if (!Here(sc, a)) yield break;
                if (close)
                {
                    a.LookT = 0; a.Soot = 1; a.HopV = 3.6f * a.U; a.HopY = .01f; a.Do(Act.Boom); a.Go(a.X + away * 26 * a.U, 3); for (int i = 0; i < 9; i++) { var p = AddPuff(a.X + RR(-14, 14) * S, a.Bottom - a.H * .7f + RR(-12, 12) * S, RR(9, 15) * S, .5f); if (p != null) p.Rgb = 0x5A5560; }
                    a.StillT = 5; yield return 1.0f; if (!Here(sc, a)) yield break; a.Stop();
                    foreach (var p in Pets) if (p != a && p.Scene == null && p.State == 1 && OnMain(p) && Math.Abs(p.X - a.X) < 620 * S) { p.Stop(); p.Face(a.X); p.LookAt(a.X, a.Bottom - a.H * .6f, 3.4f); p.Do(Act.Laugh, 2.6f); p.HappyT = 3; p.Think = 3; }
                    a.Do(Act.Cough); yield return .5f; var q = AddPuff(a.X + a.Dir * 14 * S, a.Bottom - a.H * .55f, 6 * S, .5f); if (q != null) q.Rgb = 0x4C4852; yield return 1.3f;
                    if (!Here(sc, a)) yield break;
                    a.Do(Act.Shake); for (int i = 0; i < 12; i++) { var b = AddBit(4, a.X + RR(-8, 8) * S, a.Bottom - a.H * RR(.5f, .85f), RR(-3.5f, 3.5f) * S, -RR(.5f, 3) * S); if (b != null) { b.Color = 99; b.Life = 1.6f; } }
                    for (int i = 0; i < 24; i++) { a.Soot = 1 - i / 24f; yield return .03f; }
                    a.Soot = 0; a.Do(Act.Proud, 1.2f); a.HappyT = 2; yield return .8f;
                }
            }
            // 6. 抬头看，拍手，跳
            float end = 0; while ((t.State == 3 || T - LastBurstT < 1.2f) && end < 12)
            {
                if (!Here(sc, a)) yield break;
                if (a.Arrived && a.Act != Act.LookUp && a.Act != Act.Clap && a.Act != Act.Cheer) { a.Face(spot); a.HappyT = 3; a.Do(new[] { Act.LookUp, Act.Clap, Act.Cheer }[Rnd.Next(3)], RR(1.1f, 1.9f)); }
                end += Sec; yield return 0;
            }
            if (Here(sc, a)) { a.Do(Act.Cheer, 1.2f); yield return 1.2f; }
        }

        // ================= 年兽来了（重头戏二） =================
        public bool StartNian()
        {
            if (BigOn || MainGround == null || Pets.Count == 0 || Guests.Exists(g => g.Kind == 3)) return false;
            EndScene("放烟花"); EndScene("吃年夜饭"); EndScene("送年货"); EndScene("点着玩");
            var sc = Begin("年兽来了", true); sc.It = NianRun(sc); return true;
        }
        void FedNian(Pet n)
        {
            NianFed++; SaveWanted = true; nianFedNow = 1; Hearts(n.X, n.Bottom - n.H * .8f, 5); n.HappyT = 5;
        }
        int nianFedNow;
        IEnumerator<float> NianRun(Scene sc)
        {
            var g = MainGround.Rect; nianScared = 0; nianFedNow = 0; float edge = Main.Left, food = ShowTable ? TableX : g.Left + g.Width * .82f;
            var n = Guest(sc, 3, edge - 34 * S * PetK, g.Top); n.Dir = 1; n.Turn = 1; n.Do(Act.Freeze);
            // 1. 屏幕边上先探出一双眼睛
            foreach (var p in Pets.ToArray()) if (p.Child && p.State == 1 && p.On != null && !p.On.Ground) { LeaveScene(p); Descend(p); }      // 窗口上的小孩先下来，一会儿好点鞭炮
            n.LookAt(edge + 900 * S, g.Top - 60 * S, 1); yield return .4f; n.Go(edge + 2 * S, 2); while (!n.Arrived) yield return 0;
            n.LookAt(edge - 200 * S, g.Top - 300 * S, .7f); yield return .8f; n.LookAt(edge + 900 * S, g.Top - 200 * S, 1f); yield return .9f;
            // 2. 踮着脚溜进来；有人看过来就定住装没事
            float x1 = Clamp(edge + g.Width * .22f, edge + 120 * S, food - 260 * S), stop = Clamp(edge + g.Width * .42f, x1 + 30 * S, food - 200 * S);
            n.Do(Act.Sneak); n.Go(x1, 2); n.GoSpeed = 1.5f; while (!n.Arrived && nianScared == 0 && nianFedNow == 0) yield return 0;
            var free = FreePets(false); Pet k1 = null;
            if (nianScared == 0 && nianFedNow == 0)
            {
                k1 = Nearest(free, n.X, q => q.Child); if (k1 != null) { Join(sc, k1); k1.Do(Act.Think); k1.Face(n.X); k1.LookAt(n.X, n.Bottom - 50 * S, 2); AddFx(6, k1.X, k1.HeadTopY - 4 * S, 9 * S, 1.1f); }
                n.Do(Act.Freeze); n.LookAt(n.X - 200 * S, n.Bottom - 400 * S, 1.4f); var no = AddFx(7, n.X + 26 * S, n.HeadTopY, 8 * S, 1.2f); if (no != null) { no.VY = -.5f * S; no.VX = .3f * S; } n.Sweat = 1; yield return 1.4f;
                if (k1 != null && Here(sc, k1)) { k1.Dir = -k1.Dir; k1.Do(Act.None); } yield return .35f;
                n.Do(Act.Sneak); n.Go(stop, 2); n.GoSpeed = 1.5f; while (!n.Arrived && nianScared == 0 && nianFedNow == 0) yield return 0;
            }
            // 3. 被发现了！
            foreach (var p in FreePets(false)) if (p.Kind != 3 && sc.Cast.Count < 6) Join(sc, p);
            var kids = sc.Cast.FindAll(q => q != n && q.State == 1);
            if (nianFedNow == 0)
            {
                foreach (var p in kids) { p.Face(n.X); p.LookAt(n.X, n.Bottom - 60 * S, 2); p.HopV = 3 * p.U; p.HopY = .01f; p.AlarmT = 1.2f; p.Do(Act.Point); }
                if (kids.Count > 0) Say(kids[0], Lang.T("年兽来啦！！", "It’s the Nian!!"), 1.8f); yield return .8f;
                n.Do(Act.Roar); n.LookAt(food, n.Bottom - 60 * S, 1); yield return .4f; Sound(7); Say(n, Lang.T("嗷呜——！！", "ROAAAR!!"), 1.5f); for (int i = 0; i < 3; i++) { AddFx(1, n.X + n.Dir * 30 * S, n.Bottom - n.H * .55f, (40 + i * 26) * S, .5f + i * .12f); }
                foreach (var p in kids) p.Do(Act.Flinch); yield return 1.1f;
            }
            // 4. 冲向饭桌；小人分头去点鞭炮：一个挑起竹竿，其他人朝它脚边扔摔炮、砸窗口边挂着的那一挂
            Pet pole = null; Cracker pc = null;
            if (nianFedNow == 0)
            {
                n.Do(Act.None); n.Go(food - 78 * S, 1); n.GoSpeed = 3.2f;
                pole = Nearest(kids, food, q => q.Child && q.State == 1 && OnMain(q)); float px = food - 215 * S;
                foreach (var p in kids) { if (p == pole) { p.Do(Act.None); p.Go(px, 1); p.GoSpeed = 5.2f; } else { p.Do(Act.None); p.Go(Clamp(n.X + (p.X > n.X ? 1 : -1) * RR(150, 230) * S, g.Left + 40 * S, food - 120 * S), 1); } }
                float t = 0; int thrown = 0; bool lit = false; float nextThrow = .7f;
                while (t < 11 && nianScared < 2 && nianFedNow == 0)
                {
                    t += Sec; if (pole == null) { pole = Nearest(kids, food, q => q.Child && Here(sc, q) && q.State == 1 && OnMain(q)); if (pole != null) { pole.Stop(); pole.Do(Act.None); pole.Go(px, 1); pole.GoSpeed = 5.6f; } }
                    if (pole != null && Here(sc, pole) && pole.Arrived && pc == null && pole.State == 1)
                    {
                        pole.Face(food); pole.Do(Act.Pull); yield return .3f; t += .3f; if (!Here(sc, pole)) continue;
                        pole.Prop = Prop.Pole; pole.PropT = 0; pole.Do(Act.Pole); pc = new Cracker(); pc.Pole = pole; pc.Len = 74 * S * PetK; pc.N = 12; pc.State = 1; pc.Vis = true; pc.Show = .3f; PlacePole(pc); Crackers.Add(pc);
                    }
                    if (t > nextThrow && thrown < 7)
                    {
                        nextThrow = t + RR(.35f, .7f); Pet q = null; foreach (var p in kids) if (p != pole && Here(sc, p) && p.State == 1 && p.Act != Act.Throw) { if (q == null || Rnd.Next(2) == 0) q = p; }
                        if (q != null)
                        {
                            Cracker hang = null; if (!lit) foreach (var c in Crackers) if (c.Pole == null && c.State == 0 && c.Vis && Math.Abs(c.X - q.X) < 520 * S) { hang = c; break; }
                            q.Stop(); q.Face(hang != null ? hang.X : n.X); q.Again(Act.Throw, .6f); thrown++;
                            if (hang != null) { var tip = hang.At(hang.N * .8f); ThrowPopper(q, tip.X, tip.Y, false); lit = true; } else ThrowPopper(q, n.X + RR(-30, 30) * S, n.Bottom - 3 * S, false);
                        }
                    }
                    if (n.Arrived && n.Act != Act.Eat && Math.Abs(n.X - food) < 120 * S) { n.Face(food); n.Do(Act.Eat); TableHop = 1; }
                    if (pc != null && pc.State >= 2) nianScared = 2;
                    if (thrown >= 5 && t > 7) nianScared = 2;
                    if (kids.TrueForAll(q => !Here(sc, q)) && t > 6) break;
                    yield return 0;
                }
            }
            // 喂了它：坐下来吃，心满意足地走；喂满三次就留下来
            if (nianFedNow > 0)
            {
                foreach (var p in kids) if (Here(sc, p)) { p.Stop(); p.Do(Act.Think); p.Face(n.X); p.LookAt(n.X, n.Bottom - 50 * S, 6); }
                n.Stop(); n.Do(Act.Eat); n.HappyT = 9; yield return 2.2f; n.Do(Act.Sit); Say(n, NianFed >= 3 && !NianTame ? Lang.T("真好吃……我不走了！", "So good… I’m staying!") : Lang.T("真香……", "Yum…"), 2f); yield return 2f;
                foreach (var p in kids) if (Here(sc, p)) { p.Do(Act.Cheer, 1.6f); p.HappyT = 3; }
                if (NianFed >= 3 && !NianTame)
                {
                    NianTame = true; SaveWanted = true; Glitter(n.X, n.Bottom - n.H * .5f, 50 * S, 26); Hearts(n.X, n.Bottom - n.H, 6);
                    sc.Cast.Remove(n); sc.Own.Remove(n); Guests.Remove(n); n.Scene = null; n.Tame = true; n.Free = false; n.Do(Act.Cheer, 2); n.Think = 3; n.X = Clamp(n.X, g.Left + 40 * S, g.Right - 40 * S); Pets.Add(n);
                    Note(n.X, n.HeadTopY - 16 * S, Lang.T("年兽留下来过年了", "The Nian is staying for New Year"), 1, 3.5f); yield return 2f; yield break;
                }
                n.Do(Act.Wave, 1.4f); yield return 1.2f; n.Do(Act.None); n.Go(edge - 90 * S, 0); n.GoSpeed = 2.2f; while (!n.Arrived) yield return 0; yield break;
            }
            // 5. 劈里啪啦！年兽捂着耳朵逃走
            n.Stop(); n.Do(Act.Ears); n.AlarmT = 9; n.HopV = 4 * n.U; n.HopY = .01f; n.Face(edge); yield return .35f;
            n.Do(Act.Ears); n.Go(edge - 100 * S, 1); n.GoSpeed = 4.6f; float tt = 0;
            foreach (var p in kids) if (Here(sc, p) && p != pole) { p.Do(Act.Point); p.Go(p.X - 120 * S, 1); }
            while (!n.Arrived && tt < 9) { tt += Sec; if (R01() < 6 * Sec) AddPuff(n.X + 20 * S, n.Bottom - 3 * S, 6 * S, .3f); yield return 0; }
            float w8 = 0; while (pc != null && Crackers.Contains(pc) && w8 < 4) { w8 += Sec; yield return 0; }
            // 6. 大家庆祝
            foreach (var p in kids) if (Here(sc, p)) { p.Prop = Prop.None; p.Stop(); p.HappyT = 4; p.Again(Act.Cheer, 2.4f); }
            var hero = kids.Find(q => Here(sc, q)); if (hero != null) { Say(hero, Lang.T("赶跑咯！", "We did it!"), 1.8f); Confetti(hero.X, hero.Bottom - hero.H, 30); }
            yield return 2.4f;
        }
        // 让窗口上的人自己跑到边沿跳下来
        void Descend(Pet p)
        {
            if (p.State != 1 || p.On == null || p.On.Ground || !Main.Contains((int)p.X, Main.Top + 5)) return;
            float e = WinEdge(p); if (float.IsNaN(e)) return;
            p.Prop = Prop.None; p.Do(Act.None); p.Go(e, 1); p.Think = 20;
        }
        // 从窗口哪一边跳下去：近的那边，但不能跳到屏幕外面
        float WinEdge(Pet p)
        {
            var r = p.On.Rect; bool l = r.Left - 30 * S > Main.Left, q = r.Right + 30 * S < Main.Right; if (!l && !q) return float.NaN;
            return l && (!q || p.X - r.Left < r.Right - p.X) ? r.Left - 26 * S : r.Right + 26 * S;
        }
        void PlacePole(Cracker c) { var h = c.Pole.HandWorld(true); c.X = h.X + c.Pole.Dir * 46 * c.Pole.U; c.Y = h.Y - 62 * c.Pole.U; }

        // ================= 财神 =================
        public bool StartCaishen()
        {
            if (SceneOn("财神") || Grounds.Count == 0) return false;
            var sc = Begin("财神", false); sc.It = CaiRun(sc); return true;
        }
        IEnumerator<float> CaiRun(Scene sc)
        {
            var m = Main; float y0 = m.Top + m.Height * .30f, x0 = m.Right + 90 * S, x1 = m.Left - 110 * S; var c = Guest(sc, 4, x0, y0); c.State = 3; c.On = null; c.Dir = -1; c.Turn = -1; c.HappyT = 99; c.Do(Act.Bow);
            float dur = Math.Max(9, (x0 - x1) / (150 * S)), next = 1.2f, t = 0; int said = 0;
            while (t < dur)
            {
                t += Sec; float k = t / dur; c.X = Lerp(x0, x1, k); c.Bottom = y0 + (float)Math.Sin(t * 1.3f) * 16 * S; c.Tilt = (float)Math.Cos(t * 1.3f) * .03f;
                if (R01() < 18 * Sec) Spark(c.X + 40 * S, c.Bottom + RR(-6, 8) * S, RR(3, 6) * S, 2);
                if (t > next && c.X > m.Left + 60 * S && c.X < m.Right - 60 * S)
                {
                    next = t + RR(.55f, 1.0f); c.Again(Act.Throw, .7f); var g = DropPacket(c.X - 18 * S, c.Bottom - 40 * S, Rnd.Next(4) == 0 ? 1 : 0); if (g != null) { g.VX = RR(-3.2f, .6f) * S; g.VY = -RR(1.5f, 3.4f) * S; }
                    if (said == 0 && k > .25f) { said = 1; Say(c, Lang.T("恭喜发财！", "May you prosper!"), 2.4f); }
                }
                if (c.Act == Act.None) c.Do(Act.Bow);
                foreach (var p in Pets) if (p.Scene == null && p.State == 1 && p.Arrived && p.Act == Act.None && Math.Abs(p.X - c.X) < 320 * S) { p.LookAt(c.X, c.Bottom, 1); p.HappyT = 2; p.Do(Act.Cheer, 1.4f); p.Think = 1.6f; }
                yield return 0;
            }
            sc.Own.Remove(c); Guests.Remove(c);
        }

        // ================= 妈妈：压岁钱先帮你存着 =================
        static readonly Lines MomLines = new Lines(new[] { "妈先帮你存着", "妈替你保管，乖", "先放妈这儿，不会少你的" }, new[] { "I’ll keep it safe for you", "Let Mom look after that", "Mom’s bank. Best rates in town" });
        static readonly Lines MomBye = new Lines(new[] { "等你长大了再给你", "以后上学用", "都记着账呢" }, new[] { "You’ll get it when you’re older", "It’s for college", "I’m writing it all down" });
        public void StartMom(float x, float y)
        {
            var f = new Fly(); f.Kind = 2; f.X = f.X0 = x; f.Y = f.Y0 = y - 34 * S; f.Life = 60; f.Text = "钱"; Flies.Add(f); Note(x, y - 66 * S, Lang.T("开到压岁钱 ¥", "New Year money! $") + new[] { "200", "500", "666", "888" }[Rnd.Next(4)] + Lang.T("！", ""), 1, 2.6f);
            if (MainGround == null) return;
            var sc = Begin("压岁钱", false); sc.It = MomRun(sc, f); sc.OnEnd = delegate { Flies.Remove(f); };
        }
        IEnumerator<float> MomRun(Scene sc, Fly f)
        {
            var g = MainGround.Rect; f.X = Clamp(f.X, g.Left + 60 * S, g.Right - 60 * S); bool left = f.X < g.Left + g.Width / 2; float edge = left ? Main.Left - 50 * S : Main.Right + 50 * S;
            yield return .9f; var m = Guest(sc, 5, edge, g.Top); m.Dir = left ? 1 : -1; m.Turn = m.Dir; m.LookAt(f.X, f.Y, 20);
            float dist = Math.Abs(edge - f.X); m.Go(f.X - m.Dir * 30 * m.U, dist > 500 * S ? 1 : 0); m.GoSpeed = Clamp(dist / (170 * S), 1.7f, 4.2f); while (!m.Arrived) yield return 0;
            m.HappyT = 2; m.Do(Act.Wave, .7f); yield return .55f;
            Say(m, MomLines[Rnd.Next(MomLines.Length)], 2.2f); m.Do(Act.Reach); yield return .75f;
            f.X0 = f.X; f.Y0 = f.Y; f.T = 0; f.Life = .55f; f.To = m; yield return .55f; m.Prop = Prop.Money; m.Do(Act.Pull); m.HappyT = 4; yield return .8f; m.Prop = Prop.None;
            foreach (var p in FreePets(true)) if (Math.Abs(p.X - m.X) < 420 * S && p.Child) { p.Stop(); p.Face(m.X); p.LookAt(m.X, m.Bottom - 40 * S, 2.5f); p.Do(Act.Sad, 2.4f); p.Think = 2.6f; }
            m.Do(Act.Proud); Say(m, MomBye[Rnd.Next(MomBye.Length)], 2f); yield return 1.7f;
            m.Do(Act.None); m.Go(edge, 0); m.GoSpeed = 2.2f; while (!m.Arrived) yield return 0;
        }

        // ================= 大姨：灵魂拷问 =================
        static readonly Lines AuntAsk = new Lines(new[] { "期末考得怎么样呀？", "有对象了没有呀？", "怎么又在玩电脑？", "毕业了打算干啥呀？", "一个月挣多少钱呀？", "你看隔壁家小明……", "是不是又胖啦？", "学的啥？会修电脑不？", "几点睡的呀昨晚？" }, new[] { "So, how were your finals?", "Seeing anyone yet?", "Still on that computer?", "What’s the plan after college?", "How much do they pay you?", "You know, your cousin is a doctor…", "Did you put on weight?", "You do computers? Mine’s slow…", "How late were you up?" });
        bool auntHappy;
        public bool StartAunt()
        {
            if (BigOn || SceneOn("大姨") || MainGround == null) return false;
            var sc = Begin("大姨", false); sc.It = AuntRun(sc); return true;
        }
        IEnumerator<float> AuntRun(Scene sc)
        {
            var g = MainGround.Rect; auntHappy = false; var a = Guest(sc, 6, Main.Right + 50 * S, g.Top); a.Dir = -1; a.Turn = -1; a.Prop = Prop.Seeds;
            a.Go(Math.Max(g.Left + 80 * S, TableX - 150 * S), 0); a.GoSpeed = 1.7f; while (!a.Arrived) yield return 0;
            a.Do(Act.Wave, .9f); Say(a, Lang.T("哎哟，都在家呢？", "Oh good, everyone’s home!"), 1.8f); yield return 1.5f; a.Do(Act.Crack); yield return 1.2f;
            int n = 4 + Rnd.Next(2), last = -1;
            for (int i = 0; i < n && !auntHappy; i++)
            {
                int q = Rnd.Next(AuntAsk.Length); if (q == last) q = (q + 1) % AuntAsk.Length; last = q; if (a.Act != Act.Crack) a.Do(Act.Crack); Say(a, AuntAsk[q], 3f);
                var kid = Nearest(FreePets(true), a.X, p => p.Child); if (kid != null && Math.Abs(kid.X - a.X) < 520 * S) { kid.Stop(); kid.Prop = Prop.None; kid.Face(a.X); kid.LookAt(a.X, a.Bottom - 50 * S, 3); kid.Sweat = 1.6f; kid.Do(i % 2 == 0 ? Act.Think : Act.Refuse, 2.2f); kid.Think = 3; }
                float t = 0; while (t < 5.2f && !auntHappy) { t += Sec; if (R01() < .9f * Sec) { var h = a.HandWorld(true); var b = AddBit(4, h.X, h.Y, a.Dir * RR(.6f, 1.8f) * S, -RR(.6f, 1.6f) * S); if (b != null) { b.Color = 98; b.Life = 1.5f; b.R = 1.6f * S; } } yield return 0; }
            }
            if (auntHappy) { a.HappyT = 9; Say(a, Lang.T("哎呀，真懂事！", "Aww, such a good kid!"), 2f); Hearts(a.X, a.HeadTopY, 4); yield return 2.2f; float t = 0; while (t < 9) { t += Sec; a.HappyT = 2; if (t > 4 && a.Act != Act.Crack) a.Do(Act.Crack); yield return 0; } Say(a, Lang.T("真香，走啦～", "Tasty! Bye now~"), 1.6f); }
            else Say(a, Lang.T("行，你们玩，我走啦", "OK, have fun. I’m off!"), 1.8f);
            a.Do(Act.Wave, 1.1f); yield return 1.2f; a.Do(Act.None); a.Go(Main.Right + 60 * S, 0); a.GoSpeed = 1.7f; while (!a.Arrived) yield return 0;
        }

        // ================= 数羊：半夜还开着电脑 =================
        static readonly Lines Nums = new Lines(new[] { "一", "两", "三", "四", "五", "六", "七", "八" }, new[] { "One", "Two", "Three", "Four", "Five", "Six", "Seven", "Eight" });
        public float FenceX = float.NaN; public float FenceA;
        public bool StartSheep()
        {
            if (BigOn || SceneOn("数羊") || MainGround == null) return false;
            var sc = Begin("数羊", false); sc.It = SheepRun(sc); sc.OnEnd = delegate { FenceA = -1; }; return true;
        }
        IEnumerator<float> SheepRun(Scene sc)
        {
            var g = MainGround.Rect; float fx = g.Left + g.Width * .46f; FenceX = fx; FenceA = .01f; int n = 6; var flock = new List<Pet>();
            for (int i = 0; i < n; i++) { var s = Guest(sc, 0, Main.Left - (50 + i * 74) * S * PetK, g.Top); s.Dir = 1; s.Turn = 1; s.Var = i % 2; flock.Add(s); }
            for (int i = 0; i < n; i++)      // 排着队，一只一只跳过篱笆
            {
                var s = flock[i]; for (int j = i; j < n; j++) if (flock[j].Scene == sc) { flock[j].Go(fx - (24 + (j - i) * 62) * s.U, 0); flock[j].GoSpeed = 2.4f; }
                while (!s.Arrived) { FenceA = Math.Min(1, Math.Max(FenceA, 0) + 1.8f * Sec); if (s.Scene != sc) yield break; yield return 0; }
                yield return .25f;
                if (i == n - 1)
                {
                    s.Do(Act.Think); yield return .8f; Say(s, Lang.Zh ? "第" + Nums[i] + "只……" : "Sheep number " + Nums[i].ToLowerInvariant() + "…", 1.6f); yield return 1.2f; s.Do(Act.Sleep); yield return .8f;
                    float zz = 0; while (zz < 6) { zz += .8f; var z = AddFx(5, s.X + 12 * S, s.Bottom - 34 * S, 7 * S, 1.8f); if (z != null) { z.VX = .35f * S; z.VY = -.5f * S; } if (zz > 1.4f && zz < 2.3f) Say(s, Lang.T("……睡着了。你也早点睡", "…fell asleep. You should too"), 4.5f); yield return .8f; }
                    Say(s, Lang.T("咩？", "Baa?"), 1f); s.Do(Act.None); yield return .8f;
                }
                s.HopV = 4.9f * s.U; s.HopY = .01f; s.Go(fx + 46 * s.U, 0); s.GoSpeed = 2.5f; s.HappyT = 1; Note(fx, g.Top - 92 * S, Nums[i] + Lang.T("只羊", " sheep"), 2, 1.8f); if (Rnd.Next(3) == 0) Sound(4);
                while (!s.Arrived) yield return 0;
                s.Go(Main.Right + 60 * S, 0); s.GoSpeed = 2.4f;
            }
            float w = 0; while (flock.Exists(q => !q.Arrived) && w < 30) { w += Sec; FenceA = Math.Max(0, FenceA - .6f * Sec); yield return 0; }
        }

        // ================= 舞狮 =================
        public float ScrollT = -1; public Pet ScrollWho;
        public bool StartLion()
        {
            if (BigOn || SceneOn("舞狮") || MainGround == null) return false;
            var sc = Begin("舞狮", true); sc.It = LionRun(sc); sc.OnEnd = delegate { ScrollT = -1; }; return true;
        }
        IEnumerator<float> LionRun(Scene sc)
        {
            var g = MainGround.Rect; float mid = g.Left + g.Width * .5f; var l = Guest(sc, 8, Main.Left - 100 * S, g.Top); l.Dir = 1; l.Turn = 1; l.HappyT = 99;
            l.Go(mid - 220 * S, 0); l.GoSpeed = 2.6f; float beat = 0;
            while (!l.Arrived) { beat += Sec; if (beat > .5f) { beat = 0; l.HopV = 1.7f * l.U; l.HopY = .01f; Sound(8); } yield return 0; }
            foreach (var p in FreePets(true)) { p.Stop(); p.Prop = Prop.None; p.Face(l.X); p.HappyT = 9; p.Do(Act.Clap, 9); p.Think = 9; p.LookAt(l.X, l.Bottom - 40 * S, 9); }
            for (int i = 0; i < 3; i++)      // 摇头、蹲、腾空
            {
                l.Do(Act.Shake); yield return .8f; l.Do(Act.Put); yield return .45f; l.Do(Act.Cheer); l.HopV = 5.2f * l.U; l.HopY = .01f; l.Go(l.X + 110 * S, 0); l.GoSpeed = 2.4f; Sound(8); yield return .95f; for (int k = 0; k < 3; k++) AddPuff(l.X + RR(-40, 40) * S, l.Bottom - 2 * S, 7 * S, .25f);
            }
            l.Stop(); l.Do(Act.Proud); ScrollWho = l; ScrollT = 0; Confetti(l.X + 50 * S, l.Bottom - 60 * S, 40); Sound(8); while (ScrollT < 3.6f) { ScrollT += Sec; yield return 0; }
            for (int i = 0; i < 12; i++) { ScrollT += .08f; yield return 1f / 60; } ScrollT = -1;
            l.Do(Act.None); l.Go(Main.Right + 110 * S, 0); l.GoSpeed = 3f; beat = 0; while (!l.Arrived) { beat += Sec; if (beat > .5f) { beat = 0; l.HopV = 1.7f * l.U; l.HopY = .01f; } yield return 0; }
        }

        // ================= 扫地的奶奶 =================
        public float ScrapSum(Ledge l) { float s = 0; if (l != null) for (int i = 0; i < l.H.Length; i += 4) s += l.H[i] * 4; return s; }
        public bool StartSweep()
        {
            if (BigOn || SceneOn("扫地") || MainGround == null) return false;
            var sc = Begin("扫地", false); sc.It = SweepRun(sc); return true;
        }
        IEnumerator<float> SweepRun(Scene sc)
        {
            var L = MainGround; var g = L.Rect; var a = Guest(sc, 7, Main.Left - 50 * S, g.Top); a.Dir = 1; a.Turn = 1; a.Prop = Prop.Broom;
            if (DayOff == 0)      // 初一不扫地
            {
                a.Go(g.Left + g.Width * .3f, 0); a.GoSpeed = 1.8f; while (!a.Arrived) yield return 0;
                a.Do(Act.Refuse); Say(a, Lang.T("初一不扫，财都扫没了", "No sweeping today, or the luck goes too"), 3f); yield return 3f; a.Do(Act.None); a.Go(Main.Left - 60 * S, 0); a.GoSpeed = 1.8f; while (!a.Arrived) yield return 0; yield break;
            }
            float end = Math.Min(g.Right - 60 * S, ShowTable ? BoxX - 60 * S : g.Right), carry = 0; a.Do(Act.Sweep); a.Go(end, 0); a.GoSpeed = 2.0f; int said = 0;
            while (!a.Arrived)
            {
                float got = TakeScraps(L, a.X + 26 * S, 9 * S, .55f * S * Sec * 60) + TakeScraps(L, a.X, 10 * S, .3f * S * Sec * 60); carry += got;
                if (got > 1.5f * S && R01() < .3f) AddBit(0, a.X + 28 * S, g.Top - 3 * S, RR(.8f, 3f) * S, -RR(.6f, 2.2f) * S);
                if (said == 0 && a.X > g.Left + g.Width * .3f) { said = 1; Say(a, Lang.T("碎碎平安，碎碎平安～", "Red paper means good luck~"), 2.4f); }
                yield return 0;
            }
            float h = Math.Min(L.Max, (float)Math.Sqrt(carry) * .22f), hw = Math.Max(20 * S, h * 2.6f); float cx = end + 34 * S;       // 扫成一堆
            for (int s = 0; s < 14; s++) { for (int j = 0; j < L.H.Length; j++) { float d = (g.Left + j - cx) / hw; if (d > -1 && d < 1) L.H[j] = Math.Max(L.H[j], h * (s + 1) / 14f * (1 - d * d)); } if (h > 1) { L.Any = true; L.Stamp++; } yield return .03f; }
            a.Do(Act.Proud); Say(a, Lang.T("干净咯", "All clean"), 1.4f); yield return 1.6f; a.Do(Act.None); a.Go(Main.Right + 60 * S, 0); a.GoSpeed = 1.9f; while (!a.Arrived) yield return 0;
        }

        // ================= 吃年夜饭 =================
        public bool StartEat()
        {
            if (!ShowTable || SceneOn("吃年夜饭")) return false;
            var free = FreePets(true); if (free.Count == 0) free = FreePets(false); free.Sort(delegate(Pet x, Pet y) { return Math.Abs(x.X - TableX).CompareTo(Math.Abs(y.X - TableX)); });
            if (free.Count == 0) return false;
            var sc = Begin("吃年夜饭", false); for (int i = 0; i < Math.Min(3, free.Count); i++) if (free[i].Kind != 3) Join(sc, free[i]);
            if (sc.Cast.Count == 0) { sc.Over = true; Scenes.Remove(sc); return false; }
            sc.It = EatRun(sc); return true;
        }
        static readonly Lines YumLines = new Lines(new[] { "真香！", "再来一个", "好烫好烫", "妈妈包的最好吃" }, new[] { "So good!", "One more", "Hot hot hot!", "Mom’s are the best" });
        IEnumerator<float> EatRun(Scene sc)
        {
            var who = sc.Cast.ToArray(); if (who.Length == 0) yield break;      // 刚要开饭，人就被拎走了
            float[] seat = { -34, 34, 0 }; Say(who[0], DayOff == 14 ? Lang.T("吃汤圆咯！", "Sweet rice balls!") : Lang.T("开饭啦！", "Dinner time!"), 1.5f);
            foreach (var p in who) { p.Prop = Prop.None; p.Do(Act.None); Descend(p); }
            float t = 0; Func<int, bool> seated = i => { var p = who[i]; return !Here(sc, p) || (OnMain(p) && p.State == 1 && p.Arrived && Math.Abs(p.X - TableX - seat[i] * S) < 5 * S); };
            while (t < 26 && !(seated(0) && (who.Length < 2 || seated(1)) && (who.Length < 3 || seated(2))))
            {
                t += Sec; for (int i = 0; i < who.Length; i++) { var p = who[i]; if (Here(sc, p) && OnMain(p) && p.State == 1 && Math.Abs((p.Arrived ? p.X : p.Goal) - (TableX + seat[i] * S)) > 2) { p.Behind = true; p.Go(TableX + seat[i] * S, 1); p.GoSpeed = Clamp(Math.Abs(p.X - TableX) / (150 * S), 3.1f, 6f); } } yield return 0;
            }
            for (int i = 0; i < who.Length; i++) if (Here(sc, who[i]) && seated(i)) { who[i].Dir = i == 0 ? 1 : -1; who[i].Prop = Prop.Dumpling; who[i].Again(Act.Eat, 0); who[i].HappyT = 12; who[i].LookAt(TableX, TableY - 50 * S, 10); yield return .2f; }
            yield return 3f; var q = Array.Find(who, p => Here(sc, p)); if (q != null) { Say(q, YumLines[Rnd.Next(YumLines.Length)], 1.8f); Hearts(q.X, q.HeadTopY, 2); }
            yield return 4f; foreach (var p in who) if (Here(sc, p)) { p.Behind = false; p.Prop = Prop.None; p.Do(Act.None); p.Go(Math.Max(MainGround.Rect.Left + 40 * S, TableX - RR(130, 330) * S), 0); } t = 0;
            while (t < 6 && Array.Exists(who, p => Here(sc, p) && !p.Arrived)) { t += Sec; yield return 0; }
        }

        // ================= 零点（重头戏三） =================
        public void StartMidnight()
        {
            if (Grounds.Count == 0) return;
            foreach (var s in Scenes.ToArray()) Finish(s); Scenes.RemoveAll(s => s.Over); line.Clear(); CountNum = -1; NoCard();      // 又点了一次“重看零点”：旧按钮先收掉
            var sc = Begin("零点", true); sc.It = MidnightRun(sc); sc.OnEnd = delegate { LanternBoost = 0; BigTextT = -1; };
        }
        IEnumerator<float> MidnightRun(Scene sc)
        {
            StartShow(true); LanternBoost = 1; Sound(5); int y = Clock.Year; if (Clock > Lunar.NewYear(y).AddDays(60)) y++;
            BigText1 = "新年快乐"; BigText2 = Lang.Zh ? Lunar.Animal(y) + "年大吉" : "Happy New Year " + y; BigTextT = 0; BigTextLife = 9;
            foreach (var c in Crackers) if (c.State == 0 && c.Vis) LightCracker(c); LightAllGoods(9);
            // 小人从各处跑过来，排成一排
            var row = Pets.FindAll(p => p.State != 2); foreach (var p in row) Join(sc, p); var g = MainGround.Rect; float mid = g.Left + g.Width * .5f, gap = 62 * S * PetK;
            row.Sort(delegate(Pet a, Pet b) { return a.X.CompareTo(b.X); });
            for (int i = 0; i < row.Count; i++) { row[i].HappyT = 60; if (!OnMain(row[i]) && row[i].On != null) continue; row[i].Go(mid + (i - (row.Count - 1) / 2f) * gap, 1); row[i].GoSpeed = Clamp(Math.Abs(row[i].X - row[i].Goal) / (120 * S), 3.2f, 6f); }
            float t = 0; var down = new bool[row.Count];
            while (t < 10 && row.Exists(p => Here(sc, p) && (!p.Arrived || p.State != 1 || !OnMain(p) || Math.Abs(p.X - mid - (row.IndexOf(p) - (row.Count - 1) / 2f) * gap) > 6 * S)))
            {
                t += Sec; for (int i = 0; i < row.Count; i++)
                {
                    var p = row[i]; if (!Here(sc, p)) continue; float want = mid + (i - (row.Count - 1) / 2f) * gap;
                    if (p.State == 1 && p.On != null && !p.On.Ground && !down[i]) { down[i] = true; float e = WinEdge(p); if (float.IsNaN(e)) continue; p.Go(e, 1); p.GoSpeed = 5; }      // 在窗口上：先跳下来
                    else if (p.State == 1 && OnMain(p) && Math.Abs((p.Arrived ? p.X : p.Goal) - want) > 2) { p.Go(want, 1); p.GoSpeed = Clamp(Math.Abs(p.X - want) / (100 * S), 3.2f, 7f); }
                }
                yield return 0;
            }
            for (int i = 0; i < row.Count; i++) if (Here(sc, row[i])) { row[i].Dir = i < row.Count / 2f ? 1 : -1; row[i].Again(Act.Bow, 0); }
            if (row.Count > 0 && Here(sc, row[row.Count / 2])) Say(row[row.Count / 2], Lang.T("给大家拜年啦！", "Happy New Year, everyone!"), 2.6f);
            { float half = row.Count == 0 ? 0 : (row.Count - 1) / 2f * gap + 30 * S; OfferCard(sc, mid - half, mid + half, g.Top); }
            yield return 4.6f; float left = 0;
            while (ShowOn && left < 40)
            {
                for (int i = 0; i < row.Count; i++) if (Here(sc, row[i]) && row[i].Act != Act.LookUp) row[i].Do(new[] { Act.LookUp, Act.Clap, Act.Cheer }[Rnd.Next(3)], RR(1.4f, 2.4f)); else if (Here(sc, row[i]) && row[i].ActLen <= 0) row[i].ActLen = row[i].ActT + 1.5f;
                left += .5f; yield return .5f;
            }
            yield return 3.5f; foreach (var p in row) if (Here(sc, p)) p.Again(Act.Bow, 2.2f); yield return 2.4f; tCai = Math.Min(tCai, 6);
        }

        // ================= 点客人 =================
        void GuestClicked(Pet g)
        {
            g.HopV = g.Kind == 4 ? 0 : 2 * g.U; if (g.HopV > 0) g.HopY = .01f;
            if (g.Kind == 6) { if (!auntHappy) { auntHappy = true; Note(g.X, g.HeadTopY - 30 * S, Lang.T("塞她一把瓜子", "You hand her sunflower seeds"), 2, 1.5f); } }
            else if (g.Kind == 4) { g.Again(Act.Throw, .7f); Say(g, Lang.T("恭喜发财，大吉大利！", "Good fortune, good luck!"), 1.8f); Coins(g.X, g.Bottom - 40 * S, 8); for (int i = 0; i < 3; i++) { var p = DropPacket(g.X, g.Bottom - 40 * S, i == 0 ? 1 : 0); if (p != null) { p.VX = RR(-4, 4) * S; p.VY = -RR(2, 5) * S; } } }
            else if (g.Kind == 5) Say(g, Lang.T("压岁钱都给你存着呢", "It’s all saved up for you"), 1.8f);
            else if (g.Kind == 7) Say(g, Lang.T("乖，穿秋裤了没？", "Are you wearing long johns?"), 1.8f);
            else if (g.Kind == 3) { nianScared = Math.Max(nianScared, 1); Say(g, Lang.T("嗷？", "Rawr?"), 1f); }
            else if (g.Kind == 0) { Say(g, Lang.T("咩～", "Baa~"), 1.2f); Sound(4); }
            else if (g.Kind == 8) { g.HopV = 3.4f * g.U; g.HopY = .01f; Confetti(g.X, g.Bottom - 60 * S, 14); }
        }

        // ================= 每帧：看日子、安排谁什么时候来 =================
        float dayCheck; bool lineUp;
        void StepFest(float dt)
        {
            float sec = dt / 60f; Clock = NowFunc(); dayCheck -= sec; if (dayCheck <= 0) { dayCheck = 1; DayOff = Lunar.Offset(Clock); }
            TableHop = Math.Max(0, TableHop - 0.05f * dt); if (Dumplings < 9) { dumplingBack -= sec; if (dumplingBack <= 0) { Dumplings++; dumplingBack = 3; } }
            if (FenceA < 0) { FenceA = 0; FenceX = float.NaN; }
            StepCard(sec); if (BigTextT >= 0) { BigTextT += sec; if (BigTextT > BigTextLife) BigTextT = -1; }
            foreach (var c in Crackers) if (c.Pole != null) PlacePole(c);
            StepFlies(sec);

            // 除夕倒计时、零点
            var ny = Lunar.NextNewYear(Clock); double left = (ny - Clock).TotalSeconds; CountText = null; int num = -1;
            if (left <= 24 * 3600)
            {
                if (Countdown) { var ts = TimeSpan.FromSeconds(Math.Ceiling(left)); CountText = (ts.TotalHours >= 24 ? "24" : ts.Hours.ToString("00")) + ":" + ts.Minutes.ToString("00") + ":" + ts.Seconds.ToString("00"); }
                if (Countdown && left <= 10 && left > 0) { num = (int)Math.Ceiling(left); CountPhase = 1 - (float)(left - Math.Floor(left)); if (CountPhase >= 1) CountPhase = 0; }
            }
            if (num != CountNum) { if (num > 0) { Sound(5); if (num == 10) { EndScene("放烟花"); EndScene("送年货"); EndScene("点着玩"); EndScene("年兽来了"); EndScene("大姨"); EndScene("吃年夜饭"); } foreach (var p in Pets) if (p.State == 1 && p.Scene == null) { p.HopV = 2 * p.U; p.HopY = .01f; p.HappyT = 1.2f; } } CountNum = num; }
            countBig += ((num > 0 ? 1 : 0) - countBig) * 0.1f * dt; if (countBig < .01f) countBig = 0;
            var ty = Lunar.NewYear(Clock.Year);
            if (Clock >= ty && Clock < ty.AddHours(1) && MidnightYear != Clock.Year) { MidnightYear = Clock.Year; SaveWanted = true; StartMidnight(); return; }     // 错过一小时以内也补放

            StepLine(sec); lineUp = false;
            if (!AutoScenes || num > 0 || (left < 60 && left > 0)) return;
            StepHello(sec);
            // 平时：各种小剧情轮着来，大的一次只来一个
            tFire -= sec; tNian -= sec; tCai -= sec; tAunt -= sec; tLion -= sec; tSweep -= sec; tEat -= sec; tSheep -= sec; tPlay -= sec; float k = BusyK; int have = GoodsLeft(), want = WantGoods();
            if (want == 0 || have * 3 > want) tCart = Math.Max(tCart, 9 * k); else tCart -= sec;      // 地上快放完了，过一会儿推车再来
            if (BigOn || SceneOn("送年货") || line.Count > 0) return;
            if (Full) { lineUp = (tPlay <= 0 && !showed && have >= 2) || tFire <= 0 || tNian <= 0 || tCai <= 0 || tAunt <= 0 || tLion <= 0 || tEat <= 0 || tCart <= 0; return; }      // 有正经的在等空位：小打小闹的先别开新的
            if (tCart <= 0) { if (SceneOn("放烟花") || SceneOn("大姨") || SceneOn("扫地") || SceneOn("数羊") || SceneOn("点着玩")) tCart = 1.5f; else tCart = StartCart() ? RR(12, 26) * k : 5; return; }
            if (tPlay <= 0)
            {
                bool go = have >= 2 && !SceneOn("放烟花") && !SceneOn("点着玩") && StartPlayToy(); showed |= go; tPlay = go ? RR(50, 110) * k : (showed ? 8 : 1); if (Full) return;      // 头一回是做给人看的（地上的能点），没轮上就赶紧再试
            }
            bool night = Clock.Hour >= 1 && Clock.Hour < 5;
            if (tFire <= 0) { tFire = StartFireworkScene(false) ? RR(120, 240) * k : 6; }
            else if (tNian <= 0 && !SceneOn("放烟花") && !SceneOn("大姨") && !SceneOn("数羊") && !SceneOn("扫地")) { tNian = !NianTame && StartNian() ? RR(900, 1500) * k : 60; }
            else if (tCai <= 0) { tCai = StartCaishen() ? (DayOff == 4 ? RR(100, 180) : RR(480, 840)) * k : 20; }
            else if (tAunt <= 0) { tAunt = AuntOn && !SceneOn("放烟花") && StartAunt() ? RR(1500, 2400) * k : 60; }
            else if (tLion <= 0) { tLion = !SceneOn("放烟花") && !SceneOn("大姨") && !SceneOn("扫地") && !SceneOn("吃年夜饭") && StartLion() ? RR(1300, 2100) * k : 40; }
            else if (tSweep <= 0) { tSweep = 60; if (ScrapSum(MainGround) > 1500 * S * S && !SceneOn("放烟花") && StartSweep()) tSweep = RR(800, 1300) * k; }
            else if (tEat <= 0) { tEat = !SceneOn("放烟花") && !SceneOn("大姨") && StartEat() ? RR(240, 420) * k : 30; }
            else if (night && tSheep <= 0) { tSheep = StartSheep() ? RR(1200, 2400) : 60; }
        }
    }
}
