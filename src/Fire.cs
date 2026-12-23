// 除夕桌面 CnyDesk —— 火光：烟花、烟花筒、鞭炮、火星、烟
// C# 5 语法；不依赖 Windows。
using System;
using System.Collections.Generic;
using System.Drawing;

namespace CnyDesk
{
    // 一闪的光。Now = 现在的亮度 0~1
    public class Flash
    {
        public float X, Y, R, Power, Life, Max; public int Rgb;
        public float Now { get { float t = Life / Max; return t <= 0 ? 0 : t * t; } }
    }

    // 火星。Kind: 0 星 1 拖尾巴的星 2 地上的火花 3 一闪一闪的 4 飞到头再炸一小朵（千轮） 5 火箭尾巴
    // (MX,MY)(TX,TY) 是慢半拍跟在后面的两个点，用来画弯弯的尾巴
    public struct Ember
    {
        public float X, Y, VX, VY, MX, MY, TX, TY, Life, Max, Size, Drag, Grav, Ph; public int Rgb, Rgb2; public byte Kind;
    }

    public class Rocket { public float X, Y, VX, VY, R, Ph; public int Type, Color; public bool Big; }
    public class Puff { public float X, Y, VX, VY, R, Grow, Life, Max, A; public int Rgb; }

    // 烟花筒。State: 0 被抱着 1 放在地上 2 引线在烧 3 正在发射 4 放完了 5 哑火 6 从手里掉下来
    public class Tube
    {
        public float X, Y, VY, T, Kick, Fade = 1, ShotT, Wait; public int State, Shots, Kind, Color; public Pet Owner; public Ledge On; public int Was; public bool Dud, ByUser, Stay;      // Stay = 推车送来的，一直留在地上等人点；On = 站在哪个窗口顶上（地上 = null）；Was = 掉下去之前在干什么
        public const float FuseLen = 1.7f;
    }

    // 一挂鞭炮。State: 0 挂着 1 引线在烧 2 正在炸 3 炸完了等着重新挂
    public class Cracker
    {
        public long WinId; public float X, Y, Len, Ang, AngV, T, Burn, Show; public int State, N, Z; public bool Vis; public Pet Pole; public object Pic;
        public int Left { get { return State == 3 ? 0 : Math.Max(0, N - (int)Burn); } }
        public PointF At(float i)          // 第 i 节（从上往下数）的位置
        {
            float t = N <= 0 ? 0 : i / N, d = Len * t, a = Ang * (0.6f + 0.6f * t);
            return new PointF(X + (float)Math.Sin(a) * d, Y + (float)Math.Cos(a) * d);
        }
        public PointF FuseTip(float S) { var p = At(N); return new PointF(p.X + 2 * S + (float)Math.Sin(Ang) * 10 * S, p.Y + 13 * S); }
        public bool HitFuse(PointF p, float S)
        {
            var a = At(N * 0.6f); var b = FuseTip(S);
            return p.X > Math.Min(a.X, b.X) - 13 * S && p.X < Math.Max(a.X, b.X) + 13 * S && p.Y > a.Y && p.Y < b.Y + 10 * S;
        }
    }

    public partial class Sim
    {
        public Ember[] Em = new Ember[2600];
        public int EmN;
        public int Cap = 2600;                 // 火星上限：画不过来或用电池时改小
        public readonly List<Rocket> Rockets = new List<Rocket>();
        public readonly List<Flash> Flashes = new List<Flash>();
        public readonly List<Flash> Glows = new List<Flash>();     // 一朵烟花整体的光晕
        public readonly List<Puff> Puffs = new List<Puff>();
        public readonly List<Tube> Tubes = new List<Tube>();
        public readonly List<Cracker> Crackers = new List<Cracker>();
        public readonly List<int> Sounds = new List<int>();     // 这一帧要响的声音：0 咻 1 嘭 2 啪 3 鞭炮 4 咩 5 钟 6 金币 7 吼 8 鼓 9 喷花
        public bool Dim = true;                // 大场面时把屏幕压暗一点
        public float DimNow, DimWant;
        public int BurstCount;                 // 统计：一共炸了多少朵
        public PointF LastBurst;               // 最近一朵的位置（小人抬头看它）
        public float LastBurstT = -99;

        public static readonly int[] FireColors = { 0xFF5B4B, 0xFFC052, 0x74EE9C, 0x6DB6FF, 0xC88BFF, 0xFF8EC2, 0xF4F1E6, 0xFF9A40 };
        // 样式：0 牡丹 1 菊（带尾巴） 2 垂柳 3 千轮 4 爱心 5 小羊头 6 福 7 羊 8 双层 9 椰树
        public const int FwPeony = 0, FwMum = 1, FwWillow = 2, FwThousand = 3, FwHeart = 4, FwSheep = 5, FwFu = 6, FwYang = 7, FwDouble = 8, FwPalm = 9;

