// 除夕桌面 CnyDesk —— 小人：骨架和动作、走动、撑伞降落、平时自己找事做、对鼠标的反应
// C# 5 语法；不依赖 Windows。
using System;
using System.Collections.Generic;
using System.Drawing;

namespace CnyDesk
{
    public enum Act
    {
        None, Think, Pull, Carry, Put, Hold, Light, Poke, Ears, LookUp, Clap, Cheer, Bow, Peek, Shake, Laugh, Throw, Pick, Sparkler, Sit, Eat, Wave, Refuse,
        Roar, Sneak, Freeze, Pole, Point, Sad, Sleep, Flinch, Sweep, Crack, Give, Proud, Cough, Lantern, Reach, Boom, Hang, Push, Lift
    }
    public enum Prop { None, Tube, Incense, Sparkler, Popper, Packet, Pole, Seeds, Broom, Dumpling, Lantern, Money, Ingot, Sky }

    // 姿势。手的位置以胸口为原点、以手臂长为 1；X 正 = 面朝的方向，Y 正 = 往下
    public struct Pose
    {
        public float FX, FY, BX, BY, Ear, Lean, Crouch, HeadTilt, HeadDY, LookX, LookY, Hop, Sit;
        public static Pose Rest { get { var p = new Pose(); p.FX = .92f; p.FY = .86f; p.BX = -.92f; p.BY = .86f; return p; } }
        public void Mix(ref Pose b, float k, float kLook)
        {
            FX += (b.FX - FX) * k; FY += (b.FY - FY) * k; BX += (b.BX - BX) * k; BY += (b.BY - BY) * k; Ear += (b.Ear - Ear) * k; Lean += (b.Lean - Lean) * k; Crouch += (b.Crouch - Crouch) * k;
            HeadTilt += (b.HeadTilt - HeadTilt) * k; HeadDY += (b.HeadDY - HeadDY) * k; LookX += (b.LookX - LookX) * kLook; LookY += (b.LookY - LookY) * kLook; Hop += (b.Hop - Hop) * k; Sit += (b.Sit - Sit) * k * 0.7f;
        }
    }

    // 每种角色的身体尺寸（设计单位，脚底 = 0，往上是负）
    public static class Rig
    {
        // 0 小羊 1 男孩 2 女孩 3 年兽 4 财神 5 妈妈 6 大姨 7 奶奶 8 舞狮
        public static readonly float[] H = { 50, 58, 58, 92, 80, 76, 73, 68, 78 };
        public static readonly float[] W = { 36, 32, 32, 74, 48, 34, 38, 34, 128 };
        public static readonly float[] ShY = { -21, -23, -23, -36, -42, -42, -39, -36, -40 };
        public static readonly float[] ShX = { 8, 8, 8, 19, 10.5f, 9.5f, 10.5f, 9.5f, 10 };
        public static readonly float[] Reach = { 13, 15, 15, 27, 21, 21, 20, 19, 15 };
        public static readonly float[] HeadY = { -33, -39.5f, -39.5f, -55, -58, -57, -54, -50, -50 };
        public static readonly float[] EarX = { 13, 14.5f, 14.5f, 27, 13, 12.5f, 13.5f, 13, 14 };
        public static readonly float[] Hip = { -8, -9, -9, -13, -20, -21, -19, -17, -14 };
    }

    public class Pet
    {
        public int Kind, Var; public float X, Bottom, VX, VY, H = 50, W = 30, U = 1;
        public int Dir = 1, State; public float Turn = 1, Tilt, SpinV, Walk, WalkAmp, Speed, Air, Sq;       // State: 0 空中 1 站着 2 被拎着 3 由剧情带着飞
        public Ledge On; public bool Umb, Free, Ghost, Behind, Tame, Leaving; public float UmbT;
        public Act Act; public float ActT, ActLen; public Pose Cur = Pose.Rest;
        public Prop Prop; public float PropT; public string PropText;
        public float Goal = float.NaN, GoSpeed; public int Gait;        // 0 走 1 跑 2 踮脚 3 倒退
        public Scene Scene; public float Think = 1, IdleT;
        public float HopY, HopV, HeldT, AlarmT, CoverT, Soot, Angry, Sweat, Fluff, FluffT, Blink, BlinkIn = 2, LookT, HappyT, StillT, Alpha = 1;
        public PointF LookP; public float Sway, SwayV; public int Clicks; public float ClickT = 9, RevengeT = -1, TalkT; public object Pic;
        public bool Arrived { get { return float.IsNaN(Goal); } }
        public void Do(Act a, float len) { if (Act != a) { Act = a; ActT = 0; } ActLen = len <= 0 ? 0 : ActT + len; }
        public void Do(Act a) { Do(a, 0); }
        public void Again(Act a, float len) { Act = a; ActT = 0; ActLen = len; }
        public void Go(float x, int gait) { Goal = x; Gait = gait; GoSpeed = gait == 1 ? 3.1f : (gait == 2 ? 0.75f : (gait == 3 ? 1.5f : 1.25f)); }
        public void Stop() { Goal = float.NaN; }
        public void Face(float x) { if (Math.Abs(x - X) > 1) Dir = x > X ? 1 : -1; }
        public void LookAt(float x, float y, float t) { LookP = new PointF(x, y); LookT = t; }
        public bool Child { get { return Kind <= 2; } }

        // 设计坐标（面朝右）→ 屏幕坐标；上半身的点要跟着弯腰和蹲下走
        public PointF Upper(float x, float y)
        {
            float hip = Rig.Hip[Kind], c = (float)Math.Cos(Cur.Lean), s = (float)Math.Sin(Cur.Lean), dy = y - hip, dx = x;
            return Place(dx * c - dy * s, hip + dx * s + dy * c + Drop);
        }
        public float Drop { get { return Cur.Crouch * -Rig.Hip[Kind] * 0.55f + Cur.Sit * -Rig.Hip[Kind] * (Kind >= 5 ? 0.46f : 0.72f); } }
        public PointF Place(float x, float y)
        {
            float c = (float)Math.Cos(Tilt), s = (float)Math.Sin(Tilt), px = x * Turn * U, py = (y - Cur.Hop) * U - HopY;
            return new PointF(X + px * c - py * s, Bottom + px * s + py * c);
        }
        // 手的位置（设计坐标，上半身坐标系）
        public PointF Hand(bool front)
        {
            int k = Kind; float r = Rig.Reach[k], hx = front ? Cur.FX : Cur.BX, hy = front ? Cur.FY : Cur.BY, sx = front ? Rig.ShX[k] : -Rig.ShX[k];
            float x = hx * r, y = Rig.ShY[k] + 2 + hy * r;
            float ex = (front ? 1 : -1) * Rig.EarX[k] + (float)Math.Sin(Cur.HeadTilt) * 6, ey = Rig.HeadY[k] + Cur.HeadDY + 1;
            x += (ex - x) * Cur.Ear; y += (ey - y) * Cur.Ear;
            float dx = x - sx, dy = y - Rig.ShY[k] - 2, d = (float)Math.Sqrt(dx * dx + dy * dy), max = r * 1.18f;
            if (d > max) { x = sx + dx * max / d; y = Rig.ShY[k] + 2 + dy * max / d; }
            return new PointF(x, y);
        }
        public PointF HandWorld(bool front) { var h = Hand(front); return Upper(h.X, h.Y); }
        public float HeadTopY { get { return Bottom - H * 0.98f - HopY + Drop * U; } }
    }

    // 一段剧情：用 yield 一步一步往下演。Cast = 正在演的人；Own = 为这段剧情临时来的客人
    public class Scene
    {
        public string Name; public bool Big, Over, Mine; public float Wait, T; public IEnumerator<float> It; public Action OnEnd;
        public readonly List<Pet> Cast = new List<Pet>(); public readonly List<Pet> Own = new List<Pet>(); public readonly List<Tube> Tubes = new List<Tube>();
    }

