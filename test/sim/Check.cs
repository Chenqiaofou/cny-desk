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
            foreach (var g in s.Toys) { if (Nan(g.X, g.Y, g.Rot, g.Burn)) return "地上的烟花坐标坏了 " + g.Kind; if (g.T > 30 && g.State != 1) return "烟花卡住了 " + g.Kind + " 状态 " + g.State; if (s.MainGround != null && g.State == 1 && Math.Abs(g.Y - s.MainGround.Rect.Top) > 1.5f) return "烟花没贴着地 " + g.Kind; } if (s.Toys.Count > 45) return "地上的烟花越攒越多 " + s.Toys.Count; if (s.TheCart != null && Nan(s.TheCart.X, s.TheCart.Y, s.TheCart.Hop, s.TheCart.Wheel)) return "推车坐标坏了"; if (s.TheCart != null && s.TheCart.Gone <= 0 && !s.SceneOn("送年货")) return "车没人推了还在";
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
                        if (r.Next(50) == 0) { tx = s.VS.Left + r.Next(s.VS.Width); ty = s.VS.Top + r.Next(s.VS.Height); int c = r.Next(12); var all = new List<Pet>(s.Pets); all.AddRange(s.Guests); if (c < 3 && all.Count > 0) { var p = all[r.Next(all.Count)]; tx = p.X; ty = p.Bottom - p.H / 2; } if (c == 3) { tx = s.TableX; ty = s.TableY - 60 * s.S; } if (c == 4) { tx = s.BoxX; ty = s.TableY - 10 * s.S; } if (c == 5 && s.Packets.Count > 0) { tx = s.Packets[0].X; ty = s.Packets[0].Y; } if (c == 6 && s.Crackers.Count > 0) { var q = s.Crackers[0].At(s.Crackers[0].N); tx = q.X; ty = q.Y; } if (c == 7 && s.Tubes.Count > 0) { tx = s.Tubes[0].X; ty = s.Tubes[0].Y - 10 * s.S; } if (c >= 9 && s.Toys.Count > 0) { var q = s.Toys[r.Next(s.Toys.Count)]; tx = q.X; ty = q.Y - 10 * s.S; } if (c == 8 && s.Door != null) { tx = s.Door.FuX; ty = s.Door.FuY; } }
                        tx = Math.Max(s.VS.Left, Math.Min(s.VS.Right - 1, tx)); ty = Math.Max(s.VS.Top, Math.Min(s.VS.Bottom - 1, ty)); px += (tx - px) * .2f; py += (ty - py) * .2f; var pt = new PointF(px, py); long ms = f * 16L; s.UpdateHeld(pt, ms); s.MouseBusy = r.Next(300) < 20; if (wins.Count > 0) s.ActiveRect = wins[0].Rect;
                        if (!down && r.Next(18) == 0 && s.WantsMouse(pt)) { var o = s.HitObject(pt); string nm = o == Sim.TableTok ? "点桌子" : o == Sim.DumplingTok ? "点饺子" : o == Sim.PopperBoxTok ? "拿摔炮" : o == Sim.FuTok ? "点福字" : o is Pet ? "点小人" : o is Packet ? "开红包" : o is Toy ? "点地上的" + "喷窜踢鼠盘筒"[((Toy)o).Kind] : o == Sim.CartTok ? "点推车" : o is Tube ? "点烟花筒" : o is Cracker ? "点鞭炮" : o is Lantern ? "猜灯谜" : "点别的"; int v; seen.TryGetValue(nm, out v); seen[nm] = v + 1; s.MouseDown(pt, ms); down = true; } else if (down && r.Next(25) == 0) { s.MouseUp(ms); down = false; }
                        // 控制窗口里乱点
                        if (r.Next(500) == 0) switch (r.Next(19)) { case 16: s.StartCart(); break; case 17: s.SetStock(r.Next(4)); break; case 18: s.StartPlayToy(); break; case 0: s.StartShow(false); break; case 1: s.StartNian(); break; case 2: s.StartCaishen(); break; case 3: s.StartLion(); break; case 4: s.StartSweep(); break; case 5: s.StartAunt(); break; case 6: s.StartSheep(); break; case 7: s.StartEat(); break; case 8: s.StartMidnight(); break; case 9: s.PetLevel = r.Next(4); s.SyncPets(); break; case 10: s.PetSize = r.Next(3); s.SyncPets(); break; case 11: s.CoupletId = r.Next(4); s.MyCouplet = new[] { r.Next(2) == 0 ? "" : "自己写的上联很长很长很长", "下", r.Next(2) == 0 ? "" : "横批" }; break; case 12: s.Lanterns = r.Next(2) == 0; s.WinLanterns = r.Next(2) == 0; s.CoupletOn = r.Next(3) > 0; s.CrackerOn = r.Next(3) > 0; s.FuOn = r.Next(3) > 0; break; case 13: s.Snow = !s.Snow; s.Scraps = r.Next(4) > 0; s.ShowTable = r.Next(4) > 0; break; case 14: s.Cap = new[] { 2600, 1900, 1200, 500 }[r.Next(4)]; Draw.Lite = r.Next(2) == 0; break; case 15: s.NianFed = 2; s.StartNian(); break; }
                        s.Step(dt); foreach (var sc in s.Scenes) if (sc.T < .02f * dt) { int v; seen.TryGetValue(sc.Name, out v); seen[sc.Name] = v + 1; } s.Sounds.Clear();
                        string e = Broken(s, dt / 60); if (e != null) throw new Exception(e); if (f % 37 == 0 || (s.ShowOn && f % 11 == 0)) foreach (var b in boards) b.Draw(s);
                    }
                    // 收场：全部关掉，画面要擦得干干净净，不留一个点
                    if (down) s.MouseUp(f * 16L); s.StopShow(); s.SetStock(0); s.EndScenes(); s.AutoScenes = false; s.PetLevel = 0; s.NianTame = false; s.SyncPets(); s.Lanterns = s.CoupletOn = s.FuOn = s.CrackerOn = s.ShowTable = s.Snow = s.Scraps = s.Countdown = false; s.Packets.Clear(); s.Poppers.Clear(); s.ClearScraps(); s.SetWindows(new List<WinInfo>()); s.MidnightYear = 9999; day = new DateTime(2027, 6, 1).AddSeconds(-s.T);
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

            Console.WriteLine("== 推车送货、地上的烟花"); int came2 = 0, gone2 = 0, spread = 0, kinds2 = 0; float longC = 0;
            for (int i = 0; i < 12; i++)
            {
                var s = Quiet(500 + i, norm, i % 2 == 0); if (!s.StartCart()) { Console.WriteLine("    没来 " + i); continue; } bool saw = false; float t = 0; while (Sc(s, "送年货") != null && t < 60) { saw |= s.TheCart != null && s.TheCart.X > 100; s.SetWindows(wins1); s.Step(1); t += 1 / 60f; } if (saw) came2++; Run(s, 1.5f, 1); if (s.TheCart == null && s.Guests.Count == 0) gone2++; longC = Math.Max(longC, t);
                var xs = new List<float>(); var ks = new HashSet<int>(); foreach (var q in s.Toys) { xs.Add(q.X); ks.Add(q.Kind); } foreach (var q in s.Tubes) if (q.Stay) { xs.Add(q.X); ks.Add(5); } xs.Sort(); float near = 999; for (int j = 1; j < xs.Count; j++) near = Math.Min(near, xs[j] - xs[j - 1]); if (xs.Count == s.WantGoods() && near > 24 && xs[xs.Count - 1] - xs[0] > 800) spread++; else Console.WriteLine("    " + xs.Count + " 件，最近 " + near + "，跨 " + (xs.Count > 0 ? xs[xs.Count - 1] - xs[0] : 0)); if (ks.Count == 6) kinds2++;
            }
            Ok(came2 == 12 && gone2 == 12, "推车进来 " + came2 + "/12，卸完车没了、小羊也走了 " + gone2 + "/12（最长 " + longC.ToString("0") + " 秒）"); Ok(spread == 12 && kinds2 == 12, "货散在地上不挤在一起 " + spread + "/12，六样都有 " + kinds2 + "/12");
            for (int k = 0; k < 5; k++)
            {
                var s = Quiet(520 + k, norm, false); var q = new Toy(); q.Kind = k; q.State = 1; q.X = 700; q.Y = s.MainGround.Rect.Top; s.Toys.Add(q); s.Step(1); int b0 = s.BurstCount; float sum = s.ScrapSum(s.MainGround); bool want = s.WantsMouse(new PointF(700, q.Y - 10)); Click(s, 700, q.Y - 10); bool lit = q.State == 2; int most = 0; float t = 0; while (s.Toys.Contains(q) && t < 20) { s.Step(1); t += 1 / 60f; most = Math.Max(most, s.EmN); }
                Ok(want && lit && !s.Toys.Contains(q) && most > 8 && (k != 1 || s.BurstCount > b0), "点" + new[] { "喷花", "窜天猴", "二踢脚", "地老鼠", "大盘鞭炮" }[k] + "：放完收走（" + t.ToString("0.0") + " 秒，最多 " + most + " 颗火星）");
            }
            { var s = Quiet(530, norm, false); s.StartCart(); Run(s, 24, 1); var q = s.Tubes.Find(z => z.Stay); int b0 = s.BurstCount; Run(s, 60, 1); bool stay = q != null && s.Tubes.Contains(q); if (q != null) Click(s, q.X, q.Y - 12); Run(s, 4, 1); Ok(stay && s.BurstCount > b0, "推车送来的烟花筒一直留着，点了就放"); }
            { var s = Quiet(531, norm, false); s.StartCart(); Run(s, 24, 1); int n0 = s.GoodsLeft(); s.SetStock(0); Run(s, 3, 1); Ok(n0 > 3 && s.GoodsLeft() == 0 && s.Toys.Count == 0 && s.Tubes.Count == 0, "选“不要”：地上的都收走"); s.AutoScenes = true; bool c2 = false; for (int i = 0; i < 60 * 60; i++) { s.Step(1); c2 |= s.TheCart != null; } Ok(!c2, "选“不要”以后推车不再来"); }
            { var s = Quiet(532, norm, false); s.StartCart(); Run(s, 6, 1); s.EndScenes(); Run(s, 3, 1); Ok(s.TheCart == null && s.GoodsLeft() >= 3, "卸到一半被打断：车没了，货留下（" + s.GoodsLeft() + " 件）"); }
            { var s = Quiet(533, norm, false); s.AutoScenes = true; float t = Until(s, () => s.TheCart != null, 30); Ok(t < 12, "一打开推车就来（第 " + t.ToString("0") + " 秒）"); Until(s, () => s.TheCart == null, 60); Run(s, 3, 1); foreach (var q in s.Toys) if (q.State == 1) s.LightToy(q); foreach (var q in s.Tubes) if (q.Stay) s.LightTube(q); t = Until(s, () => s.TheCart != null, 240); Ok(t < 200, "放光以后推车会再来（过了 " + t.ToString("0") + " 秒）"); }
            { var s = Quiet(534, norm, false); s.StartCart(); Run(s, 24, 1); bool ok = false; for (int i = 0; i < 60 * 60 && !(ok = s.StartPlayToy()); i++) s.Step(1); int n0 = s.GoodsLeft(); Until(s, () => Sc(s, "点着玩") == null, 40); Ok(ok && s.GoodsLeft() == n0 - 1, "小人自己会去点一个"); }
            { var s = Quiet(535, norm, false); s.StartNian(); Run(s, 6, 1); var n = s.Guests.Find(z => z.Kind == 3); var q = new Toy(); q.Kind = 2; q.State = 1; q.X = n.X + 80; q.Y = s.MainGround.Rect.Top; s.Toys.Add(q); s.LightToy(q); float x0 = n.X; float t = Until(s, () => !s.Guests.Contains(n), 40); Ok(t < 40, "年兽来了在它旁边放二踢脚：吓跑"); }
            { var s = Quiet(536, norm, false); s.StartCart(); Run(s, 24, 1); s.SetDisplay(new Rectangle(0, 0, 1280, 832), new List<Rectangle> { new Rectangle(0, 0, 1280, 832) }, new List<Rectangle> { new Rectangle(0, 0, 1280, 800) }, 0, 1); Run(s, 1, 1); bool ok = s.GoodsLeft() >= 6; foreach (var q in s.Toys) ok &= q.X < 1280 && Math.Abs(q.Y - 800) < 1; foreach (var q in s.Tubes) ok &= q.X < 1280 && Math.Abs(q.Y - 800) < 1; Ok(ok, "换分辨率：地上的烟花跟着挪"); }
            { var s = Quiet(537, norm, false); s.StartCart(); Run(s, 24, 1); s.StartMidnight(); Run(s, 16, 1); Ok(s.GoodsLeft() == 0, "零点：地上的也一起放掉"); }

            Console.WriteLine("== 12-23 查出来的毛病"); Func<Sim, float, Toy> putToy = delegate(Sim q, float x) { var y = new Toy(); y.State = 1; y.X = x; y.Y = q.MainGround.Rect.Top; q.Toys.Add(y); return y; };
            Func<Sim, float, Pet> stand = delegate(Sim q, float x) { var y = q.Pets[0]; y.Stop(); y.X = x; y.State = 1; y.On = q.MainGround; y.Bottom = q.MainGround.Rect.Top; y.Think = 99; y.HopY = 0; y.Behind = false; return y; };
            {
                var s = Quiet(600, norm, false); var p = s.Pets[0]; p.State = 0; p.On = null; p.Umb = true; p.UmbT = 0; p.X = 300; p.Bottom = 200; p.VX = 12; p.VY = 1; p.Goal = float.NaN; Run(s, 1.5f, 1); float v60 = Math.Abs(p.VX), x60 = p.X;
                Ok(v60 < 1.5f && x60 < 760, "撑着伞被甩出去：横着飘会慢下来（1.5 秒后速度 " + v60.ToString("0.0") + "，飘了 " + (x60 - 300).ToString("0") + "）");
            }
            { var s = Quiet(601, norm, false); s.Pets[0].Soot = 1; Run(s, 2.5f, 1); Ok(s.Pets[0].Soot == 0, "熏黑的脸演到一半被打断：过一会儿自己变干净"); }
            {
                var s = Quiet(602, norm, false); var p = s.Pets[0]; p.State = 0; p.On = null; p.X = 500; p.Bottom = 400; p.VY = 0; var b = new Popper(); b.X = 500; b.Y = p.Bottom - p.H / 2; b.VX = 1; s.Poppers.Add(b); s.SetWindows(wins1); s.Step(1);
                Ok(!s.Poppers.Contains(b), "摔炮砸中空中的小人：只炸一次");
            }
            {
                var s = Quiet(603, norm, false); foreach (var q in s.Pets) q.X = 1700; s.StartCaishen(); Run(s, 1, 1); var g = s.Guests[0]; var p = stand(s, 700); g.X = 700; g.Bottom = p.Bottom; bool a1 = s.HitObject(new PointF(700, p.Bottom - p.H / 2)) == p; p.X = 1700;
                var c = new Cart(); c.X = 500; c.Y = s.MainGround.Rect.Top; s.TheCart = c; putToy(s, 500); bool a2 = s.HitObject(new PointF(500, c.Y - 12)) == Sim.CartTok; s.TheCart = null; bool a3 = s.HitObject(new PointF(500, c.Y - 12)) is Toy; s.Toys.Clear();
                var t1 = s.NewTube(400, c.Y, 1); var t2 = s.NewTube(406, c.Y, 1); bool a4 = s.HitObject(new PointF(403, c.Y - 15)) == t2; p.X = s.TableX; p.Behind = true; bool a5 = s.HitObject(new PointF(s.TableX + 30, s.TableY - 20)) == Sim.TableTok; p.Behind = false;
                Ok(a1 && a2 && a3 && a4 && a5, "叠在一起时点到的就是看着在最前面的那个（人 " + a1 + "、车 " + a2 + "、货 " + a3 + "、筒 " + a4 + "、桌子 " + a5 + "）");
            }
            {
                var s = Quiet(604, norm, false); foreach (var q in s.Pets) stand(s, 1700); foreach (var q in s.Pets) q.X = 1700; var y = putToy(s, 600); var pt = new PointF(600, y.Y - 10); s.UpdateHeld(pt, 0); Run(s, .5f, 1); float h1 = y.Hover; var p = stand(s, 600); s.UpdateHeld(new PointF(600, y.Y - 10), 0); for (int i = 0; i < 30; i++) { p.X = 600; s.Step(1); } float h2 = y.Hover;
                p.X = 1700; s.ActiveRect = new Rectangle(0, 0, 1920, 1080); for (int i = 0; i < 30; i++) { p.X = 1700; s.Step(1); } float h3 = y.Hover; Ok(h1 > .9f && h2 < .1f && h3 < .1f, "地上的烟花只有真能点到时才亮（" + h1.ToString("0.0") + " / 前面站了人 " + h2.ToString("0.0") + " / 正用着的窗口盖住 " + h3.ToString("0.0") + "）");
            }
            {
                var s = Quiet(605, norm, false); var y = putToy(s, 800); y.Kind = 2; s.LightToy(y); Until(s, () => y.State == 3 && y.Y < s.MainGround.Rect.Top - 120, 5); float up = s.MainGround.Rect.Top - y.Y; var z = putToy(s, 900); z.State = 0; z.Y = s.MainGround.Rect.Top - 200; z.VY = 0;
                var r2 = new Rectangle(0, 0, 1280, 832); s.SetDisplay(r2, new List<Rectangle> { r2 }, new List<Rectangle> { new Rectangle(0, 0, 1280, 800) }, 0, 1); float up2 = s.MainGround.Rect.Top - y.Y, z2 = s.MainGround.Rect.Top - z.Y; Run(s, 6, 1); Ok(Math.Abs(up - up2) < 1 && Math.Abs(z2 - 200) < 1 && !s.Toys.Contains(y) && z.State == 1, "换分辨率：天上的二踢脚和正往下掉的货不会被按到地上（离地 " + up.ToString("0") + " → " + up2.ToString("0") + "）");
            }
            { var s = Quiet(606, norm, false); s.StartCart(); Until(s, () => s.TheCart != null && s.TheCart.X > 600, 20); var r2 = new Rectangle(0, 0, 1280, 832); s.SetDisplay(r2, new List<Rectangle> { r2 }, new List<Rectangle> { new Rectangle(0, 0, 1280, 800) }, 0, 1); bool inside = s.TheCart == null || Math.Abs(s.TheCart.Y - 800) < 1; foreach (var q in s.Toys) inside &= q.Y <= 801; Run(s, 4, 1); foreach (var q in s.Toys) inside &= q.X > 0 && q.X < 1280 && q.State == 1 && q.Y == 800; Ok(inside && s.TheCart == null && s.Guests.Count == 0 && s.GoodsLeft() > 3, "推车推到一半换分辨率：车嘭掉，货落在新的地面上"); }
            {
                int fine = 0, n = 0; for (int k = 0; k < 6; k++) { var s = Quiet(610 + k, norm, false); s.StartCart(); Run(s, 24, 1); for (int i = 0; i < 60 * 40 && !s.StartPlayToy(); i++) s.Step(1); var sc = Sc(s, "点着玩"); if (sc == null) continue; var a = sc.Cast[0]; Until(s, () => a.Act == Act.Light, 20); if (a.Act != Act.Light) continue; n++; foreach (var q in s.Toys) if (q.State == 1 && Math.Abs(q.X - a.X) < 60) s.LightToy(q); foreach (var q in s.Tubes) if (q.State == 1 && Math.Abs(q.X - a.X) < 60) s.LightTube(q); Run(s, .1f, 1); if (a.Act != Act.Light && a.Prop != Prop.Incense) fine++; }
                Ok(n > 3 && fine == n, "他蹲下要点的时候你先点着了：马上捂耳朵跑，不对着空气点 " + fine + "/" + n);
                n = 0; fine = 0; for (int k = 0; k < 6; k++) { var s = Quiet(620 + k, norm, false); if (!s.StartFireworkScene(true)) continue; var sc = Sc(s, "放烟花"); var a = sc.Cast[0]; Until(s, () => a.Act == Act.Light, 40); if (a.Act != Act.Light || sc.Tubes.Count == 0) continue; n++; s.LightTube(sc.Tubes[0]); Run(s, .12f, 1); if (a.Act == Act.Ears) fine++; } Ok(n > 3 && fine == n, "他正要点烟花筒你先点着了：也是马上跑 " + fine + "/" + n);
            }
            { int fine = 0; for (int k = 0; k < 8; k++) { var s = Quiet(630 + k, norm, false); s.StartCart(); Until(s, () => s.Toys.Count > 2 && s.Toys.Exists(q => q.State == 0), 20); s.StartMidnight(); Run(s, 16, 1); if (s.GoodsLeft() == 0 && s.TheCart == null) fine++; } Ok(fine == 8, "零点正好推车推到一半：还在天上的货也跟着一起放掉 " + fine + "/8"); }
            {
                var s = Quiet(640, norm, true); var t = s.NewTube(900, 200, 6); Run(s, 2, 1); bool on = t.State == 1 && Math.Abs(t.Y - 330) < 12; float x0 = t.X, y0 = t.Y; wins1[0] = Win(1, 500, 390, 800, 520); Run(s, .1f, 1); bool follow = Math.Abs(t.X - x0 + 60) < 1 && Math.Abs(t.Y - y0 - 60) < 1; s.LightTube(t); Run(s, 1, 1); wins1.Clear(); Run(s, 1.5f, 1); bool fell = Math.Abs(t.Y - ground(s)) < 12; int b0 = s.BurstCount; Run(s, 6, 1);
                Ok(on && follow && fell && s.BurstCount > b0, "落在窗口顶上的烟花筒：跟着窗口走，窗口关了掉到地上接着放（" + on + follow + fell + "）");
            }
            { bool ok = true; int hit = 0; for (int k = 0; k < 6; k++) { var s = Quiet(650 + k, norm, true); var p = s.Pets[0]; p.State = 0; p.On = null; p.X = 900; p.Bottom = 290; p.VX = p.VY = 0; s.StartMidnight(); try { for (int i = 0; i < 240; i++) { s.SetWindows(wins1); s.Step(1); if (p.State == 1 && p.On != null && !p.On.Ground) { hit++; s.ReleaseWindow(1); wins1.Clear(); s.Step(1); break; } } Run(s, 12, 1); } catch (Exception ex) { ok = false; Console.WriteLine("    " + ex.GetType().Name); } } Ok(ok && hit > 3, "零点，小人刚落到窗口上窗口就关了：不出错（" + hit + " 次）"); }
            {
                float[] took = new float[2]; for (int k = 0; k < 2; k++) for (int i = 0; i < 8 && took[k] == 0; i++) { var s = Quiet(660 + i, norm, true); var p = stand(s, 480); if (!s.StartLift(p)) continue; float dt = k == 0 ? 1 : 2; Until(s, () => p.State == 3, 20, dt); took[k] = Until(s, () => p.State != 3, 40, dt); }
                Ok(took[0] > 1 && Math.Abs(took[0] - took[1]) < took[0] * .12f, "拎着孔明灯往上飘：60 帧 " + took[0].ToString("0.0") + " 秒，省电 30 帧 " + took[1].ToString("0.0") + " 秒，一样快");
            }
            {
                var s = new Sim(670); var A = new Rectangle(-1280, 0, 1280, 1080); var B = new Rectangle(0, 0, 1920, 1080); s.NowFunc = delegate { return norm; }; s.AutoScenes = false; wins1 = new List<WinInfo>(); s.PetLevel = 0; s.Lanterns = false; s.CrackerOn = false; s.SetDisplay(Rectangle.Union(A, B), new List<Rectangle> { B, A }, new List<Rectangle> { new Rectangle(0, 0, 1920, 1032), new Rectangle(-1280, 0, 1280, 1032) }, 0, 1); s.ClearScraps(); Run(s, 2, 1);
                int seen2 = 0, seen1 = 0; bool grab = false; using (var b2 = new Board(640, 540, .5f, -1280, 0)) using (var b1 = new Board(960, 540, .5f, 0, 0)) { s.StartCart(); for (int i = 0; i < 60 * 3; i++) { s.SetWindows(wins1); s.Step(1); b2.Draw(s); b1.Draw(s); seen2 = Math.Max(seen2, Leftover(b2)); seen1 = Math.Max(seen1, Leftover(b1)); foreach (var q in s.Guests) if (q.X < -20) grab |= s.HitObject(new PointF(q.X, q.Bottom - 20)) != null; } }
                Ok(seen2 == 0 && seen1 > 200 && !grab, "两块屏幕：推车从主屏幕边上进来，不会先在旁边那块上冒出来（旁边画了 " + seen2 + " 个点）");
            }
            { var s = Quiet(680, norm, true); s.CoupletId = 3; s.MyCouplet[0] = "\U0001F9E8放个大炮仗\U0001F9E8"; s.MyCouplet[2] = "\U0001F411年"; Run(s, 3, 1); bool ok = Sim.Glyphs(s.MyCouplet[0]).Length == 7 && Sim.Glyphs(s.MyCouplet[2]).Length == 2; using (var b = new Board(960, 540, .5f, 0, 0)) b.Draw(s); Ok(ok, "春联里写表情符号：一个算一个字"); }

            { int n = 0; bool ok = true; for (int k = 0; k < 6; k++) { var s = Quiet(690 + k, norm, false); s.Pets.RemoveRange(1, s.Pets.Count - 1); var p = stand(s, 700); if (!s.StartEat()) continue; var pt = new PointF(p.X, p.Bottom - p.H / 2); s.UpdateHeld(pt, 0); s.MouseDown(pt, 0); if (s.Held != p) continue; n++; try { s.Step(1); Run(s, 1, 1); } catch (Exception ex) { ok = false; Console.WriteLine("    " + ex.GetType().Name); } } Ok(ok && n > 3, "刚喊完“开饭啦”就把人拎走：不出错（" + n + " 次）"); }
            {
                var s = Quiet(700, norm, false); var h = new FakeHost { Shown = true }; var u = new PanelUI(s, h); float k = PanelUI.Fit(720, 39, 1); u.View = PanelUI.SeeH(720, 39, 1); using (var bd = new Board((int)(PanelUI.W * k), (int)(u.View * k), 1, 0, 0))
                {
                    Action tap = delegate { Draw.PaintPanel(bd.G, u, k); var t6 = u.Hits.Find(z => z.Id == "t6"); float x = t6.R.X + t6.R.Width / 2, y = t6.R.Y + t6.R.Height / 2; u.Press(x, y); u.Release(x, y); };
                    tap(); string t1 = u.Tip; Run(s, 1, 1); tap(); string t2 = u.Tip; u.Tip = ""; u.TipT = 0; Draw.PaintPanel(bd.G, u, k); var p0 = bd.Pixels(); u.Say(t2); u.TipT = 2; Draw.PaintPanel(bd.G, u, k); var p1 = bd.Pixels(); int low = 0, diff = 0; for (int i = 0; i < p0.Length; i++) if (p0[i] != p1[i] && i / bd.W > bd.H * .9f) { diff++; low = Math.Max(low, i / bd.W); }
                    Ok(t1 == "推车从左边来了" && t2 == "小车已经在路上了" && diff > 1000 && low < bd.H - 4, "推车在路上时再点“推车送货”：提示“" + t2 + "”，在 768 高的屏幕上整条都看得见");
                }
            }
            {
                var s = Quiet(701, norm, false); s.Lanterns = s.WinLanterns = s.CoupletOn = s.FuOn = s.CrackerOn = s.ShowTable = s.Snow = s.Scraps = s.Countdown = false; s.PetLevel = 0; s.SyncPets(); s.ClearScraps(); s.Bits.Clear(); Run(s, 20, 1); using (var bd = new Board(960, 540, .5f, 0, 0)) { bd.Draw(s); bd.Draw(s); bool idle = !bd.Draw(s) && Leftover(bd) == 0; s.StartShow(false); bool on = false; for (int i = 0; i < 180; i++) { s.Step(1); on |= bd.Draw(s); } s.StopShow(); bool skipOk = true; for (int i = 0; i < 60 * 25; i++) { s.Step(1); bool m = bd.Draw(s); if (!m && Leftover(bd) != 0) skipOk = false; } bool off = !bd.Draw(s); Ok(idle && on && skipOk && off, "屏幕上什么都没有时不再重复交给系统显示；一有烟花马上又画，放完擦干净（" + idle + on + skipOk + off + "）"); }
            }
            {      // 画不过来时降清晰度，闲下来要能升回去；慢电脑也不能忽清忽糊。cost = 第几秒、是不是低清、是不是少光，一帧要几毫秒
                bool sharp = true; Func<Func<float, bool, bool, double>, float, float[]> live = delegate(Func<float, bool, bool, double> cost, float secs)
                {
                    var p = new Pace(sharp); float t = 0, hi = 0, back = -1, n = 0; bool was = false; float dim = 0, dims = 0; while (t < secs) { int d = p.Cap ? 2 : 1; p.Took(cost(t, p.Lo, p.Lite), d); t += d / 60f; if (p.Lo != was) { n++; was = p.Lo; } if (!p.Lo) hi += d / 60f; if (p.Lite) dim += d / 60f; if ((p.Lite ? 1 : 0) != (int)dims % 2) dims++; if (p.Lo || p.Lite || p.Cap) back = -1; else if (back < 0) back = t; }
                    return new[] { back, n, hi / secs, p.Cap ? 1 : 0, dim / secs, dims };
                };
                var m5 = live((t, lo, lite) => t > 30 && t < 50 ? (lite ? 9.5 : lo ? 11 : 14) : lo ? 5.4 : 5.9, 300); var blip = live((t, lo, lite) => t > 30 && t < 31 ? 25 : lo ? 5.4 : 5.9, 300);
                var slow = live((t, lo, lite) => lo ? 6.5 : 9.5, 1800); var weak = live((t, lo, lite) => lite ? 18 : lo ? 22 : 30, 600); var hour = live((t, lo, lite) => t % 120 < 20 ? (lite ? 9.5 : lo ? 11 : 14) : lo ? 5.4 : 5.9, 3600);
                Ok(m5[0] > 50 && m5[0] < 85 && m5[1] == 2, "Mac：放完大烟花，清晰度和火星在 " + (m5[0] - 50).ToString("0") + " 秒内都恢复"); Ok(blip[0] > 31 && blip[0] < 55 && blip[1] == 2, "Mac：电脑只卡了一下，" + (blip[0] - 31).ToString("0") + " 秒后恢复高清");
                Ok(slow[1] <= 16 && slow[2] < .02f, "Mac：画不动高清的旧电脑，半小时只试 " + (int)(slow[1] / 2) + " 次，不会忽清忽糊"); Ok(weak[3] == 1 && weak[1] == 1, "Mac：很慢的电脑稳在 30 帧，不来回跳"); Ok(hour[2] > .5f, "Mac：每两分钟放一次烟花，一小时里 " + (hour[2] * 100).ToString("0") + "% 的时间是高清");
                sharp = false; var w1 = live((t, lo, lite) => t > 30 && t < 50 ? (lite ? 8.5 : 12) : lite ? 4.6 : 5.6, 300); var w2 = live((t, lo, lite) => lite ? 6.5 : 9.6, 1800); var w3 = live((t, lo, lite) => lite ? 18 : 26, 600); var w4 = live((t, lo, lite) => t < 60 ? 20 : lite ? 6 : 7, 300);
                Ok(w1[0] > 50 && w1[0] < 80 && w1[5] == 2, "Windows：放完大烟花，火星在 " + (w1[0] - 50).ToString("0") + " 秒内恢复（以前一帧要快到 4 毫秒才肯恢复，一直偏少）"); Ok(w2[5] <= 16, "Windows：画不动的旧电脑，半小时只试 " + (int)(w2[5] / 2) + " 次，不会忽明忽暗"); Ok(w3[3] == 1, "Windows：很慢的电脑稳在 30 帧"); Ok(w4[0] > 60 && w4[0] < 100, "Windows：忙过一阵以后，" + (w4[0] - 60).ToString("0") + " 秒内回到 60 帧");
            }
            {      // 桌面上的字按轮廓画：同一句话不管多大、什么角度、多少种字号，只存一份；也要跟系统画的一样粗、一样宽
                var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center }; string bad1 = ""; int shapes0 = 0;
                foreach (var q in new[] { new { S = "恭喜发财！", F = "Microsoft YaHei UI", P = 14f, B = FontStyle.Regular }, new { S = "福", F = "KaiTi", P = 9f, B = FontStyle.Bold }, new { S = "Zz ♪", F = "Microsoft YaHei UI", P = 18f, B = FontStyle.Bold } })
                {
                    double[] ink = new double[2]; float[] wide = new float[2]; for (int v = 0; v < 2; v++) using (var bd = new Board(400, 120, 1, 0, 0)) { bd.G.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias; bd.G.Outline = v == 1; bd.G.TranslateTransform(200, 60); bd.G.ScaleTransform(2, 2); var f = new Font(q.F, q.P, q.B, GraphicsUnit.Pixel); bd.G.DrawString(q.S, f, new SolidBrush(Color.White), 0, 0, sf); wide[v] = bd.G.MeasureString(q.S, f, PointF.Empty, sf).Width; foreach (int px in bd.Pixels()) ink[v] += (uint)px >> 24; }
                    if (Math.Abs(ink[1] / ink[0] - 1) > .16 || Math.Abs(wide[1] / wide[0] - 1) > .03) bad1 += q.S + " 粗细 " + (ink[1] / ink[0]).ToString("0.00") + " 宽 " + (wide[1] / wide[0]).ToString("0.00") + "  ";
                }
                using (var bd = new Board(400, 120, 1, 0, 0)) { shapes0 = CGText.ShapeCount; for (int i = 0; i < 300; i++) { bd.G.ResetTransform(); bd.G.TranslateTransform(200, 60); bd.G.RotateTransform(i * .37f); bd.G.ScaleTransform(1 + i * .003f, 1 + i * .003f); bd.G.DrawString("咚咚锵", new Font("KaiTi", 6 + i * .5f % 40, FontStyle.Bold, GraphicsUnit.Pixel), new SolidBrush(Color.White), 0, 0, sf); } shapes0 = CGText.ShapeCount - shapes0; }
                Ok(bad1 == "" && shapes0 == 1, "Mac 上的字按轮廓画：300 种大小和角度只存 " + shapes0 + " 份，粗细和宽度跟系统画的一样 " + bad1);
            }
            {
                int n = 0, inn = 0, roll = 0; float least = 9; string worst = ""; int[][] scr = { new[] { 1024, 768 }, new[] { 1366, 768 }, new[] { 1280, 720 }, new[] { 1280, 800 }, new[] { 800, 600 }, new[] { 1920, 1080 }, new[] { 2560, 1440 }, new[] { 3840, 2160 } };
                foreach (var z in scr) foreach (float dpi in new[] { 1f, 1.25f, 1.5f, 1.75f, 2f, 2.5f, 3f })
                    for (int side = 0; side < 3; side++)
                    {
                        if (z[1] / dpi < 400) continue; int bar = (int)(48 * dpi), fr = (int)(31 * dpi) + 8; var work = side == 0 ? new Rectangle(0, 0, z[0], z[1] - bar) : (side == 1 ? new Rectangle(0, bar, z[0], z[1] - bar) : new Rectangle(-z[0], 0, z[0], z[1] - bar));
                        float k = PanelUI.Fit(work.Height, fr, dpi); float see = PanelUI.SeeH(work.Height, fr, dpi); var size = new Size((int)(PanelUI.W * k) + 16, (int)(see * k) + fr); n++; if (see < PanelUI.H - 1) roll++; bool all = true; foreach (var want in new[] { new Point(work.Left + 131, work.Top + 131), new Point(-5000, -5000), new Point(9000, 9000), new Point(work.Left + (work.Width - size.Width) / 2, work.Top + (work.Height - size.Height) / 2) }) all &= work.Contains(new Rectangle(PanelUI.Inside(work, size, want), size));
                        if (all) inn++; else Console.WriteLine("    露出去了 " + z[0] + "×" + z[1] + " ×" + dpi); if (k / dpi < least) { least = k / dpi; worst = z[0] + "×" + z[1] + " 缩放 " + dpi * 100 + "%"; }
                    }
                Ok(inn == n, "控制窗口：各种屏幕和缩放下整个窗口都在任务栏上面 " + inn + "/" + n + "（字最小的一种是 " + worst + "，是平时的 " + (least * 100).ToString("0") + "%；" + roll + " 种要用滚轮滚）"); Ok(least > .84f, "字不会缩得看不清"); Ok(PanelUI.Fit(1032, 39, 1) == 1 && PanelUI.Fit(2064, 70, 2) == 2, "屏幕够高时不缩小");
            }

            Console.WriteLine("== 同一时间最多两段");
            {
                int most = 0, starts = 0, burst = 0; float lastT = -9; var got = new SortedDictionary<string, int>(); for (int k = 0; k < 3; k++) { var s = Quiet(800 + k, norm, true); s.PetLevel = 3; s.Busy = 2; s.SyncPets(); s.AutoScenes = true; var seen3 = new HashSet<Scene>(); for (int i = 0; i < 60 * 60 * 60; i++) { if (i % 4 == 0) s.SetWindows(wins1); s.Step(1); s.Sounds.Clear(); most = Math.Max(most, s.Playing); foreach (var q in s.Scenes) if (seen3.Add(q)) { starts++; if (s.T - lastT < 1) burst++; lastT = s.T; int v; got.TryGetValue(q.Name, out v); got[q.Name] = v + 1; } if (seen3.Count > 400) seen3.Clear(); } }
                string line = ""; foreach (var kv in got) line += kv.Key + " " + kv.Value + "，"; Console.WriteLine("    最热闹，3 小时开了 " + starts + " 段，一秒内接连开 " + burst + " 次：" + line); Ok(most == 2, "最热闹的档位跑 3 小时，同时最多 " + most + " 段"); Ok(got.ContainsKey("送年货") && got.ContainsKey("放烟花") && got.ContainsKey("财神") && got.ContainsKey("大姨") && got.ContainsKey("舞狮") && got.ContainsKey("吃年夜饭") && got.ContainsKey("年兽来了"), "该来的都来过，没有谁一直排不上");
            }
            {
                var s = Quiet(810, norm, false); s.StartCaishen(); s.StartAunt(); Run(s, 2, 1); int r1 = s.Book("送年货", s.StartCart); bool a1 = r1 == 1 && s.SceneOn("送年货") && s.Playing == 2; int r2 = s.Book("扫地", s.StartSweep); bool a2 = r2 == 1 && s.SceneOn("扫地") && s.SceneOn("送年货") && s.Playing == 2;
                int r3 = s.Book("财神", s.StartCaishen), r4 = s.Book("财神", s.StartCaishen); bool a3 = r3 == 2 && r4 == 2 && !s.SceneOn("财神") && s.Playing == 2; float t = Until(s, () => s.SceneOn("财神"), 60); bool a4 = t < 60 && s.Playing <= 2; Until(s, () => !s.SceneOn("财神"), 60); Run(s, 3, 1); Ok(a1 && a2 && a3 && a4 && !s.SceneOn("财神"), "手动点的优先：前两段马上来、自己来的先收场；第三段排队，" + t.ToString("0") + " 秒后轮到，点两下也只来一次");
            }
            { var s = Quiet(811, norm, false); s.Book("送年货", s.StartCart); s.Book("扫地", s.StartSweep); s.Book("财神", s.StartCaishen); s.StartMidnight(); Run(s, .1f, 1); bool a = s.SceneOn("零点") && s.Playing == 1; s.EndScenes(); Run(s, 5, 1); bool b = !s.SceneOn("财神"); s.Book("送年货", s.StartCart); s.Book("扫地", s.StartSweep); Run(s, 1, 1); int r = s.Book("年兽来了", s.StartNian); Ok(a && b && r == 1 && s.SceneOn("年兽来了") && s.Playing <= 2, "零点清场，排着队的也散了；年兽也能清场"); }
            { var s = Quiet(812, norm, false); s.StartLion(); int r = s.Book("年兽来了", s.StartNian); float t = Until(s, () => s.SceneOn("年兽来了"), 60); Ok(r == 2 && t < 60, "舞狮的时候点年兽：排队，舞完就来（" + t.ToString("0") + " 秒）"); }
            { var s = Quiet(813, new DateTime(2027, 2, 5, 23, 59, 30), false); s.Countdown = false; Run(s, .1f, 1); int big = 0; bool txt = false; Until(s, () => { big = Math.Max(big, s.CountNum); txt |= s.CountText != null; return s.SceneOn("零点"); }, 40); Run(s, .2f, 1); Ok(big <= 0 && !txt && s.SceneOn("零点") && s.BigText2 == "羊年大吉", "关掉“倒计时”：角上的和最后 10 秒的大数字都没有，零点烟花和拜年照常"); }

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
            { var s = Quiet(20, norm, true); Run(s, 3, 1); Ok(s.Door != null && s.Door.Fu, "窗口贴上春联和福字"); if (s.Door != null) { Click(s, s.Door.FuX, s.Door.FuY); Run(s, 1.5f, 1); Ok(Math.Abs(s.FuTo) > 1, "点福字，倒过来"); } s.CoupletId = 3; s.MyCouplet = new[] { "", "", "" }; Ok(s.CurCouplet()[0] == "窗外烟花迎岁至" && s.CurCouplet()[1] == "桌前灯火候人归" && s.CurCouplet()[2] == "羊年大吉", "“自己写”还没写时用默认的"); s.MyCouplet = new[] { "猫在键盘上睡觉", " ", "" }; Ok(s.CurCouplet()[0] == "猫在键盘上睡觉" && s.CurCouplet()[1] == "桌前灯火候人归" && s.CurCouplet()[2] == "羊年大吉", "只写一行，另外两行用默认的"); s.MyCouplet = new[] { "上联", "下联", "横批" }; Ok(s.CurCouplet()[0] == "上联", "自己写的春联用上了"); }
            { var s = Quiet(21, new DateTime(2027, 1, 10, 2, 0, 0), false); s.StartSheep(); Run(s, 6, 1); Ok(s.Guests.FindAll(q => q.Kind == 0).Count == 6, "半夜数羊，来了 6 只"); float t = Until(s, () => Sc(s, "数羊") == null, 120); Run(s, 5, 1); Ok(t < 120 && s.Guests.Count == 0, "跳完篱笆都走了"); s.StartLion(); bool scroll = false; t = Until(s, () => { scroll |= s.ScrollT > 0; return Sc(s, "舞狮") == null; }, 90); Ok(scroll && t < 90, "舞狮吐出卷轴，" + t.ToString("0") + " 秒演完"); }
            { var s = Quiet(22, norm, true); Until(s, () => s.Pets.Exists(p => p.State == 1 && p.On == s.MainGround), 40); bool st = s.StartEat(); int eat = 0; float t = Until(s, () => { eat = Math.Max(eat, s.Pets.FindAll(p => p.Act == Act.Eat).Count); return Sc(s, "吃年夜饭") == null; }, 60); Ok(st && eat >= 1 && t < 60, "吃年夜饭：" + eat + " 个人上桌"); }

            Console.WriteLine("== 自己安排（不碰它，40 分钟）");
            { var s = New(23, 1920, 1080, 1); wins1 = new List<WinInfo> { Win(1, 560, 330, 800, 520) }; s.NowFunc = delegate { return norm.AddSeconds(s.T); }; var cnt = new SortedDictionary<string, int>(); Scene last = null; int two = 0; for (int i = 0; i < 60 * 60 * 40; i++) { if (i % 4 == 0) s.SetWindows(wins1); s.Step(1); int big = 0; foreach (var q in s.Scenes) { if (q.Big) big++; if (q.T < .02f && q != last) { int v; cnt.TryGetValue(q.Name, out v); cnt[q.Name] = v + 1; last = q; } } if (big > 1) two++; s.Sounds.Clear(); string e = Broken(s, 1 / 60f); if (e != null) { Ok(false, e); break; } } string line = ""; foreach (var kv in cnt) line += kv.Key + " " + kv.Value + " 次，"; Console.WriteLine("    " + line); Ok(cnt.ContainsKey("放烟花") && cnt["放烟花"] >= 6 && cnt.ContainsKey("年兽来了") && cnt.ContainsKey("财神") && cnt.ContainsKey("舞狮") && cnt.ContainsKey("大姨") && cnt.ContainsKey("扫地") && cnt.ContainsKey("吃年夜饭"), "放烟花、年兽、财神、舞狮、大姨、扫地、吃饭都自己来过"); Ok(!cnt.ContainsKey("数羊") && !cnt.ContainsKey("零点"), "晚上八点没有数羊和零点"); Ok(two == 0, "大场面不会两个撞在一起"); }

            Console.WriteLine("== 30 帧和 60 帧一样快");
            { string[] nm = { "财神", "舞狮", "扫地", "年兽来了", "数羊" }; Func<Sim, bool>[] go = { s => s.StartCaishen(), s => s.StartLion(), s => s.StartSweep(), s => s.StartNian(), s => s.StartSheep() }; for (int k = 0; k < nm.Length; k++) { float a = 0, b = 0; for (int i = 0; i < 4; i++) { var s = Quiet(300 + i, norm, false); go[k](s); a += Until(s, () => Sc(s, nm[k]) == null, 150, 1); s = Quiet(300 + i, norm, false); go[k](s); b += Until(s, () => Sc(s, nm[k]) == null, 150, 2); } Ok(Math.Abs(a - b) < a * .2f, nm[k] + "：60 帧 " + (a / 4).ToString("0.0") + " 秒，30 帧 " + (b / 4).ToString("0.0") + " 秒"); } }

            FirstCheck(); ScreenCheck(); CardCheck(); EmojiCheck();
            Console.WriteLine("== 控制窗口");
            { var s = New(24, 1920, 1080, 1); wins1 = new List<WinInfo>(); var h = new FakeHost { Shown = true }; var u = new PanelUI(s, h); int n = 0; for (int pg = 0; pg < 4; pg++) for (int rep = 0; rep < 60; rep++) { u.Page = pg == 3 ? 1 : pg; h.Wall = pg == 3; var bm = new Bitmap(PanelUI.W, PanelUI.H, System.Drawing.Imaging.PixelFormat.Format32bppPArgb); Draw.PaintPanel(Graphics.FromImage(bm), u, 1); if (rep >= u.Hits.Count) break; var q = u.Hits[rep]; if (q.R.Right > PanelUI.W + .5f || q.R.Bottom > PanelUI.H + .5f || q.R.X < 0) Ok(false, "按钮跑出窗口 " + q.Id); u.Press(q.R.X + q.R.Width / 2, q.R.Y + q.R.Height / 2); u.Release(q.R.X + q.R.Width / 2, q.R.Y + q.R.Height / 2); n++; Run(s, .2f, 1); u.Tick(.03f); } Ok(n > 50 && h.Changes > 30, "三页 " + n + " 个按钮挨个点过，没出错"); Ok(h.Log.Contains("换") && h.Log.Contains("回") && h.Log.Contains("帮") && h.Log.Contains("退"), "壁纸、怎么玩、退出都接上了"); }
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
