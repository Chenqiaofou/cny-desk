// 控制窗口出图、声音检查
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

namespace CnyDesk
{
    class FakeHost : IHost
    {
        public bool Shown { get; set; } public bool DesktopOnly { get; set; } public bool AutoHide { get; set; } public bool LowPower { get; set; } public bool AutoBattery { get; set; } public bool Startup { get; set; } public int Volume { get; set; } public bool Wall; public bool WallOn { get { return Wall; } }
        public string[] Scr = { Lang.T("屏幕 1（主）", "Display 1 (main)"), Lang.T("屏幕 2", "Display 2") }; public string[] Screens { get { return Scr; } } public bool ScreenOn(int i) { return i == 0; } public void SetScreen(int i, bool on) { }
        public int Changes; public void Changed() { Changes++; } public string Log = ""; public void SetWallpaper() { Log += "换"; } public void RestoreWallpaper() { Log += "回"; } public void Help() { Log += "帮"; } public void Quit() { Log += "退"; } public void Card() { Log += "图"; }
    }
    static partial class Test
    {
        // 把控制窗口画到像素里。x0 = 在大图里的横向位置
        static void PanelInto(int[] sheet, int sw, int x0, PanelUI u, MiniScene m, float k)
        {
            int w = (int)(PanelUI.W * k), h = (int)(PanelUI.H * k); var bm = new Bitmap(w, h, PixelFormat.Format32bppPArgb); var g = Graphics.FromImage(bm); Draw.PaintPanel(g, u, k); var px = new int[w * h]; g.Flush(System.Drawing.Drawing2D.FlushIntention.Sync); Marshal.Copy(bm.Bits, px, 0, px.Length);
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { int s = px[y * w + x], a = 255 - (int)((uint)s >> 24), d = y < m.H && x < m.W ? m.Out[y * m.W + x] : 0; sheet[y * sw + x0 + x] = unchecked((int)0xFF000000) | (((s >> 16) & 255) + ((d >> 16) & 255) * a / 255) << 16 | (((s >> 8) & 255) + ((d >> 8) & 255) * a / 255) << 8 | ((s & 255) + (d & 255) * a / 255); }
        }
        static void PanelShots()
        {
            var sim = New(3, 1920, 1080, 1); sim.NowFunc = delegate { return new DateTime(2026, 12, 23, 20, 0, 0); }; var h = new FakeHost { Shown = true, AutoHide = true, AutoBattery = true, Startup = true }; float k = 1.2f; int w = (int)(PanelUI.W * k), ht = (int)(PanelUI.H * k), sw = w * 4 + 36; var sheet = new int[sw * ht];
            var m = new MiniScene(w, (int)(PanelUI.BannerH * k), k); for (int i = 0; i < 60 * 16; i++) { m.Step(1); if (i % 2 == 0 && i > 900) m.Paint(); }
            for (int i = 0; i < 4; i++) { var u = new PanelUI(sim, h); u.Page = i == 3 ? 1 : i; if (i == 3) { sim.CoupletId = 3; u.Dark = true; } for (int j = 0; j < 40; j++) { u.Tick(1 / 30f); if (j < 39) { var bm = new Bitmap(w, ht, PixelFormat.Format32bppPArgb); Draw.PaintPanel(Graphics.FromImage(bm), u, k); } } if (i == 0) u.Say(Lang.T("地上还有好多，先放几个吧", "Plenty on the ground. Light a few first")); if (i == 1 && !Lang.Zh) u.Say(Sim.CoupletsEn[1]); PanelInto(sheet, sw, i * (w + 12), u, m, k); }
            Png.Write(Out + "/panel-" + Lang.T("zh", "en") + ".png", sw, ht, sheet, unchecked((int)0xFF808488)); Console.WriteLine("ok");
        }
        static void IconShot()
        {
            int[] sz = { 16, 20, 24, 32, 48, 64, 128, 256 }; Directory.CreateDirectory(Out + "/icon");
            foreach (int n in sz) { var bm = new Bitmap(n, n, PixelFormat.Format32bppPArgb); var g = Graphics.FromImage(bm); Draw.IconArt(g, n); g.Flush(System.Drawing.Drawing2D.FlushIntention.Sync); var px = new int[n * n]; Marshal.Copy(bm.Bits, px, 0, px.Length); Png.Write(Out + "/icon/" + n + ".png", n, n, px, 0); }
            Console.WriteLine("ok");
        }
        static void SoundTest()
        {
            for (int id = 0; id < Synth.Count; id++)
            {
                var b = Synth.Get(id); float pk = 0; double e = 0; foreach (float v in b) { pk = Math.Max(pk, Math.Abs(v)); e += v * v; } Console.WriteLine("声音 " + id + "：" + (b.Length / (float)Synth.Rate).ToString("0.00") + " 秒，最响 " + pk.ToString("0.00") + "，平均 " + Math.Sqrt(e / b.Length).ToString("0.000") + "，收尾 " + Math.Abs(b[b.Length - 1]).ToString("0.0000"));
                if (pk < .05f || pk > .95f || Math.Abs(b[b.Length - 1]) > .01f) throw new Exception("声音不对 " + id);
            }
            // 全部一起响：不能爆音
            var m = new Mixer(); m.Volume = 1; for (int id = 0; id < Synth.Count; id++) for (int j = 0; j < 4; j++) m.Play(id); var o = new short[Synth.Rate * 4]; m.Fill(o, o.Length); int mx = 0; foreach (short v in o) mx = Math.Max(mx, Math.Abs((int)v)); Console.WriteLine("一起响最大 " + mx + "，放完还剩 " + m.Busy); if (mx >= 32767 || m.Busy) throw new Exception("混音不对");
            int n = o.Length; using (var f = new BinaryWriter(File.Create(Out + "/all.wav"))) { var all = new System.Collections.Generic.List<short>(); for (int id = 0; id < Synth.Count; id++) { foreach (float v in Synth.Get(id)) all.Add((short)(v * 30000)); for (int j = 0; j < 6000; j++) all.Add(0); } f.Write(new[] { 'R', 'I', 'F', 'F' }); f.Write(36 + all.Count * 2); f.Write(new[] { 'W', 'A', 'V', 'E', 'f', 'm', 't', ' ' }); f.Write(16); f.Write((short)1); f.Write((short)1); f.Write(Synth.Rate); f.Write(Synth.Rate * 2); f.Write((short)2); f.Write((short)16); f.Write(new[] { 'd', 'a', 't', 'a' }); f.Write(all.Count * 2); foreach (short v in all) f.Write(v); }
        }
    }
}