    public partial class Sim
    {
        public readonly List<Pet> Pets = new List<Pet>();        // 住在桌面上的
        public readonly List<Pet> Guests = new List<Pet>();      // 来做客的：年兽、财神、妈妈……
        public readonly List<Scene> Scenes = new List<Scene>();
        public int PetLevel = 2;                                 // 0 不要 1 少 2 正常 3 热闹
        public int PetSize = 1;                                  // 0 小 1 正常 2 大
        public bool NianTame;                                    // 年兽被喂熟了，留下来了
        public float PetK { get { return PetSize == 0 ? 0.82f : (PetSize == 2 ? 1.22f : 1f); } }
        public bool Alive(Pet p) { return Pets.Contains(p) || Guests.Contains(p); }
        public bool SceneUses(Tube t) { foreach (var s in Scenes) if (s.Tubes.Contains(t)) return true; return false; }
        public bool BigOn { get { foreach (var s in Scenes) if (s.Big) return true; return false; } }
        public bool SceneOn(string name) { foreach (var s in Scenes) if (s.Name == name) return true; return false; }

        public int WantPets()
        {
            if (PetLevel <= 0) return 0;
            float w = Main.Width / S; int n = w < 1300 ? 3 : (w > 2300 ? 5 : 4);
            return PetLevel == 1 ? 2 : (PetLevel == 3 ? n + 2 : n);
        }
        static readonly int[] Order = { 0, 1, 2, 0, 2, 1, 0 };
        public Pet NewPet(int kind, float x, float bottom) { var p = new Pet(); p.Kind = kind; p.X = x; p.Bottom = bottom; Size(p); p.BlinkIn = RR(1, 4); p.Dir = Rnd.Next(2) == 0 ? -1 : 1; p.Turn = p.Dir; return p; }
        void Size(Pet p) { p.U = S * PetK; p.H = Rig.H[p.Kind] * p.U; p.W = Rig.W[p.Kind] * p.U; }
        public void ApplyPetSize() { foreach (var p in Pets) Size(p); foreach (var p in Guests) Size(p); }
        public void SyncPets()
        {
            if (Grounds.Count == 0) return;
            int want = WantPets(); var normal = Pets.FindAll(p => p.Kind != 3);
            for (int i = normal.Count - 1; i >= want; i--) { LeaveScene(normal[i]); if (held == normal[i]) held = null; Pets.Remove(normal[i]); }
            for (int i = normal.Count; i < want; i++)
            {
                int kind = Order[i % Order.Length]; var p = NewPet(kind, Main.Left + Main.Width * (0.16f + 0.62f * ((i * 0.37f + 0.1f) % 1f)), Main.Top - (60 + i * 130) * S);
                p.Var = i >= 3 ? 1 : 0; Pets.Add(p);
            }
            bool has = Pets.Exists(p => p.Kind == 3);
            if (NianTame && PetLevel > 0 && !has) { var n = NewPet(3, Main.Left + Main.Width * 0.4f, Main.Top - 200 * S); n.Tame = true; Pets.Add(n); }
            else if ((!NianTame || PetLevel <= 0) && has) { foreach (var p in Pets.FindAll(q => q.Kind == 3)) { LeaveScene(p); if (held == p) held = null; Pets.Remove(p); } }
            ApplyPetSize();
        }

        // ================= 剧情的架子 =================
        // 同一时间最多两段，不然桌面上乱哄哄的，看不过来：
        //  · 自己来的：没空位就等着（StepFest、StepIdle 开演前先看 Full）
        //  · 你点的（Mine）：马上来，没空位就请一段自己来的先收场，先收小打小闹的
        //  · 两段都是你点的、或者正演着大场面：排队，一有空位就来
        public const int MaxScenes = 2;
        int Count(Predicate<Scene> f) { int n = 0; foreach (var s in Scenes) if (!s.Over && f(s)) n++; return n; }
        public int Playing { get { return Count(s => true); } }
        bool Full { get { return Playing >= MaxScenes; } }
        bool AllMine { get { return Count(s => s.Mine) >= MaxScenes; } }
        static bool Tiny(Scene s) { return !s.Mine && !s.Big && (s.Name == "捡红包" || s.Name == "拜年" || s.Name == "追着玩" || s.Name == "摔炮" || s.Name == "孔明灯" || s.Name == "点着玩" || s.Name == "扔回去"); }
        void MakeRoom()
        {
            for (int guard = 0; Full && guard < 9; guard++)
            {
                Scene go = null; int best = 9; foreach (var s in Scenes) { if (s.Over) continue; int r = Tiny(s) ? 0 : (s.Mine ? 2 : 1); if (r < best) { best = r; go = s; } }      // 一样要紧的，请先来的那段走
                Finish(go);
            }
            Scenes.RemoveAll(s => s.Over);
        }
        class Wish { public string Name; public Func<bool> Go; public float T, Next; }
        readonly List<Wish> line = new List<Wish>(); bool byHand;
        bool Hand(Func<bool> f) { bool o = byHand; byHand = true; try { return f(); } finally { byHand = o; } }
        // 你点了一段：1 来了  2 排上队了  0 现在来不了
        public int Book(string name, Func<bool> go)
        {
            if (!SceneOn(name) && (BigOn || (AllMine && name != "年兽来了"))) { if (!line.Exists(w => w.Name == name)) { if (line.Count >= 4) return 0; var q = new Wish(); q.Name = name; q.Go = go; line.Add(q); } return 2; }
            return Hand(go) ? 1 : 0;
        }
        void StepLine(float sec)
        {
            if (line.Count == 0) return; foreach (var q in line) q.T += sec;
            var w = line[0]; w.Next -= sec; if (w.Next > 0 || BigOn || (AllMine && w.Name != "年兽来了")) return;
            w.Next = 1; if (Hand(w.Go) || w.T > 150) line.Remove(w);      // 来不了（人都在天上飘着）就过一秒再试
        }
        Scene Begin(string name, bool big, params Pet[] cast)
        {
            MakeRoom(); var sc = new Scene(); sc.Name = name; sc.Big = big; sc.Mine = byHand;
            foreach (var p in cast) Join(sc, p);
            Scenes.Add(sc);
            return sc;
        }
        void Join(Scene sc, Pet p) { if (p == null || p.Scene == sc) return; LeaveScene(p); p.Scene = sc; p.Stop(); p.Do(Act.None); p.Prop = Prop.None; sc.Cast.Add(p); }
        Pet Guest(Scene sc, int kind, float x, float bottom)
        {
            var g = NewPet(kind, x, bottom); g.Scene = sc; g.Free = true; g.State = 1; g.On = MainGround; sc.Cast.Add(g); sc.Own.Add(g); Guests.Add(g);
            return g;
        }
        void LeaveScene(Pet p)
        {
            if (p.Scene == null) return; if (p.State == 3 && Pets.Contains(p)) p.State = 0;
            p.Scene.Cast.Remove(p); p.Scene = null; Reset(p);
        }
        void Reset(Pet p) { p.Do(Act.None); p.Prop = Prop.None; p.Stop(); p.Behind = false; p.Think = RR(0.6f, 2f); }
        void DropCarry(Pet p) { foreach (var t in Tubes) if (t.State == 0 && t.Owner == p) { t.State = 6; t.VY = 0; t.Owner = null; } foreach (var c in Crackers) if (c.Pole == p && c.State != 2) { c.State = 3; c.T = 99; } Crackers.RemoveAll(c => c.Pole == p && c.State == 3); }
        void Finish(Scene sc)
        {
            sc.Over = true;
            foreach (var p in sc.Cast.ToArray()) { DropCarry(p); if (p.Scene == sc) { p.Scene = null; Reset(p); if (p.State == 3 && Pets.Contains(p)) { p.State = 0; p.VX = p.VY = 0; } } }      // 正飘在空中的：撑伞下来
            sc.Cast.Clear();
            foreach (var g in sc.Own) if (Guests.Contains(g)) { g.Leaving = true; g.Scene = null; }
            if (sc.OnEnd != null) { var f = sc.OnEnd; sc.OnEnd = null; f(); }
        }
        public void EndScenes()
        {
            foreach (var s in Scenes.ToArray()) Finish(s);
            line.Clear(); Scenes.Clear(); Guests.Clear(); NoCard(); Tubes.RemoveAll(t => !t.Stay || t.State != 1); TheCart = null; Crackers.RemoveAll(c => c.Pole != null);
        }
        public void EndScene(string name) { foreach (var s in Scenes.ToArray()) if (s.Name == name) Finish(s); Scenes.RemoveAll(s => s.Over); }
        float Sec = 1f / 60;      // 这一帧有多长（秒）：剧情里自己数时间都用它，30 帧和 60 帧才一样快
        void StepScenes(float sec)
        {
            Sec = sec;
            for (int i = 0; i < Scenes.Count; i++)
            {
                var s = Scenes[i]; if (s.Over) continue;
                s.T += sec; s.Wait -= sec; int guard = 0;
                while (s.Wait <= 0 && !s.Over && guard++ < 50)
                {
                    if (!s.It.MoveNext()) { Finish(s); break; }
                    if (s.It.Current <= 0) { s.Wait = 0; break; }
                    s.Wait += s.It.Current;
                }
                if (s.T > 240) Finish(s);      // 保险：再长的剧情也不会卡住
            }
            Scenes.RemoveAll(s => s.Over);
        }
        // 这个人还在演、而且脚踩在地上
        static bool Here(Scene sc, Pet p) { return p.Scene == sc && p.State != 2; }
        IEnumerable<float> WalkTo(Scene sc, Pet p, float x, int gait)
        {
            p.Go(x, gait); float t = 0;
            while (Here(sc, p) && (!p.Arrived || p.State == 0) && t < 25) { if (p.State == 0 && p.Arrived) p.Go(x, gait); t += Sec; yield return 0; }
        }