        public void Sound(int id) { if (Sounds.Count < 24) Sounds.Add(id); }

        // ---- 加东西 ----
        public bool AddEmber(byte kind, float x, float y, float vx, float vy, float life, float size, int rgb, int rgb2, float drag, float grav)
        {
            if (EmN >= Cap) return false;
            int i = EmN++;
            Em[i].Kind = kind; Em[i].X = Em[i].MX = Em[i].TX = x; Em[i].Y = Em[i].MY = Em[i].TY = y; Em[i].VX = vx; Em[i].VY = vy; Em[i].Life = Em[i].Max = life; Em[i].Size = size;
            Em[i].Rgb = rgb; Em[i].Rgb2 = rgb2; Em[i].Drag = drag; Em[i].Grav = grav; Em[i].Ph = R01() * 6.28f;
            return true;
        }
        public void AddFlash(float x, float y, float r, int rgb, float power, float life)
        {
            if (Flashes.Count >= 14) Flashes.RemoveAt(0);
            var f = new Flash(); f.X = x; f.Y = y; f.R = r; f.Rgb = rgb; f.Power = power; f.Life = f.Max = life; Flashes.Add(f);
        }
        public Puff AddPuff(float x, float y, float r, float a)
        {
            if (Puffs.Count >= 60) return null;
            var p = new Puff(); p.X = x; p.Y = y; p.R = r; p.A = a; p.Grow = r * 0.9f; p.Life = p.Max = RR(0.7f, 1.3f); p.VX = RR(-0.3f, 0.3f) * S + Wind * 0.3f * S; p.VY = -RR(0.25f, 0.7f) * S; p.Rgb = 0xE9E3DC; Puffs.Add(p);
            return p;
        }
        public void GroundSparks(float x, float y, int n, float sp, int rgb)
        {
            for (int i = 0; i < n; i++)
            {
                double a = -Math.PI * Rnd.NextDouble(); float v = RR(0.3f, 1f) * sp * S;
                if (!AddEmber(2, x, y, (float)Math.Cos(a) * v, (float)Math.Sin(a) * v, RR(0.18f, 0.5f), RR(1.1f, 2f) * S, rgb, 0xFF7A2A, 0.95f, 0.2f * S)) return;
            }
        }

        // 打一发上天。(tx, ty) = 炸开的位置
        public Rocket Launch(float x, float y, float tx, float ty, int type, float r, int color)
        {
            float g = 0.17f * S, h = Math.Max(60 * S, y - ty), vy = (float)Math.Sqrt(2 * g * h), t = vy / g;
            var k = new Rocket(); k.X = x; k.Y = y; k.VY = -vy; k.VX = (tx - x) / t; k.Type = type; k.R = r; k.Color = color; k.Ph = R01() * 6.28f;
            Rockets.Add(k); Sound(0);
            return k;
        }

        static float FireN(float r, float S) { return Clamp(r / (165f * S), 0.35f, 1.7f); }

