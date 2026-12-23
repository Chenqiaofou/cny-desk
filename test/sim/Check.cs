// 查错：./run.sh soak [场景数] [从哪个种子开始]   随机乱来，看会不会出错
//       ./run.sh check                          每个玩法从头到尾走一遍
//       ./run.sh perf                           量流畅度
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;

namespace CnyDesk
{
    static partial class Test
    {
        static int bad; static void Ok(bool v, string what) { Console.WriteLine((v ? "  ✓ " : "  ✗✗ ") + what); if (!v) bad++; }
        static bool Nan(params float[] v) { foreach (float x in v) if (float.IsNaN(x) || float.IsInfinity(x)) return true; return false; }
        // 任何时候都必须成立的事
        static readonly Dictionary<Pet, float> airT = new Dictionary<Pet, float>();
        static string Broken(Sim s, float sec)
        {
            foreach (var p in s.Pets)
            {
                if (Nan(p.X, p.Bottom, p.VX, p.VY, p.Tilt, p.HopY)) return "小人坐标坏了 " + p.Kind; if (p.State != 2 && p.X < s.VS.Left - 60 * s.S || p.State != 2 && p.X > s.VS.Right + 60 * s.S || p.State != 2 && p.Bottom > s.VS.Bottom + 60 * s.S || p.X < s.VS.Left - 300 * s.S || p.X > s.VS.Right + 300 * s.S) return "小人跑出屏幕 " + p.Kind + " " + p.X + "," + p.Bottom + " 态" + p.State + " 戏" + (p.Scene == null ? "" : p.Scene.Name) + " 屏" + s.VS + " 站" + (p.On == null ? "空" : p.On.Rect.ToString());
                if (p.State == 3 && p.Scene == null) return "没在演戏却飘着 " + p.Kind; if (p.Scene != null && !s.Scenes.Contains(p.Scene)) return "剧情没了人还没放"; if (p.State == 2 && s.Held != p) return "没人拎却悬着";
                float t; airT.TryGetValue(p, out t); t = p.State == 0 ? t + sec : 0; airT[p] = t; if (Environment.GetEnvironmentVariable("TR") == "1" && t > 6 && ((int)(t * 60)) % 60 == 0) Console.WriteLine("   半空 " + t.ToString("0") + " 秒 " + p.X.ToString("0") + "," + p.Bottom.ToString("0") + " VY" + p.VY.ToString("0.0") + " 伞" + p.Umb + " 戏" + (p.Scene == null ? "" : p.Scene.Name) + " 屏" + s.Main);
                if (t > 30) return "卡在半空 " + p.Kind + " " + p.X + "," + p.Bottom + " VY" + p.VY;
                if (p.State == 1 && p.On == null) return "站在空气上 " + p.Kind;
            }
            foreach (var g in s.Guests) if (Nan(g.X, g.Bottom)) return "客人坐标坏了 " + g.Kind;
            foreach (var b in s.Bits) if (Nan(b.X, b.Y, b.VX, b.VY)) return "碎纸坐标坏了";
            for (int i = 0; i < s.EmN; i++) if (Nan(s.Em[i].X, s.Em[i].Y, s.Em[i].VX, s.Em[i].VY)) return "火星坐标坏了";
            foreach (var g in s.Packets) if (Nan(g.X, g.Y)) return "红包坐标坏了"; foreach (var c in s.Crackers) if (Nan(c.X, c.Y, c.Ang)) return "鞭炮坐标坏了";
            foreach (var q in s.Strings) foreach (var a in q.L) if (Nan(a.X, a.Y, a.Ang)) return "灯笼坐标坏了";
            foreach (var l in s.Active) foreach (float h in l.H) if (!(h >= 0 && h <= l.Max + .01f)) return "碎红高度坏了 " + h; foreach (var l in s.Grounds) foreach (float h in l.H) if (!(h >= 0 && h <= l.Max + .01f)) return "地上碎红高度坏了 " + h;
            if (s.EmN > s.Em.Length) return "火星超了"; if (s.Bits.Count > Sim.MaxBits) return "碎纸超了"; if (s.Packets.Count > 40 || s.Flies.Count > 60 || s.Puffs.Count > 900 || s.Fxs.Count > 500 || s.Sparkles.Count > 900 || s.Bubbles.Count > 60 || s.Rockets.Count > 200 || s.Flashes.Count > 400 || s.Tubes.Count > 40 || s.Crackers.Count > 30 || s.Guests.Count > 40) return "有东西越攒越多：红包" + s.Packets.Count + " 飞" + s.Flies.Count + " 烟" + s.Puffs.Count + " 特效" + s.Fxs.Count + " 星" + s.Sparkles.Count + " 气泡" + s.Bubbles.Count + " 弹" + s.Rockets.Count + " 闪" + s.Flashes.Count + " 筒" + s.Tubes.Count + " 炮" + s.Crackers.Count + " 客" + s.Guests.Count;
            foreach (var sc in s.Scenes) if (sc.T > 241) return "剧情演不完 " + sc.Name; if (s.DimNow < -.01f || s.DimNow > 1) return "压暗程度坏了";
            return null;
        }
        static int Leftover(Board b) { int n = 0; foreach (int v in b.Pixels()) if (v != 0) n++; return n; }