        // 站着做一会儿动作；ok 不成立了（比如要点的那个被别人先点着了）就马上往下走
        IEnumerable<float> HoldFor(Scene sc, Pet p, float secs, Func<bool> ok) { float t = 0; while (t < secs && Here(sc, p) && ok()) { t += Sec; yield return 0; } }

        // 从窗口上走到边沿跳下去（撑伞），直到落到地上
        IEnumerable<float> ComeDown(Scene sc, Pet p)
        {
            float t = 0;
            while (Here(sc, p) && p.On != MainGround && t < 24)
            {
                if (p.State == 1 && p.On != null && p.Arrived)
                {
                    if (p.On.Ground) yield break;      // 在别的显示器上：不过来了
                    var r = p.On.Rect; bool left = r.Left - 30 * S > Main.Left && (p.X - r.Left < r.Right - p.X || r.Right + 30 * S > Main.Right); if (!left && r.Right + 30 * S > Main.Right && r.Left - 30 * S <= Main.Left) yield break; p.Go(left ? r.Left - 26 * S : r.Right + 26 * S, 1);
                }
                t += Sec; yield return 0;
            }
            while (Here(sc, p) && p.State == 0) yield return 0; if (Here(sc, p)) p.Stop();
        }
        // 拎着孔明灯慢慢飘到窗口顶上
        public bool StartLift(Pet p)
        {
            if (SceneOn("孔明灯")) return false; Ledge best = null; foreach (var l in Active) { if (l.Rect.Width < 200 * S || l.Rect.Top < Main.Top + 130 * S || l.Rect.Top > p.Bottom - 120 * S || Math.Abs(l.Rect.Left + l.Rect.Width / 2f - p.X) > l.Rect.Width / 2f + 500 * S) continue; if (best == null || Rnd.Next(2) == 0) best = l; }
            if (best == null || !OnMain(p)) return false; var sc = Begin("孔明灯", false, p); sc.It = LiftRun(sc, p, best); return true;
        }
        IEnumerator<float> LiftRun(Scene sc, Pet p, Ledge L)
        {
            // 先走到窗口外侧，免得从窗口正中间穿过去
            float side = p.X < L.Rect.Left + L.Rect.Width / 2f ? -1 : 1, gx = side < 0 ? L.Rect.Left - 58 * S : L.Rect.Right + 58 * S; if (gx < Main.Left + 30 * S || gx > Main.Right - 30 * S) gx = p.X;
            foreach (float w in WalkTo(sc, p, gx, 0)) yield return w; if (!Here(sc, p) || p.State != 1) yield break;
            p.Do(Act.Pull); yield return .6f; if (!Here(sc, p)) yield break; p.Prop = Prop.Sky; p.PropT = 0; p.Do(Act.Hang); p.HappyT = 9; yield return 1f; if (!Here(sc, p) || p.State != 1) yield break;
            p.State = 3; p.On = null; float t = 0, sway = R01() * 6, x0 = p.X, vy = 0;
            while (p.Scene == sc && p.State == 3 && t < 30)
            {
                t += Sec; float f = Sec * 60, top = L.Rect.Top - 34 * S; if (!Active.Contains(L)) break; bool up = p.Bottom > top; vy += ((up ? -1.5f * S : 0) - vy) * Math.Min(1, .04f * f); p.Bottom += vy * f; p.Tilt = (float)Math.Sin(t * 1.4f + sway) * .08f;
                if (up) p.X = x0 + (float)Math.Sin(t * 1.1f + sway) * 5 * S; else { x0 = p.X; p.X += -side * 1.1f * S * f; p.Dir = side < 0 ? 1 : -1; if (side < 0 ? p.X > L.Rect.Left + 46 * S : p.X < L.Rect.Right - 46 * S) break; }
                yield return 0;
            }
            if (p.State == 3) { p.State = 0; p.VY = 0; p.VX = 0; } if (p.Prop == Prop.Sky) { p.Prop = Prop.None; var sky = new Fly(); sky.Kind = 4; sky.X = p.X; sky.Y = p.Bottom - p.H * 1.5f; sky.Life = 9; Flies.Add(sky); p.LookAt(sky.X, sky.Y - 300 * S, 3); } p.Do(Act.Wave, 1.6f); yield return 1.4f;
        }

        // ================= 找人 =================
        public bool OnMain(Pet p) { return p.On == MainGround; }
        List<Pet> FreePets(bool groundOnly)
        {
            var o = new List<Pet>();
            foreach (var p in Pets) if (p.Scene == null && p.State == 1 && p.Fluff <= 0 && p.Soot <= 0 && (!groundOnly || OnMain(p)) && Main.Contains((int)p.X, Main.Top + 10)) o.Add(p);
            return o;
        }
        Pet Nearest(List<Pet> list, float x, Func<Pet, bool> ok)
        {
            Pet b = null; float bd = float.MaxValue;
            foreach (var p in list) { float d = Math.Abs(p.X - x); if (d < bd && ok(p)) { bd = d; b = p; } }
            return b;
        }

        // ================= 对声音、鼠标的反应 =================
        // 附近突然一响：小人吓一跳
        public void Noise(float x, float y, float r)
        {
            for (int k = 0; k < 2; k++)
                foreach (var p in k == 0 ? Pets : Guests)
                {
                    if (p.State != 1 || p.Kind == 4 || p.Kind == 8) continue;
                    float d2 = D2(x, y, p.X, p.Bottom - p.H * 0.5f); if (d2 > r * r) continue;
                    if (p.HopY <= 0 && p.StillT <= 0) { p.HopV = RR(1.8f, 2.8f) * p.U; p.HopY = 0.01f; p.StillT = 0.9f; }
                    if (p.Scene == null && p.Act != Act.Ears) { p.Stop(); p.Do(Act.Ears, 0.9f); p.LookAt(x, y, 1.5f); p.Think = 1.3f; }
                }
        }

