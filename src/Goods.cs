// 除夕桌面 CnyDesk —— 地上散着的烟花爆竹（点一下就放），和送货的小推车。C# 5 语法；不依赖 Windows。
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace CnyDesk
{
    // 地上的一件货。Kind: 0 喷花 1 窜天猴 2 二踢脚 3 地老鼠 4 大盘鞭炮 5 烟花筒（落地以后就变成 Tube）
    // State: 0 从车上蹦出来，还在空中 1 躺在地上等人点 2 引线在烧 3 正在放 4 放完了
    public class Toy
    {
        public int Kind, State, Color, Style; public float X, Y, VX, VY, Rot, VR, T, Kick, Fade = 1, Hover, Wait, Next, Burn, Goal; public bool Bounced;
        public static readonly float[] W = { 9, 6, 6.5f, 9, 13, 9 }, H = { 26, 48, 28, 19, 27, 30 }, Fuse = { .9f, .75f, 1.1f, .55f, .9f, 1.7f };
        // 引线头的位置（设计单位，脚底中点 = 0），k = 烧掉了多少
        public static PointF Tip(int kind, float k)
        {
            switch (kind) { case 0: return new PointF(5 - 4 * k, -28 + 5 * k); case 1: return new PointF(8 - 5 * k, -23 - 2 * k); case 2: return new PointF(11 - 5 * k, -15 + 4 * k); case 3: return new PointF(12 - 5 * k, -15 + 3 * k); default: return new PointF(20 - 7 * k, -5 - 3 * k); }
        }
    }

    // 小推车。X = 车轮中间；Gone > 0 = 正在消失
    public class Cart { public float X, Y, Wheel, Tilt, TiltWant, Hop, HopV, Gone; public readonly List<Toy> Load = new List<Toy>(); public Pet Who; }

    public partial class Sim
    {
        public int Stock = 2;                      // 地上的烟花：0 不要 1 少 2 正常 3 多
        public readonly List<Toy> Toys = new List<Toy>();
        public Cart TheCart; public static readonly object CartTok = new object();
        float tCart = 4, tPlay = 15; Rectangle goodsOn; float wave = -1;

        float ToyU { get { return S * PetK; } }
        float GoodsLo { get { return MainGround.Rect.Left + 46 * S; } }
        float GoodsHi { get { return Math.Max(GoodsLo + 60 * S, ShowTable ? BoxX - 44 * S : MainGround.Rect.Right - 50 * S); } }
        public int WantGoods() { if (Stock <= 0 || MainGround == null) return 0; int n = Stock == 1 ? 4 : (Stock == 2 ? 7 : 12); return Math.Max(2, Math.Min(n, (int)((GoodsHi - GoodsLo) / (58 * ToyU)))); }
        public int GoodsLeft() { int n = 0; foreach (var t in Toys) if (t.State <= 1) n++; foreach (var t in Tubes) if (t.Stay && t.State == 1) n++; return n; }
        public void SetStock(int v)
        {
            if (v > Stock) tCart = Math.Min(tCart, 2.5f); Stock = v; if (v > 0) return;
            EndScene("送年货"); foreach (var t in Toys) if (t.State <= 1) { t.State = 4; t.Fade = .8f; t.T = 9; } foreach (var t in Tubes) if (t.Stay && t.State == 1) { t.State = 4; t.T = 9; }
        }

        // ================= 点着 =================
        public void LightToy(Toy t) { if (t.State != 1) return; t.State = 2; t.T = 0; t.Wait = 0; t.Rot = 0; var p = Toy.Tip(t.Kind, 0); Spark(t.X + p.X * ToyU, t.Y + p.Y * ToyU, 6 * S, 0); }
        // 零点：地上剩下的也一起放掉（刚从车上蹦出来、还没落地的也算）
        void LightAllGoods(float within) { foreach (var t in Toys) if (t.State <= 1) t.Wait = RR(.3f, within); foreach (var t in Tubes) if (t.Stay && t.State == 1) t.Wait = RR(.3f, within); }
        public Toy ToyAt(PointF p)
        {
            Toy best = null; float bd = 1e9f, u = ToyU;
            foreach (var t in Toys) { if (t.State != 1) continue; float dx = Math.Abs(p.X - t.X); if (dx > Math.Max(13 * S, (Toy.W[t.Kind] + 3) * u) || p.Y > t.Y + 3 * S || p.Y < t.Y - (Toy.H[t.Kind] + 5) * u || dx >= bd) continue; bd = dx; best = t; }
            return best;
        }
        bool CartHit(PointF p) { var c = TheCart; return c != null && c.Gone <= 0 && Math.Abs(p.X - c.X) < 34 * ToyU && p.Y < c.Y && p.Y > c.Y - 62 * ToyU; }
        // 车上的东西颠出来一件，落到 x
        void Toss(Cart c, Toy t, float x)
        {
            float u = ToyU, g = .34f * S, vy = RR(5.2f, 6.8f) * S; t.State = 0; t.T = 0; t.Bounced = false; t.X = c.X + RR(-10, 14) * u; t.Y = c.Y - RR(38, 46) * u; float h = Math.Max(1, c.Y - t.Y), n = (vy + (float)Math.Sqrt(vy * vy + 2 * g * h)) / g;
            t.VY = -vy; t.VX = (x - t.X) / n; t.VR = Clamp(t.VX * .03f / S, -.16f, .16f) + RR(-.04f, .04f); c.HopV = 2.2f * u; c.Hop = Math.Max(c.Hop, .01f); Toys.Add(t);
        }
        void TossNext(Cart c, float x) { if (c.Load.Count == 0) return; var t = c.Load[c.Load.Count - 1]; c.Load.RemoveAt(c.Load.Count - 1); Toss(c, t, x); }
        // 每件货落在哪：离已有的东西越远越好，看着才散
        List<float> Spots(int n)
        {
            float lo = GoodsLo, hi = GoodsHi; var taken = new List<float>(); var o = new List<float>(); foreach (var t in Toys) if (t.State <= 2) taken.Add(t.X); foreach (var t in Tubes) if (t.State != 0) taken.Add(t.X);
            for (int i = 0; i < n; i++)
            {
                float best = RR(lo, hi), bd = -1; for (int k = 0; k < 16; k++) { float x = RR(lo, hi), d = Math.Min(x - lo, hi - x) + 40 * S; foreach (float q in taken) d = Math.Min(d, Math.Abs(q - x)); d = Math.Min(d, 110 * S) + RR(0, 30) * S; if (Blocked(x, 16 * S)) d *= .15f; if (d > bd) { bd = d; best = x; } }
                taken.Add(best); o.Add(best);
            }
            o.Sort(); return o;
        }

        // 啪的一响：旁边的人捂耳朵；年兽在附近就吓跑
        void Loud(float x, float y, float r, bool big)
        {
            Noise(x, y, r); foreach (var g in Guests) if (g.Kind == 3 && !g.Tame && Math.Abs(g.X - x) < 420 * S) nianScared = Math.Max(nianScared, big ? 2 : 1);
        }

        // ================= 推车送货 =================
        static readonly Lines CartLines = new Lines(new[] { "年货到咯～", "让一让，烟花来啦！", "咩～送货上门" }, new[] { "Fireworks delivery~", "Coming through!", "Baa~ special delivery" }), CartBye = new Lines(new[] { "咦？车呢？", "收工！", "点着玩吧～", "下回见～" }, new[] { "Huh? Where’s my cart?", "All done!", "Have fun with these~", "See you next time~" });
        public bool NeedGoods { get { return GoodsLeft() < (Stock > 0 ? WantGoods() : 7) + 4; } }      // 地上还放得下吗
        public bool StartCart()
        {
            if (BigOn || MainGround == null || TheCart != null || SceneOn("送年货") || GoodsHi - GoodsLo < 120 * S) return false;
            int want = Stock > 0 ? WantGoods() : 7, n = want - GoodsLeft(); if (!NeedGoods) return false; n = Math.Max(3, n);
            var sc = Begin("送年货", false); var g = MainGround.Rect; float u = ToyU; var c = new Cart(); var w = Guest(sc, 0, Main.Left - 110 * u, g.Top); w.Var = 1; w.Dir = 1; w.Turn = 1; w.HappyT = 99; w.Do(Act.Push); c.Who = w; c.X = w.X + 57 * u; c.Y = g.Top;
            var kinds = new List<int>(); while (kinds.Count < n) { var bag = new List<int> { 0, 1, 2, 3, 4, 5 }; while (bag.Count > 0) { int i = Rnd.Next(bag.Count); kinds.Add(bag[i]); bag.RemoveAt(i); } }      // 每样都有，再打乱
            for (int i = 0; i < n; i++) { var t = new Toy(); t.Kind = kinds[i]; t.Color = Rnd.Next(4); t.Style = Rnd.Next(FireColors.Length); c.Load.Add(t); }
            TheCart = c; sc.It = CartRun(sc, w, c); sc.OnEnd = delegate { if (TheCart == c && c.Gone <= 0) CartPoof(c); }; return true;
        }
        void CartPoof(Cart c)
        {
            c.Gone = .001f; float u = ToyU; if (Stock <= 0) c.Load.Clear(); else if (MainGround != null) { var sp = Spots(c.Load.Count); for (int i = 0; c.Load.Count > 0; i++) TossNext(c, sp[i]); }      // 没卸完就被打断：剩下的都蹦出来
            for (int i = 0; i < 12; i++) { var p = AddPuff(c.X + RR(-30, 30) * u, c.Y - RR(4, 40) * u, RR(8, 14) * u, .6f); if (p != null) { p.VX += RR(-1.2f, 1.2f) * S; p.Rgb = 0xFFF6EC; } }
            Glitter(c.X, c.Y - 24 * u, 34 * u, 16); AddFx(1, c.X, c.Y - 22 * u, 46 * u, .4f); AddFlash(c.X, c.Y - 22 * u, 150 * S, 0xFFE0A8, .5f, .2f); Sound(2);
        }
        IEnumerator<float> CartRun(Scene sc, Pet w, Cart c)
        {
            float u = ToyU, lo = GoodsLo, hi = GoodsHi, off = 57 * u, stop = Math.Max(lo + 40 * S, lo + (hi - lo) * .68f); var sp = Spots(c.Load.Count); int k = 0; bool said = false, greet = false;
            w.Go(stop - off, 0); w.GoSpeed = Clamp((stop - w.X) / (u * 60 * 7.5f), 1.9f, 3.6f);
            while (Here(sc, w) && !w.Arrived)
            {
                if (!said && w.X > Main.Left + 30 * u) { said = true; Say(w, CartLines[Rnd.Next(CartLines.Length)], 2.2f); }
                if (!greet && c.X > Main.Left + 60 * u) { greet = true; Pet one = null; foreach (var p in FreePets(true)) { p.Stop(); p.Prop = Prop.None; p.Face(c.X); p.LookAt(c.X, c.Y - 30 * u, 3); p.HappyT = 3; p.Do(Act.Cheer, 1.6f); p.Think = 2.4f; one = p; } if (one != null) Say(one, Lang.T("有烟花放啦！", "Yay, fireworks!"), 1.8f); }
                if (k < sp.Count - 2 && c.X > Main.Left + 36 * u && c.X > sp[k] - 46 * u) { TossNext(c, sp[k]); k++; yield return .16f; continue; }      // 一路走一路颠出来
                yield return 0;
            }
            if (!Here(sc, w)) yield break;
            // 停下，把车一掀，剩下的都倒出去
            w.Do(Act.Lift); c.TiltWant = 1; yield return .32f; while (c.Load.Count > 0 && k < sp.Count) { TossNext(c, sp[k]); k++; yield return .13f; }
            yield return .5f; c.TiltWant = 0; yield return .35f; if (!Here(sc, w)) yield break;
            // 松手，嘭，车没了
            w.Do(Act.Proud); w.Go(w.X - 12 * u, 3); yield return .75f; CartPoof(c); w.Do(Act.Flinch); w.HopV = 3 * w.U; w.HopY = .01f; yield return .55f; if (!Here(sc, w)) yield break;
            if ((Told & 1) == 0) { Tell(1); wave = GoodsLo - 60 * S; w.Do(Act.Wave); Say(w, Lang.T("点一下就能放哦～", "Click one to light it~"), 2.8f); yield return 2.2f; }
            else { int i = Rnd.Next(CartBye.Length); w.Do(i == 0 ? Act.Think : Act.Wave); if (i == 0) AddFx(6, w.X, w.HeadTopY - 4 * S, 9 * S, 1f); Say(w, CartBye[i], 1.9f); yield return 1.6f; }
            w.Do(Act.None); w.Go(Main.Left - 60 * u, 1); w.GoSpeed = 3.4f; while (!w.Arrived) yield return 0;
        }

        // ================= 小人自己去点一个 =================
        public bool StartPlayToy()
        {
            var free = FreePets(true); Toy best = null; Pet who = null; float bd = (showed ? 520 : 1300) * S;
            foreach (var t in Toys) if (t.State == 1 && t.Wait <= 0) { var p = Nearest(free, t.X, q => q.Kind == 1 || q.Kind == 2); if (p != null && Math.Abs(p.X - t.X) + RR(0, 200) * S < bd) { bd = Math.Abs(p.X - t.X); best = t; who = p; } }
            if (best == null) return false; var sc = Begin("点着玩", false, who); sc.It = PlayRun(sc, who, best); return true;
        }
        IEnumerator<float> PlayRun(Scene sc, Pet a, Toy t)
        {
            float side = a.X < t.X ? 1 : -1; var g = MainGround.Rect; if (t.X - side * 44 * a.U < g.Left + 24 * S) side = -1; a.HappyT = 2; var f = AddFx(6, a.X, a.HeadTopY - 4 * S, 9 * S, .7f); if (f != null) f.Color = 1; yield return .4f;
            foreach (float w in WalkTo(sc, a, t.X - side * 41 * a.U, 0)) { if (t.State != 1) yield break; yield return w; }
            if (!Here(sc, a) || t.State != 1) yield break;
            Func<bool> cold = delegate { return t.State == 1; };      // 被你先点着了：不用点了，直接捂耳朵跑
            a.Face(t.X); a.Do(Act.Pull); foreach (float w in HoldFor(sc, a, .4f, cold)) yield return w; if (!Here(sc, a)) yield break;
            if (cold()) { a.Prop = Prop.Incense; a.PropT = 0; a.Do(Act.Light); a.LookAt(t.X, t.Y - 16 * S, 3); a.Sweat = 1; foreach (float w in HoldFor(sc, a, .9f, cold)) yield return w; if (!Here(sc, a)) yield break; }
            LightToy(t); a.Prop = Prop.None; a.LookT = 0; a.HopV = 2.6f * a.U; a.HopY = .01f; a.Do(Act.Ears); float to = t.X - side * 135 * S; if (to < g.Left + 26 * S || to > g.Right - 26 * S) to = t.X + side * 135 * S; a.Go(to, 1);
            float n = 0; while (n < 9 && Toys.Contains(t) && t.State < 4) { n += Sec; if (!Here(sc, a)) yield break; if (a.Arrived) { a.Face(t.X); if (t.State == 3 && t.Kind != 4 && a.Act != Act.Clap && a.Act != Act.Cheer) { a.HappyT = 3; a.Do(Rnd.Next(2) == 0 ? Act.Clap : Act.Cheer, RR(1, 1.8f)); } } yield return 0; }
            if (Here(sc, a)) { a.HappyT = 2; a.Do(Act.Cheer, 1.2f); yield return 1.2f; }
        }

        // 换了分辨率、任务栏动了：跟着挪到新的地面上。还在天上的（刚蹦出来的、二踢脚）只平移，不按到地上
        void MoveGoods(Rectangle g)
        {
            var a = goodsOn; goodsOn = g; if (a == g || a.Width <= 0) return; float k = g.Width / (float)a.Width; int dy = g.Top - a.Top;
            foreach (var t in Toys) { t.X = g.Left + (t.X - a.Left) * k; t.Y = t.State == 0 || (t.State == 3 && t.Kind == 2) ? t.Y + dy : g.Top; }
            foreach (var t in Tubes) if (t.Stay && t.State > 0 && t.State < 6) { t.X = g.Left + (t.X - a.Left) * k; t.Y = g.Top; }
            if (TheCart != null) { TheCart.X = g.Left + (TheCart.X - a.Left) * k; TheCart.Y = g.Top; }
        }

        // ================= 每帧 =================
        void StepGoods(float dt)
        {
            float sec = dt / 60f, u = ToyU; if (MainGround == null) return; var g = MainGround.Rect;
            StepCart(dt, u); if (wave >= 0) { float w0 = wave; wave += 26 * S * dt; foreach (var t in Toys) if (t.State == 1 && t.X >= w0 && t.X < wave) t.Kick = 1; foreach (var t in Tubes) if (t.Stay && t.State == 1 && t.X >= w0 && t.X < wave) t.Kick = 1; if (wave > g.Right) wave = -1; }      // 说“点一下就能放”的时候，地上的挨个跳一下，指的就是它们
            var hot = Play && held == null ? ToyAt(Cursor) : null; if (hot != null && (HitObject(Cursor) != hot || !WantsMouse(Cursor))) hot = null;      // 前面有人挡着、或者点下去是别的窗口：不亮
            foreach (var t in Tubes) if (t.Wait > 0 && t.State == 1) { t.Wait -= sec; if (t.Wait <= 0) LightTube(t); }
            for (int i = Toys.Count - 1; i >= 0; i--)
            {
                var t = Toys[i]; t.T += sec; t.Kick = Math.Max(0, t.Kick - .08f * dt); t.Hover += ((t == hot ? 1 : 0) - t.Hover) * Math.Min(1, .22f * dt); if (t.Hover < .004f) t.Hover = 0;
                if (t.State > 0 && t.State < 3) t.X = Clamp(t.X, g.Left + 14 * S, g.Right - 14 * S);
                if (t.State == 0)
                {
                    t.VY += .34f * S * dt; t.X += t.VX * dt; t.Y += t.VY * dt; t.Rot += t.VR * dt; if (t.X < g.Left + 14 * S || t.X > g.Right - 14 * S) { t.X = Clamp(t.X, g.Left + 14 * S, g.Right - 14 * S); t.VX = 0; }
                    if (t.Y >= g.Top)
                    {
                        t.Y = g.Top; t.Kick = 1; AddPuff(t.X, t.Y - 2 * S, 5 * S, .25f); if (!t.Bounced) { t.Bounced = true; t.VY *= -.3f; t.VX *= .2f; t.Rot = NormAngle(t.Rot) * .35f; t.VR = -t.Rot * .09f; continue; }
                        t.State = 1; t.T = 0; t.VX = t.VY = 0; if (t.Kind == 5) { var tb = NewTube(t.X, t.Y, 1); tb.Stay = true; tb.Kind = t.Color; tb.Kick = .7f; tb.Wait = t.Wait; Toys.RemoveAt(i); continue; }
                    }
                }
                else if (t.State == 1) { t.Rot *= 1 - Math.Min(1, .2f * dt); if (Math.Abs(t.Rot) < .003f) t.Rot = 0; if (t.Wait > 0) { t.Wait -= sec; if (t.Wait <= 0) LightToy(t); } }
                else if (t.State == 2)
                {
                    float k = Math.Min(1, t.T / Toy.Fuse[t.Kind]); var p = Toy.Tip(t.Kind, k); if (R01() < .7f * dt) AddEmber(2, t.X + p.X * u, t.Y + p.Y * u, RR(-1.6f, 1.6f) * S, -RR(.3f, 1.9f) * S, RR(.12f, .3f), RR(1f, 1.8f) * S, 0xFFF0C0, 0xFF8030, .94f, .12f * S);
                    if (k >= 1) { t.State = 3; t.T = 0; t.Next = 0; GoToy(t, u); }
                }
                else if (t.State == 3) RunToy(t, dt, u, g);
                else if (t.T > 4) t.Fade -= sec * 1.5f;
                if (t.Fade <= 0) Toys.RemoveAt(i);
            }
        }
        void StepCart(float dt, float u)
        {
            var c = TheCart; if (c == null) return; float sec = dt / 60f;
            if (c.Gone > 0) { c.Gone += sec * 3.4f; if (c.Gone >= 1) TheCart = null; return; }
            if (MainGround != null) c.Y = MainGround.Rect.Top; c.Tilt += (c.TiltWant - c.Tilt) * Math.Min(1, .2f * dt);
            if (c.Who != null && c.Who.Act == Act.Push) { float x = c.Who.X + 57 * u; c.Wheel += (x - c.X) / (12 * u); if (x > c.X + .1f && x > Main.Left && R01() < .05f * dt) { AddPuff(x - 6 * u, c.Y - 2 * S, 4 * S, .2f); if (c.Hop <= 0) { c.HopV = RR(.7f, 1.3f) * u; c.Hop = .01f; } } c.X = x; }
            if (c.Hop > 0) { c.HopV -= .3f * u * dt; c.Hop += c.HopV * dt; if (c.Hop <= 0) { c.Hop = 0; c.HopV = 0; } }
        }
        // 引线烧完那一下
        void GoToy(Toy t, float u)
        {
            float y = t.Y; Rectangle m = Main;
            if (t.Kind == 0) { AddFlash(t.X, y - 24 * u, 130 * S, 0xFFD890, .6f, .2f); Sound(9); }
            else if (t.Kind == 1)
            {
                float ty = Math.Max(m.Top + 90 * S, y - m.Height * RR(.34f, .6f)), tx = Clamp(t.X + RR(-90, 90) * S, m.Left + 90 * S, m.Right - 90 * S); Launch(t.X + 3 * u, y - 34 * u, tx, ty, new[] { FwPeony, FwPalm, FwMum, FwDouble, FwHeart }[Rnd.Next(5)], RR(72, 98) * S, t.Style);
                t.Kick = 1; AddFlash(t.X, y - 26 * u, 120 * S, 0xFFC070, .7f, .18f); GroundSparks(t.X, y - 25 * u, 10, 3.6f, 0xFFE0A0); for (int i = 0; i < 2; i++) AddPuff(t.X + RR(-3, 3) * S, y - 25 * u, 6 * S, .4f); t.State = 4; t.T = 0; Noise(t.X, y - 20 * S, 70 * S);
            }
            else if (t.Kind == 2) { PopAt(t.X, y - 4 * S, 1.8f); AddFx(0, t.X, y - 6 * S, 24 * S, .18f); t.VY = -RR(8.4f, 9.4f) * S; t.VX = RR(-.6f, .6f) * S; t.VR = RR(.05f, .12f) * Sgn(); Loud(t.X, y - 10 * S, 200 * S, true); Sound(3); }      // 第一响：在地上，把自己崩上天
            else if (t.Kind == 3) { t.Goal = Sgn() * RR(1.4f, 2.6f) * S; t.Next = RR(.4f, .8f); Sound(9); Noise(t.X, y - 8 * S, 90 * S); }
            else if (t.Kind == 4) { AddFlash(t.X, y - 14 * u, 190 * S, 0xFFC27A, .9f, .2f); Loud(t.X, y - 10 * S, 260 * S, true); }
        }
        void RunToy(Toy t, float dt, float u, Rectangle g)
        {
            float sec = dt / 60f, lod = Clamp(Cap / 2600f, .35f, 1);
            if (t.Kind == 0)      // 喷花：先金后彩，最后一把银花
            {
                const float D = 5.6f; float k = Math.Min(1, t.T / .5f) * Clamp((D - t.T) / .7f, 0, 1); int ph = t.T < 1.9f ? 0 : (t.T < 3.9f ? 1 : 2), c1 = ph == 0 ? 0xFFE9A8 : (ph == 1 ? FireColors[t.Style] : 0xFFFDF2), c2 = ph == 0 ? 0xFF9A3C : (ph == 1 ? FireColors[(t.Style + 3) % 8] : 0xCFE2FF);
                t.Burn += 3.1f * k * lod * dt; while (t.Burn >= 1) { t.Burn -= 1; float a = RR(-.26f, .26f) + (float)Math.Sin(t.T * 7) * .05f, v = RR(4.6f, 8.0f) * S * (.45f + .55f * k); AddEmber((byte)(ph == 2 && Rnd.Next(2) == 0 ? 3 : 2), t.X, t.Y - 23 * u, (float)Math.Sin(a) * v, -(float)Math.Cos(a) * v, RR(.6f, 1.15f), RR(1.3f, 2.2f) * S, c1, c2, .982f, .13f * S); }
                t.Next -= sec; if (t.Next <= 0) { t.Next = .17f; if (k > .2f) AddFlash(t.X, t.Y - 62 * S, 190 * S * (.6f + .4f * k), c1, .42f, .26f); if (Rnd.Next(4) == 0) AddPuff(t.X, t.Y - 60 * S, 9 * S, .16f); }
                if (t.T % .55f < sec && t.T < D - .6f) Sound(9); t.Kick = Math.Max(t.Kick, .12f * k); if (t.T >= D) { t.State = 4; t.T = 0; AddPuff(t.X, t.Y - 25 * u, 6 * S, .4f); }
            }
            else if (t.Kind == 2)      // 二踢脚：升上去，第二响
            {
                t.VY += .17f * S * dt; t.X += t.VX * dt; t.Y += t.VY * dt; t.Rot += t.VR * dt; AddEmber(5, t.X, t.Y - 4 * S, RR(-.4f, .4f) * S, RR(.3f, 1.4f) * S, RR(.2f, .5f), RR(1, 1.8f) * S, 0xFFE3A6, 0xFF8A3C, .95f, .03f * S);
                if (t.VY < -.5f * S) return; float y = t.Y - 14 * u; AddFlash(t.X, y, 300 * S, 0xFFE2B4, 1f, .3f); AddFx(1, t.X, y, 54 * S, .35f); AddFx(0, t.X, y, 34 * S, .2f); Sphere(t.X, y, 58 * S, (int)(34 * lod), 0, .93f, .03f * S, .55f, 2.5f, 0xFFF3CE, 0xFFA84A, .7f); PaperBurst(t.X, y, 18, 5f); for (int i = 0; i < 4; i++) AddPuff(t.X + RR(-10, 10) * S, y + RR(-8, 8) * S, 11 * S, .4f);
                LastBurst = new PointF(t.X, y); LastBurstT = T; Sound(1); Sound(2); Loud(t.X, g.Top - 20 * S, 170 * S, true); t.Fade = 0;
            }
            else if (t.Kind == 3)      // 地老鼠：满地乱转
            {
                const float D = 3.8f; float k = Math.Min(1, t.T / .35f) * Clamp((D - t.T) / .5f, .25f, 1); t.Rot += .62f * k * dt; t.Next -= sec; if (t.Next <= 0) { t.Next = RR(.3f, .75f); t.Goal = (Rnd.Next(4) == 0 ? Math.Sign(t.Goal) : -Math.Sign(t.Goal)) * RR(1.2f, 3.6f) * S; }
                t.VX += (t.Goal - t.VX) * .06f * dt; t.X += t.VX * k * dt; float a0 = g.Left + 20 * S, a1 = Math.Max(a0 + 20 * S, ShowTable ? BoxX - 24 * S : g.Right - 20 * S); if (t.X < a0 || t.X > a1) { t.X = Clamp(t.X, a0, a1); t.VX = -t.VX; t.Goal = -t.Goal; }
                t.Burn += 2.6f * k * lod * dt; int c = FireColors[(t.Style + (int)(t.T * 2.2f)) % 8]; while (t.Burn >= 1) { t.Burn -= 1; double q = t.Rot + (Rnd.Next(2) == 0 ? 0 : Math.PI) + RR(-.2f, .2f); float co = (float)Math.Cos(q), si = (float)Math.Sin(q), v = RR(2.2f, 4.6f) * S; AddEmber(2, t.X + co * 8 * u, t.Y - 9 * u + si * 8 * u, -si * v + co * v * .5f, co * v + si * v * .5f - .6f * S, RR(.22f, .5f), RR(1.2f, 2.1f) * S, 0xFFF3D0, c, .955f, .07f * S); }
                if (t.T % .22f < sec) AddFlash(t.X, t.Y - 12 * S, 130 * S, c, .4f, .28f); if (t.T % .55f < sec && t.T < D - .6f) Sound(9); if (t.T % .9f < sec) Noise(t.X, t.Y - 8 * S, 52 * S);
                if (t.T >= D) { PopAt(t.X, t.Y - 7 * S, 1.2f); t.Fade = 0; }
            }
            else if (t.Kind == 4)      // 大盘鞭炮：噼里啪啦一大片
            {
                const int N = 40; int before = (int)t.Burn; t.Burn += .23f * dt; int now = Math.Min(N, (int)t.Burn);
                for (int i = before; i < now; i++)
                {
                    float x = t.X + RR(-20, 20) * u, y = t.Y - RR(2, 16) * u; PaperBurst(x, y, 4, 4.8f); GroundSparks(x, y, 5, 4.6f, 0xFFE6A8); AddFx(0, x, y, RR(9, 15) * S, .12f); Sound(3); t.Kick = .5f; t.Rot = RR(-.06f, .06f);
                    if (i % 2 == 0) { AddFlash(x, y, 160 * S, 0xFFC27A, .7f, .13f); AddPuff(x, y, 7 * S, .34f); }
                }
                if (now > before && now % 6 == 0) Loud(t.X, t.Y - 10 * S, 220 * S, true); if (now >= N) { PopAt(t.X, t.Y - 5 * S, 2f); AddFx(1, t.X, t.Y - 10 * S, 44 * S, .35f); t.Fade = 0; }
            }
        }
    }

    // ================= 画 =================
    public static partial class Draw
    {
        static readonly int[] goodCol = { 0xDB2F36, 0xE87A22, 0x2F63C4, 0x8A3FB8 };
        // 底边中点是 (0,0)，u = 一个设计单位多大。full = 还没放（带引线、窜天猴还插在瓶子里）
        static void ToyArt(int kind, int color, float u, bool full, float burn, float a)
        {
            int c = goodCol[color & 3]; var gold = B(HA(0xFFD056, a)); var fuse = P(HA(0xD8CBB8, a), 1.5f * u); var tip = Toy.Tip(kind, burn);
            switch (kind)
            {
                case 0:      // 喷花：小圆锥，斜条纹
                    if (full && burn < 1) Curve(fuse, 0, -22 * u, 2 * u, -25.5f * u, tip.X * u, tip.Y * u);
                    Poly(B(HA(Dk(c, .5f), a)), -10 * u, .4f * u, 10 * u, .4f * u, 3.4f * u, -23.6f * u, -3.4f * u, -23.6f * u); Poly(B(HA(c, a)), -8.9f * u, -.6f * u, 8.9f * u, -.6f * u, 2.6f * u, -22.8f * u, -2.6f * u, -22.8f * u);
                    Poly(B(HA(Lt(c, .4f), .6f * a)), -7 * u, -1 * u, -4 * u, -1 * u, -1 * u, -22 * u, -2 * u, -22 * u); Poly(gold, -8.9f * u, -.6f * u, 8.9f * u, -.6f * u, 8.1f * u, -3.6f * u, -8.1f * u, -3.6f * u); Poly(gold, -4.2f * u, -17 * u, 4.2f * u, -17 * u, 3.7f * u, -19 * u, -3.7f * u, -19 * u); Star(.3f * u, -9.4f * u, 4.6f * u, .46f, 5, 0, B(HA(0xFFF0B0, a)));
                    if (!full) Ell(B(HA(0x3A2A2A, a)), 0, -22.6f * u, 2.6f * u, 1.3f * u); break;
                case 1:      // 窜天猴：插在玻璃瓶里
                    if (full)
                    {
                        g.TranslateTransform(0, -20 * u); g.RotateTransform(5); Line(P(HA(0xC9A26B, a), 1.5f * u), 0, 16 * u, 0, -8 * u); if (burn < 1) Curve(fuse, 1.5f * u, -7 * u, 4 * u, -6.5f * u, (tip.X - 1) * u, (tip.Y + 20) * u);
                        Rounded(B(HA(c, a)), P(HA(Dk(c, .5f), a), 1.5f * u), -3.4f * u, -21 * u, 6.8f * u, 14 * u, 1.2f * u); g.FillRectangle(gold, -3.4f * u, -18.5f * u, 6.8f * u, 1.9f * u); g.FillRectangle(gold, -3.4f * u, -11.2f * u, 6.8f * u, 1.9f * u); Poly(B(HA(Dk(0xFFC23C, .75f), a)), -4.8f * u, -20.6f * u, 4.8f * u, -20.6f * u, 0, -29.5f * u); Poly(B(HA(0xFFD056, a)), -3.6f * u, -21.2f * u, 3.6f * u, -21.2f * u, 0, -28 * u); g.RotateTransform(-5); g.TranslateTransform(0, 20 * u);
                    }
                    {
                        const int gl = 0x3FA372; var o = P(HA(Dk(gl, .5f), .9f * a), 1.4f * u); var b = B(HA(gl, .82f * a)); Rounded(b, o, -2.4f * u, -23 * u, 4.8f * u, 11 * u, 1 * u); Rounded(b, o, -5.6f * u, -15 * u, 11.2f * u, 15 * u, 3 * u); g.FillRectangle(b, -2 * u, -16 * u, 4 * u, 3 * u);
                        g.FillRectangle(B(HA(0xFFF6E0, .92f * a)), -5.4f * u, -9.6f * u, 10.8f * u, 5.4f * u); Ell(B(HA(0xD8262E, a)), 0, -6.9f * u, 1.7f * u, 1.7f * u); g.FillRectangle(B(HA(0xFFFFFF, .5f * a)), -4.1f * u, -13.4f * u, 1.4f * u, 3 * u);
                    }
                    break;
                case 2:      // 二踢脚：粗粗一根，两头牛皮纸
                    if (full && burn < 1) Curve(fuse, 5.4f * u, -9 * u, 8.5f * u, -9.5f * u, tip.X * u, tip.Y * u);
                    Rounded(B(HA(0xCF2A30, a)), P(HA(0x6E1218, a), 1.7f * u), -6 * u, -26 * u, 12 * u, 26 * u, 1.6f * u); g.FillRectangle(B(HA(0xF07A6A, .55f * a)), -4.4f * u, -24 * u, 2.4f * u, 22 * u); g.FillRectangle(B(HA(0xD9B27C, a)), -6 * u, -26 * u, 12 * u, 4 * u); g.FillRectangle(B(HA(0xD9B27C, a)), -6 * u, -3.6f * u, 12 * u, 3.6f * u);
                    g.FillEllipse(B(HA(0xEFD3A4, a)), -6 * u, -28 * u, 12 * u, 4 * u); g.FillRectangle(gold, -6 * u, -14.6f * u, 12 * u, 1.5f * u); Text("响", F(8.2f * u, true, true), HA(0xFFDC86, a), .2f * u, -18.2f * u); Text("响", F(8.2f * u, true, true), HA(0xFFDC86, a), .2f * u, -8.6f * u); break;
                case 3:      // 地老鼠：彩色小转盘（转动由外面转）
                    if (full && burn < 1) Curve(fuse, 6 * u, -12 * u, 9 * u, -13 * u, tip.X * u, tip.Y * u); g.TranslateTransform(0, -9 * u); Disc(u, a); g.TranslateTransform(0, 9 * u); break;
                case 4:      // 大盘鞭炮：盘成一圈一圈的大地红
                    if (full && burn < 1) Curve(fuse, 11.5f * u, -7 * u, 15.5f * u, -4 * u, tip.X * u, tip.Y * u); Ell(B(HA(0x6E1218, a)), 0, -13.4f * u, 14 * u, 14 * u); Ell(B(HA(0xD8262E, a)), 0, -13.4f * u, 12.9f * u, 12.9f * u);
                    for (int r = 0; r < 2; r++) { float rr = (11 - r * 3.7f) * u; int n = 20 - r * 6; for (int i = 0; i < n; i++) { double q = i * Math.PI * 2 / n + r * .2; float co = (float)Math.Cos(q), si = (float)Math.Sin(q); Line(P(HA(i % 5 == 2 ? 0xF0A83A : (i % 2 == 0 ? 0xF04A40 : 0xB81C26), a), 2.5f * u), co * (rr - 1.3f * u), -13.4f * u + si * (rr - 1.3f * u), co * (rr + 1.3f * u), -13.4f * u + si * (rr + 1.3f * u)); } }
                    Ell(B(HA(0xB47A1E, a)), 0, -13.4f * u, 5.5f * u, 5.5f * u); Ell(gold, 0, -13.4f * u, 4.7f * u, 4.7f * u); Text("红", F(7 * u, true, true), HA(0xB01820, a), .1f * u, -13.2f * u); break;
                default: TubeArt(0, 0, u, color, full, burn, a); break;
            }
        }
        static void Disc(float u, float a)      // 圆心在 (0,0)
        {
            Ell(B(HA(0x5A1A3A, a)), 0, 0, 9.3f * u, 9.3f * u); for (int i = 0; i < 6; i++) { var f = new float[18]; for (int k = 0; k <= 7; k++) { double q = (i + k / 7.0) * Math.PI / 3; f[2 + k * 2] = (float)Math.Cos(q) * 8.2f * u; f[3 + k * 2] = (float)Math.Sin(q) * 8.2f * u; } Poly(B(HA(new[] { 0xE8353C, 0xFFC23C, 0x2FA86A, 0x3A7BE0, 0xE8353C, 0xFFC23C }[i], a)), f); }
            Ell(B(HA(0xFFF6E0, a)), 0, 0, 3.3f * u, 3.3f * u); Ell(B(HA(0xD8262E, a)), 0, 0, 1.6f * u, 1.6f * u);
        }
        static void DrawToys()
        {
            if (sim.Toys.Count == 0) return; float u = S * sim.PetK; bool flushed = false;
            foreach (var t in sim.Toys)      // 躺着不动的：贴缓存好的小图，不用每帧重画
            {
                if (!Still(t) || !Vis(t.X, t.Y - 24 * u, 40 * u)) continue; float w = 56 * u, h = 58 * u; int kind = t.Kind, col = t.Color;
                var sp = Baked("toy" + kind + "c" + col, u.ToString("0.00"), w, h, delegate { g.TranslateTransform(w / 2, h - 3 * u); ToyArt(kind, col, u, true, 0, 1); }); DirtyBox(t.X - w / 2, t.Y - h + 3 * u, t.X + w / 2, t.Y + 3 * u); if (!flushed) { g.Flush(FlushIntention.Sync); flushed = true; } Px.Blit(sp, t.X - w / 2, t.Y - h + 3 * u, 1, sp.H, null);
                float tw = (float)Math.Sin(sim.T * 1.1f + t.X * .37f) - .86f; if (tw > 0 && !Lite) { var p = Toy.Tip(kind, 0); AddHalo(t.X + p.X * u, t.Y + p.Y * u, 10 * S, 0xFFE9A0, tw * 6, true); }      // 偶尔闪一下：告诉人这个能点
            }
            foreach (var t in sim.Toys)
            {
                if (Still(t) || !Vis(t.X, t.Y - 24 * u, 60 * u)) continue; float k = t.Kick, a = Sim.Clamp(t.Fade, 0, 1), hv = t.Hover, sc = 1 + .13f * hv; if (a <= .01f) continue; Dirty(t.X, t.Y - 20 * u, 44 * u); var st = g.Save(); g.TranslateTransform(t.X, t.Y - Math.Abs((float)Math.Sin(sim.T * 7)) * 2.4f * u * hv);
                if (t.State == 0 || t.State == 3 && t.Kind == 2) { g.TranslateTransform(0, -14 * u); g.RotateTransform(t.Rot * 57.3f); g.TranslateTransform(0, 14 * u); }
                else if (t.Kind == 3 && t.State == 3) { g.TranslateTransform(0, -9 * u - Math.Abs((float)Math.Sin(t.T * 13)) * 2 * u); g.RotateTransform(t.Rot * 57.3f % 360); g.TranslateTransform(0, 9 * u); }
                else g.RotateTransform(t.Rot * 57.3f + (float)Math.Sin(sim.T * 9) * 3 * hv);
                g.ScaleTransform(sc * (1 + .13f * k), sc * (1 - .16f * k)); if (t.Kind == 4 && t.State == 3) { float z = 1 - .45f * Math.Min(1, t.Burn / 40); g.ScaleTransform(z, z); }
                ToyArt(t.Kind, t.Color, u, t.State < 3, t.State == 2 ? Math.Min(1, t.T / Toy.Fuse[t.Kind]) : 0, a); g.Restore(st);
                if (hv > .05f) AddHalo(t.X, t.Y - 16 * u, 34 * u, 0xFFC860, .34f * hv, false);
                if (t.State == 2) { var p = Toy.Tip(t.Kind, Math.Min(1, t.T / Toy.Fuse[t.Kind])); AddHalo(t.X + p.X * u, t.Y + p.Y * u, 13 * S, 0xFFE0A0, 1.1f, true); }
                if (t.State == 3 && t.Kind == 0) AddHalo(t.X, t.Y - 25 * u, 26 * S, 0xFFF0C8, .9f, true); if (t.State == 3 && t.Kind == 3) AddHalo(t.X, t.Y - 9 * u, 30 * S, Sim.FireColors[(t.Style + (int)(t.T * 2.2f)) % 8], .55f, false);
            }
        }
        static bool Still(Toy t) { return t.State == 1 && t.Hover <= 0 && t.Kick <= 0 && t.Rot == 0 && t.Fade >= 1; }

        // 小木推车：两边车把朝左，一只大轮子，红布边，插一面“年货”小旗
        static readonly float[] loadX = { -20, 17, -3, 9, -12, 21, -23, 2, 13, -8, 5, -16 }, loadY = { -33, -33, -35, -36, -37, -30, -31, -44, -42, -43, -40, -40 }, loadR = { -10, 12, 3, -6, 8, 20, -20, -4, 9, 5, 0, -8 };
        static void DrawCart()
        {
            var c = sim.TheCart; if (c == null) return; float u = S * sim.PetK; if (!Vis(c.X, c.Y - 30 * u, 90 * u)) return; float z = c.Gone > 0 ? 1 + .16f * (float)Math.Sin(Math.Min(1, c.Gone * 2) * Math.PI) - Sim.Smooth(Sim.Clamp((c.Gone - .35f) / .65f, 0, 1)) : 1; if (z <= .03f) return;
            DirtyBox(c.X - 70 * u, c.Y - 112 * u, c.X + 72 * u, c.Y + 3 * u); var st = g.Save(); g.TranslateTransform(c.X, c.Y - c.Hop); g.ScaleTransform(z, z); float wx = 6 * u, wy = -12 * u;
            g.TranslateTransform(wx, wy); g.RotateTransform(c.Tilt * 24 + (float)Math.Sin(c.Wheel * 2) * .9f); g.TranslateTransform(-wx, -wy); int wood = 0xB9773A, dark = 0x6B3F1C;
            // 旗子
            float fx = 29 * u, wave = (float)Math.Sin(sim.T * 5) * 1.5f * u; Line(P(H(dark), 2 * u), fx, -24 * u, fx, -88 * u); Ell(Bh(0xFFD056), fx, -89 * u, 2.2f * u, 2.2f * u); Line(P(H(dark), 1.6f * u), fx, -84 * u, fx - 15 * u, -84 * u);
            Blob(Bh(0xD8262E), Out(0xD8262E, 1.4f * u), fx - 1.6f * u, -83.5f * u, fx - 8 * u, -83.8f * u, fx - 14.6f * u, -83.5f * u, fx - 14.6f * u - wave * .4f, -68 * u, fx - 14.6f * u - wave, -54 * u, fx - 8 * u - wave, -51 * u, fx - 1.6f * u - wave, -54 * u, fx - 1.6f * u - wave * .4f, -68 * u); Text("年", F(10.5f * u, true, true), H(0xFFDC86), fx - 8.1f * u - wave * .25f, -75.6f * u); Text("货", F(10.5f * u, true, true), H(0xFFDC86), fx - 8.1f * u - wave * .7f, -62.6f * u);
            // 车上的货：前面的盖住后面的
            for (int i = Math.Min(c.Load.Count, loadX.Length) - 1; i >= 0; i--) { var s2 = g.Save(); g.TranslateTransform(loadX[i] * u, (loadY[i] + 8) * u); g.RotateTransform(loadR[i]); ToyArt(c.Load[i].Kind, c.Load[i].Color, u * .92f, true, 1, 1); g.Restore(s2); }
            // 车把、车斗
            Line(P(H(Dk(wood, .55f)), 5.4f * u), -26 * u, -23 * u, -45 * u, -19.5f * u); Line(P(H(wood), 3.4f * u), -26 * u, -23 * u, -45 * u, -19.5f * u); Line(P(H(dark), 3.2f * u), -23 * u, -22 * u, -25 * u, -3 * u);
            var body = new[] { -32 * u, -39 * u, 31 * u, -39 * u, 26 * u, -20 * u, -27 * u, -20 * u }; g.DrawPolygon(P(H(dark), 2.8f * u), Pts(body)); Poly(Bh(wood), body); for (int i = 1; i < 3; i++) Line(P(H(Dk(wood, .72f)), 1.1f * u), (-32 + i * 1.7f) * u, (-39 + i * 6.3f) * u, (31 - i * 1.7f) * u, (-39 + i * 6.3f) * u); Line(P(H(Lt(wood, .35f)), 1.3f * u), -31 * u, -37.6f * u, 30 * u, -37.6f * u);
            for (int i = 0; i < 6; i++) { float x = (-31 + i * 10.3f) * u; Poly(Bh(i % 2 == 0 ? 0xD8262E : 0xF2B23A), x, -40 * u, x + 10.3f * u, -40 * u, x + 5.15f * u, -33.5f * u); }      // 红黄三角布边
            var s3 = g.Save(); g.TranslateTransform(-14 * u, -28 * u); g.RotateTransform(45); g.FillRectangle(Bh(0x8E1420), -5.6f * u, -5.6f * u, 11.2f * u, 11.2f * u); g.FillRectangle(Bh(0xD8262E), -4.9f * u, -4.9f * u, 9.8f * u, 9.8f * u); g.RotateTransform(-45); Text("福", F(8.6f * u, true, true), H(0xFFDC86), 0, .2f * u); g.Restore(s3);
            // 轮子
            g.TranslateTransform(wx, wy); g.RotateTransform(c.Wheel * 57.3f % 360); g.DrawEllipse(P(H(dark), 4.4f * u), -10 * u, -10 * u, 20 * u, 20 * u); g.DrawEllipse(P(H(0xD08A48), 2.2f * u), -10 * u, -10 * u, 20 * u, 20 * u); for (int i = 0; i < 4; i++) { double q = i * Math.PI / 4; float co = (float)Math.Cos(q) * 9 * u, si = (float)Math.Sin(q) * 9 * u; Line(P(H(wood), 1.9f * u), -co, -si, co, si); } Ell(Bh(dark), 0, 0, 3.4f * u, 3.4f * u); Ell(Bh(0xFFD056), 0, 0, 1.7f * u, 1.7f * u);
            g.Restore(st);
        }
        // 控制窗口按钮上的小推车
        static void CartIcon(float t)
        {
            var os = sim; float oS = S; var s = new[] { 0, 5, 1 }; const float u = .74f; g.TranslateTransform(4, 0); for (int i = 0; i < 3; i++) { var q = g.Save(); g.TranslateTransform((-14 + i * 13) * u, -26 * u); g.RotateTransform((i - 1) * 9); ToyArt(s[i], i, u * .95f, true, 1, 1); g.Restore(q); }
            var body = new[] { -30 * u, -39 * u, 29 * u, -39 * u, 24 * u, -20 * u, -25 * u, -20 * u }; Line(P(H(0x8A5526), 3.4f * u), -24 * u, -23 * u, -44 * u, -19 * u); g.DrawPolygon(P(H(0x6B3F1C), 2.6f * u), Pts(body)); Poly(Bh(0xB9773A), body); for (int i = 0; i < 6; i++) { float x = (-29 + i * 9.7f) * u; Poly(Bh(i % 2 == 0 ? 0xD8262E : 0xF2B23A), x, -40 * u, x + 9.7f * u, -40 * u, x + 4.85f * u, -33.5f * u); }
            g.TranslateTransform(3 * u, -11 * u); g.RotateTransform(t * 50 % 360); g.DrawEllipse(P(H(0x6B3F1C), 3.6f * u), -9.5f * u, -9.5f * u, 19 * u, 19 * u); for (int i = 0; i < 4; i++) { double q = i * Math.PI / 4; float co = (float)Math.Cos(q) * 9 * u, si = (float)Math.Sin(q) * 9 * u; Line(P(H(0xB9773A), 1.8f * u), -co, -si, co, si); } Ell(Bh(0xFFD056), 0, 0, 2.4f * u, 2.4f * u); sim = os; S = oS;
        }
    }
}