        static int Soak(int count, int from)
        {
            int fails = 0; var seen = new SortedDictionary<string, int>(); var sw = Stopwatch.StartNew(); long frames = 0;
            for (int seed = from; seed < from + count; seed++)
            {
                airT.Clear(); var r = new Random(seed * 7919); var s = new Sim(seed); var boards = new List<Board>(); var wins = new List<WinInfo>(); long nextId = 1; string note = ""; int f = 0;
                try
                {
                    DateTime[] days = { new DateTime(2026, 12, 23, 15, 0, 0), new DateTime(2027, 2, 5, 23, 58, 40), new DateTime(2027, 2, 6, 10, 0, 0), new DateTime(2027, 2, 10, 9, 0, 0), new DateTime(2027, 2, 20, 20, 0, 0), new DateTime(2027, 3, 3, 2, 30, 0), new DateTime(2028, 1, 25, 23, 59, 20), new DateTime(2027, 2, 5, 12, 0, 0) };
                    var day = days[r.Next(days.Length)]; s.NowFunc = delegate { return day.AddSeconds(s.T); };
                    Action display = delegate
                    {
                        float sc = new[] { 1f, 1f, 1.25f, 1.5f, 2f }[r.Next(5)]; Size[] sz = { new Size(1920, 1080), new Size(1366, 768), new Size(2560, 1440), new Size(3840, 2160), new Size(1080, 1920), new Size(3440, 1440), new Size(1024, 768) };
                        var screens = new List<Rectangle>(); int n = r.Next(3) == 0 ? 2 : 1; int x = r.Next(4) == 0 ? -1366 : 0, y = 0; for (int i = 0; i < n; i++) { var q = sz[r.Next(sz.Length)]; screens.Add(new Rectangle(x, y, q.Width, q.Height)); if (r.Next(3) == 0) { y += q.Height; } else x += q.Width; }
                        var vs = screens[0]; foreach (var q in screens) vs = Rectangle.Union(vs, q); var work = new List<Rectangle>(); foreach (var q in screens) work.Add(new Rectangle(q.X, q.Y, q.Width, q.Height - (r.Next(6) == 0 ? 0 : (int)(48 * sc)))); s.SetDisplay(vs, screens, work, r.Next(n), sc);
                        foreach (var b in boards) b.Dispose(); boards.Clear(); foreach (var q in screens) { float k = 1f / 3; boards.Add(new Board((int)(q.Width * k), (int)(q.Height * k), k, q.X, q.Y)); } note = n + " 屏 ×" + sc;
                    };
                    display(); float px = s.VS.Left + s.VS.Width / 2f, py = s.VS.Top + 300; bool down = false; int len = 60 * (90 + r.Next(80)); float tx = px, ty = py; int fps = r.Next(4);
                    for (f = 0; f < len; f++)
                    {
                        frames++; float dt = fps == 0 ? 2 : (fps == 1 ? (float)(.5 + r.NextDouble() * 2.5) : 1);
                        if (r.Next(140) == 0 && wins.Count < 9) { var m = s.Screens[r.Next(s.Screens.Count)]; bool mx = r.Next(7) == 0; wins.Insert(0, new WinInfo { Id = nextId++, Holds = !mx && r.Next(8) != 0, Max = mx, Rect = mx ? m : new Rectangle(m.X + r.Next(-100, Math.Max(1, m.Width - 200)), m.Y + r.Next(0, Math.Max(1, m.Height - 200)), 150 + r.Next(m.Width), 80 + r.Next(m.Height)) }); }
                        if (r.Next(170) == 0 && wins.Count > 0) { int i = r.Next(wins.Count); if (r.Next(2) == 0) s.ReleaseWindow(wins[i].Id); wins.RemoveAt(i); }
                        if (wins.Count > 0 && f % 400 < 70 && r.Next(2) == 0) { var w = wins[0]; w.Rect = new Rectangle(w.Rect.X + r.Next(-30, 31), w.Rect.Y + r.Next(-20, 21), Math.Max(60, w.Rect.Width + (r.Next(5) == 0 ? r.Next(-60, 60) : 0)), w.Rect.Height); }
                        if (r.Next(200) == 0 && wins.Count > 1) { int i = r.Next(wins.Count); var w = wins[i]; wins.RemoveAt(i); wins.Insert(0, w); }
                        if (f % 4 == 0) s.SetWindows(wins); if (r.Next(4000) == 0) { display(); wins.Clear(); px = Math.Max(s.VS.Left, Math.Min(s.VS.Right - 1, px)); py = Math.Max(s.VS.Top, Math.Min(s.VS.Bottom - 1, py)); tx = px; ty = py; }
                        // 鼠标：到处晃，专挑能点的东西点
                        if (r.Next(50) == 0) { tx = s.VS.Left + r.Next(s.VS.Width); ty = s.VS.Top + r.Next(s.VS.Height); int c = r.Next(9); var all = new List<Pet>(s.Pets); all.AddRange(s.Guests); if (c < 3 && all.Count > 0) { var p = all[r.Next(all.Count)]; tx = p.X; ty = p.Bottom - p.H / 2; } if (c == 3) { tx = s.TableX; ty = s.TableY - 60 * s.S; } if (c == 4) { tx = s.BoxX; ty = s.TableY - 10 * s.S; } if (c == 5 && s.Packets.Count > 0) { tx = s.Packets[0].X; ty = s.Packets[0].Y; } if (c == 6 && s.Crackers.Count > 0) { var q = s.Crackers[0].At(s.Crackers[0].N); tx = q.X; ty = q.Y; } if (c == 7 && s.Tubes.Count > 0) { tx = s.Tubes[0].X; ty = s.Tubes[0].Y - 10 * s.S; } if (c == 8 && s.Door != null) { tx = s.Door.FuX; ty = s.Door.FuY; } }
                        tx = Math.Max(s.VS.Left, Math.Min(s.VS.Right - 1, tx)); ty = Math.Max(s.VS.Top, Math.Min(s.VS.Bottom - 1, ty)); px += (tx - px) * .2f; py += (ty - py) * .2f; var pt = new PointF(px, py); long ms = f * 16L; s.UpdateHeld(pt, ms); s.MouseBusy = r.Next(300) < 20; if (wins.Count > 0) s.ActiveRect = wins[0].Rect;
                        if (!down && r.Next(18) == 0 && s.WantsMouse(pt)) { var o = s.HitObject(pt); string nm = o == Sim.TableTok ? "点桌子" : o == Sim.DumplingTok ? "点饺子" : o == Sim.PopperBoxTok ? "拿摔炮" : o == Sim.FuTok ? "点福字" : o is Pet ? "点小人" : o is Packet ? "开红包" : o is Tube ? "点烟花筒" : o is Cracker ? "点鞭炮" : o is Lantern ? "猜灯谜" : "点别的"; int v; seen.TryGetValue(nm, out v); seen[nm] = v + 1; s.MouseDown(pt, ms); down = true; } else if (down && r.Next(25) == 0) { s.MouseUp(ms); down = false; }
                        // 控制窗口里乱点
                        if (r.Next(500) == 0) switch (r.Next(16)) { case 0: s.StartShow(false); break; case 1: s.StartNian(); break; case 2: s.StartCaishen(); break; case 3: s.StartLion(); break; case 4: s.StartSweep(); break; case 5: s.StartAunt(); break; case 6: s.StartSheep(); break; case 7: s.StartEat(); break; case 8: s.StartMidnight(); break; case 9: s.PetLevel = r.Next(4); s.SyncPets(); break; case 10: s.PetSize = r.Next(3); s.SyncPets(); break; case 11: s.CoupletId = r.Next(4); s.MyCouplet = new[] { r.Next(2) == 0 ? "" : "自己写的上联很长很长很长", "下", r.Next(2) == 0 ? "" : "横批" }; break; case 12: s.Lanterns = r.Next(2) == 0; s.WinLanterns = r.Next(2) == 0; s.CoupletOn = r.Next(3) > 0; s.CrackerOn = r.Next(3) > 0; s.FuOn = r.Next(3) > 0; break; case 13: s.Snow = !s.Snow; s.Scraps = r.Next(4) > 0; s.ShowTable = r.Next(4) > 0; break; case 14: s.Cap = new[] { 2600, 1900, 1200, 500 }[r.Next(4)]; Draw.Lite = r.Next(2) == 0; break; case 15: s.NianFed = 2; s.StartNian(); break; }
                        s.Step(dt); foreach (var sc in s.Scenes) if (sc.T < .02f * dt) { int v; seen.TryGetValue(sc.Name, out v); seen[sc.Name] = v + 1; } s.Sounds.Clear();
                        string e = Broken(s, dt / 60); if (e != null) throw new Exception(e); if (f % 37 == 0 || (s.ShowOn && f % 11 == 0)) foreach (var b in boards) b.Draw(s);
                    }
                    // 收场：全部关掉，画面要擦得干干净净，不留一个点
                    if (down) s.MouseUp(f * 16L); s.StopShow(); s.EndScenes(); s.AutoScenes = false; s.PetLevel = 0; s.NianTame = false; s.SyncPets(); s.Lanterns = s.CoupletOn = s.FuOn = s.CrackerOn = s.ShowTable = s.Snow = s.Scraps = s.Countdown = false; s.Packets.Clear(); s.Poppers.Clear(); s.ClearScraps(); s.SetWindows(new List<WinInfo>()); s.MidnightYear = 9999; day = new DateTime(2027, 6, 1).AddSeconds(-s.T);
                    for (int i = 0; i < 60 * 70; i++) { s.Step(1); if (i % 29 == 0) foreach (var b in boards) b.Draw(s); if (i == 60) s.SetWindows(new List<WinInfo>()); } foreach (var b in boards) { b.Draw(s); b.Draw(s); int n = Leftover(b); if (n > 0) { b.Bmp.SavePng(Out + "/left" + seed + ".png", unchecked((int)0xFF000000)); throw new Exception("关掉以后画面没擦干净，剩 " + n + " 个点；火星" + s.EmN + " 碎纸" + s.Bits.Count + " 烟" + s.Puffs.Count + " 客" + s.Guests.Count + " 筒" + s.Tubes.Count + " 炮" + s.Crackers.Count + " 飞" + s.Flies.Count + " 气泡" + s.Bubbles.Count + " 暗" + s.DimNow + " 桌" + s.ShowTable + " 门" + (s.Door != null) + (s.OldDoor != null)); } }
                }
                catch (Exception ex) { fails++; Console.WriteLine("✗ 场景 " + seed + "（" + note + "，第 " + (f / 60f).ToString("0.0") + " 秒）：" + ex.Message + "\n" + (ex.StackTrace ?? "").Split('\n')[0].Trim()); if (fails >= 12) break; }
                foreach (var b in boards) b.Dispose();
            }
            Console.WriteLine("随机场景 " + count + " 个，出错 " + fails + " 个；共 " + frames / 3600 + " 分钟画面，跑了 " + sw.Elapsed.TotalSeconds.ToString("0") + " 秒"); string line = ""; foreach (var kv in seen) line += kv.Key + " " + kv.Value + "  "; Console.WriteLine("遇到过：" + line); return fails == 0 ? 0 : 1;
        }