        bool HitByPopper(Popper b, float px, float py)
        {
            for (int k = 0; k < 2; k++)
                foreach (var p in k == 0 ? Guests : Pets)
                {
                    if (p.State == 2 || p.Ghost || (b.Owner == p && b.Age < 20) || p.State == 3) continue;
                    if (SegD2(px, py, b.X, b.Y, p.X, p.Bottom - p.H * 0.5f) > p.H * p.H * 0.16f) continue;
                    PopAt(b.X, b.Y, 1.2f); p.HopV = 3.4f * p.U; p.HopY = 0.01f; p.StillT = 0.6f; p.AlarmT = 0.5f; p.Face(b.X);
                    if (p.State == 0) { p.VX += b.VX * 0.3f; p.Umb = false; p.SpinV = b.VX * 0.004f / S; return true; }
                    if (p.Kind == 3 && !p.Tame) nianScared = Math.Max(nianScared, 1);
                    else if (b.Owner == null && p.Scene == null && p.RevengeT < 0) { p.Angry = 1; p.RevengeT = 0.8f; }     // 你扔的：等着，它要扔回来
                    return true;
                }
            foreach (var c in Crackers)
            {
                if (c.State != 0 || !c.Vis) continue;
                var a = c.At(0); var e = c.FuseTip(S);
                if (SegD2(a.X, a.Y, e.X, e.Y, b.X, b.Y) < 15 * 15 * S * S) { PopAt(b.X, b.Y, 1); LightCracker(c); return true; }    // 砸中挂着的鞭炮：点着了
            }
            foreach (var t in Tubes) if (t.State == 1 && D2(b.X, b.Y, t.X, t.Y - 18 * S) < 20 * 20 * S * S) { PopAt(b.X, b.Y, 1); LightTube(t); return true; }
            foreach (var t in Toys) if (t.State == 1 && D2(b.X, b.Y, t.X, t.Y - 14 * S) < 18 * 18 * S * S) { PopAt(b.X, b.Y, 1); LightToy(t); return true; }
            return false;
        }

        // 扔一个摔炮过去。screen = 朝“屏幕外面”扔（扔回给你）
        public Popper ThrowPopper(Pet p, float tx, float ty, bool screen)
        {
            var h = p.HandWorld(true); var b = new Popper(); b.X = h.X; b.Y = h.Y; b.Owner = p;
            float g = G * 0.8f, d = Math.Abs(tx - b.X), t = Clamp(d / (9f * S), 16, 46);
            b.VX = (tx - b.X) / t; b.VY = (ty - b.Y) / t - 0.5f * g * t; if (screen) b.ScreenAge = t;
            Poppers.Add(b);
            return b;
        }

        static readonly Lines KidLines = new Lines(new[] { "新年好！", "过年好呀", "恭喜发财！", "红包拿来～", "放烟花去！", "吃饺子啦", "过年啦！" }, new[] { "Happy New Year!", "Good luck this year!", "May you prosper!", "Red packet, please~", "Let’s light fireworks!", "Dumplings!", "It’s New Year!" });
        static readonly Lines SheepLines = new Lines(new[] { "咩～", "咩咩！", "羊年大吉", "喜气羊羊", "咩～新年好" }, new[] { "Baa~", "Baa baa!", "It’s my year!", "Have a wool-derful year!", "Baa~ Happy New Year" });
        public void PetClicked(Pet p)
        {
            if (p.ClickT < 0.75f) p.Clicks++; else p.Clicks = 1;
            p.ClickT = 0;
            if (p.State == 0 && p.On == null) { Ledge L; float s = SurfaceUnder(p.X, p.Bottom - 6 * S, out L); if (L != null && s - p.Bottom < 8 * S) { p.State = 1; p.On = L; p.Bottom = s; p.VY = 0; p.VX = 0; } }
            p.HopV = 2.6f * p.U; p.HopY = 0.01f; p.HappyT = 1.6f; p.Think = 2f; p.Tilt = 0;
            if (p.Kind == 0 && p.Clicks >= 3 && p.FluffT <= 0)     // 连点三下：炸成一团毛球
            {
                p.Clicks = 0; p.FluffT = 3.2f; Say(p, Lang.T("咩——！", "BAAA!"), 1.2f); Sound(4);
                for (int i = 0; i < 26; i++) { double a = Rnd.NextDouble() * 6.28; float v = RR(2, 6) * S; AddBit(4, p.X, p.Bottom - p.H * 0.45f, (float)Math.Cos(a) * v, (float)Math.Sin(a) * v - S); }
                return;
            }
            if (p.Kind == 0) { Say(p, SheepLines[Rnd.Next(SheepLines.Length)], 1.7f); Sound(4); p.Do(Act.Wave, 1.2f); }
            else if (p.Kind == 3) { Say(p, Rnd.Next(2) == 0 ? Lang.T("嗷呜～", "Rawr~") : Lang.T("还有饺子吗？", "Any dumplings left?"), 1.8f); Hearts(p.X, p.Bottom - p.H, 3); p.Do(Act.Wave, 1.4f); }
            else { Say(p, KidLines[Rnd.Next(KidLines.Length)], 1.8f); p.Do(Rnd.Next(2) == 0 ? Act.Bow : Act.Wave, 1.5f); }
        }

        // ================= 每帧 =================
        void StepPets(float dt)
        {
            float sec = dt / 60f;
            StepScenes(sec);
            foreach (var p in Pets) { StepPet(p, dt); if (p.Scene == null) StepIdle(p, sec); }
            for (int i = Guests.Count - 1; i >= 0; i--)
            {
                var g = Guests[i]; StepPet(g, dt);
                if (g.Leaving)
                {
                    if (g.State == 3) { g.X -= 4 * S * dt; g.Bottom -= 1 * S * dt; }
                    else if (g.State == 1 && g.Arrived) { g.Prop = Prop.None; g.Go(g.X < Main.Left + Main.Width / 2 ? Main.Left - 120 * S : Main.Right + 120 * S, 1); }
                    if (g.X < Main.Left - 100 * S || g.X > Main.Right + 100 * S || !OnSomeScreen(Clamp(g.X, Main.Left, Main.Right - 1), g.Bottom - 5)) Guests.RemoveAt(i);
                }
            }
            // 站得太挤就挪开一点（剧情里不管）
            for (int i = 0; i < Pets.Count; i++)
                for (int j = i + 1; j < Pets.Count; j++)
                {
                    var a = Pets[i]; var b = Pets[j];
                    if (a.State != 1 || b.State != 1 || a.On != b.On || a.Scene != null || b.Scene != null || !a.Arrived || !b.Arrived) continue;
                    float d = b.X - a.X, need = (a.W + b.W) * 0.42f; if (Math.Abs(d) >= need) continue;
                    float push = (need - Math.Abs(d)) * 0.02f * dt * (d >= 0 ? 1 : -1); Slide(a, -push); Slide(b, push);
                }
        }
        void Slide(Pet p, float dx) { if (p.On == null) return; float nx = p.X + dx; if (p.On.In(p.On.Idx(nx - 14 * S)) && p.On.In(p.On.Idx(nx + 14 * S))) p.X = nx; }

        static readonly Pose HeldPose = MakeHeld();
        static Pose MakeHeld() { var o = Pose.Rest; o.FX = 1.25f; o.FY = -.75f; o.BX = -1.25f; o.BY = -.75f; return o; }