        // 炸开一朵
        public void Burst(int type, float x, float y, float R, int color)
        {
            BurstCount++; LastBurst = new PointF(x, y); LastBurstT = T;
            int rgb = FireColors[color % FireColors.Length], rgb2 = FireColors[(color + 1 + Rnd.Next(FireColors.Length - 1)) % FireColors.Length];
            float k = FireN(R, S) * Cap / 2600f; if (EmN > Cap * 0.6f) k *= 0.55f;
            AddFlash(x, y, R * 4.2f, type == FwWillow ? 0xFFC052 : (type == FwFu || type == FwYang ? 0xFFB040 : rgb), 1.0f, 0.75f);
            if (Glows.Count < 12) { var gl = new Flash(); gl.X = x; gl.Y = y + R * .06f; gl.R = R; gl.Rgb = type == FwHeart ? 0xFF5F7E : (type == FwSheep ? 0xFFD9A0 : (type == FwWillow || type == FwFu ? 0xFFA040 : (type == FwYang ? 0xFF6A4E : rgb))); gl.Power = .3f; gl.Life = gl.Max = type == FwWillow ? 2.4f : 1.5f; Glows.Add(gl); }
            Sound(1);
            for (int i = 0; i < 3; i++) { var p = AddPuff(x + RR(-0.2f, 0.2f) * R, y + RR(-0.2f, 0.2f) * R, R * 0.28f, 0.10f); if (p != null) { p.Life = p.Max = 2.2f; p.VY *= 0.4f; p.Rgb = 0xC8C4D4; } }
            float gr = 0.028f * S;
            switch (type)
            {
                case FwMum: Sphere(x, y, R * 1.08f, (int)(150 * k), 1, 0.958f, gr, 1.7f, 2.9f, rgb, rgb, 0.96f); Sphere(x, y, R * 0.42f, (int)(50 * k), 0, 0.955f, gr, 1.2f, 2.8f, rgb2, rgb2, 0.9f); break;
                case FwWillow: Sphere(x, y, R * 1.0f, (int)(135 * k), 1, 0.965f, 0.05f * S, 3.0f, 2.5f, 0xFFD88A, 0xF08A28, 0.72f); break;
                case FwPalm: Sphere(x, y, R * 1.05f, (int)(26 * k) + 6, 1, 0.965f, 0.045f * S, 2.1f, 4.2f, rgb, 0xFFB050, 0.97f); Sphere(x, y, R * 0.3f, (int)(36 * k), 3, 0.95f, gr, 1.3f, 2.6f, 0xFFF0D0, 0xFFF0D0, 0.6f); break;
                case FwThousand:
                    {
                        int n = Math.Max(9, (int)(22 * k));
                        for (int i = 0; i < n; i++)
                        {
                            double a = Rnd.NextDouble() * Math.PI * 2; float d = R * (float)Math.Sqrt(R01()) * 1.05f, v = d * (1 - 0.95f);
                            AddEmber(4, x, y, (float)Math.Cos(a) * v, (float)Math.Sin(a) * v, RR(0.55f, 1.15f), 2.4f * S, 0xFFE9C0, FireColors[Rnd.Next(FireColors.Length)], 0.95f, gr);
                        }
                        break;
                    }
                case FwDouble: Sphere(x, y, R, (int)(170 * k), 0, 0.955f, gr, 1.6f, 3.3f, rgb, rgb2, 0.985f); Sphere(x, y, R * 0.5f, (int)(84 * k), 0, 0.955f, gr, 1.5f, 3.0f, rgb2, 0xFFF0D0, 0.99f); break;
                case FwHeart: case FwSheep: case FwFu: case FwYang: ShapeBurst(type, x, y, R * 0.95f, k); break;
                default: Sphere(x, y, R, (int)(250 * k), 0, 0.955f, gr, 1.7f, 3.3f, rgb, R01() < 0.5f ? rgb2 : rgb, 0.86f); if (R01() < 0.6f) Sphere(x, y, R * 0.9f, (int)(40 * k), 3, 0.957f, gr, 2.1f, 2.6f, 0xFFF4DC, 0xFFF4DC, 0.6f); break;
            }
        }

        // 一个球面：每颗朝空间里随机一个方向飞，投影到屏幕上就有立体感。even 越接近 1 越整齐
        void Sphere(float x, float y, float R, int n, byte kind, float drag, float grav, float life, float size, int c1, int c2, float even)
        {
            float off = R01() * 6.28f;
            for (int i = 0; i < n; i++)
            {
                double z = 1 - 2 * (i + 0.5) / n, rr = Math.Sqrt(1 - z * z), a = off + i * 2.39996323; float v = R * (1 - drag) * RR(even, 1f);
                float vx = (float)(rr * Math.Cos(a)) * v, vy = (float)z * v;
                if (!AddEmber(kind, x, y, vx, vy, life * RR(0.78f, 1.08f), size * S * RR(0.85f, 1.15f), c1, c2, drag, grav)) return;
            }
        }

