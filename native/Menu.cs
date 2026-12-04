using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Helios {
    // Standalone presentation layer. The supplied DLL has no compilable menu source or settings API.
    internal sealed class Menu : Form {
        [DllImport("user32.dll")] private static extern bool RegisterHotKey(IntPtr hwnd, int id, uint modifiers, uint key);
        [DllImport("user32.dll")] private static extern bool UnregisterHotKey(IntPtr hwnd, int id);
        [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr hwnd, out RECT rect);
        [StructLayout(LayoutKind.Sequential)] private struct RECT { public int Left, Top, Right, Bottom; }
        private readonly Image logo = Theme.Image("darkus_logo");
        private readonly Timer timer = new Timer();
        private readonly Dictionary<string, Rectangle> hit = new Dictionary<string, Rectangle>();
        private readonly Dictionary<string, bool> switches = new Dictionary<string, bool>();
        private readonly Dictionary<string, int> sliders = new Dictionary<string, int>();
        private string category = "Legitbot";
        private string hover = "";
        private string dragSlider = null;
        private bool hotkeyRegistered;

        public Menu() {
            Text = "Helios — In-game Menu";
            ClientSize = new Size(960, 720);
            MinimumSize = new Size(960, 720);
            MaximumSize = new Size(960, 720);
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Theme.Bg;
            DoubleBuffered = true;
            TopMost = true;
            ShowInTaskbar = false;
            Opacity = .97;
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            switches["Aim Assist"] = false;
            switches["Triggerbot"] = false;
            switches["Pro-Spread"] = false;
            switches["Keep Current Target"] = false;
            switches["Aim Recoil"] = false;
            switches["Independent Recoil"] = false;
            switches["Auto Wall"] = false;
            sliders["Field of View"] = 5;
            sliders["Hit Chance"] = 80;
            sliders["Min Damage"] = 0;
            sliders["Auto Wall Hit Chance"] = 80;
            timer.Interval = 1600;
            timer.Tick += delegate { AlignToGame(); };
            timer.Start();
        }

        protected override void OnHandleCreated(EventArgs e) {
            base.OnHandleCreated(e);
            hotkeyRegistered = RegisterHotKey(Handle, 17, 0, (uint)Keys.Insert);
        }
        protected override void OnHandleDestroyed(EventArgs e) {
            if (hotkeyRegistered) UnregisterHotKey(Handle, 17);
            base.OnHandleDestroyed(e);
        }
        protected override void WndProc(ref Message m) {
            if (m.Msg == 0x0312 && m.WParam.ToInt32() == 17) { Visible = !Visible; return; }
            base.WndProc(ref m);
        }

        private void AlignToGame() {
            try {
                Process[] processes = Process.GetProcessesByName("cs2");
                if (processes.Length == 0 || processes[0].MainWindowHandle == IntPtr.Zero) return;
                RECT r;
                if (!GetWindowRect(processes[0].MainWindowHandle, out r)) return;
                int x = r.Left + (r.Right - r.Left - Width) / 2;
                int y = r.Top + (r.Bottom - r.Top - Height) / 2;
                if (x != Left || y != Top) Location = new Point(x, y);
            } catch { }
        }

        private void AddHit(string id, Rectangle rect) { hit[id] = rect; }
        protected override void OnPaint(PaintEventArgs e) { base.OnPaint(e); Render(e.Graphics); }
        public void Render(Graphics g) {
            Theme.Setup(g); g.Clear(Theme.Bg); hit.Clear();
            Theme.Box(g, new RectangleF(0, 0, 960, 720), Theme.Bg, Theme.Border, 10);
            Theme.Box(g, new RectangleF(0, 0, 208, 720), Theme.Side, Theme.Border, 9);
            Theme.FitImage(g, logo, new RectangleF(18, 16, 35, 35));
            Theme.Text(g, "HELIOS", Theme.Bold, Theme.White, 63, 18);
            Theme.Text(g, "Counter-Strike 2", Theme.Small, Theme.Muted, 63, 35);
            Theme.Text(g, "COMBAT", Theme.TinyBold, Theme.Muted, 23, 83);
            Nav(g, "Legitbot", 110, "◉"); Nav(g, "Ragebot", 151, "⌖"); Nav(g, "Movement", 192, "↗");
            Theme.Line(g, 20, 244, 188, 244, Theme.Border);
            Nav(g, "Players", 260, "♟"); Nav(g, "View", 301, "◈"); Nav(g, "World", 342, "◎");
            Nav(g, "Grenades", 383, "◆"); Nav(g, "Items", 424, "▣");
            Theme.Line(g, 20, 466, 188, 466, Theme.Border);
            Nav(g, "Skins", 483, "▤"); Nav(g, "HUD", 524, "▥");
            Theme.Line(g, 20, 566, 188, 566, Theme.Border);
            Nav(g, "Misc", 583, "⚙"); Nav(g, "Logs", 624, "☷"); Nav(g, "Configs", 665, "◧");
            Theme.Box(g, new RectangleF(208, 0, 752, 68), Theme.Side, Theme.Border, 0);
            Theme.Box(g, new RectangleF(317, 17, 348, 34), Theme.Card2, Theme.Border, 4);
            Theme.Text(g, "◈   Global", Theme.Body, Theme.White, 333, 25);
            Theme.Text(g, "⌄", Theme.Body, Theme.Muted, 642, 25);
            Theme.Box(g, new RectangleF(770, 17, 170, 34), Theme.Card, Theme.Border, 4);
            Theme.Text(g, "⌕   Find feature", Theme.Body, Theme.Muted, 784, 25);
            Theme.Text(g, "×", Theme.H2, Theme.Muted, 928, 69);
            AddHit("close", new Rectangle(915, 68, 40, 37));
            Theme.Text(g, category.ToUpperInvariant(), Theme.TinyBold, Theme.Lilac, 225, 80);
            if (category != "Legitbot") {
                Theme.Text(g, category, Theme.H1, Theme.White, 226, 126);
                Theme.Text(g, "Helios skin shell — controls for this page require an integration API.", Theme.Body, Theme.Muted, 229, 181);
                return;
            }
            Theme.Text(g, "Aim Assist", Theme.Small, Theme.Muted, 225, 107);
            Theme.Text(g, "Triggerbot", Theme.Small, Theme.Muted, 593, 107);
            Panel(g, 224, 127, 354, 179);
            Panel(g, 592, 127, 352, 312);
            ToggleRow(g, 224, 127, 354, 44, "Aim Assist", false);
            SliderRow(g, 224, 171, 354, 48, "Field of View", "°", 180);
            LinkRow(g, 224, 219, 354, 44, "Aim Motion");
            LinkRow(g, 224, 263, 354, 43, "Aim Conditions");
            ToggleRow(g, 592, 127, 352, 44, "Triggerbot", false);
            ToggleRow(g, 592, 171, 352, 44, "Pro-Spread", false);
            SliderRow(g, 592, 215, 352, 45, "Hit Chance", "%", 100);
            SliderRow(g, 592, 260, 352, 45, "Min Damage", "", 100);
            LinkRow(g, 592, 305, 352, 44, "Shot Accuracy");
            LinkRow(g, 592, 349, 352, 44, "Shot Timing");
            LinkRow(g, 592, 393, 352, 46, "Trigger Conditions");
            Theme.Text(g, "Targeting", Theme.Small, Theme.Muted, 225, 321);
            Panel(g, 224, 340, 354, 132);
            Theme.Text(g, "Aim Hitboxes", Theme.Body, Theme.White, 242, 356);
            Theme.Box(g, new RectangleF(408, 350, 150, 31), Theme.Card2, Theme.Border, 4);
            Theme.Text(g, "Head (default)   ⌄", Theme.Small, Theme.White, 419, 358);
            LinkRow(g, 224, 384, 354, 44, "Target Selection");
            ToggleRow(g, 224, 428, 354, 44, "Keep Current Target", false);
            Theme.Text(g, "Recoil Control", Theme.Small, Theme.Muted, 225, 489);
            Panel(g, 224, 508, 354, 88);
            ToggleRow(g, 224, 508, 354, 44, "Aim Recoil", false);
            ToggleRow(g, 224, 552, 354, 44, "Independent Recoil", false);
            Theme.Text(g, "Auto Wall", Theme.Small, Theme.Muted, 593, 455);
            Panel(g, 592, 475, 352, 133);
            ToggleRow(g, 592, 475, 352, 44, "Auto Wall", false);
            SliderRow(g, 592, 519, 352, 44, "Min Damage", "", 100);
            SliderRow(g, 592, 563, 352, 45, "Auto Wall Hit Chance", "%", 100);
            Theme.Text(g, "HELIOS  /  LOCAL UI", Theme.Tiny, Theme.Muted, 225, 683);
            Theme.Text(g, "INSERT  TO TOGGLE", Theme.Tiny, Theme.Muted, 827, 683);
        }

        private void Nav(Graphics g, string name, int y, string glyph) {
            bool active = category == name;
            if (active) Theme.Box(g, new RectangleF(12, y, 184, 35), Theme.Card2, Color.Transparent, 5);
            Theme.Text(g, glyph, Theme.Body, active ? Theme.Lilac : Theme.Muted, 27, y + 8);
            Theme.Text(g, name, Theme.Body, active ? Theme.White : Theme.Muted, 60, y + 8);
            AddHit("nav:" + name, new Rectangle(12, y, 184, 35));
        }
        private static void Panel(Graphics g, int x, int y, int w, int h) { Theme.Box(g, new RectangleF(x, y, w, h), Theme.Card, Theme.Border, 7); }
        private void ToggleRow(Graphics g, int x, int y, int w, int h, string label, bool sub) {
            if (y > 127 && y != 340) Theme.Line(g, x + 16, y, x + w - 16, y, Theme.Border);
            Theme.Text(g, label, Theme.Body, Theme.White, x + 17, y + 12);
            bool on = switches.ContainsKey(label) && switches[label];
            int sx = x + w - 61, sy = y + 12;
            Theme.Box(g, new RectangleF(sx, sy, 39, 20), on ? Theme.Violet : Color.FromArgb(53, 49, 66), Color.Transparent, 10);
            Theme.Box(g, new RectangleF(sx + (on ? 21 : 3), sy + 3, 14, 14), on ? Theme.White : Theme.Muted, Color.Transparent, 7);
            AddHit("toggle:" + label, new Rectangle(x, y, w, h));
        }
        private void SliderRow(Graphics g, int x, int y, int w, int h, string label, string unit, int max) {
            Theme.Line(g, x + 16, y, x + w - 16, y, Theme.Border);
            Theme.Text(g, label == "Auto Wall Hit Chance" ? "Hit Chance" : label, Theme.Body, Theme.White, x + 17, y + 12);
            int value = sliders.ContainsKey(label) ? sliders[label] : 0;
            int sx = x + w - 165, sy = y + 23;
            Theme.Line(g, sx, sy, sx + 93, sy, Theme.Border);
            Theme.Line(g, sx, sy, sx + 93 * value / max, sy, Theme.Lilac);
            Theme.Box(g, new RectangleF(sx + 93 * value / max - 5, sy - 5, 10, 10), Theme.White, Color.Transparent, 5);
            Theme.Text(g, value.ToString() + unit, Theme.Small, Theme.Muted, x + w - 55, y + 12);
            AddHit("slider:" + label, new Rectangle(sx - 5, y, 112, h));
        }
        private void LinkRow(Graphics g, int x, int y, int w, int h, string label) {
            Theme.Line(g, x + 16, y, x + w - 16, y, Theme.Border);
            Theme.Text(g, label, Theme.Body, Theme.White, x + 17, y + 12);
            Theme.Text(g, "›", Theme.H3, Theme.Lilac, x + w - 32, y + 7);
        }

        protected override void OnMouseMove(MouseEventArgs e) {
            base.OnMouseMove(e);
            if (dragSlider != null) { UpdateSlider(dragSlider, e.X); return; }
            string next = "";
            foreach (KeyValuePair<string, Rectangle> item in hit) if (item.Value.Contains(e.Location)) { next = item.Key; break; }
            if (next != hover) { hover = next; Cursor = next == "" ? Cursors.Default : Cursors.Hand; }
        }
        private void UpdateSlider(string name, int x) {
            Rectangle r = hit["slider:" + name];
            int max = name == "Field of View" ? 180 : 100;
            sliders[name] = Math.Max(0, Math.Min(max, (x - r.X - 5) * max / 93));
            Invalidate();
        }
        protected override void OnMouseDown(MouseEventArgs e) {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            foreach (KeyValuePair<string, Rectangle> item in hit) if (item.Value.Contains(e.Location)) {
                if (item.Key == "close") Close();
                else if (item.Key.StartsWith("nav:")) { category = item.Key.Substring(4); Invalidate(); }
                else if (item.Key.StartsWith("toggle:")) { string name = item.Key.Substring(7); switches[name] = !switches[name]; Invalidate(); }
                else if (item.Key.StartsWith("slider:")) { dragSlider = item.Key.Substring(7); UpdateSlider(dragSlider, e.X); }
                return;
            }
        }
        protected override void OnMouseUp(MouseEventArgs e) { dragSlider = null; base.OnMouseUp(e); }
        protected override void OnFormClosed(FormClosedEventArgs e) { timer.Stop(); if (logo != null) logo.Dispose(); base.OnFormClosed(e); }
        [STAThread] private static void Main(string[] args) {
            Application.EnableVisualStyles();
            string render = null;
            for (int i = 0; i < args.Length; i++) if (args[i] == "--render" && i + 1 < args.Length) render = args[++i];
            using (Menu form = new Menu()) {
                if (render != null) using (Bitmap bitmap = new Bitmap(960, 720)) using (Graphics g = Graphics.FromImage(bitmap)) { form.Render(g); bitmap.Save(render, System.Drawing.Imaging.ImageFormat.Png); }
                else Application.Run(form);
            }
        }
    }
}