        void StepPet(Pet p, float dt)
        {
            float sec = dt / 60f, u = p.U;
            p.ActT += sec; p.PropT += sec; p.ClickT += sec; p.LookT -= sec; p.HappyT -= sec; p.StillT -= sec; p.AlarmT -= sec; p.TalkT -= sec;
            p.Angry = Math.Max(0, p.Angry - sec * 0.28f); p.Sweat = Math.Max(0, p.Sweat - sec * 0.5f); if (p.Soot > 0 && (p.Scene == null || p.Scene.Name != "放烟花")) p.Soot = Math.Max(0, p.Soot - sec * 0.7f); p.Sq *= 1 - 0.13f * dt; if (p.Sq < 0.01f) p.Sq = 0;
            if (p.ActLen > 0 && p.ActT >= p.ActLen) p.Do(Act.None);
            p.BlinkIn -= sec; if (p.BlinkIn <= 0) { p.Blink = 0.13f; p.BlinkIn = R01() < 0.15f ? 0.25f : RR(1.8f, 5f); } p.Blink -= sec;
            if (p.FluffT > 0)
            {
                p.FluffT -= sec; p.Fluff += ((p.FluffT > 0.7f ? 1 : 0) - p.Fluff) * 0.25f * dt; if (p.FluffT < 0.8f && p.Act != Act.Shake) p.Do(Act.Shake, 0.7f);
                if (p.FluffT <= 0) { p.Fluff = 0; p.FluffT = 0; }
            }
            if (p.Behind && p.Arrived && p.State == 1 && Math.Abs(p.X - TableX) < 60 * S) { p.HopV = 0; p.HopY += (Math.Max(0, 88 * S - p.H) - p.HopY) * Math.Min(1, .16f * dt); }      // 坐在桌子后面：垫高了才看得见
            else if (p.HopV != 0 || p.HopY > 0) { p.HopV -= 0.34f * u * dt; p.HopY += p.HopV * dt; if (p.HopY <= 0) { p.HopY = 0; if (p.HopV < -1.2f * u) p.Sq = Math.Max(p.Sq, 0.5f); p.HopV = 0; } }
            float ox = p.X, oy = p.Bottom;

            if (p.State == 2) { p.HeldT += sec; p.Walk += 0.32f * dt; p.WalkAmp += (0.8f - p.WalkAmp) * 0.1f * dt; p.Umb = false; }
            else if (p.State == 0) StepAir(p, dt);
            else if (p.State == 1) StepGround(p, dt);

            // 围巾、铃铛、小辫子跟着甩
            float mv = p.State == 2 ? p.VX : (p.X - ox) / Math.Max(0.2f, dt);
            p.SwayV += (Clamp(-mv * 0.10f / S, -0.9f, 0.9f) - p.Sway) * 0.06f * dt; p.SwayV *= 1 - 0.14f * dt; p.Sway += p.SwayV * dt;
            p.Turn += (p.Dir - p.Turn) * Math.Min(1, 0.30f * dt);

            if (p.Prop == Prop.Sparkler)       // 仙女棒：手里一直冒小火星
            {
                var h = p.HandWorld(true); float hx = h.X + p.Dir * 5 * u, hy = h.Y - 15 * u + Math.Min(12, p.PropT * 2.2f) * u;
                for (int i = 0; i < 2; i++) if (R01() < 0.8f * dt) { double a = Rnd.NextDouble() * 6.28; float v = RR(1.2f, 3.2f) * S; AddEmber(2, hx, hy, (float)Math.Cos(a) * v, (float)Math.Sin(a) * v, RR(0.10f, 0.28f), RR(0.9f, 1.6f) * S, 0xFFF3CF, 0xFFB347, 0.9f, 0.05f * S); }
                if (p.PropT > 5.2f) { p.Prop = Prop.None; if (p.Act == Act.Sparkler) p.Do(Act.None); AddPuff(hx, hy, 4 * S, 0.3f); }
            }
            Pose tgt = p.State == 2 ? HeldPose : PoseOf(p); Gaze(p, ref tgt);
            float k = p.Act == Act.Shake || p.Act == Act.Throw || p.Act == Act.Poke || p.Act == Act.Flinch ? 0.5f : 0.24f;
            p.Cur.Mix(ref tgt, Math.Min(1, k * dt), Math.Min(1, 0.16f * dt));
        }

        void StepAir(Pet p, float dt)
        {
            Ledge L; float prev = p.Bottom, s0 = SurfaceUnder(p.X, p.Bottom - 4 * S, out L); p.Air = L == null ? 0 : Math.Max(0, s0 - p.Bottom);
            if (!p.Umb && p.VY > 1.2f * S && p.Air > 80 * S) { p.Umb = true; p.UmbT = 0; p.SpinV = 0; }
            if (p.Umb)
            {
                p.UmbT += dt / 60f; float fall = 2.3f * S * Clamp(ScreenAt(p.X, p.Bottom).Height / (1080f * S), 1, 2); p.VY += (fall - p.VY) * 0.09f * dt;      // 屏幕很高时飘快一点
                p.VX = p.VX * (1 - 0.05f * dt) + Wind * 0.02f * S * dt;      // 横着飘会慢慢停下来，再被风带一点
                p.Tilt += ((float)Math.Sin(T * 1.7f + p.Var * 2 + p.Kind) * 0.13f + p.VX * 0.02f / S - NormAngle(p.Tilt)) * 0.08f * dt;
                if (!float.IsNaN(p.Goal) && Math.Abs(p.Goal - p.X) > 8 * S) { p.Dir = p.Goal > p.X ? 1 : -1; p.VX += p.Dir * 0.05f * S * dt; }
            }
            else { p.VY += G * dt; if (p.VY > 24 * S) p.VY = 24 * S; p.VX *= 1 - 0.008f * dt; p.Tilt += p.SpinV * dt; if (Math.Abs(p.SpinV) < 0.001f) p.Tilt *= 1 - 0.08f * dt; }
            p.X += p.VX * dt; p.Bottom += p.VY * dt;
            if (p.X < VS.Left + 12 * S) { p.X = VS.Left + 12 * S; p.VX = Math.Abs(p.VX) * 0.5f; } if (p.X > VS.Right - 12 * S) { p.X = VS.Right - 12 * S; p.VX = -Math.Abs(p.VX) * 0.5f; }
            p.Walk += 0.12f * dt; p.WalkAmp += (0.3f - p.WalkAmp) * 0.1f * dt;
            if (p.VY <= 0) return;
            float s = SurfaceUnder(p.X, Math.Min(prev, p.Bottom) - 4 * S, out L), floor = FloorAt(p.X, prev - 2 * S);
            if (L == null && p.Bottom >= floor) { L = GroundAt(p.X, prev - 2 * S); s = floor; if (L != null) p.X = Clamp(p.X, L.Rect.Left + 14 * S, L.Rect.Right - 14 * S); }
            if (L == null || p.Bottom < s) return;
            if (p.Umb) { var f = AddFx(2, p.X, s - p.H * 1.35f, 26 * p.U, 0.8f); if (f != null) { f.VX = 0; f.Color = p.Var; } }
            for (int i = 0; i < 3; i++) { var d = AddPuff(p.X + RR(-10, 10) * S, s - 2 * S, 5 * S, 0.22f); if (d != null) { d.VY *= 0.3f; d.VX = RR(-1, 1) * S; } }
            p.Bottom = s; p.State = 1; p.On = L; p.Sq = Clamp(p.VY / (7 * S), 0.35f, 1f); p.VX = p.VY = 0; p.Umb = false; p.SpinV = 0; p.Tilt = 0; p.Air = 0; p.Speed = 0;
            if (L.Any) { float got = TakeScraps(L, p.X, 14 * S, 2 * S); for (int i = 0; i < Math.Min(9, got / (6 * S * S)); i++) AddBit(0, p.X + RR(-12, 12) * S, s - 3 * S, RR(-3, 3) * S, -RR(1.5f, 4) * S); }
            if (p.Scene == null) p.Think = RR(0.6f, 1.6f);
        }