        // ---- 图案烟花：一笔一笔描出来的 ----
        class Stroke { public int Color; public float[] P; public Stroke(int c, params float[] p) { Color = c; P = p; } }
        static List<Stroke> Ellipse(int c, float cx, float cy, float rx, float ry, float a0, float a1)
        {
            var p = new List<float>();
            for (int i = 0; i <= 24; i++) { double a = a0 + (a1 - a0) * i / 24.0; p.Add(cx + rx * (float)Math.Cos(a)); p.Add(cy + ry * (float)Math.Sin(a)); }
            return new List<Stroke> { new Stroke(c, p.ToArray()) };
        }
        static List<Stroke> ShapeOf(int type)
        {
            var o = new List<Stroke>(); const float PI = 3.14159f;
            if (type == FwHeart)
            {
                var p = new List<float>();
                for (int i = 0; i <= 48; i++) { double t = Math.PI * 2 * i / 48; p.Add((float)(Math.Pow(Math.Sin(t), 3) * 0.98)); p.Add(-(float)((13 * Math.Cos(t) - 5 * Math.Cos(2 * t) - 2 * Math.Cos(3 * t) - Math.Cos(4 * t)) / 16.5)); }
                o.Add(new Stroke(0xFF5F7E, p.ToArray()));
            }
            else if (type == FwFu)
            {
                const int c = 0xFFC34A;
                o.Add(new Stroke(c, -.62f, -.95f, -.48f, -.76f)); o.Add(new Stroke(c, -.88f, -.52f, -.36f, -.52f, -.6f, -.12f, -.92f, .16f));
                o.Add(new Stroke(c, -.6f, -.1f, -.6f, .95f)); o.Add(new Stroke(c, -.5f, -.06f, -.3f, .14f));
                o.Add(new Stroke(c, -.12f, -.86f, .9f, -.86f)); o.Add(new Stroke(c, .04f, -.58f, .74f, -.58f, .74f, -.14f, .04f, -.14f, .04f, -.58f));
                o.Add(new Stroke(c, -.08f, .14f, .86f, .14f, .86f, .92f, -.08f, .92f, -.08f, .14f)); o.Add(new Stroke(c, .39f, .14f, .39f, .92f)); o.Add(new Stroke(c, -.08f, .53f, .86f, .53f));
            }
            else if (type == FwYang)
            {
                const int c = 0xFF6A4E;
                o.Add(new Stroke(c, -.42f, -.98f, -.2f, -.66f)); o.Add(new Stroke(c, .44f, -1f, .2f, -.66f));
                o.Add(new Stroke(c, -.68f, -.5f, .68f, -.5f)); o.Add(new Stroke(c, -.54f, -.1f, .54f, -.1f)); o.Add(new Stroke(c, -.9f, .32f, .9f, .32f)); o.Add(new Stroke(c, 0, -.5f, 0, .98f));
            }
            else   // 小羊头：云朵一样的卷毛、两只弯角、脸、眼睛、笑嘴
            {
                const int wool = 0xF6F2E8, horn = 0xFFB347, face = 0xFFD9B8, dark = 0x9FD0FF;
                for (int i = 0; i < 7; i++) { double a = PI * (1.08 + 0.84 * i / 6); o.AddRange(Ellipse(wool, (float)Math.Cos(a) * .5f, -.08f + (float)Math.Sin(a) * .56f, .2f, .2f, (float)a - 1.75f, (float)a + 1.75f)); }
                o.AddRange(Ellipse(face, 0, .16f, .46f, .62f, -.35f, PI + .35f));
                for (int s = -1; s <= 1; s += 2)
                {
                    var p = new List<float>();
                    for (int i = 0; i <= 26; i++) { double t = i / 26.0, a = -2.0 + t * 6.2, r = .36 * (1 - t * .72); p.Add(s * (float)(.82 + Math.Cos(a) * r)); p.Add((float)(-.02 + Math.Sin(a) * r)); }
                    o.Add(new Stroke(horn, p.ToArray()));
                    o.AddRange(Ellipse(dark, s * .19f, .12f, .05f, .075f, 0, PI * 2));
                }
                o.AddRange(Ellipse(0xFF8FA0, 0, .42f, .15f, .13f, .25f, PI - .25f));
            }
            return o;
        }
        void ShapeBurst(int type, float x, float y, float R, float k)
        {
            var strokes = ShapeOf(type); float total = 0;
            foreach (var s in strokes) for (int i = 2; i < s.P.Length; i += 2) total += (float)Math.Sqrt(D2(s.P[i], s.P[i + 1], s.P[i - 2], s.P[i - 1]));
            float gap = total / Math.Max(80f, Math.Min(420f, 330 * k)), tilt = RR(-0.1f, 0.1f), cs = (float)Math.Cos(tilt), sn = (float)Math.Sin(tilt); const float drag = 0.94f;
            foreach (var s in strokes)
            {
                float left = 0;
                for (int i = 2; i < s.P.Length; i += 2)
                {
                    float ax = s.P[i - 2], ay = s.P[i - 1], bx = s.P[i], by = s.P[i + 1], len = (float)Math.Sqrt(D2(ax, ay, bx, by)); if (len < 1e-4f) continue;
                    for (; left <= len; left += gap)
                    {
                        float px = ax + (bx - ax) * left / len, py = ay + (by - ay) * left / len, v = R * (1 - drag) * RR(0.985f, 1.015f);
                        if (!AddEmber(0, x, y, (px * cs - py * sn) * v, (px * sn + py * cs) * v, RR(2.0f, 2.5f), 3.4f * S, s.Color, s.Color, drag, 0.012f * S)) return;
                    }
                    left -= len;
                }
            }
        }

