// 除夕桌面 CnyDesk —— 控制窗口的外壳：窗口本身、鼠标、输入框。画面全在 PanelUI.cs。C# 5 语法。
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace CnyDesk
{
    class ControlForm : Form, IHost
    {
        readonly App app; readonly Overlay ov; readonly PanelUI ui; readonly MiniScene mini; readonly Bitmap banner; GCHandle pin; readonly float k, dpi, seeH; readonly int frame; readonly Timer timer = new Timer(); readonly TextBox[] edits = new TextBox[3]; int beat; bool dirtySave; float saveIn;

        public ControlForm(App app, Icon icon)
        {
            this.app = app; ov = app.Overlay; ui = new PanelUI(ov.Sim, this);
            using (var g = Graphics.FromHwnd(IntPtr.Zero)) dpi = g.DpiX / 96f;      // 别用 CreateGraphics：它会提前把窗口建出来，后面设的位置就不管用了
            Text = App.Name; Icon = icon; FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; AutoScaleMode = AutoScaleMode.None; ClientSize = new Size(100, 100); frame = Height - ClientSize.Height;
            var work = Screen.FromPoint(Cursor.Position).WorkingArea; k = PanelUI.Fit(work.Height, frame, dpi); ui.View = seeH = PanelUI.SeeH(work.Height, frame, dpi);
            ClientSize = new Size((int)(PanelUI.W * k), (int)(seeH * k)); StartPosition = FormStartPosition.Manual; Location = PanelUI.Start(work, Size, dpi);
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true); KeyPreview = true;
            mini = new MiniScene(ClientSize.Width, (int)(PanelUI.BannerH * k), k); pin = GCHandle.Alloc(mini.Out, GCHandleType.Pinned); banner = new Bitmap(mini.W, mini.H, mini.W * 4, PixelFormat.Format32bppPArgb, pin.AddrOfPinnedObject()); mini.Paint();
            for (int i = 0; i < 3; i++)
            {
                int q = i; var t = new TextBox(); t.BorderStyle = BorderStyle.None; t.MaxLength = i == 2 ? 6 : 11; t.Font = new Font("Microsoft YaHei UI", 13.5f * k, FontStyle.Regular, GraphicsUnit.Pixel); t.Visible = false; t.Text = ov.Sim.MyCouplet[i]; t.ImeMode = ImeMode.NoControl;
                t.TextChanged += delegate { ov.Sim.MyCouplet[q] = t.Text.Trim(); dirtySave = true; saveIn = .8f; }; Hint(t, () => ov.Sim.Preset(0)[q]);
                edits[i] = t; Controls.Add(t);
            }
            timer.Interval = 33; timer.Tick += delegate { Beat(); }; timer.Start(); SyncState();
        }

        // 现在这块屏幕（去掉任务栏）放得下、大小也合适吗
        public bool Fits() { var b = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds; int h = Screen.FromRectangle(b).WorkingArea.Height; return Math.Abs(PanelUI.Fit(h, frame, dpi) - k) < .02f && Math.Abs(PanelUI.SeeH(h, frame, dpi) - seeH) < 6; }
        // 整个窗口都要在屏幕里、不压在任务栏后面
        public void KeepInside() { if (WindowState != FormWindowState.Normal) return; var q = PanelUI.Inside(Screen.FromRectangle(Bounds).WorkingArea, Size, Location); if (q != Location) Location = q; }
        protected override void WndProc(ref Message m) { base.WndProc(ref m); if (m.Msg == 0x7E && Visible) BeginInvoke(new MethodInvoker(KeepInside)); }      // 换了分辨率

        void Beat()
        {
            try
            {
                if (dirtySave && (saveIn -= .033f) <= 0) { dirtySave = false; app.Save(); }
                if (!Visible || WindowState == FormWindowState.Minimized) return; beat++;
                bool front = Form.ActiveForm == this; if (!front && beat % 3 != 0) return;      // 没在用这个窗口时画慢一点，省电
                float dt = front ? 2 : 3; mini.Step(dt); if (!front) mini.Step(dt); mini.Paint(); ui.Tick(front ? .033f : .1f); Invalidate();
            }
            catch (Exception ex) { timer.Stop(); Program.Log(ex); }
        }

        protected override void OnPaintBackground(PaintEventArgs e) { }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.DrawImage(banner, new Rectangle(0, -(int)Math.Round(ui.Scroll * k), mini.W, mini.H), 0, 0, mini.W, mini.H, GraphicsUnit.Pixel); Draw.PaintPanel(g, ui, k); PlaceEdits();
        }
        void PlaceEdits()
        {
            for (int i = 0; i < 3; i++)
            {
                var t = edits[i]; if (t.Visible != ui.EditsOn) t.Visible = ui.EditsOn; if (!ui.EditsOn) continue; var r = ui.Edits[i]; int h = t.PreferredHeight; var q = new Rectangle((int)(r.X * k), (int)(r.Y * k + (r.Height * k - h) / 2), (int)(r.Width * k), h); if (t.Bounds != q) t.Bounds = q;
                var bc = ui.Dark ? Color.FromArgb(0x48, 0x48, 0x4A) : Color.FromArgb(0xE6, 0xE6, 0xEB); if (t.BackColor != bc) { t.BackColor = bc; t.ForeColor = ui.Dark ? Color.FromArgb(0xF5, 0xF5, 0xF7) : Color.FromArgb(0x1D, 0x1D, 0x1F); }
            }
        }

        protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); bool hand = ui.Move(e.X / k, e.Y / k); Cursor = hand ? Cursors.Hand : Cursors.Default; }
        protected override void OnMouseWheel(MouseEventArgs e) { base.OnMouseWheel(e); ui.Wheel(-e.Delta * .6f); }      // 一格 = 72
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); ui.Hot = ""; }
        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); if (e.Button == MouseButtons.Left) { if (ActiveControl != null) ActiveControl = null; ui.Press(e.X / k, e.Y / k); Invalidate(); } }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e); if (e.Button != MouseButtons.Left) return;
            try { ui.Release(e.X / k, e.Y / k); } catch (Exception ex) { Program.Log(ex); ui.Say(Lang.T("出了点错，已经记下来了", "Something went wrong. It’s in the log")); } if (!IsDisposed) Invalidate();
        }

        // 每次打开窗口时核对一遍：深浅色跟着系统走
        public void SyncState()
        {
            ui.Dark = DarkNow();
            for (int i = 0; i < 3; i++) if (!edits[i].Focused && edits[i].Text.Trim() != ov.Sim.MyCouplet[i]) edits[i].Text = ov.Sim.MyCouplet[i]; startup = Startup.IsOn(); Invalidate();
        }

        // 点叉 = 藏到托盘，不退出
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!app.Exiting && e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; if (dirtySave) { dirtySave = false; app.Save(); } Hide(); app.PanelHidden(); return; }
            base.OnFormClosing(e);
        }
        protected override void Dispose(bool disposing) { if (disposing) { timer.Stop(); timer.Dispose(); banner.Dispose(); mini.Free(); if (pin.IsAllocated) pin.Free(); } base.Dispose(disposing); }

        // ---- 控制窗口要 Windows 这边做的事 ----
        bool startup;
        bool IHost.Shown { get { return !ov.Paused; } set { if (value == ov.Paused) app.SetShown(value); } }
        bool IHost.DesktopOnly { get { return ov.DesktopOnly; } set { if (ov.DesktopOnly != value) { ov.DesktopOnly = value; ov.ApplyLayer(); } } }
        bool IHost.AutoHide { get { return ov.AutoHideFull; } set { ov.AutoHideFull = value; } }
        bool IHost.LowPower { get { return ov.LowPower; } set { ov.LowPower = value; } }
        bool IHost.AutoBattery { get { return ov.AutoBattery; } set { ov.AutoBattery = value; } }
        bool IHost.Startup { get { return startup; } set { if (!CnyDesk.Startup.Set(value)) ui.Say(Lang.T("没改成，可能被安全软件拦住了", "That didn’t work. Is security software blocking it?")); startup = CnyDesk.Startup.IsOn(); } }
        bool wallOn; int wallAt = -1; bool IHost.WallOn { get { int now = Environment.TickCount & int.MaxValue; if (wallAt < 0 || now < wallAt || now - wallAt > 3000) { wallAt = now; wallOn = Wallpaper.OnNow(); } return wallOn; } }
        int IHost.Volume { get { return ov.Volume; } set { ov.Volume = value; Speaker.SetVolume(value); if (value > 0) { Speaker.Play(4); } } }
        string[] IHost.Screens { get { var a = Screen.AllScreens; var o = new string[a.Length]; for (int i = 0; i < a.Length; i++) o[i] = a.Length > 3 ? (i + 1).ToString() : Lang.T("屏幕 ", "Display ") + (i + 1) + (a[i].Primary ? Lang.T("（主）", " (main)") : ""); return o; } }
        static bool AnyOn(Overlay ov) { foreach (var s in Screen.AllScreens) if (!ov.OffScreens.Contains(s.DeviceName)) return true; return false; }
        bool IHost.ScreenOn(int i) { var a = Screen.AllScreens; if (i >= a.Length) return false; return AnyOn(ov) ? !ov.OffScreens.Contains(a[i].DeviceName) : a[i].Primary; }
        void IHost.SetScreen(int i, bool on)
        {
            var a = Screen.AllScreens; if (i >= a.Length) return; var me = (IHost)this; int n = 0; for (int j = 0; j < a.Length; j++) if (j == i ? on : me.ScreenOn(j)) n++; if (n == 0) { ui.Say(Lang.T("至少要留一块屏幕", "Keep at least one display on")); return; }
            var want = new bool[a.Length]; for (int j = 0; j < a.Length; j++) want[j] = j == i ? on : me.ScreenOn(j); for (int j = 0; j < a.Length; j++) if (want[j]) ov.OffScreens.Remove(a[j].DeviceName); else ov.OffScreens.Add(a[j].DeviceName); ov.ApplyScreens();
        }
        void IHost.Changed() { app.Save(); }
        void IHost.SetWallpaper() { wallAt = -1; Cursor = Cursors.WaitCursor; try { ui.Say(App.SafeRun(Wallpaper.ApplyOurs) ? Lang.T("换好了", "Done") : Lang.T("没换成，可能被安全软件拦住了", "That didn’t work. Is security software blocking it?")); } finally { Cursor = Cursors.Default; } }
        void IHost.RestoreWallpaper() { wallAt = -1; string why = ""; bool ok = false; try { ok = Wallpaper.Restore(out why); } catch (Exception ex) { Program.Log(ex); why = Lang.T("出错了，已经记下来", "Something went wrong. Details are in error.log."); } if (ok) ui.Say(why != "" ? why : Lang.T("换回来了", "Your wallpaper is back")); else MessageBox.Show(this, why, App.Name, MessageBoxButtons.OK, MessageBoxIcon.Information); }
        void IHost.Help() { App.ShowHelp(); }
        void IHost.Quit() { app.AskExit(); }
        void IHost.Card() { Cursor = Cursors.WaitCursor; try { app.OpenCard(); } finally { Cursor = Cursors.Default; } }
        public static bool DarkNow() { try { using (var r = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize")) { object v = r == null ? null : r.GetValue("AppsUseLightTheme"); return v is int && (int)v == 0; } } catch { return false; } }
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, string l);
        public static void Hint(TextBox t, Func<string> s) { t.HandleCreated += delegate { SendMessage(t.Handle, 0x1501, (IntPtr)1, s()); }; }      // 灰字提示：没写就用这一句
    }

    // 贺年图的窗口：一张图、一行字、一个“保存”
    class CardForm : Form
    {
        CardUI ui; readonly TextBox edit = new TextBox(); readonly Timer timer = new Timer(); readonly float k; readonly Bitmap pic; readonly Icon own; GCHandle pin; Font ink; string look = "";
        public CardForm(App app, Icon icon, Icon mine)
        {
            own = mine;
            using (var g = Graphics.FromHwnd(IntPtr.Zero)) k = g.DpiX / 96f; ui = new CardUI(app.Overlay.Sim); ui.Save = SaveIt; ui.Dark = ControlForm.DarkNow();
            Text = Lang.T("贺年图", "New Year card"); Icon = icon; FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; AutoScaleMode = AutoScaleMode.None; ClientSize = new Size(100, 100); int frame = Height - ClientSize.Height;
            var work = Screen.FromPoint(Cursor.Position).WorkingArea; ui.Fit((work.Height - frame - 12 * k) / k, k); ClientSize = new Size((int)Math.Round(ui.FullW * k), (int)Math.Round(ui.FullH * k)); StartPosition = FormStartPosition.Manual; Location = PanelUI.Inside(work, Size, new Point(work.Left + (work.Width - Width) / 2, work.Top + (work.Height - Height) / 2));
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true); KeyPreview = true;
            pin = GCHandle.Alloc(ui.Small, GCHandleType.Pinned); pic = new Bitmap(ui.SW, ui.SH, ui.SW * 4, PixelFormat.Format32bppRgb, pin.AddrOfPinnedObject());
            edit.BorderStyle = BorderStyle.None; edit.MaxLength = GreetCard.MaxWish; edit.Font = ink = new Font("Microsoft YaHei UI", 13.5f * k, FontStyle.Regular, GraphicsUnit.Pixel); edit.ImeMode = ImeMode.NoControl; edit.BackColor = ui.Dark ? Color.FromArgb(0x48, 0x48, 0x4A) : Color.FromArgb(0xE6, 0xE6, 0xEB); edit.ForeColor = ui.Dark ? Color.FromArgb(0xF5, 0xF5, 0xF7) : Color.FromArgb(0x1D, 0x1D, 0x1F);
            edit.TextChanged += delegate { try { ui.Words = edit.Text; } catch (Exception ex) { Program.Log(ex); } Invalidate(); }; ControlForm.Hint(edit, () => GreetCard.Default); edit.KeyDown += delegate(object s, KeyEventArgs e) { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; SaveIt(); } };
            int h = edit.PreferredHeight; float ey = 20 + ui.IH + 14 + 17; edit.Bounds = new Rectangle((int)(30 * k), (int)(ey * k - h / 2f), (int)((ui.FullW - 40 - 96 - 20) * k), h); Controls.Add(edit);
            timer.Interval = 33; timer.Tick += delegate { if (!Visible || WindowState == FormWindowState.Minimized) return; bool tip = ui.TipT > 0; ui.Tick(.033f); string now = ui.Hot + "|" + ui.Down; if (tip || now != look) { look = now; Invalidate(); } }; timer.Start();
        }
        protected override void OnPaintBackground(PaintEventArgs e) { }
        protected override void OnPaint(PaintEventArgs e) { var g = e.Graphics; var at = ui.PicAt; Draw.PaintCard(g, ui, k, delegate { g.DrawImage(pic, new Rectangle(at.X, at.Y, ui.SW, ui.SH), 0, 0, ui.SW, ui.SH, GraphicsUnit.Pixel); }); }
        protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); Cursor = ui.Move(e.X / k, e.Y / k) ? Cursors.Hand : Cursors.Default; }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); ui.Hot = ""; }
        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); if (e.Button == MouseButtons.Left) { ui.Press(e.X / k, e.Y / k); Invalidate(); } }
        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); if (e.Button != MouseButtons.Left) return; try { ui.Release(e.X / k, e.Y / k); } catch (Exception ex) { Program.Log(ex); } if (!IsDisposed) Invalidate(); }
        protected override void OnKeyDown(KeyEventArgs e) { base.OnKeyDown(e); if (e.KeyCode == Keys.Escape) Close(); }
        void SaveIt()
        {
            using (var d = new SaveFileDialog())
            {
                d.Filter = Lang.T("图片", "Picture") + " (*.png)|*.png"; d.DefaultExt = "png"; d.AddExtension = true; d.OverwritePrompt = true; d.RestoreDirectory = true; d.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures); d.FileName = GreetCard.FileName;
                if (d.ShowDialog(this) != DialogResult.OK) return; bool ok = false; var p = GCHandle.Alloc(ui.Card.Out, GCHandleType.Pinned);
                try { using (var b = new Bitmap(GreetCard.W, GreetCard.H, GreetCard.W * 4, PixelFormat.Format32bppRgb, p.AddrOfPinnedObject())) b.Save(d.FileName, ImageFormat.Png); ok = true; } catch (Exception ex) { Program.Log(ex); } finally { p.Free(); }
                ui.Saved(ok); Invalidate();
            }
        }
        protected override void Dispose(bool disposing) { if (disposing) { timer.Stop(); timer.Dispose(); pic.Dispose(); if (pin.IsAllocated) pin.Free(); } base.Dispose(disposing); if (disposing) { if (ink != null) ink.Dispose(); if (own != null) own.Dispose(); ink = null; ui = null; } }
    }
}