        void StepGround(Pet p, float dt)
        {
            if (p.On == null) { p.State = 0; p.VY = 0; p.VX = 0; return; }
            float want = 0; int dir = 0;
            if (!p.Arrived)
            {
                float d = p.Goal - p.X; dir = d >= 0 ? 1 : -1; if (p.Gait != 3) p.Dir = dir;
                want = Math.Min(p.GoSpeed * p.U, Math.Abs(d) * 0.13f + 0.25f * p.U);
                if (Math.Abs(d) <= Math.Max(0.6f, p.Speed * dt)) { p.X = p.Goal; p.Stop(); want = 0; dir = 0; }
            }
            p.Speed += (want - p.Speed) * Math.Min(1, (want > p.Speed ? 0.12f : 0.3f) * dt); if (p.Speed < 0.02f) p.Speed = 0;
            if (dir != 0)
            {
                p.X += dir * p.Speed * dt; p.Walk += p.Speed / p.U / (p.Kind == 3 ? 7.5f : 4.6f) * dt * (p.Gait == 3 ? -1 : 1);
                if (p.Gait == 1 && p.On != null && p.On.Any && p.On.In(p.On.Idx(p.X)) && p.On.H[p.On.Idx(p.X)] > 1.2f * S && R01() < 0.12f * dt)      // 跑过碎红：带起几片
                { TakeScraps(p.On, p.X, 6 * S, 1f * S); AddBit(0, p.X, p.Bottom - 2 * S, -dir * RR(0.3f, 1.6f) * S, -RR(1.5f, 3.2f) * S); }
            }
            p.WalkAmp += ((dir != 0 && p.Speed > 0.1f * p.U ? 1 : 0) - p.WalkAmp) * Math.Min(1, 0.2f * dt);
            var L = p.On;
            if (L.Ground) { if (!p.Free) p.X = Clamp(p.X, L.Rect.Left + 14 * S, L.Rect.Right - 14 * S); }
            if (!L.Ground && L.Rect.Top > FloorAt(p.X, p.Bottom - p.H) + 2 * S) { var g0 = GroundAt(p.X, p.Bottom - p.H); if (g0 != null) { p.On = L = g0; p.Stop(); } }      // 窗口被拖到任务栏下面去了：改站到任务栏上
            if (!L.Ground && (p.X < VS.Left + 10 * S || p.X > VS.Right - 10 * S)) { p.Stop(); p.X = Clamp(p.X, VS.Left + 12 * S, VS.Right - 12 * S); p.Dir = p.X < VS.Left + VS.Width / 2 ? 1 : -1; }      // 窗口有一半在屏幕外：别跟出去
            int idx = L.Idx(p.X);
            if (!L.Ground && (!L.In(idx) || !L.Vis[idx])) { p.On = null; p.State = 0; p.VX = p.Dir * 1.2f * S; p.VY = -0.6f * S; return; }     // 走出窗口边，或者窗口被挡住：跳下去，撑伞
            float y = L.Rect.Top - (L.In(idx) ? L.H[idx] * 0.35f : 0); p.Bottom += (y - p.Bottom) * Math.Min(1, 0.4f * dt); if (Math.Abs(y - p.Bottom) < 0.3f) p.Bottom = y;
        }

        // 眼睛看哪儿：指定的地方 → 刚炸开的烟花 → 鼠标 → 随便看看
        void Gaze(Pet p, ref Pose t)
        {
            float hx = p.X, hy = p.Bottom - p.H * 0.7f; PointF q; bool any = true;
            if (p.LookT > 0) q = p.LookP;
            else if (T - LastBurstT < 1.6f && p.Act != Act.Ears && p.Act != Act.Peek) q = LastBurst;
            else if (Play && D2(Cursor.X, Cursor.Y, hx, hy) < 300 * 300 * S * S) q = Cursor;
            else { q = PointF.Empty; any = false; }
            if (any) { float dx = (q.X - hx) * p.Dir, dy = q.Y - hy, d = (float)Math.Sqrt(dx * dx + dy * dy) + 1; float m = Math.Min(1, d / (70 * S)); t.LookX = dx / d * m; t.LookY = dy / d * m; }
            else { t.LookX += (float)Math.Sin(T * 0.45f + p.Kind * 2 + p.Var) * 0.35f; }
        }

