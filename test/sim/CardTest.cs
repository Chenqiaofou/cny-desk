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
                    s.UpdateHeld(p, 0); s.Cursor = p; Until(s, () => Sc(s, "零点") == null, 120); Run(s, 25, 1); if (s.CardT > 0 && s.HitObject(p) == Sim.CardTok) hot++;      // 停在上面不会消失
                    if (seed == 0) { Click(s, p.X, p.Y); if (s.CardWanted && s.CardT < 0) click++; } else { s.Cursor = new PointF(-9999, -9999); s.UpdateHeld(s.Cursor, 0); Run(s, 20, 1); if (s.CardT < 0 && s.HitObject(p) != Sim.CardTok && !s.CardWanted) gone++; }
                }
                Ok(shown == n, "零点拜年时冒出“存张贺年图” " + shown + "/" + n + "（开机后 " + late + " 秒）"); Ok(inside == n && table == n, "按钮没出屏幕、没压住饭桌 " + inside + "、" + table); Ok(hot == n && gone == n * 2 / 3 && click == n / 3, "停在上面不消失 " + hot + "，不理它自己没了 " + gone + "，点了开窗口 " + click);
            }
            {
                // 从鞠躬到这一段结束，按钮一直在、一直点得到；结束后 15 秒左右没了。60 帧和 30 帧都试
                int stay = 0, end = 0, move = 0, n = 0; string how = ""; var far = new PointF(-9999, -9999);
                Func<int, DateTime, Sim> night = (seed, st) => { var s = New(seed, 1920, 1080, 1); wins1 = new List<WinInfo>(); s.NowFunc = delegate { return st.AddSeconds(s.T); }; s.Cursor = far; return s; }; var eve = new DateTime(2027, 2, 5, 23, 59, 50);
                foreach (float dt in new[] { 1f, 2f }) for (int seed = 0; seed < 3; seed++)
                {
                    n++; var s = night(520 + seed, eve); Until(s, () => s.CardT > .2f, 60, dt); var p = new PointF(s.CardX, s.CardY); bool ok = true, fire = false; float last = s.CardT, part = Until(s, () => { if (Sc(s, "零点") == null) return true; fire |= s.ShowOn; if (s.CardT < 0 || s.HitObject(p) != Sim.CardTok) ok = false; return false; }, 150, dt);
                    if (ok && fire && part > 16) stay++; if (s.CardT > last + part - 1) move++; float after = Until(s, () => s.CardT < 0, 60, dt); if (after > 14 && after < 16.5f && s.HitObject(p) != Sim.CardTok) end++; how = "烟花那段还有 " + part.ToString("0") + " 秒，结束后 " + after.ToString("0.0") + " 秒没的";
                }
                Ok(stay == n && move == n, "烟花还在放，按钮一直在、一直在浮动 " + stay + "、" + move + "/" + n); Ok(end == n, "整段结束 15 秒左右才没 " + end + "/" + n + "（" + how + "）");
                // 又点一次“重看零点”：旧的马上收掉，新的到鞠躬才来，全程最多一个，最后也没了
                { var s = night(530, eve); int came = 0; bool on = false; Action look = () => { bool now = s.CardT >= 0; if (now && !on) came++; on = now; }; Until(s, () => { look(); return s.CardT > 3; }, 60); s.StartMidnight(); look(); bool off = !on; Until(s, () => { look(); return came == 2 && s.CardT > 3; }, 60); s.StartMidnight(); look(); off &= !on; Until(s, () => { look(); return came == 3 && s.CardT < 0; }, 200); Ok(off && came == 3 && s.CardT < 0 && Sc(s, "零点") == null, "连着重看两次：每次只有一个，最后收掉（前后出来 " + came + " 次）"); }
                // 被打断：剧情被清场、换分辨率、藏起来两小时再打开
                { var s = night(531, eve); Until(s, () => s.CardT > 3, 60); s.EndScene("零点"); float a = Until(s, () => s.CardT < 0, 60); s = night(532, eve); Until(s, () => s.CardT > 3, 60); var all = new Rectangle(0, 0, 1280, 720); s.SetDisplay(all, new List<Rectangle> { all }, new List<Rectangle> { new Rectangle(0, 0, 1280, 680) }, 0, 1); bool b = s.CardT < 0; double skip = 0; var z = night(533, eve); z.NowFunc = delegate { return eve.AddSeconds(z.T + skip); }; Until(z, () => z.CardT > 3, 60); skip = 7200; float c = Until(z, () => z.CardT < 0, 200); Ok(a > 13 && a < 16.5f && b && c < 90 && z.CardT < 0 && Sc(z, "零点") == null, "被打断也收得掉：清场后 " + a.ToString("0") + " 秒，换分辨率马上，藏两小时再打开 " + c.ToString("0") + " 秒"); }
            }
            { var s = New(9, 1280, 800, 1); var h = new FakeHost { Shown = true }; var u = new PanelUI(s, h); var bm = new Bitmap(PanelUI.W, PanelUI.H, System.Drawing.Imaging.PixelFormat.Format32bppPArgb); Draw.PaintPanel(Graphics.FromImage(bm), u, 1); u.Press(220, 667); u.Release(220, 667); Ok(h.Log.EndsWith("图"), "控制窗口“来热闹”最下面能打开贺年图"); }
            {
                string[] w = { "祝爸妈身体健康", new string('福', 40), "Wishing Grandma, Grandpa and everyone joy", new string('W', 40), "一二三四五六七八九十一二三四五六七八九十 abc defg hijk lmn", "🎉🎉🎉🎉🎉🎉🎉🎉🎉🎉🎉🎉🎉🎉🎉🎉🎉🎉🎉🎉", "好" }; int fit = 0; var c = new GreetCard(5); var bare = (int[])typeof(GreetCard).GetField("scene", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(c); var a0 = (int[])c.Out.Clone();
                foreach (string q in w) { c.Wish = q; int lo = 9999, hi = -1, top = 9999, bot = -1; for (int y = 0; y < GreetCard.H; y++) for (int x = 0; x < GreetCard.W; x++) { if (((c.Out[y * GreetCard.W + x] ^ bare[y * GreetCard.W + x]) & 0xFFFFFF) != 0) { lo = Math.Min(lo, x); hi = Math.Max(hi, x); top = Math.Min(top, y); bot = Math.Max(bot, y); } } if (lo > 135 && hi < GreetCard.W - 135 && top > 505 && bot < 712) fit++; else Console.WriteLine("    “" + q + "” 红纸 " + lo + "～" + hi + "，" + top + "～" + bot); }
                Ok(fit == w.Length, "长短句子的红纸都在两条春联中间 " + fit + "/" + w.Length); c.Wish = ""; int dif = 0; for (int i = 0; i < a0.Length; i++) if (a0[i] != c.Out[i]) dif++; Ok(dif == 0, "删掉自己写的，回到默认那句"); c.Shuffle(6); dif = 0; for (int i = 0; i < a0.Length; i++) if (a0[i] != c.Out[i]) dif++; Ok(dif > a0.Length / 40, "点一下换一张：变了 " + (100.0 * dif / a0.Length).ToString("0") + "%"); int clear = 0; foreach (int v in c.Out) if ((uint)v >> 24 != 255) clear++; Ok(clear == 0, "整张不透明"); Ok(GreetCard.FileName.IndexOfAny(System.IO.Path.GetInvalidFileNameChars()) < 0 && GreetCard.FileName.IndexOf(':') < 0, "默认文件名 " + GreetCard.FileName);
            }
        }
        // 假装是 Windows：字体里没有的字、看不见的符号，画出来都是方框；表情字体只有单色的，也不会把几个人拼起来
        static int fakeBoxes; static readonly List<string> fakeSaid = new List<string>();
        static string FakeWin(string s, string font)
        {
            var o = new System.Text.StringBuilder(); bool emo = font.StartsWith("Segoe UI Emoji"), sym = font.StartsWith("Segoe UI Symbol");
            for (int i = 0; i < s.Length; i++)
            {
                int c = char.IsSurrogatePair(s, i) ? char.ConvertToUtf32(s, i++) : s[i]; bool pic = c >= 0x1F000 || c >= 0x2600 && c <= 0x27BF, no = c >= 0xFE00 && c <= 0xFE0F || c >= 0x200B && c <= 0x200F || c == 0x20E3 || c == 0x2FE3 || c >= 0x1FA00 || c == 0x1F8FF || pic && !emo && !(sym && c < 0x10000);
                if (no) { o.Append('▯'); fakeBoxes++; } else o.Append(pic ? "◆●▲■"[c % 4].ToString() : char.ConvertFromUtf32(c));
            }
            fakeSaid.Add(s); return o.ToString();
        }
        static void EmojiCheck()
        {
            Console.WriteLine("== 贺年图里的表情（假 Windows）"); var c = new GreetCard(5); int bad = 0; string why = "";
            Func<string, int[]> draw = q => { c.Wish = q; c.Wish = "x"; fakeBoxes = 0; fakeSaid.Clear(); c.Wish = q; if (fakeBoxes > 0) { bad++; why += " “" + q + "”"; } return (int[])c.Out.Clone(); }; Func<string, string, bool> same = (p, q) => { var a = draw(p); var b = draw(q); for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false; return true; };
            System.Drawing.CGText.Fake = FakeWin; Draw.ForgetMarks();
            try
            {
                Ok(same("Hello from Windows 🎆🐑❤️", "Hello from Windows 🎆🐑❤"), "看不见的符号没画出来"); Ok(same("好👍🏽呀", "好👍呀"), "带肤色的画成不带肤色的"); Ok(same("我们👨‍👩‍👧一家", "我们👨👩👧一家"), "一家三口拆成三个人"); Ok(same("新年好\U0001FAE9", "新年好"), "电脑里没有的表情跳过"); Ok(same("1️⃣ 月", "1 月"), "按键数字画成数字"); Ok(same("\U0001FAE9\u200D", ""), "一个都画不出来：用默认那句");
                draw("Hello from Windows 🎆🐑❤️"); int serif = 0; foreach (var q in fakeSaid) if (q == "Hello from Windows") serif++; Ok(serif > 0 && !fakeSaid.Exists(q => q.Contains("Hello") && q.Contains("🎆")), "字和表情分开画"); foreach (var q in new[] { "🇨🇳加油", "👩🏻‍🚀🏳️‍🌈☺️", new string('福', 20) + "🎉🎉🎉🎉🎉🎉🎉🎉🎉🎉", "©️2027 ★ →", "\uD83C", "🎆", "🧧恭喜🧧发财🧧" }) draw(q); Ok(bad == 0, "图上没有方框" + why);
            }
            finally { System.Drawing.CGText.Fake = null; Draw.ForgetMarks(); }
            // 换回 Mac：还是彩色的；前面的字跟没有表情时用同一种字体
            Func<string, int> hues = q => { c.Wish = "　"; c.Wish = q; int n = 0; for (int y = 540; y < 670; y++) for (int x = 200; x < 880; x++) { int v = c.Out[y * GreetCard.W + x], b = v & 255, r = (v >> 16) & 255; if (b > r + 30 && b > 130) n++; } return n; }; int blue = hues("新年好💙💙"), none = hues("新年好"); Ok(blue > 800 && none < 50, "Mac 上还是彩色的 " + blue + "（没表情时 " + none + "）");
        }
        static void Cards(string[] a)
        {
            int n = a.Length > 1 ? int.Parse(a[1]) : 1, seed = a.Length > 2 ? int.Parse(a[2]) : 1; string l = Lang.T("zh", "en");
            CardWindow(Out + "/cardwin-" + l + ".png", false, 600, 2, Lang.T("祝爸妈身体健康", "Miss you, Mom and Dad")); CardWindow(Out + "/cardwin-" + l + "-dark.png", true, 430, 2, "");
            for (int i = 0; i < n; i++) { var sw = Stopwatch.StartNew(); var c = new GreetCard(seed + i); double t = sw.Elapsed.TotalMilliseconds; sw.Restart(); if (a.Length > 3) c.Wish = a[3]; Console.WriteLine("画一张 " + t.ToString("0") + " 毫秒，改字 " + sw.Elapsed.TotalMilliseconds.ToString("0") + " 毫秒"); Png.Write(Out + "/card-" + l + "-" + (seed + i) + ".png", GreetCard.W, GreetCard.H, c.Out, unchecked((int)0xFF000000)); }
        }
    }
}
