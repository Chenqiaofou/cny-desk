// 英文界面：./run.sh en
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace CnyDesk
{
    static partial class Test
    {
        const string Str = "\"((?:[^\"\\\\]|\\\\.)*)\"";
        static bool Han(string s) { foreach (char c in s) if (c > 0x2E7F && c != '福') return true; return false; }
        static string Root() { var d = new DirectoryInfo(AppContext.BaseDirectory); while (d != null && !File.Exists(Path.Combine(d.FullName, "pack.py"))) d = d.Parent; return d.FullName; }
        // 源码里每一对“中文、英文”
        static List<string[]> Pairs(string file)
        {
            var o = new List<string[]>(); string t = File.ReadAllText(file); foreach (Match m in Regex.Matches(t, @"\bT\(\s*" + Str + @",\s*" + Str + @"\s*\)")) o.Add(new[] { m.Groups[1].Value, m.Groups[2].Value });
            foreach (Match m in Regex.Matches(t, @"new Lines\(new\[\] \{(.*?)\}, new\[\] \{(.*?)\}\)")) { var a = Regex.Matches(m.Groups[1].Value, Str); var b = Regex.Matches(m.Groups[2].Value, Str); for (int i = 0; i < Math.Max(a.Count, b.Count); i++) o.Add(new[] { i < a.Count ? a[i].Groups[1].Value : "", i < b.Count ? b[i].Groups[1].Value : a[0].Groups[1].Value }); }
            return o;
        }
        static int En()
        {
            bad = 0; string root = Root(); int n = 0; var wrong = new List<string>(); var talk = new List<string>();
            foreach (var f in Directory.GetFiles(root + "/src", "*.cs").Concat(new[] { root + "/mac/Core.cs", root + "/mac/Shell.swift" }))
                foreach (var p in Pairs(f)) { n++; if (Han(p[1]) || p[1].Trim() == "" && p[0] != "！") wrong.Add(Path.GetFileName(f) + "：" + p[0]); string b = Path.GetFileName(f); if (b == "Fest.cs" || b == "Pets.cs" || b == "Goods.cs" || b == "Decor.cs") foreach (var q in p[1].Split('|')) if (!talk.Contains(q)) talk.Add(q); }
            foreach (var w in wrong) Console.WriteLine("    " + w); Ok(n > 250 && wrong.Count == 0, n + " 句中文都配了英文，英文里没夹中文");
            string sw = File.ReadAllText(root + "/mac/Shell.swift"), he = Regex.Match(sw, "let helpEn = \"\"\"\n(.*?)\n\"\"\"", RegexOptions.Singleline).Groups[1].Value; Ok(he == PanelUI.HelpEn, "“怎么玩”两边一样");
            Ok(Lunar.Say(new DateTime(2026, 12, 23)) == "44 days to Chinese New Year’s Eve" && Lunar.Say(new DateTime(2027, 2, 4)) == "1 day to Chinese New Year’s Eve" && Lunar.Say(new DateTime(2027, 2, 6)).EndsWith("Year of the Sheep") && Lunar.Say(new DateTime(2027, 2, 9)) == "Day 4 of the New Year", "日子说得对：" + Lunar.Say(new DateTime(2026, 12, 23)));

            // 真的跑起来，把冒出来的每句话都记下
            var said = new SortedSet<string>(); int leak = 0; float widest = 0; var days = new[] { new DateTime(2027, 1, 10, 20, 0, 0), new DateTime(2027, 2, 5, 23, 57, 0), new DateTime(2027, 2, 6, 10, 0, 0), new DateTime(2027, 2, 20, 20, 0, 0), new DateTime(2027, 1, 10, 2, 0, 0) };
            for (int d = 0; d < 15; d++)
            {
                var s = New(700 + d, 1280, 800, 1); s.Busy = 2; var day = days[d % 5]; s.NowFunc = delegate { return day.AddSeconds(s.T); }; wins1 = new List<WinInfo> { Win(1, 300, 240, 620, 420) }; var r = new Random(d);
                for (int i = 0; i < 60 * 60 * 6; i++)
                {
                    s.SetWindows(wins1); s.Step(1); if (i % 3000 == 1500) { switch (r.Next(9)) { case 0: s.StartNian(); break; case 1: s.StartAunt(); break; case 2: s.StartLion(); break; case 3: s.StartSweep(); break; case 4: s.StartEat(); break; case 5: s.StartCaishen(); break; case 6: s.StartCart(); break; case 7: s.StartSheep(); break; default: s.StartFireworkScene(true); break; } }
                    if (i % 40 == 0) { var pt = new PointF(r.Next(1280), r.Next(800)); if (r.Next(3) > 0) { if (s.Guests.Count > 0 && r.Next(2) == 0) { var q = s.Guests[r.Next(s.Guests.Count)]; pt = new PointF(q.X, q.Bottom - q.H * .5f); } else if (s.Packets.Count > 0) { var q = s.Packets[r.Next(s.Packets.Count)]; pt = new PointF(q.X, q.Y - 6); } else if (s.Pets.Count > 0) { var q = s.Pets[r.Next(s.Pets.Count)]; pt = new PointF(q.X, q.Bottom - q.H * .5f); } } long ms = i * 1000L / 60; s.MouseDown(pt, ms); s.MouseUp(ms); }
                    foreach (var b in s.Bubbles) if (said.Add(b.Text) && Han(b.Text)) { leak++; Console.WriteLine("    漏了：" + b.Text); } if (s.BigTextT >= 0 && Han(s.BigText2)) { leak++; s.BigText2 = "x"; }
                }
            }
            Ok(leak == 0 && said.Count > 60, "跑了一个半小时，冒出 " + said.Count + " 种英文，没有漏翻的");

            // 每句话画成气泡，一张图看完
            using (var b = new Board(1500, 60 + (talk.Count + 2) / 3 * 44, 1, 0, 0))
            {
                var s = New(1, b.W, b.H + 60, 1); s.AutoScenes = false; s.Lanterns = false; s.ShowTable = false; s.PetLevel = 0; s.SyncPets(); s.Pets.Clear(); s.Bubbles.Clear();
                for (int i = 0; i < talk.Count; i++) { var q = s.Note(250 + i % 3 * 500, 60 + i / 3 * 44, talk[i], i % 3 == 1 ? 1 : 0, 9999); q.T = 2; widest = Math.Max(widest, talk[i].Length); }
                b.Draw(s); Png.Write(Out + "/talk-en.png", b.W, b.H, b.Pixels(), unchecked((int)0xFF3A4A70)); Console.WriteLine("  气泡 " + talk.Count + " 句，最长 " + widest + " 个字母：" + Out + "/talk-en.png");
            }
            // 倒计时和零点的大字
            using (var b = new Board(1280, 800, 1, 0, 0))
            {
                var s = New(9, 1280, 800, 1); var day = new DateTime(2027, 2, 5, 23, 59, 20); s.NowFunc = delegate { return day.AddSeconds(s.T); }; var ws = new List<WinInfo> { Win(1, 300, 240, 620, 420) };
                for (int i = 0; i < 60 * 45; i++) { s.SetWindows(ws); s.Step(1); if (i == 60 * 20) { b.Draw(s); Compose(s, b, Out + "/count-en.png", true); } if (i > 60 * 40 && i % 2 == 0) b.Draw(s); } b.Draw(s); Compose(s, b, Out + "/midnight-en.png", true);
            }
            Console.WriteLine(bad == 0 ? "全部通过" : "没过的有 " + bad + " 项"); return bad == 0 ? 0 : 1;
        }
    }
}