        // 每个动作的姿势。t = 这个动作做了多久
        static float Bump(float t, float a, float b) { return t < a || t > b ? 0 : (float)Math.Sin((t - a) / (b - a) * Math.PI); }
        Pose PoseOf(Pet p)
        {
            var o = Pose.Rest; float t = p.ActT, w = (float)Math.Sin(p.Walk), run = p.Gait == 1 ? 1 : 0, amp = p.WalkAmp, sn = (float)Math.Sin(t * 9);
            o.FY += (float)Math.Sin(T * 2.1f + p.Kind) * 0.03f; o.HeadDY = (float)Math.Sin(T * 2.1f + p.Kind) * 0.35f;
            if (p.State == 0) { if (p.Umb) { o.FX = 1.38f; o.FY = -.72f; o.BX = -.95f; o.BY = .1f + (float)Math.Sin(T * 3) * .15f; } else { o.FX = 1.25f; o.FY = -.85f; o.BX = -1.25f; o.BY = -.85f; } return o; }
            if (amp > 0.05f)      // 走路摆手，跑起来幅度大、身子往前倾
            {
                float sw = (0.38f + 0.35f * run) * amp; o.FX += w * sw; o.BX -= w * sw; o.FY -= Math.Abs(w) * 0.12f * amp + run * 0.35f * amp; o.BY -= Math.Abs(w) * 0.12f * amp + run * 0.35f * amp;
                o.Lean = p.Gait == 3 ? -0.05f : (0.04f + 0.13f * run) * amp; o.HeadTilt = (float)Math.Cos(p.Walk) * 0.03f * amp;
            }
            switch (p.Act)
            {
                case Act.Think: o.FX = .42f; o.FY = -.42f; o.BX = .1f; o.BY = .5f; o.HeadTilt = .13f; o.LookY = -.6f; break;
                case Act.Pull: o.FX = -.55f; o.FY = .35f + (float)Math.Sin(t * 20) * .12f; o.BX = -.9f; o.BY = .4f; o.HeadTilt = -.1f; o.LookX = -.7f; o.Lean = -.05f; break;
                case Act.Carry: o.FX = 1.05f; o.FY = .5f; o.BX = .55f; o.BY = .6f; o.Lean = -.09f + o.Lean * 0.3f; break;
                case Act.Put: { float k = Smooth(t / .3f); o.FX = 1.05f + .2f * k; o.FY = .5f - .02f * k; o.BX = .65f + .25f * k; o.BY = .6f; o.Crouch = k; o.Lean = .16f * k; break; }
                case Act.Hold: o.FX = .95f; o.FY = -.05f; break;
                case Act.Light: { float k = Smooth(t / .45f); o.FX = .7f + .75f * k; o.FY = .1f + (float)Math.Sin(t * 26) * .03f; o.BX = -.95f; o.BY = -.05f; o.Lean = -.26f * k; o.HeadTilt = -.16f * k; o.Crouch = .28f * k; o.LookX = .8f; break; }
                case Act.Poke: o.FX = .25f; o.FY = -.1f; o.BX = -.4f; o.BY = -.1f; o.Lean = -.3f; o.HeadTilt = -.1f; o.Crouch = .1f; break;
                case Act.Ears: o.Ear = 1; o.Crouch = .22f; o.Lean = o.Lean * .5f - .05f; break;
                case Act.LookUp: o.HeadTilt = -.2f; o.LookY = -1; o.FX = .5f; o.FY = .55f; o.BX = -.5f; o.BY = .55f; o.Lean = -.06f; break;
                case Act.Clap: { float g = Math.Abs((float)Math.Sin(t * 11)) * .32f; o.FX = .62f + g; o.BX = .5f - g; o.FY = o.BY = -.12f; o.HeadTilt = -.15f; o.Hop = Math.Abs((float)Math.Sin(t * 5.5f)) * 1.2f; break; }
                case Act.Cheer: { float h = Math.Abs((float)Math.Sin(t * 6.2f)); o.FX = 1.28f; o.FY = -.98f + .12f * sn; o.BX = -1.28f; o.BY = -.98f - .12f * sn; o.Hop = h * 7; o.HeadTilt = -.1f; break; }
                case Act.Bow: { float b = Math.Max(0, (float)Math.Sin(t * 4.2f)); o.FX = .88f; o.FY = -.02f + .1f * sn; o.BX = .72f; o.BY = .0f + .1f * sn; o.Lean = .26f * b; o.HeadTilt = .12f * b; break; }
                case Act.Peek: o.Lean = .42f; o.Crouch = .35f; o.FX = .55f; o.FY = .85f; o.BX = -.2f; o.BY = .9f; o.HeadTilt = .12f + (float)Math.Sin(t * 5) * .06f; o.LookX = 1; o.LookY = .3f; break;
                case Act.Shake: { float s = (float)Math.Sin(t * 40); o.Lean = s * .16f; o.HeadTilt = -s * .22f; o.FX = .8f; o.BX = -.8f; o.FY = o.BY = .4f + s * .15f; break; }
                case Act.Laugh: o.FX = 1.25f; o.FY = -.15f; o.BX = .2f; o.BY = .45f; o.Lean = -.14f; o.HeadTilt = -.12f + (float)Math.Sin(t * 14) * .05f; o.Hop = Math.Abs((float)Math.Sin(t * 10)) * 1.8f; break;
                case Act.Throw: if (t < .26f) { o.FX = -.85f; o.FY = -.85f; o.BX = .8f; o.BY = -.2f; o.Lean = -.22f; } else { o.FX = 1.2f; o.FY = .0f; o.BX = -.8f; o.BY = .4f; o.Lean = .24f; } break;
                case Act.Pick: if (t < .45f) { o.Crouch = 1; o.Lean = .35f; o.FX = 1f; o.FY = 1f; o.BX = -.2f; o.BY = .9f; } else { o.FX = 1.25f; o.FY = -.9f; o.HeadTilt = -.1f; o.LookY = -.7f; } break;
                case Act.Sparkler: o.FX = 1.42f + .16f * (float)Math.Cos(t * 3.4f); o.FY = -.42f + .26f * (float)Math.Sin(t * 3.4f); o.HeadTilt = .05f * sn; o.LookX = .8f; o.LookY = -.3f; o.Hop = Math.Abs((float)Math.Sin(t * 3.4f)) * 1.2f; break;
                case Act.Lantern: o.FX = .95f + (amp > .05f ? w * .08f : 0); o.FY = .0f; break;
                case Act.Sit: o.Sit = 1; o.FX = .7f; o.FY = .62f; o.BX = -.4f; o.BY = .75f; break;
                case Act.Sleep: o.Sit = 1; o.FX = .4f; o.FY = .7f; o.BX = -.2f; o.BY = .7f; o.HeadTilt = .3f + (float)Math.Sin(T * 1.6f) * .04f; o.HeadDY += 1.5f; break;
                case Act.Eat: { float k = .5f + .5f * (float)Math.Sin(t * 5); o.FX = .85f - .5f * k; o.FY = .25f - .72f * k; o.BX = .5f; o.BY = .4f; o.HeadTilt = .05f * k; break; }
                case Act.Crack: { float k = Bump(t % 1.1f, 0, .55f); o.FX = .75f - .4f * k; o.FY = .45f - .95f * k; o.BX = .45f; o.BY = .55f; o.Sit = 1; break; }
                case Act.Wave: o.FX = 1.32f + .2f * (float)Math.Sin(t * 11); o.FY = -.98f; o.HeadTilt = .08f * (float)Math.Sin(t * 5.5f); break;
                case Act.Refuse: { float s = (float)Math.Sin(t * 10); o.FX = 1.0f + .22f * s; o.BX = .55f + .22f * s; o.FY = o.BY = -.08f; o.HeadTilt = .12f * (float)Math.Sin(t * 7); o.Lean = -.06f; break; }
                case Act.Roar: { float k = Smooth((t - .25f) / .18f); o.FX = 1.1f + .45f * k; o.BX = -1.1f - .45f * k; o.FY = -.3f - .75f * k; o.BY = -.3f - .75f * k; o.Lean = -.16f + .3f * k; o.HeadTilt = k > .5f ? (float)Math.Sin(t * 45) * .03f : -.1f; o.Crouch = .3f * (1 - k); break; }
                case Act.Sneak: o.FX = 1.28f; o.FY = -.02f + w * .1f; o.BX = .75f; o.BY = .06f - w * .1f; o.Lean = .16f; o.Crouch = .22f + .16f * (float)Math.Cos(p.Walk * 2) * amp; o.HeadTilt = -.06f; break;
                case Act.Freeze: o.FX = 1.35f; o.FY = -.95f; o.BX = -1.3f; o.BY = -.05f; o.Lean = -.05f; o.LookX = .9f; o.Hop = 0; break;
                case Act.Pole: o.FX = 1.0f; o.FY = -.35f; o.BX = .5f; o.BY = .28f; o.Lean = -.16f; o.HeadTilt = -.14f; break;
                case Act.Point: o.FX = 1.3f; o.FY = -.3f; o.BX = -.6f; o.BY = .4f; o.Lean = .06f; o.Hop = Math.Abs((float)Math.Sin(t * 8)) * 1.2f; break;
                case Act.Sad: o.HeadTilt = .2f; o.HeadDY += 1.2f; o.FX = .4f; o.FY = .95f; o.BX = -.4f; o.BY = .95f; o.Lean = .06f; o.LookY = .8f; break;
                case Act.Flinch: o.FX = .5f; o.FY = -.5f; o.BX = -.6f; o.BY = -.4f; o.Lean = -.28f; o.HeadTilt = -.12f; break;
                case Act.Sweep: { float s = (float)Math.Sin(t * 5.2f); o.FX = .78f + .2f * s; o.FY = .38f; o.BX = .42f + .12f * s; o.BY = -.08f; o.Lean = .13f + .04f * s; o.LookY = .7f; o.LookX = .5f; break; }
                case Act.Give: o.FX = 1.25f; o.FY = .02f; o.BX = -.4f; o.BY = .6f; o.Lean = .1f; break;
                case Act.Reach: o.FX = 1.3f; o.FY = -.25f; o.BX = .5f; o.BY = .1f; o.Lean = .14f; break;
                case Act.Proud: o.FX = .85f; o.FY = .5f; o.BX = -.85f; o.BY = .5f; o.Lean = -.09f; o.HeadTilt = -.1f; break;
                case Act.Cough: { float b = Bump(t % .8f, 0, .35f); o.FX = .38f; o.FY = -.4f; o.BX = -.2f; o.BY = .5f; o.Lean = .06f + .22f * b; o.HeadTilt = .16f * b; break; }
                case Act.Push: o.FX = 1.12f; o.FY = .05f; o.BX = .82f; o.BY = .16f; o.Lean = .17f + .03f * w * amp; o.HeadTilt = -.1f; break;      // 推车
                case Act.Lift: { float k = Smooth(t / .3f); o.FX = 1.12f; o.FY = .05f - .8f * k; o.BX = .82f; o.BY = .16f - .75f * k; o.Lean = .17f - .1f * k; o.HeadTilt = -.12f; break; }      // 把车把往上一掀
                case Act.Hang: o.FX = .75f; o.FY = -1.05f; o.BX = -.2f; o.BY = -1.05f; o.LookY = -.5f; break;
                case Act.Boom: o.FX = .75f; o.FY = .1f; o.BX = -.75f; o.BY = .1f; o.Lean = -.04f; break;      // 被熏黑，愣在原地
            }
            return o;
        }