        // ---------------- 每个玩法走一遍 ----------------
        static Sim Quiet(int seed, DateTime day, bool win)
        {
            var s = New(seed, 1920, 1080, 1); s.NowFunc = delegate { return day.AddSeconds(s.T); }; s.AutoScenes = false; wins1 = win ? new List<WinInfo> { Win(1, 560, 330, 800, 520) } : new List<WinInfo>(); Run(s, 8, 1); return s;
        }
        static List<WinInfo> wins1; static void Run(Sim s, float secs, float dt) { for (float t = 0; t < secs * 60; t += dt) { s.SetWindows(wins1); s.Step(dt); } }
        static float Until(Sim s, Func<bool> f, float max, float dt = 1) { float t = 0; while (t < max && !f()) { s.SetWindows(wins1); s.Step(dt); t += dt / 60; } return t; }
        static Scene Sc(Sim s, string n) { return s.Scenes.Find(q => q.Name == n); }
        static void Click(Sim s, float x, float y) { var p = new PointF(x, y); s.UpdateHeld(p, 0); s.MouseDown(p, 0); s.MouseUp(16); }

        static int Check()
        {
            bad = 0; var norm = new DateTime(2027, 1, 10, 20, 0, 0); var ground = new Func<Sim, float>(s => s.MainGround.Rect.Top);
            Console.WriteLine("== 日子");
            Ok(Lunar.NewYear(2027) == new DateTime(2027, 2, 6), "2027 年初一是 2 月 6 日"); Ok(Lunar.NewYear(2026) == new DateTime(2026, 2, 17) && Lunar.NewYear(2028) == new DateTime(2028, 1, 26) && Lunar.NewYear(2029) == new DateTime(2029, 2, 13) && Lunar.NewYear(2030) == new DateTime(2030, 2, 3), "2026、2028、2029、2030 年初一也对"); Ok(Lunar.Animal(2027) == "羊" && Lunar.Animal(2028) == "猴", "生肖：2027 羊、2028 猴");
            Ok(Lunar.Say(new DateTime(2027, 2, 5, 12, 0, 0)) == "今天是除夕" && Lunar.Say(new DateTime(2027, 2, 6)).StartsWith("大年初一") && Lunar.Say(new DateTime(2027, 2, 10)) == "初五，迎财神" && Lunar.Say(new DateTime(2027, 2, 20)) == "元宵节快乐", "除夕、初一、初五、元宵都认得"); Ok(Lunar.Say(new DateTime(2027, 2, 7)).StartsWith("正月初二") && Lunar.Say(new DateTime(2027, 2, 15)).StartsWith("正月初十") && Lunar.Say(new DateTime(2027, 2, 16)).StartsWith("正月十一") && Lunar.Say(new DateTime(2027, 2, 19)).StartsWith("正月十四"), "初二到十四叫法对：" + Lunar.Say(new DateTime(2027, 2, 15)) + " / " + Lunar.Say(new DateTime(2027, 2, 16)));
            Ok(Lunar.Say(new DateTime(2026, 12, 23)) == "离除夕还有 44 天" && Lunar.Say(new DateTime(2027, 2, 21)).StartsWith("离除夕"), "普通日子报还有几天");

            Console.WriteLine("== 小人放烟花（20 遍）"); int good = 0, dudOk = 0, sooted = 0, shots = 0; float longest = 0;
            for (int i = 0; i < 20; i++) { var s = Quiet(100 + i, norm, i % 2 == 0); s.ForceDud = i % 4 == 3 ? 1 : 2; int b0 = s.BurstCount; if (!s.StartFireworkScene(true)) { Console.WriteLine("    种子 " + i + " 没开始"); continue; } bool carry = false, put = false, light = false, ears = false, dudS = false, soot = false; float t = 0; while (Sc(s, "放烟花") != null && t < 90) { var sc = Sc(s, "放烟花"); if (sc.Cast.Count > 0) { var p = sc.Cast[0]; carry |= p.Act == Act.Carry; put |= p.Act == Act.Put; light |= p.Act == Act.Light && p.Prop == Prop.Incense; ears |= p.Act == Act.Ears; soot |= p.Soot > .5f; } foreach (var q in s.Tubes) dudS |= q.State == 5; s.SetWindows(wins1); s.Step(1); t += 1 / 60f; } longest = Math.Max(longest, t); shots += s.BurstCount - b0; bool ok = carry && put && light && ears && s.BurstCount > b0 && t < 90; if (ok) good++; else Console.WriteLine("    种子 " + i + "：抱" + carry + " 放" + put + " 点" + light + " 捂耳" + ears + " 炸" + (s.BurstCount - b0) + " 用时" + t); if (s.ForceDud == 1) { if (dudS) dudOk++; if (soot) sooted++; } }
            Ok(good == 20, "抱来、放下、点火、捂耳朵、炸开，整套走完 " + good + "/20（最长 " + longest.ToString("0") + " 秒，平均炸 " + shots / 20f + " 朵）"); Ok(dudOk == 5 && sooted == 5, "哑火 " + dudOk + "/5 次都回去看，被熏黑 " + sooted + " 次");
            { var s = Quiet(7, norm, false); s.ForceDud = 2; s.StartFireworkScene(true); Until(s, () => s.Tubes.Exists(q => q.State == 1), 40); var tb = s.Tubes.Find(q => q.State == 1); int b0 = s.BurstCount; Ok(tb != null && s.WantsMouse(new PointF(tb.X, tb.Y - 12)), "地上没点着的烟花筒能点"); if (tb != null) Click(s, tb.X, tb.Y - 12); Until(s, () => s.BurstCount > b0, 10); Ok(s.BurstCount > b0, "点一下引线，抢在小人前面放了"); }
            { var s = Quiet(8, norm, false); s.ForceDud = 2; s.StartFireworkScene(true); Until(s, () => Sc(s, "放烟花").Cast.Count > 0 && Sc(s, "放烟花").Cast[0].Act == Act.Carry, 20); var p = Sc(s, "放烟花").Cast[0]; Run(s, .5f, 1); var pt = new PointF(p.X, p.Bottom - p.H / 2); s.UpdateHeld(pt, 0); s.MouseDown(pt, 0); Ok(s.Held == p, "抱着烟花走到一半，能被拎起来"); for (int i = 0; i < 60; i++) { pt.Y -= 8; s.UpdateHeld(pt, i * 16); s.Step(1); } s.MouseUp(960); bool umb = false; Until(s, () => { umb |= p.Umb; return p.State == 1; }, 20); Ok(umb && p.State == 1, "从高处松手：撑开油纸伞，落地"); Run(s, 25, 1); Ok(Broken(s, 0) == null && s.Tubes.TrueForAll(q => q.State != 0), "剧情收拾干净，烟花筒没飘在空中"); }

            Console.WriteLine("== 年兽"); int came = 0, left = 0, pole = 0, scrap = 0; longest = 0;
            for (int i = 0; i < 12; i++) { var s = Quiet(200 + i, norm, i % 2 == 0); s.ClearScraps(); if (!s.StartNian()) continue; bool roar = false, pl = false; float mx = -9999, t = 0; while (Sc(s, "年兽来了") != null && t < 120) { var n = s.Guests.Find(q => q.Kind == 3); if (n != null) { mx = Math.Max(mx, n.X); roar |= n.Act == Act.Roar; } pl |= s.Crackers.Exists(c => c.Pole != null && c.State == 2); s.SetWindows(wins1); s.Step(1); t += 1 / 60f; } longest = Math.Max(longest, t); if (roar && mx > 600) came++; if (pl) pole++; Run(s, 6, 1); if (!s.Guests.Exists(q => q.Kind == 3) && t < 120) left++; if (s.ScrapSum(s.MainGround) > 200) scrap++; }
            Ok(came == 12 && left == 12, "来 " + came + "/12，被赶跑 " + left + "/12（最长 " + longest.ToString("0") + " 秒）"); Ok(pole >= 11, "竹竿挑鞭炮 " + pole + "/12"); Ok(scrap == 12, "放完鞭炮地上有碎红 " + scrap + "/12");
            { var s = Quiet(31, norm, false); for (int k = 0; k < 3; k++) { s.StartNian(); Run(s, 7, 1); Click(s, s.TableX, s.TableY - 60); Until(s, () => Sc(s, "年兽来了") == null, 90); Run(s, 8, 1); } Ok(s.NianFed == 3 && s.NianTame && s.Pets.Exists(p => p.Kind == 3), "喂三次饺子，年兽留下来过年（喂了 " + s.NianFed + " 次）"); Ok(s.SaveWanted, "记得存盘"); s.PetLevel = 0; s.SyncPets(); Ok(s.Pets.Count == 0, "“不要小伙伴”时它也收起来"); s.PetLevel = 2; s.SyncPets(); Ok(s.Pets.Exists(p => p.Kind == 3), "再打开它还在"); }

            Console.WriteLine("== 鞭炮和碎红");
            { var s = Quiet(9, norm, true); var c = s.Crackers.Find(q => q.Vis && q.State == 0); Ok(c != null, "窗口边上挂着鞭炮"); if (c != null) { var led = s.WinLedges[1]; for (int i = 0; i < 3 && c != null; i++) { var tip = c.At(c.N); Click(s, tip.X, tip.Y); if (i == 0) { Run(s, .3f, 1); Ok(c.State >= 1 && c.State != 0, "点一下尾巴就着了"); } Until(s, () => s.Crackers.Exists(q => q.Vis && q.State == 0), 60); c = s.Crackers.Find(q => q.Vis && q.State == 0); } for (int i = 0; i < 40; i++) s.PaperBurst(700 + i * 12, 280, 3, 1); Run(s, 5, 1); float h = 0; foreach (float v in led.H) h += v; Ok(h > 50, "碎红堆在窗口顶上（" + h.ToString("0") + "）"); wins1[0].Rect = new Rectangle(600, 340, 800, 520); s.SetWindows(wins1); h = 0; foreach (float v in led.H) h += v; Ok(h < 1 && s.Bits.Count > 10, "一拖窗口就抖下来（飞起 " + s.Bits.Count + " 片）"); Run(s, 6, 1); Ok(s.ScrapSum(s.MainGround) > 50, "落到任务栏上"); float g0 = s.ScrapSum(s.MainGround); s.StartSweep(); Until(s, () => Sc(s, "扫地") == null, 80); float mid = 0; var L = s.MainGround; for (int j = 200; j < 1500; j++) mid += L.H[j]; Ok(mid < g0 * .5f, "奶奶扫过以后干净了"); } }
            { var s = Quiet(10, new DateTime(2027, 2, 6, 14, 0, 0), false); s.MidnightYear = 2027; for (int i = 0; i < 40; i++) s.PaperBurst(300 + i * 25, ground(s) - 60, 4, 1); Run(s, 5, 1); float g0 = s.ScrapSum(s.MainGround); s.StartSweep(); bool said = false; Until(s, () => { said |= s.Bubbles.Exists(b => b.Text != null && b.Text.Contains("初一不扫")); return Sc(s, "扫地") == null; }, 60); Ok(said && s.ScrapSum(s.MainGround) > g0 * .8f, "大年初一奶奶不扫地（说了 " + said + "，碎红 " + g0.ToString("0") + " → " + s.ScrapSum(s.MainGround).ToString("0") + "）"); }

            Console.WriteLine("== 零点");
            { var s = New(11, 1920, 1080, 1); wins1 = new List<WinInfo> { Win(1, 560, 330, 800, 520) }; var st = new DateTime(2027, 2, 5, 23, 59, 40); s.NowFunc = delegate { return st.AddSeconds(s.T); }; Run(s, 3, 1); Ok(s.CountText != null && s.CountText.StartsWith("00:00:1"), "除夕角上有倒计时 " + s.CountText); var nums = new List<int>(); Until(s, () => { if (s.CountNum > 0 && (nums.Count == 0 || nums[nums.Count - 1] != s.CountNum)) nums.Add(s.CountNum); return Sc(s, "零点") != null; }, 30); Ok(string.Join(",", nums) == "10,9,8,7,6,5,4,3,2,1", "倒数 " + string.Join(",", nums)); Ok(s.Clock >= new DateTime(2027, 2, 6) && s.Clock < new DateTime(2027, 2, 6, 0, 0, 1), "正好零点开始"); int b0 = s.BurstCount, cai0 = 0; Run(s, 6, 1); Ok(s.BigText1 == "新年快乐" && s.BigText2 == "羊年大吉" && s.DimNow > .2f, "大字“新年快乐 羊年大吉”，屏幕压暗"); Run(s, 30, 1); Ok(s.BurstCount - b0 > 45, "放了 " + (s.BurstCount - b0) + " 朵"); int c1 = 0; Run(s, 60, 1); Ok(Sc(s, "零点") == null && s.DimNow < .02f && s.BigTextT < 0, "演完恢复原样"); Run(s, 30, 1); Ok(s.MidnightYear == 2027 && Sc(s, "零点") == null, "只放一次"); cai0 += c1; }
            { var s = New(12, 1920, 1080, 1); wins1 = new List<WinInfo>(); var st = new DateTime(2027, 2, 6, 0, 40, 0); s.NowFunc = delegate { return st.AddSeconds(s.T); }; Run(s, 2, 1); Ok(Sc(s, "零点") != null, "开机晚了 40 分钟：补放"); s = New(13, 1920, 1080, 1); st = new DateTime(2027, 2, 6, 9, 0, 0); s.NowFunc = delegate { return st.AddSeconds(s.T); }; Run(s, 2, 1); Ok(Sc(s, "零点") == null, "第二天早上开机：不会突然放"); s.Countdown = false; st = new DateTime(2028, 1, 25, 20, 0, 0); Run(s, 1, 1); Ok(s.CountText == null, "倒计时可以关掉"); s.StartMidnight(); Run(s, .2f, 1); Ok(s.BigText2 == "猴年大吉", "2028 年自动变成猴年"); }

            Console.WriteLine("== 彩蛋和客人");
            { var s = Quiet(14, norm, false); s.StartCaishen(); int mxp = 0; Until(s, () => { mxp = Math.Max(mxp, s.Packets.Count); return Sc(s, "财神") == null; }, 60); Ok(mxp >= 5, "财神撒了 " + mxp + " 个红包元宝"); Run(s, 4, 1); var pk = s.Packets.Find(q => q.State < 2 && q.Kind == 0); Ok(pk != null, "红包落在地上"); if (pk != null) { Click(s, pk.X, pk.Y); Run(s, .5f, 1); Ok(pk.State == 2, "点开红包：" + (pk.Text ?? "压岁钱")); } }
            { var s = Quiet(15, norm, false); s.StartMom(900, ground(s) - 30); bool say = false; Until(s, () => { say |= s.Bubbles.Exists(b => b.Text != null && (b.Text.Contains("存着") || b.Text.Contains("保管") || b.Text.Contains("放妈"))); return Sc(s, "压岁钱") == null; }, 60); Ok(say && s.Flies.Count == 0, "开到压岁钱，妈妈来收走"); }
            { var s = Quiet(16, norm, false); s.StartAunt(); Run(s, 14, 1); var a = s.Guests.Find(q => q.Kind == 6); float t = 0; if (a != null) { Click(s, a.X, a.Bottom - a.H / 2); t = Until(s, () => Sc(s, "大姨") == null, 60); } Ok(a != null && t < 40, "大姨：塞一把瓜子，" + t.ToString("0") + " 秒后走了"); }
            { int coin = 0, n = 0; var s = Quiet(17, norm, false); for (int i = 0; i < 80; i++) { s.TakeDumpling(); foreach (var q in s.Flies) if (q.Text == "$") { coin++; q.Text = "x"; } n++; Run(s, 2, 1); } Ok(coin > 2 && coin < 25, "点 " + n + " 个饺子，吃到硬币 " + coin + " 次"); }
            { var s = Quiet(18, norm, false); int b0 = s.Poppers.Count; var pt = new PointF(s.BoxX, s.TableY - 12); s.UpdateHeld(pt, 0); s.MouseDown(pt, 0); Ok(s.Holding, "从盒子里拿出摔炮"); var tg = s.Pets.Find(p => p.State == 1 && p.On == s.MainGround && p.Scene == null); for (int i = 0; i < 40; i++) { pt = new PointF(pt.X + ((tg.X + 160) - pt.X) * .2f, pt.Y + ((tg.Bottom - tg.H * .5f - 10) - pt.Y) * .2f); s.UpdateHeld(pt, i * 16); s.Step(1); } for (int i = 0; i < 5; i++) { pt.X -= 24; s.UpdateHeld(pt, 640 + i * 16); s.Step(1); } s.MouseUp(720); bool angry = false, back = false; Until(s, () => { foreach (var p in s.Pets) angry |= p.Angry > .1f; back |= s.Poppers.Exists(q => q.ScreenAge > 0); return back; }, 12); Ok(angry && back, "砸中小人：他生气，朝鼠标扔回来"); }
            { var s = Quiet(19, new DateTime(2027, 2, 20, 20, 0, 0), true); Lantern la = null; float ly = 0; foreach (var q in s.Strings) foreach (var l in q.L) for (float dy = 0; dy < 90 && la == null; dy += 3) if (l.Vis && s.HitObject(new PointF(l.X, l.Y + dy)) == l) { la = l; ly = l.Y + dy; } Ok(la != null, "元宵灯笼上有灯谜，点得到"); if (la != null) { Func<string, string> text = pre => { var b = s.Bubbles.FindLast(x => x.Text != null && x.Text.StartsWith("谜底") == (pre == "谜底")); return b == null ? "" : b.Text; }; Click(s, la.X, ly); Run(s, .3f, 1); string q1 = text(""); Click(s, la.X, ly); Run(s, .3f, 1); Ok(q1.Length > 2 && text("谜底").Length > 3, "点一下出谜面，再点出谜底：" + q1 + " → " + text("谜底")); } var s2 = Quiet(19, norm, true); bool any = false; foreach (var q in s2.Strings) foreach (var l in q.L) for (float dy = 0; dy < 90; dy += 5) any |= s2.HitObject(new PointF(l.X, l.Y + dy)) is Lantern; Ok(!any, "平常日子没有灯谜，灯笼不挡鼠标"); }
            { var s = Quiet(20, norm, true); Run(s, 3, 1); Ok(s.Door != null && s.Door.Fu, "窗口贴上春联和福字"); if (s.Door != null) { Click(s, s.Door.FuX, s.Door.FuY); Run(s, 1.5f, 1); Ok(Math.Abs(s.FuTo) > 1, "点福字，倒过来"); } s.CoupletId = 3; s.MyCouplet = new[] { "", "", "" }; Ok(s.CurCouplet()[0] == Sim.Couplets[2][0] || s.CurCouplet()[0].Length > 0, "“自己写”还没写时先用自带的"); s.MyCouplet = new[] { "上联", "下联", "横批" }; Ok(s.CurCouplet()[0] == "上联", "自己写的春联用上了"); }
            { var s = Quiet(21, new DateTime(2027, 1, 10, 2, 0, 0), false); s.StartSheep(); Run(s, 6, 1); Ok(s.Guests.FindAll(q => q.Kind == 0).Count == 6, "半夜数羊，来了 6 只"); float t = Until(s, () => Sc(s, "数羊") == null, 120); Run(s, 5, 1); Ok(t < 120 && s.Guests.Count == 0, "跳完篱笆都走了"); s.StartLion(); bool scroll = false; t = Until(s, () => { scroll |= s.ScrollT > 0; return Sc(s, "舞狮") == null; }, 90); Ok(scroll && t < 90, "舞狮吐出卷轴，" + t.ToString("0") + " 秒演完"); }
            { var s = Quiet(22, norm, true); Until(s, () => s.Pets.Exists(p => p.State == 1 && p.On == s.MainGround), 40); bool st = s.StartEat(); int eat = 0; float t = Until(s, () => { eat = Math.Max(eat, s.Pets.FindAll(p => p.Act == Act.Eat).Count); return Sc(s, "吃年夜饭") == null; }, 60); Ok(st && eat >= 1 && t < 60, "吃年夜饭：" + eat + " 个人上桌"); }

            Console.WriteLine("== 自己安排（不碰它，40 分钟）");
            { var s = New(23, 1920, 1080, 1); wins1 = new List<WinInfo> { Win(1, 560, 330, 800, 520) }; s.NowFunc = delegate { return norm.AddSeconds(s.T); }; var cnt = new SortedDictionary<string, int>(); Scene last = null; int two = 0; for (int i = 0; i < 60 * 60 * 40; i++) { if (i % 4 == 0) s.SetWindows(wins1); s.Step(1); int big = 0; foreach (var q in s.Scenes) { if (q.Big) big++; if (q.T < .02f && q != last) { int v; cnt.TryGetValue(q.Name, out v); cnt[q.Name] = v + 1; last = q; } } if (big > 1) two++; s.Sounds.Clear(); string e = Broken(s, 1 / 60f); if (e != null) { Ok(false, e); break; } } string line = ""; foreach (var kv in cnt) line += kv.Key + " " + kv.Value + " 次，"; Console.WriteLine("    " + line); Ok(cnt.ContainsKey("放烟花") && cnt["放烟花"] >= 6 && cnt.ContainsKey("年兽来了") && cnt.ContainsKey("财神") && cnt.ContainsKey("舞狮") && cnt.ContainsKey("大姨") && cnt.ContainsKey("扫地") && cnt.ContainsKey("吃年夜饭"), "放烟花、年兽、财神、舞狮、大姨、扫地、吃饭都自己来过"); Ok(!cnt.ContainsKey("数羊") && !cnt.ContainsKey("零点"), "晚上八点没有数羊和零点"); Ok(two == 0, "大场面不会两个撞在一起"); }

            Console.WriteLine("== 30 帧和 60 帧一样快");
            { string[] nm = { "财神", "舞狮", "扫地", "年兽来了", "数羊" }; Func<Sim, bool>[] go = { s => s.StartCaishen(), s => s.StartLion(), s => s.StartSweep(), s => s.StartNian(), s => s.StartSheep() }; for (int k = 0; k < nm.Length; k++) { float a = 0, b = 0; for (int i = 0; i < 4; i++) { var s = Quiet(300 + i, norm, false); go[k](s); a += Until(s, () => Sc(s, nm[k]) == null, 150, 1); s = Quiet(300 + i, norm, false); go[k](s); b += Until(s, () => Sc(s, nm[k]) == null, 150, 2); } Ok(Math.Abs(a - b) < a * .2f, nm[k] + "：60 帧 " + (a / 4).ToString("0.0") + " 秒，30 帧 " + (b / 4).ToString("0.0") + " 秒"); } }

            Console.WriteLine("== 控制窗口");
            { var s = New(24, 1920, 1080, 1); wins1 = new List<WinInfo>(); var h = new FakeHost { Shown = true }; var u = new PanelUI(s, h); int n = 0; for (int pg = 0; pg < 3; pg++) for (int rep = 0; rep < 60; rep++) { u.Page = pg; var bm = new Bitmap(PanelUI.W, PanelUI.H, System.Drawing.Imaging.PixelFormat.Format32bppPArgb); Draw.PaintPanel(Graphics.FromImage(bm), u, 1); if (rep >= u.Hits.Count) break; var q = u.Hits[rep]; if (q.R.Right > PanelUI.W + .5f || q.R.Bottom > PanelUI.H + .5f || q.R.X < 0) Ok(false, "按钮跑出窗口 " + q.Id); u.Press(q.R.X + q.R.Width / 2, q.R.Y + q.R.Height / 2); u.Release(q.R.X + q.R.Width / 2, q.R.Y + q.R.Height / 2); n++; Run(s, .2f, 1); u.Tick(.03f); } Ok(n > 50 && h.Changes > 30, "三页 " + n + " 个按钮挨个点过，没出错"); Ok(h.Log.Contains("换") && h.Log.Contains("回") && h.Log.Contains("帮") && h.Log.Contains("退"), "壁纸、怎么玩、退出都接上了"); }
            Console.WriteLine(bad == 0 ? "全部通过" : "没过的有 " + bad + " 项"); return bad == 0 ? 0 : 1;
        }