        // ---- 烟花筒 ----
        public Tube NewTube(float x, float y, int state)
        {
            var t = new Tube(); t.X = x; t.Y = y; t.State = state; t.Kind = Rnd.Next(4); t.Color = Rnd.Next(FireColors.Length); t.Shots = Rnd.Next(3, 6); Tubes.Add(t);
            return t;
        }
        // 脚下的窗口没了：掉下去，落地以后接着干刚才的事（在烧的接着烧，在放的接着放）
        void DropTube(Tube t) { t.On = null; t.Was = t.State; t.State = 6; t.VY = 0; }
        public void LightTube(Tube t) { if (t.State != 1 && t.State != 5) return; t.State = 2; t.T = 0; t.ByUser = true; t.Dud = false; Spark(t.X + 6 * S, t.Y - 28 * S * PetK, 6 * S, 0); }

        int PickType()
        {
            int[] pool = { 0, 0, 1, 1, 2, 3, 3, 4, 5, 6, 7, 8, 8, 9 };
            return pool[Rnd.Next(pool.Length)];
        }
        // 从筒里打一发。每一筒都会带一个有图案的
        void TubeShot(Tube t, int left)
        {
            Rectangle scr = ScreenAt(t.X, t.Y - 10 * S);
            float h = scr.Height, ty = Math.Max(scr.Top + 130 * S, t.Y - h * RR(0.42f, 0.62f)), tx = Clamp(t.X + RR(-150, 150) * S, scr.Left + 130 * S, scr.Right - 130 * S);
            int type = left == 0 ? new[] { FwSheep, FwFu, FwHeart, FwYang }[t.Kind] : PickType();
            Launch(t.X, t.Y - 30 * S * PetK, tx, ty, type, RR(100, 138) * S * (left == 0 ? 1.12f : 1f), t.Color + left * 3);
            t.Kick = 1;
            AddFlash(t.X, t.Y - 30 * S * PetK, 190 * S, 0xFFC070, 0.9f, 0.22f); GroundSparks(t.X, t.Y - 31 * S * PetK, 16, 5.5f, 0xFFE0A0);
            for (int i = 0; i < 3; i++) AddPuff(t.X + RR(-5, 5) * S, t.Y - 32 * S * PetK, RR(6, 10) * S, 0.42f);
            Noise(t.X, t.Y - 20 * S, 130 * S);
        }
        void StepTubes(float dt)
        {
            float sec = dt / 60f;
            for (int i = Tubes.Count - 1; i >= 0; i--)
            {
                var t = Tubes[i]; t.T += sec; t.Kick = Math.Max(0, t.Kick - 0.09f * dt);
                if (t.State == 0) { if (t.Owner == null || !Alive(t.Owner)) { t.State = 6; t.VY = 0; t.Owner = null; } continue; }
                if (t.State == 6)
                {
                    float py = t.Y; t.VY += G * dt; t.Y += t.VY * dt; Ledge L; float s = SurfaceUnder(t.X, py - 3 * S, out L);
                    if (L == null) s = FloorAt(t.X, t.Y);
                    if (t.Y >= s) { t.Y = s; t.State = t.Was > 0 ? t.Was : 1; t.Was = 0; t.T = 0; t.VY = 0; t.Kick = 0.6f; t.On = L != null && !L.Ground ? L : null; }
                    continue;
                }
                if (t.On != null) { int ix = t.On.Idx(t.X); if (!t.On.In(ix) || !t.On.Vis[ix]) { DropTube(t); continue; } }      // 窗口被挡住了：掉下去
                if (t.State != 4) { var gd = GroundAt(t.X, t.Y); if (gd != null) t.X = Clamp(t.X, gd.Rect.Left + 20 * S, gd.Rect.Right - 20 * S); }
                if (t.State == 2)
                {
                    float tipX = t.X + 7 * S * PetK, tipY = t.Y - (28 - 10 * Math.Min(1, t.T / Tube.FuseLen)) * S * PetK;
                    if (R01() < 0.7f * dt) AddEmber(2, tipX, tipY, RR(-1.6f, 1.6f) * S, -RR(0.4f, 2f) * S, RR(0.12f, 0.3f), RR(1f, 1.8f) * S, 0xFFF0C0, 0xFF8030, 0.94f, 0.12f * S);
                    if (t.T >= Tube.FuseLen)
                    {
                        if (t.Dud) { t.State = 5; t.T = 0; AddPuff(t.X + 5 * S, t.Y - 28 * S * PetK, 5 * S, 0.4f); }
                        else { t.State = 3; t.T = 0; t.ShotT = 0; }
                    }
                }
                else if (t.State == 3)
                {
                    t.ShotT -= sec;
                    if (t.ShotT <= 0)
                    {
                        if (t.Shots <= 0) { t.State = 4; t.T = 0; }
                        else { t.Shots--; TubeShot(t, t.Shots); t.ShotT = t.Shots == 0 ? 1.5f : RR(0.75f, 1.15f); }
                    }
                }
                else if (t.State == 4)
                {
                    if (t.T < 3 && R01() < 0.05f * dt) AddPuff(t.X, t.Y - 30 * S * PetK, 5 * S, 0.25f);
                    if (t.T > 7) t.Fade -= sec * 1.5f;
                }
                else if ((t.State == 1 || t.State == 5) && t.T > 45 && !t.Stay && !SceneUses(t)) t.Fade -= sec;     // 没人管的自己收走
                if (t.Fade <= 0) Tubes.RemoveAt(i);
            }
        }

