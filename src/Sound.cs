// 除夕桌面 CnyDesk —— 声音：全部用算式合成，没有声音文件。这里只管“算出波形”，放出来在 Win.cs。C# 5 语法。
using System;

namespace CnyDesk
{
    public static class Synth
    {
        public const int Rate = 22050, Count = 10;
        // 0 咻 1 嘭 2 啪 3 鞭炮 4 咩 5 钟 6 金币 7 吼 8 鼓 9 喷花（嘶嘶的火花声）
        static readonly float[] Loud = { .13f, .62f, .38f, .34f, .30f, .34f, .20f, .46f, .55f, .10f };
        static readonly float[][] made = new float[Count][];
        public static float[] Get(int id) { if (made[id] == null) made[id] = Make(id); return made[id]; }

        static float[] Make(int id)
        {
            float[] secs = { .75f, 1.7f, .16f, .10f, .85f, 3.0f, .55f, 1.15f, .5f, .8f }; int n = (int)(secs[id] * Rate); var b = new float[n]; var r = new Random(100 + id); double ph = 0, ph2 = 0, lp = 0, lp2 = 0, hp = 0;
            for (int i = 0; i < n; i++)
            {
                double t = i / (double)Rate, k = i / (double)n, w = r.NextDouble() * 2 - 1, v = 0;
                switch (id)
                {
                    case 0: ph += (700 + 1900 * k * k + 40 * Math.Sin(t * 90)) / Rate; lp += (w - lp) * .35; v = (Math.Sin(ph * 6.2832) * .55 + (w - lp) * .22) * Math.Sin(Math.PI * Math.Min(1, k * 1.02)) * (.35 + .65 * k); break;
                    case 1:      // 闷响 + 沙沙的余音
                        lp += (w - lp) * (.03 + .22 * Math.Exp(-t * 14)); lp2 += (lp - lp2) * .5; ph += (46 + 70 * Math.Exp(-t * 22)) / Rate; hp += (w - hp) * .6;
                        v = lp2 * 3.2 * Math.Exp(-t * 4.2) + Math.Sin(ph * 6.2832) * .9 * Math.Exp(-t * 7) + (r.NextDouble() < .012 * Math.Exp(-t * 1.6) ? w * .55 : 0) * Math.Min(1, t * 6); break;
                    case 2: lp += (w - lp) * .55; v = (lp * 1.3 + w * .25) * Math.Exp(-t * 48) + Math.Sin(t * 6.2832 * 170) * .4 * Math.Exp(-t * 60); break;
                    case 3: lp += (w - lp) * .7; v = (lp + w * .35) * Math.Exp(-t * 85) + Math.Sin(t * 6.2832 * 240) * .3 * Math.Exp(-t * 90); break;
                    case 4:      // 咩：带颤音，几个谐波里挑出“诶”的味道
                        {
                            double f = 395 + 26 * Math.Sin(t * 6.2832 * 8.5) - 50 * k; ph += f / Rate; double a = 0; for (int h = 1; h <= 9; h++) { double q = f * h, g = Math.Exp(-Math.Pow((q - 640) / 300, 2)) + .75 * Math.Exp(-Math.Pow((q - 1850) / 380, 2)) + .3 * Math.Exp(-Math.Pow((q - 2700) / 400, 2)); a += Math.Sin(ph * 6.2832 * h) * g; }
                            v = a * .6 * (.62 + .38 * Math.Sin(t * 6.2832 * 8.5 + .6)) * Math.Min(1, t * 22) * Math.Min(1, (1 - k) * 5); break;
                        }
                    case 5: { double[] q = { 1, 2.0, 2.76, 3.9, 5.4 }, a = { .5, .32, .24, .12, .07 }; for (int h = 0; h < 5; h++) v += Math.Sin(t * 6.2832 * 262 * q[h]) * a[h] * Math.Exp(-t * (1.2 + h * 1.1)); v *= Math.Min(1, t * 300); break; }
                    case 6: { double d = t < .08 ? 0 : t - .08; v = Math.Sin(t * 6.2832 * 1318) * Math.Exp(-t * 16) * .6 + (t < .08 ? 0 : (Math.Sin(d * 6.2832 * 1976) + .3 * Math.Sin(d * 6.2832 * 3952)) * Math.Exp(-d * 9) * .7); break; }
                    case 7:      // 年兽吼：低低的，带点气声，不吓人
                        {
                            double f = 118 + 34 * Math.Sin(Math.PI * k) - 40 * k + 5 * Math.Sin(t * 6.2832 * 24); ph += f / Rate; ph2 += f * .5 / Rate; double a = 0; for (int h = 1; h <= 10; h++) { double q = f * h; a += Math.Sin(ph * 6.2832 * h) * (Math.Exp(-Math.Pow((q - (380 + 260 * Math.Sin(Math.PI * k))) / 210, 2)) + .2 / h); }
                            lp += (w - lp) * .12; v = (a * .5 + Math.Sin(ph2 * 6.2832) * .25 + lp * .7) * Math.Pow(Math.Sin(Math.PI * Math.Pow(k, .7)), .8); break;
                        }
                    case 9: lp += (w - lp) * .5; hp += (lp - hp) * .12; v = ((lp - hp) * .8 + (r.NextDouble() < .02 ? w * 1.2 : 0)) * Math.Sin(Math.PI * k) * (.8 + .2 * Math.Sin(t * 6.2832 * 13)); break;
                    case 8: ph += (62 + 88 * Math.Exp(-t * 30)) / Rate; lp += (w - lp) * .3; v = Math.Sin(ph * 6.2832) * Math.Exp(-t * 9) + lp * .5 * Math.Exp(-t * 55); break;
                }
                b[i] = (float)v;
            }
            float peak = .0001f; foreach (float x in b) peak = Math.Max(peak, Math.Abs(x)); int tail = Math.Min(n / 3, 500);
            for (int i = 0; i < n; i++) { b[i] = b[i] / peak * Loud[id]; if (i > n - tail) b[i] *= (n - i) / (float)tail; }
            return b;
        }
    }