        // ---------------- 流畅度 ----------------
        static int Perf()
        {
            string[] nm = { "平时（1 个 1080p，3 个窗口）", "平时（2 个 1080p，10 个窗口）", "零点烟花最密（1 个 1080p）", "零点烟花最密（2 个 1080p，10 个窗口）", "零点，省电模式（1 个 1080p）", "零点（1 个 4K，按一半精度画）" };
            for (int m = 0; m < nm.Length; m++)
            {
                bool two = m == 1 || m == 3, mid = m >= 2, uhd = m == 5; var s = new Sim(5); s.NowFunc = delegate { return new DateTime(2027, 1, 10, 20, 0, 0); }; var a = uhd ? new Rectangle(0, 0, 3840, 2160) : new Rectangle(0, 0, 1920, 1080); var scr = new List<Rectangle> { a }; if (two) scr.Add(new Rectangle(1920, 0, 1920, 1080)); float S = uhd ? 2 : 1; var wk = new List<Rectangle>(); foreach (var q in scr) wk.Add(new Rectangle(q.X, q.Y, q.Width, q.Height - (int)(48 * S))); s.SetDisplay(two ? new Rectangle(0, 0, 3840, 1080) : a, scr, wk, 0, S);
                var wins = new List<WinInfo>(); for (int i = 0; i < (two ? 10 : 3); i++) wins.Add(Win(900 + i, (int)((100 + i * (two ? 330 : 420)) * S), (int)((180 + i % 3 * 120) * S), (int)(700 * S), (int)(500 * S))); var bs = new List<Board>(); foreach (var q in scr) bs.Add(new Board(1920, 1080, uhd ? .5f : 1f, q.X, q.Y)); Draw.Lite = m == 4; s.Cap = m == 4 ? 1200 : 2600;
                for (int i = 0; i < 600; i++) { s.SetWindows(wins); s.Step(1); foreach (var b in bs) b.Draw(s); } if (mid) { s.StartMidnight(); for (int i = 0; i < 300; i++) { s.Step(1); foreach (var b in bs) b.Draw(s); } }
                double st = 0, dr = 0, worst = 0; int n = mid ? 1200 : 1200, mxE = 0; var sw = new Stopwatch(); for (int i = 0; i < n; i++) { sw.Restart(); if (i % 5 == 0) s.SetWindows(wins); s.Step(m == 4 ? 2 : 1); double t1 = sw.Elapsed.TotalMilliseconds; foreach (var b in bs) b.Draw(s); double t2 = sw.Elapsed.TotalMilliseconds; st += t1; dr += t2 - t1; if (t2 > 20 && Environment.GetEnvironmentVariable("SLOW") == "1") Console.WriteLine("    第 " + i + " 帧 " + t2.ToString("0.0") + " 画 " + (t2 - t1).ToString("0.0") + " 火星 " + s.EmN + " 光晕 " + s.Glows.Count + " 闪 " + s.Flashes.Count + " GC" + GC.CollectionCount(0) + "/" + GC.CollectionCount(2)); worst = Math.Max(worst, t2); mxE = Math.Max(mxE, s.EmN); }
                Console.WriteLine(nm[m] + "：模拟 " + (st / n).ToString("0.000") + " 毫秒，画 " + (dr / n).ToString("0.00") + " 毫秒，最慢一帧 " + worst.ToString("0.0") + "，火星最多 " + mxE); foreach (var b in bs) b.Dispose();
            }
            Draw.Lite = false; return 0;
        }
    }
}
