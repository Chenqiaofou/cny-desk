// 贺年图：./run.sh card [张数] [种子] [一句话]
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;

namespace CnyDesk
{
    static partial class Test
    {
        // 把贺年图的窗口画出来：正常、深色、矮屏幕各一张
        static void CardWindow(string file, bool dark, float room, float k, string words)
        {
            var u = new CardUI(New(1, 1280, 800, 1)); u.Dark = dark; u.Fit(room, k); u.Words = words; if (words == "") u.Saved(true); int w = (int)Math.Round(u.FullW * k), h = (int)Math.Round(u.FullH * k);
            using (var b = new Board(w, h, 1, 0, 0)) { var at = u.PicAt; b.G.ResetTransform(); Draw.PaintCard(b.G, u, k, delegate { for (int y = 0; y < u.SH; y++) System.Runtime.InteropServices.Marshal.Copy(u.Small, y * u.SW, b.Cv.Bits + ((at.Y + y) * w + at.X) * 4, u.SW); }); b.G.Flush(System.Drawing.Drawing2D.FlushIntention.Sync); Png.Write(file, w, h, b.Pixels(), unchecked((int)0xFF000000)); }
            Console.WriteLine(file + " " + w + "×" + h + "，按钮 " + u.Hits.Count);
        }
        // 自动检查：零点的按钮、控制窗口的按钮、长句子放不放得下、每次是不是不一样
        static void CardCheck()
        {
            Console.WriteLine("== 贺年图");
            {
                int shown = 0, table = 0, inside = 0, gone = 0, hot = 0, click = 0, n = 0; string late = "";
                foreach (var size in new[] { new Size(1920, 1080), new Size(1366, 768), new Size(2560, 1440), new Size(1280, 800) }) for (int seed = 0; seed < 3; seed++)
                {
                    n++; var s = New(500 + seed, size.Width, size.Height, size.Width > 2000 ? 1.5f : 1); wins1 = new List<WinInfo>(); var st = new DateTime(2027, 2, 5, 23, 59, 50); s.NowFunc = delegate { return st.AddSeconds(s.T); };
                    float t = Until(s, () => s.CardT > 1, 60); if (s.CardT <= 1) continue; shown++; late = t.ToString("0"); var p = new PointF(s.CardX, s.CardY); float half = Sim.CardW / 2 * s.S;
                    if (s.CardX - half >= s.Main.Left && s.CardX + half <= s.Main.Right && s.CardY + Sim.CardH * s.S / 2 <= s.MainGround.Rect.Top) inside++; if (Math.Abs(s.CardX - s.TableX) > half + 40 * s.S) table++;
                    s.UpdateHeld(p, 0); s.Cursor = p; Run(s, 25, 1); if (s.CardT > 0 && s.HitObject(p) == Sim.CardTok) hot++;      // 停在上面不会消失
                    if (seed == 0) { Click(s, p.X, p.Y); if (s.CardWanted && s.CardT < 0) click++; } else { s.Cursor = new PointF(-9999, -9999); s.UpdateHeld(s.Cursor, 0); Run(s, 20, 1); if (s.CardT < 0 && s.HitObject(p) != Sim.CardTok && !s.CardWanted) gone++; }
                }
                Ok(shown == n, "零点拜年时冒出“存张贺年图” " + shown + "/" + n + "（开机后 " + late + " 秒）"); Ok(inside == n && table == n, "按钮没出屏幕、没压住饭桌 " + inside + "、" + table); Ok(hot == n && gone == n * 2 / 3 && click == n / 3, "停在上面不消失 " + hot + "，不理它自己没了 " + gone + "，点了开窗口 " + click);
            }
            { var s = New(9, 1280, 800, 1); var h = new FakeHost { Shown = true }; var u = new PanelUI(s, h); var bm = new Bitmap(PanelUI.W, PanelUI.H, System.Drawing.Imaging.PixelFormat.Format32bppPArgb); Draw.PaintPanel(Graphics.FromImage(bm), u, 1); u.Press(220, 667); u.Release(220, 667); Ok(h.Log.EndsWith("图"), "控制窗口“来热闹”最下面能打开贺年图"); }
            {
                string[] w = { "祝爸妈身体健康", new string('福', 40), "Wishing Grandma, Grandpa and everyone joy", new string('W', 40), "一二三四五六七八九十一二三四五六七八九十 abc defg hijk lmn", "🎉🎉🎉🎉🎉🎉🎉🎉🎉🎉🎉🎉🎉🎉🎉🎉🎉🎉🎉🎉", "好" }; int fit = 0; var c = new GreetCard(5); var bare = (int[])typeof(GreetCard).GetField("scene", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(c); var a0 = (int[])c.Out.Clone();
                foreach (string q in w) { c.Wish = q; int lo = 9999, hi = -1, top = 9999, bot = -1; for (int y = 0; y < GreetCard.H; y++) for (int x = 0; x < GreetCard.W; x++) { if (((c.Out[y * GreetCard.W + x] ^ bare[y * GreetCard.W + x]) & 0xFFFFFF) != 0) { lo = Math.Min(lo, x); hi = Math.Max(hi, x); top = Math.Min(top, y); bot = Math.Max(bot, y); } } if (lo > 135 && hi < GreetCard.W - 135 && top > 505 && bot < 712) fit++; else Console.WriteLine("    “" + q + "” 红纸 " + lo + "～" + hi + "，" + top + "～" + bot); }
                Ok(fit == w.Length, "长短句子的红纸都在两条春联中间 " + fit + "/" + w.Length); c.Wish = ""; int dif = 0; for (int i = 0; i < a0.Length; i++) if (a0[i] != c.Out[i]) dif++; Ok(dif == 0, "删掉自己写的，回到默认那句"); c.Shuffle(6); dif = 0; for (int i = 0; i < a0.Length; i++) if (a0[i] != c.Out[i]) dif++; Ok(dif > a0.Length / 40, "点一下换一张：变了 " + (100.0 * dif / a0.Length).ToString("0") + "%"); int clear = 0; foreach (int v in c.Out) if ((uint)v >> 24 != 255) clear++; Ok(clear == 0, "整张不透明"); Ok(GreetCard.FileName.IndexOfAny(System.IO.Path.GetInvalidFileNameChars()) < 0 && GreetCard.FileName.IndexOf(':') < 0, "默认文件名 " + GreetCard.FileName);
            }
        }
        static void Cards(string[] a)
        {
            int n = a.Length > 1 ? int.Parse(a[1]) : 1, seed = a.Length > 2 ? int.Parse(a[2]) : 1; string l = Lang.T("zh", "en");
            CardWindow(Out + "/cardwin-" + l + ".png", false, 600, 2, Lang.T("祝爸妈身体健康", "Miss you, Mom and Dad")); CardWindow(Out + "/cardwin-" + l + "-dark.png", true, 430, 2, "");
            for (int i = 0; i < n; i++) { var sw = Stopwatch.StartNew(); var c = new GreetCard(seed + i); double t = sw.Elapsed.TotalMilliseconds; sw.Restart(); if (a.Length > 3) c.Wish = a[3]; Console.WriteLine("画一张 " + t.ToString("0") + " 毫秒，改字 " + sw.Elapsed.TotalMilliseconds.ToString("0") + " 毫秒"); Png.Write(Out + "/card-" + l + "-" + (seed + i) + ".png", GreetCard.W, GreetCard.H, c.Out, unchecked((int)0xFF000000)); }
        }
    }
}