        // ---- 鞭炮 ----
        public void LightCracker(Cracker c) { if (c.State != 0) return; c.State = 1; c.T = 0; Spark(c.FuseTip(S).X, c.FuseTip(S).Y, 7 * S, 0); }
        void StepCrackers(float dt)
        {
            float sec = dt / 60f;
            for (int i = Crackers.Count - 1; i >= 0; i--)
            {
                var c = Crackers[i]; c.T += sec; c.Show = Math.Min(1, c.Show + sec * 2.2f);
                // 像钟摆一样晃；鼠标划过会带一下
                float want = Wind * 0.05f + (float)Math.Sin(T * 1.1f + c.X * 0.01f) * 0.02f;
                c.AngV += (want - c.Ang) * 0.02f * dt; c.AngV *= 1 - 0.035f * dt; c.Ang = Clamp(c.Ang + c.AngV * dt, -0.7f, 0.7f);
                if (c.State == 0 && Play && Math.Abs(CurVX) > 2 * S && Math.Abs(CurVX) < 500 * S)
                {
                    var b = c.At(c.N); if (Cursor.Y > c.Y && Cursor.Y < b.Y + 8 * S && Math.Abs(Cursor.X - (c.X + b.X) / 2) < 12 * S + Math.Abs(CurVX)) c.AngV += Clamp(CurVX * 0.0009f / S, -0.03f, 0.03f);
                }
                if (c.State == 1)
                {
                    var f = c.FuseTip(S); var e = c.At(c.N); float k = Math.Min(1, c.T / 0.8f);
                    if (R01() < 0.8f * dt) AddEmber(2, f.X + (e.X - f.X) * k, f.Y + (e.Y - f.Y) * k, RR(-1.6f, 1.6f) * S, RR(-1.8f, 0.4f) * S, RR(0.12f, 0.3f), RR(1f, 1.8f) * S, 0xFFF0C0, 0xFF8030, 0.94f, 0.12f * S);
                    if (c.T > 0.8f) { c.State = 2; c.T = 0; }
                }
                else if (c.State == 2)
                {
                    int before = (int)c.Burn; c.Burn += 0.27f * dt; int now = Math.Min(c.N, (int)c.Burn);
                    for (int k = before; k < now; k++)
                    {
                        var p = c.At(c.N - k); float sx = ((k & 1) == 0 ? -1 : 1) * 5 * S;
                        PaperBurst(p.X + sx, p.Y, k % 2 == 0 ? 5 : 4, 4.6f); GroundSparks(p.X + sx, p.Y, 6, 4.4f, 0xFFE6A8);
                        AddFlash(p.X, p.Y, 150 * S, 0xFFC27A, 0.7f, 0.13f); if (k % 2 == 0) AddPuff(p.X, p.Y, 7 * S, 0.34f);
                        AddFx(0, p.X + sx * 1.4f, p.Y, RR(9, 14) * S, 0.12f); c.AngV += RR(-0.02f, 0.02f); Sound(3);
                    }
                    if (now > before) Noise(c.X, c.At(c.Left).Y, 240 * S);
                    if (now >= c.N) { c.State = 3; c.T = 0; c.Show = 0; if (c.Pole != null) { Crackers.RemoveAt(i); continue; } }
                }
                else if (c.State == 3 && c.T > 50) { c.State = 0; c.T = 0; c.Burn = 0; c.Show = 0; c.Ang = 0.12f; }     // 过一会儿重新挂上一串
            }
        }