        // ================= 平时自己找事做 =================
        void StepIdle(Pet p, float sec)
        {
            if (p.State != 1) return;
            if (p.RevengeT >= 0) { p.RevengeT -= sec; if (p.RevengeT < 0) { if (Full && !Scenes.Exists(Tiny)) p.RevengeT = .3f; else StartRevenge(p); return; } }      // 正演着两段正经的：等一下再扔
            // 天上放烟花：停下来看，拍手、跳
            if (T - LastBurstT < 1.2f && p.Act != Act.Ears && p.Act != Act.LookUp && p.Act != Act.Clap && p.Act != Act.Cheer && p.Prop == Prop.None && Math.Abs(LastBurst.X - p.X) < 900 * S)
            {
                p.Stop(); p.Face(LastBurst.X); int r = Rnd.Next(5); p.Do(r < 2 ? Act.LookUp : (r < 4 ? Act.Clap : Act.Cheer), RR(1.5f, 2.6f)); p.HappyT = 2.5f; p.Think = Math.Max(p.Think, 1.8f);
            }
            p.Think -= sec; if (p.Think > 0 || !p.Arrived) return;
            p.Think = RR(1.6f, 4.5f);
            bool room = !Full && !lineUp && line.Count == 0; if (p.Kind != 3 && room && PickNearPacket(p)) return;
            float roll = R01(); var L = p.On; float lo = Math.Max(VS.Left, L.Rect.Left) + 26 * S, hi = Math.Min(VS.Right, L.Rect.Right) - 26 * S;
            if (L == MainGround) hi = Math.Min(hi, Math.Max(lo + 100 * S, TableX - 92 * S));       // 平时不挡着饭桌
            if (p.Act == Act.Sit) { if (roll < 0.45f) { p.Do(Act.None); } return; }
            if (hi - lo < 40 * S) { p.Do(Act.Wave, 1.2f); return; }
            Pet friend = null;
            if (room) foreach (var q in Pets) if (q != p && q.Scene == null && q.State == 1 && q.On == p.On && q.Prop == Prop.None && Math.Abs(q.X - p.X) < 420 * S && q.Kind != 3) { friend = q; break; }
            if (p.Kind != 3 && !L.Ground && roll > 0.93f) { p.Prop = Prop.None; p.Do(Act.None); p.Go(p.X - L.Rect.Left < L.Rect.Right - p.X ? L.Rect.Left - 26 * S : L.Rect.Right + 26 * S, 0); return; }      // 跳下去，撑伞
            if (p.Kind != 3 && L == MainGround && roll > 0.93f && room && !BigOn && (showed || T > 60) && StartLift(p)) return;
            if (roll < 0.34f) { p.Prop = p.Prop == Prop.Lantern ? Prop.None : p.Prop; p.Do(Act.None); p.Go(Clamp(p.X + Sgn() * RR(60, 330) * S, lo, hi), 0); }
            else if (roll < 0.44f && p.Kind != 3) { p.Prop = Prop.Sparkler; p.PropT = 0; p.Do(Act.Sparkler, 5.2f); p.Think = 5.6f; }
            else if (roll < 0.55f && p.Kind != 3) { p.Prop = Prop.Lantern; p.PropT = 0; p.Do(Act.Lantern); p.Go(Clamp(p.X + Sgn() * RR(150, 460) * S, lo, hi), 0); p.Think = 0.5f; }
            else if (roll < 0.68f && friend != null) StartGreet(p, friend);
            else if (roll < 0.76f && friend != null) StartChase(p, friend);
            else if (roll < 0.84f && friend != null && p.Kind != 0 && p.Kind != 3) StartPrank(p, friend);
            else if (roll < 0.92f) { p.Prop = Prop.None; p.Do(Act.Sit); p.Think = RR(4, 9); }
            else if (p.Kind == 0) { p.HopV = 2.4f * p.U; p.HopY = 0.01f; p.HappyT = 1.5f; if (p.TalkT <= 0) { Say(p, Lang.T("咩～", "Baa~"), 1.2f); p.TalkT = 40; } }
            else p.Do(Act.Wave, 1.2f);
            if (p.Act != Act.Lantern && p.Prop == Prop.Lantern) p.Prop = Prop.None;
        }

        // 互相拱手拜年
        void StartGreet(Pet a, Pet b) { var sc = Begin("拜年", false, a, b); sc.It = GreetRun(sc, a, b); }
        IEnumerator<float> GreetRun(Scene sc, Pet a, Pet b)
        {
            b.Face(a.X); b.LookAt(a.X, a.Bottom - a.H * .7f, 2); float side = a.X < b.X ? -1 : 1;
            foreach (float w in WalkTo(sc, a, b.X + side * 40 * a.U, 0)) yield return w;
            if (!Here(sc, a) || !Here(sc, b)) yield break;
            a.Face(b.X); b.Face(a.X); yield return .25f;
            a.Do(Act.Bow); if (Rnd.Next(3) > 0) Say(a, a.Kind == 0 ? SheepLines[4] : KidLines[Rnd.Next(3)], 1.6f); yield return .5f;
            if (Here(sc, b)) b.Do(Act.Bow); yield return 1.5f;
            a.HappyT = b.HappyT = 1.5f; if (Rnd.Next(3) == 0) Hearts((a.X + b.X) / 2, a.Bottom - a.H, 2);
        }
        // 追着玩
        void StartChase(Pet a, Pet b) { var sc = Begin("追着玩", false, a, b); sc.It = ChaseRun(sc, a, b); }
        IEnumerator<float> ChaseRun(Scene sc, Pet a, Pet b)
        {
            a.Face(b.X); a.Do(Act.Point, .6f); yield return .5f;
            var L = b.On; if (L == null) yield break;
            float lo = L.Rect.Left + 40 * S, hi = L.Rect.Right - 40 * S; if (L == MainGround) hi = Math.Max(lo + 60 * S, TableX - 100 * S);
            int dir = b.X > a.X ? 1 : -1; b.HopV = 2.4f * b.U; b.HopY = .01f; a.HappyT = b.HappyT = 9;
            for (int lap = 0; lap < 2 + Rnd.Next(2); lap++)
            {
                float tx = Clamp(b.X + dir * RR(160, 330) * S, lo, hi); if (Math.Abs(tx - b.X) < 50 * S) { dir = -dir; tx = Clamp(b.X + dir * RR(200, 330) * S, lo, hi); }
                b.Go(tx, 1); a.Go(tx - dir * 36 * a.U, 1); float t = 0;
                while (t < 6 && Here(sc, a) && Here(sc, b) && !(a.Arrived && b.Arrived)) { t += Sec; yield return 0; }
                if (!Here(sc, a) || !Here(sc, b)) yield break;
                dir = -dir; yield return .12f;
            }
            a.Face(b.X); b.Face(a.X); a.Do(Act.Laugh, 1.2f); b.Do(Act.Laugh, 1.2f); yield return 1.2f;
        }
        // 悄悄往朋友脚边扔个摔炮
        void StartPrank(Pet a, Pet b) { var sc = Begin("摔炮", false, a, b); sc.It = PrankRun(sc, a, b); }
        IEnumerator<float> PrankRun(Scene sc, Pet a, Pet b)
        {
            float side = a.X < b.X ? -1 : 1;
            if (Math.Abs(a.X - b.X) > 190 * S || Math.Abs(a.X - b.X) < 80 * S) foreach (float w in WalkTo(sc, a, b.X + side * 130 * S, 2)) yield return w;
            if (!Here(sc, a) || !Here(sc, b)) yield break;
            a.Face(b.X); a.Prop = Prop.Popper; a.Do(Act.Think); a.HappyT = 1; b.Dir = side > 0 ? -1 : 1; yield return .7f;
            a.Again(Act.Throw, .7f); yield return .3f; a.Prop = Prop.None;
            if (!Here(sc, a) || !Here(sc, b)) yield break;
            ThrowPopper(a, b.X + side * 24 * S, b.Bottom - 2 * S, false); yield return .75f;
            if (!Here(sc, b)) yield break;
            b.Do(Act.Ears, .7f); yield return .7f; b.Face(a.X); b.Angry = 1; b.Do(Act.Point, 1); a.Do(Act.Laugh, 1.6f); yield return 1.1f;
            if (Here(sc, b) && Here(sc, a)) { b.Go(a.X - side * -30 * S, 1); a.Do(Act.None); a.Go(a.X + side * 170 * S, 1); yield return 1.4f; }
        }
        // 你扔中了它：气鼓鼓地扔回来
        void StartRevenge(Pet p) { var sc = Begin("扔回去", false, p); sc.It = RevengeRun(sc, p); }
        IEnumerator<float> RevengeRun(Scene sc, Pet p)
        {
            p.Face(Cursor.X); p.LookAt(Cursor.X, Cursor.Y, 3); p.Do(Act.Point, .6f); yield return .5f;
            p.Prop = Prop.Popper; p.Again(Act.Throw, .8f); yield return .28f; p.Prop = Prop.None;
            if (!Here(sc, p)) yield break;
            Rectangle scr = ScreenAt(p.X, p.Bottom - 5); float tx = Clamp(Cursor.X, scr.Left + 40 * S, scr.Right - 40 * S), ty = Clamp(Cursor.Y, scr.Top + 40 * S, p.Bottom - 60 * S);
            ThrowPopper(p, tx, ty, true); yield return .9f; p.Angry = 0; p.HappyT = 1.6f; p.Do(Act.Proud, 1.1f); yield return 1.1f;
        }
    }
}