    // 混音：同时最多十几个声音，太多就丢掉新的。Fill 由放音的线程调用
    public class Mixer
    {
        class Voice { public float[] B; public double Pos; public float Step, Vol; public int Wait; }
        readonly System.Collections.Generic.List<Voice> voices = new System.Collections.Generic.List<Voice>(); readonly Random rnd = new Random(); public float Volume = .6f;
        public bool Busy { get { lock (voices) return voices.Count > 0; } }
        public void Play(int id)
        {
            if (id < 0 || id >= Synth.Count) return; var b = Synth.Get(id);
            lock (voices) { int same = 0; foreach (var q in voices) if (q.B == b) same++; if (voices.Count >= 16 || same >= (id == 3 ? 6 : 4)) return; var v = new Voice(); v.B = b; v.Step = id == 5 || id == 6 ? 1 : .88f + (float)rnd.NextDouble() * .26f; v.Vol = 1f / (1 + same * .35f); v.Wait = id == 3 || id == 2 ? rnd.Next(500) : 0; voices.Add(v); }
        }
        public void Clear() { lock (voices) voices.Clear(); }
        public void Fill(short[] o, int n)
        {
            lock (voices)
                for (int i = 0; i < n; i++)
                {
                    float a = 0; for (int k = voices.Count - 1; k >= 0; k--) { var v = voices[k]; if (v.Wait > 0) { v.Wait--; continue; } int p = (int)v.Pos; if (p >= v.B.Length - 1) { voices.RemoveAt(k); continue; } float f = (float)(v.Pos - p); a += (v.B[p] * (1 - f) + v.B[p + 1] * f) * v.Vol; v.Pos += v.Step; }
                    a *= Volume; a = a / (1 + Math.Abs(a) * .55f); if (a > .98f) a = .98f; if (a < -.98f) a = -.98f; o[i] = (short)(a * 32767);      // 软压一下，不爆音
                }
        }
    }
}