        // ---- 每帧 ----
        void StepFire(float dt)
        {
            float sec = dt / 60f;
            DimNow += ((Dim ? DimWant : 0) - DimNow) * Math.Min(1, 0.04f * dt); if (DimNow < 0.004f && DimWant <= 0) DimNow = 0;
            StepShow(sec); StepTubes(dt); StepCrackers(dt);
            for (int i = Rockets.Count - 1; i >= 0; i--)
            {
                var r = Rockets[i]; r.VY += 0.17f * S * dt; r.X += (r.VX + (float)Math.Sin(r.Ph + T * 17) * 0.25f * S) * dt; r.Y += r.VY * dt;
                AddEmber(5, r.X, r.Y, RR(-0.35f, 0.35f) * S, RR(0.2f, 1.2f) * S, RR(0.25f, 0.6f), RR(1f, 1.9f) * S, 0xFFE3A6, 0xFF8A3C, 0.95f, 0.03f * S);
                if (r.VY > -1.3f * S) { Rockets.RemoveAt(i); Burst(r.Type, r.X, r.Y, r.R, r.Color); }
            }
            int cap = Cap; if (EmN > cap) EmN = cap;
            float d1 = dt;
            for (int i = 0; i < EmN; )
            {
                Em[i].Life -= sec;
                if (Em[i].Life <= 0)
                {
                    if (Em[i].Kind == 4)     // 千轮：到头了再炸一小朵
                    {
                        float x = Em[i].X, y = Em[i].Y; int c = Em[i].Rgb2, n = (int)(17 * Math.Max(0.45f, Cap / 2600f)); Em[i] = Em[--EmN];
                        Sphere(x, y, RR(26, 38) * S, n, 0, 0.93f, 0.025f * S, 0.8f, 2.7f, c, 0xFFF2D8, 0.95f); AddFlash(x, y, 110 * S, c, 0.35f, 0.25f); LastBurstT = T; continue;
                    }
                    Em[i] = Em[--EmN]; continue;
                }
                float dr = 1 - (1 - Em[i].Drag) * d1; if (dr < 0) dr = 0;
                Em[i].VX *= dr; Em[i].VY = Em[i].VY * dr + Em[i].Grav * d1;
                Em[i].X += (Em[i].VX + Wind * 0.05f * S) * d1; Em[i].Y += Em[i].VY * d1;
                if (Em[i].Kind == 1)
                {
                    float a = Math.Min(1, 0.16f * d1), b = Math.Min(1, 0.11f * d1);
                    Em[i].MX += (Em[i].X - Em[i].MX) * a; Em[i].MY += (Em[i].Y - Em[i].MY) * a; Em[i].TX += (Em[i].MX - Em[i].TX) * b; Em[i].TY += (Em[i].MY - Em[i].TY) * b;
                }
                i++;
            }
            for (int i = Flashes.Count - 1; i >= 0; i--) { Flashes[i].Life -= sec; if (Flashes[i].Life <= 0) Flashes.RemoveAt(i); }
            for (int i = Glows.Count - 1; i >= 0; i--) { Glows[i].Life -= sec; Glows[i].Y += 0.12f * S * dt; if (Glows[i].Life <= 0) Glows.RemoveAt(i); }
            for (int i = Puffs.Count - 1; i >= 0; i--)
            {
                var p = Puffs[i]; p.Life -= sec; p.X += p.VX * dt; p.Y += p.VY * dt; p.R += p.Grow * sec; p.VX *= 1 - 0.02f * dt;
                if (p.Life <= 0) Puffs.RemoveAt(i);
            }
        }

        // ================= 烟花秀 =================
        public class Cue { public float T, FX, FY, R; public int Type, Color; public bool Ground; public Rectangle Scr; }
        readonly List<Cue> cues = new List<Cue>();
        float showT; public bool ShowOn { get { return cues.Count > 0; } }
        public float ShowLeft { get { return cues.Count == 0 ? 0 : cues[cues.Count - 1].T - showT; } }
        void AddCue(float t, Rectangle scr, float fx, float fy, int type, float r, int color)
        {
            var c = new Cue(); c.T = t; c.Scr = scr; c.FX = fx; c.FY = fy; c.Type = type; c.R = r; c.Color = color; cues.Add(c);
        }
        // big = 零点那场（所有屏幕、更长）；否则是“来一场烟花”
        int PickSmall() { int r = Rnd.Next(10); return r < 4 ? FwPeony : (r < 7 ? FwMum : (r < 9 ? FwPalm : FwDouble)); }
        public void StartShow(bool big)
        {
            if (cues.Count > 0 && !big) return;
            cues.Clear(); showT = 0;
            var list = big ? Screens : new List<Rectangle> { Main };
            foreach (var scr in list)
            {
                float t = 0.1f; int c = Rnd.Next(8);
                if (!big)
                {
                    // 起：两边各一发 → 承：依次点亮 → 转：柳树和千轮 → 合：一起来
                    AddCue(t, scr, .3f, .34f, FwPeony, 150, c); AddCue(t + .5f, scr, .7f, .3f, FwDouble, 155, c + 2);
                    AddCue(t + 1.9f, scr, .18f, .4f, FwMum, 140, c + 1); AddCue(t + 2.2f, scr, .5f, .24f, FwThousand, 170, c); AddCue(t + 2.6f, scr, .82f, .38f, FwMum, 140, c + 3);
                    AddCue(t + 4.4f, scr, .5f, .32f, FwSheep, 185, 1);
                    AddCue(t + 6.3f, scr, .28f, .28f, FwWillow, 185, 1); AddCue(t + 6.6f, scr, .72f, .28f, FwWillow, 185, 1); AddCue(t + 7.2f, scr, .5f, .42f, FwHeart, 130, 0);
                    AddCue(t + 9.2f, scr, .5f, .3f, FwFu, 185, 1);
                    for (int i = 0; i < 5; i++) AddCue(t + 11.0f + i * .16f, scr, .14f + i * .18f, .3f + (i % 2) * .1f, i % 2 == 0 ? FwPeony : FwPalm, 140, c + i);
                    AddCue(t + 12.4f, scr, .34f, .24f, FwThousand, 175, c); AddCue(t + 12.6f, scr, .66f, .24f, FwThousand, 175, c + 4); AddCue(t + 13.4f, scr, .5f, .26f, FwWillow, 215, 1);
                    for (float q = .9f; q < 14; q += RR(.5f, .8f)) AddCue(t + q, scr, RR(.06f, .94f), RR(.14f, .5f), PickSmall(), RR(70, 120), Rnd.Next(8));      // 中间不断有小的补上
                    continue;
                }
                for (int i = 0; i < 5; i++) AddCue(t + Math.Abs(i - 2) * .22f, scr, .1f + i * .2f, .3f + Math.Abs(i - 2) * .05f, FwDouble, 150, c + i);
                AddCue(t + 2.2f, scr, .5f, .19f, FwYang, 145, 0);
                AddCue(t + 4.2f, scr, .22f, .3f, FwSheep, 160, 1); AddCue(t + 4.5f, scr, .78f, .3f, FwSheep, 160, 1); AddCue(t + 5.2f, scr, .5f, .22f, FwThousand, 180, 0);
                for (int i = 0; i < 6; i++) AddCue(t + 7.2f + i * .34f, scr, i % 2 == 0 ? .12f + i * .06f : .88f - i * .06f, .24f + i * .04f, i % 3 == 0 ? FwMum : (i % 3 == 1 ? FwPeony : FwPalm), 140, c + i);
                AddCue(t + 10.4f, scr, .5f, .3f, FwFu, 205, 1);
                AddCue(t + 12.4f, scr, .2f, .25f, FwWillow, 200, 1); AddCue(t + 12.6f, scr, .5f, .2f, FwWillow, 215, 1); AddCue(t + 12.8f, scr, .8f, .25f, FwWillow, 200, 1);
                AddCue(t + 15.2f, scr, .34f, .32f, FwHeart, 135, 0); AddCue(t + 15.5f, scr, .66f, .32f, FwHeart, 135, 0);
                for (int i = 0; i < 14; i++) AddCue(t + 17.2f + i * .3f, scr, RR(.1f, .9f), RR(.18f, .46f), PickType(), RR(110, 165), c + i);
                for (int i = 0; i < 7; i++) AddCue(t + 22.2f + i * .09f, scr, .08f + i * .14f, .3f - (float)Math.Sin(i / 6.0 * Math.PI) * .12f, i == 3 ? FwThousand : FwDouble, 155, c + i);
                AddCue(t + 24.2f, scr, .5f, .24f, FwWillow, 260, 1);
                for (float q = .5f; q < 24.5f; q += RR(.3f, .52f)) { float fx = RR(.04f, .96f); AddCue(t + q, scr, fx, RR(.12f, .54f), PickSmall(), RR(75, 135), Rnd.Next(8)); }
            }
            cues.Sort(delegate(Cue a, Cue b) { return a.T.CompareTo(b.T); });
        }
        public void StopShow() { cues.Clear(); showT = 0; }
        void StepShow(float sec)
        {
            if (cues.Count == 0) { DimWant = countBig > 0 ? 0.3f : 0; return; }
            showT += sec; DimWant = 0.38f;
            while (cues.Count > 0 && cues[0].T <= showT)
            {
                var c = cues[0]; cues.RemoveAt(0);
                float x = c.Scr.Left + c.Scr.Width * c.FX, y = c.Scr.Top + c.Scr.Height * c.FY, sx = x + (c.Scr.Left + c.Scr.Width * 0.5f - x) * 0.25f + RR(-30, 30) * S;
                float r = c.R * 1.28f * S * Clamp(c.Scr.Height / (1000f * S), 0.6f, 1.5f);
                Launch(sx, FloorAt(sx, c.Scr.Bottom - 5) - 4 * S, x, y, c.Type, r, c.Color);
            }
            if (cues.Count == 0) showT = 0;
        }
        float countBig;      // 倒数最后几秒：大数字的显示程度
    }
}
