using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Helios {
    internal sealed class Launcher : Form {
        [DllImport("user32.dll")] private static extern bool ReleaseCapture();
        [DllImport("user32.dll")] private static extern IntPtr SendMessage(IntPtr hwnd, int msg, int wp, int lp);
        private readonly Image logo = Theme.Image("darkus_logo");
        private readonly Image avatar = Theme.Image("github_avatar");
        private readonly Timer timer = new Timer();
        private string root;
        private string script;
        private string gamePath;
        private Process job;
        private DateTime sessionStartedAt = DateTime.MinValue;
        private bool gameLive;
        private bool runtimeLive;
        private string statusTitle = "Waiting to inject";
        private string statusDetail = "No session running";
        private string statusBadge = "IDLE";
        private string launchError;
        private string hover = "";
        private readonly Dictionary<string, Rectangle> hit = new Dictionary<string, Rectangle>();
        private static readonly Font Heading = new Font("Segoe UI", 24f, FontStyle.Bold);
        private static readonly Font DeveloperName = new Font("Segoe UI", 11f, FontStyle.Bold);
        private static readonly Color Purple = Color.FromArgb(104, 65, 169);

        public Launcher(string rootArg) {
            Text = "Helios";
            ClientSize = new Size(900, 560);
            MinimumSize = new Size(900, 560);
            MaximumSize = new Size(900, 560);
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Theme.Bg;
            DoubleBuffered = true;
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            root = ResolveRoot(rootArg);
            script = Path.Combine(root, "work", "run-standalone.ps1");
            gamePath = ResolveGame(root);
            timer.Interval = 1500;
            timer.Tick += delegate { RefreshStatus(); };
            timer.Start();
            RefreshStatus();
        }

        private static string ResolveRoot(string supplied) {
            if (!String.IsNullOrEmpty(supplied)) return Path.GetFullPath(supplied);
            DirectoryInfo d = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
            while (d != null) {
                if (File.Exists(Path.Combine(d.FullName, "work", "run-standalone.ps1"))) return d.FullName;
                d = d.Parent;
            }
            return Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", ".."));
        }

        private static string ResolveGame(string projectRoot) {
            string gameTxt = Path.Combine(projectRoot, "game.txt");
            if (File.Exists(gameTxt)) {
                foreach (string line in File.ReadAllLines(gameTxt)) {
                    string path = line.Trim();
                    if (path.Length > 0 && !path.StartsWith("#") && File.Exists(path)) return path;
                }
            }
            string relative = Path.Combine("steamapps", "common", "Counter-Strike Global Offensive", "game", "bin", "win64", "cs2.exe");
            string[] roots = { @"C:\Program Files (x86)\Steam", @"D:\Program Files (x86)\Steam", @"D:\SteamLibrary", @"E:\SteamLibrary", @"F:\SteamLibrary" };
            foreach (string steam in roots) {
                string candidate = Path.Combine(steam, relative);
                if (File.Exists(candidate)) return candidate;
            }
            return null;
        }

        private static string ResolvePwsh() {
            string standard = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "PowerShell", "7", "pwsh.exe");
            if (File.Exists(standard)) return standard;
            string bundled = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".cache", "codex-runtimes", "codex-primary-runtime", "dependencies", "native", "powershell", "pwsh.exe");
            if (File.Exists(bundled)) return bundled;
            return "pwsh.exe";
        }

        private bool BuildReady() {
            return File.Exists(script)
                && File.Exists(Path.Combine(root, "work", "payload.scrubbed.dll"))
                && File.Exists(Path.Combine(root, "tools", "caller", "bin", "caller.exe"))
                && File.Exists(Path.Combine(root, "tools", "iatfix", "bin", "iatfix.exe"))
                && File.Exists(Path.Combine(root, "loader", "XMap.cs"))
                && File.Exists(Path.Combine(root, "data", "offsets.current.bridge"));
        }

        private static string Tail(string path) {
            try {
                if (!File.Exists(path)) return "";
                using (FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)) {
                    stream.Seek(Math.Max(0, stream.Length - 65536), SeekOrigin.Begin);
                    using (StreamReader reader = new StreamReader(stream)) return reader.ReadToEnd();
                }
            } catch { return ""; }
        }

        private void RefreshStatus() {
            try { gameLive = Process.GetProcessesByName("cs2").Length > 0; } catch { gameLive = false; }
            string runtimePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "HELIOS", "CS2 Runtime", "Internal", "Logs", "Lifecycle", "runtime.log");
            string text = Tail(runtimePath);
            bool fresh = gameLive && File.Exists(runtimePath)
                && DateTime.Now - File.GetLastWriteTime(runtimePath) < TimeSpan.FromMinutes(5)
                && File.GetLastWriteTime(runtimePath) >= sessionStartedAt;
            int success = text.LastIndexOf("INITIALIZATION_SUCCESS", StringComparison.Ordinal);
            int unload = Math.Max(text.LastIndexOf("UNLOAD_REQUESTED", StringComparison.Ordinal), text.LastIndexOf("UNLOAD_INCOMPLETE", StringComparison.Ordinal));
            runtimeLive = fresh && success >= 0 && success > unload && text.LastIndexOf("INITIALIZATION_FAILURE", StringComparison.Ordinal) < success;
            bool running = job != null && !job.HasExited;
            string progress = Tail(Path.Combine(root, "work", "progress.txt")).Trim();
            if (runtimeLive) {
                statusTitle = "Cheat ready"; statusDetail = "Press Insert in CS2"; statusBadge = "LIVE";
            } else if (running) {
                statusTitle = "Injecting cheat"; statusBadge = "WORKING";
                int separator = progress.IndexOf('|');
                statusDetail = separator >= 0 && separator + 1 < progress.Length
                    ? progress.Substring(separator + 1).Replace('-', ' ') : "Starting CS2 and attaching";
            } else if (job != null && progress.EndsWith("|failed", StringComparison.OrdinalIgnoreCase)) {
                statusTitle = "Injection failed"; statusDetail = "Open logs for details"; statusBadge = "ERROR";
            } else if (!String.IsNullOrEmpty(launchError)) {
                statusTitle = "Cannot start"; statusDetail = launchError; statusBadge = "ERROR";
            } else {
                statusTitle = "Waiting to inject"; statusDetail = "No session running"; statusBadge = "IDLE";
            }
            Invalidate();
        }

        private void Launch() {
            if (job != null && !job.HasExited) return;
            if (!BuildReady()) { launchError = "Required release files are missing"; RefreshStatus(); return; }
            if (String.IsNullOrEmpty(gamePath)) { launchError = "Set the CS2 path in game.txt"; RefreshStatus(); return; }
            try {
                string args = "-NoProfile -File \"" + script + "\" -WatchMinutes 3";
                if (!String.IsNullOrEmpty(gamePath)) args += " -Game \"" + gamePath + "\"";
                ProcessStartInfo psi = new ProcessStartInfo(ResolvePwsh(), args);
                psi.WorkingDirectory = root;
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                sessionStartedAt = DateTime.Now;
                job = Process.Start(psi);
                launchError = null;
                RefreshStatus();
            } catch (Exception ex) { launchError = "Could not start: " + ex.Message; RefreshStatus(); }
        }

        private void OpenLogs() {
            string path = Path.Combine(root, "work");
            if (Directory.Exists(path)) Process.Start("explorer.exe", "\"" + path + "\"");
        }

        private static void OpenUrl(string url) { try { Process.Start(url); } catch { } }
        private void AddHit(string id, Rectangle r) { hit[id] = r; }

        private void SocialButton(Graphics g, int x, string name, string initial, string id, bool featured) {
            Color fill = featured ? Theme.Lilac : Theme.Card2;
            Color foreground = featured ? Theme.Side : Theme.White;
            if (hover == id) fill = featured ? Theme.White : Color.FromArgb(57, 43, 83);
            Theme.Box(g, new RectangleF(x, 478, 150, 38), fill, featured ? Theme.White : Theme.Border, 7);
            Theme.Box(g, new RectangleF(x + 8, 485, 24, 24), featured ? Purple : Theme.Side,
                featured ? Color.Transparent : Theme.Border, 6);
            Theme.Text(g, initial, Theme.TinyBold, Theme.White, x + 15, 490);
            Theme.Text(g, name, Theme.Bold, foreground, x + 42, 488);
            Theme.Text(g, "↗", Theme.Bold, foreground, x + 128, 487);
            AddHit(id, new Rectangle(x, 478, 150, 38));
        }

        protected override void OnPaint(PaintEventArgs e) { base.OnPaint(e); Render(e.Graphics, ClientSize.Width, ClientSize.Height); }
        public void Render(Graphics g, int w, int h) {
            Theme.Setup(g);
            g.Clear(Theme.Bg);
            hit.Clear();
            Theme.Box(g, new RectangleF(0, 0, 900, 48), Theme.Side, Theme.Border, 0);
            Theme.FitImage(g, logo, new RectangleF(14, 8, 32, 32));
            Theme.Text(g, "HELIOS", Theme.H3, Theme.White, 53, 12);
            Theme.Text(g, "LOCAL SESSION", Theme.Tiny, Theme.Muted, 151, 18);
            Theme.Text(g, "—", Theme.Body, Theme.Muted, 831, 12);
            Theme.Text(g, "×", Theme.H2, Theme.Muted, 863, 3);
            AddHit("min", new Rectangle(820, 0, 40, 48));
            AddHit("close", new Rectangle(860, 0, 40, 48));

            Rectangle hero = new Rectangle(24, 64, 852, 208);
            using (LinearGradientBrush brush = new LinearGradientBrush(hero,
                Color.FromArgb(51, 35, 84), Color.FromArgb(25, 17, 43), 0f))
            using (GraphicsPath path = Theme.Round(hero, 9)) g.FillPath(brush, path);
            Theme.Box(g, hero, Color.FromArgb(0, 0, 0, 0), Theme.Border, 9);
            Theme.FitImage(g, logo, new RectangleF(43, 77, 178, 178));
            Theme.Text(g, "●  COUNTER-STRIKE 2  /  HELIOS", Theme.TinyBold, Theme.Lilac, 235, 84);
            Theme.Text(g, "Eventually everyone", Heading, Theme.White, 232, 106);
            Theme.Text(g, "comes to us", Heading, Theme.Lilac, 232, 144);
            Theme.Button(g, new RectangleF(235, 200, 194, 39), "▶  Inject the cheat", true, hover == "launch");
            AddHit("launch", new Rectangle(235, 200, 194, 39));
            Theme.Text(g, "CS2 reopens when injection starts.", Theme.Small, Theme.Muted, 447, 198);
            Theme.Text(g, "Wait about a minute for the cheat to appear.", Theme.Small, Theme.Muted, 447, 218);

            Theme.Box(g, new RectangleF(24, 288, 292, 103), Theme.Card, Theme.Border, 8);
            Theme.Text(g, "SYSTEM STATUS", Theme.TinyBold, Theme.Muted, 42, 303);
            Theme.Box(g, new RectangleF(219, 301, 80, 25), Theme.Card2, Theme.Border, 13);
            Theme.Text(g, "●  " + statusBadge, Theme.TinyBold, Theme.Lilac, 231, 307);
            Theme.Text(g, statusTitle, Theme.H3, Theme.White, 42, 329);
            Theme.Text(g, statusDetail, Theme.Small, Theme.Muted, 43, 361);

            Theme.Box(g, new RectangleF(24, 400, 292, 130), Theme.Card, Theme.Border, 8);
            Theme.Text(g, "GAME TARGET", Theme.H3, Theme.White, 42, 414);
            Theme.Text(g, "Counter-Strike 2", Theme.Bold, Theme.White, 42, 448);
            Theme.Text(g, gameLive ? "Game detected" : "Game not detected", Theme.Small, Theme.Muted, 42, 469);
            Theme.Box(g, new RectangleF(42, 490, 130, 29), hover == "logs" ? Color.FromArgb(57, 43, 83) : Theme.Card2, Theme.Border, 5);
            Theme.Text(g, "☷  Open logs", Theme.Bold, Theme.White, 56, 495);
            AddHit("logs", new Rectangle(42, 490, 130, 29));

            Theme.Box(g, new RectangleF(330, 288, 546, 242), Theme.Card, Theme.Border, 8);
            Theme.Text(g, "DEVELOPER SHOWCASE", Theme.H3, Theme.White, 350, 304);
            Theme.Box(g, new RectangleF(350, 339, 82, 82), Theme.Card2, Theme.Violet, 41);
            GraphicsState avatarState = g.Save();
            using (GraphicsPath crop = new GraphicsPath()) {
                crop.AddEllipse(new RectangleF(353, 342, 76, 76));
                g.SetClip(crop);
                Theme.FitImage(g, avatar, new RectangleF(353, 342, 76, 76));
            }
            g.Restore(avatarState);
            Theme.Text(g, "Murat Mehmeti", DeveloperName, Theme.White, 445, 348);
            Theme.Text(g, "@infinite667", Theme.Small, Theme.Lilac, 445, 374);
            Theme.Text(g, "Developer  /  GitHub showcase", Theme.Small, Theme.Muted, 445, 395);
            Theme.Text(g, "Vulnerabilities are like ghosts – they exist", Theme.Body, Theme.Lilac, 350, 428);
            Theme.Text(g, "whether you believe in them or not.", Theme.Body, Theme.Lilac, 350, 447);
            SocialButton(g, 350, "GitHub", "G", "github", true);
            SocialButton(g, 511, "Instagram", "I", "instagram", false);
            SocialButton(g, 672, "Facebook", "F", "facebook", false);
        }

        protected override void OnMouseMove(MouseEventArgs e) {
            base.OnMouseMove(e);
            string next = "";
            foreach (KeyValuePair<string, Rectangle> pair in hit) if (pair.Value.Contains(e.Location)) { next = pair.Key; break; }
            if (next != hover) { hover = next; Cursor = next == "" ? Cursors.Default : Cursors.Hand; Invalidate(); }
        }
        protected override void OnMouseDown(MouseEventArgs e) {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            foreach (KeyValuePair<string, Rectangle> pair in hit) if (pair.Value.Contains(e.Location)) {
                switch (pair.Key) {
                    case "close": Close(); break;
                    case "min": WindowState = FormWindowState.Minimized; break;
                    case "launch": Launch(); break;
                    case "logs": OpenLogs(); break;
                    case "github": OpenUrl("https://github.com/infinite667"); break;
                    case "instagram": OpenUrl("https://www.instagram.com/muratox667/"); break;
                    case "facebook": OpenUrl("https://www.facebook.com/muratox667"); break;
                }
                return;
            }
            if (e.Y < 48) { ReleaseCapture(); SendMessage(Handle, 0xA1, 2, 0); }
        }
        protected override void OnFormClosed(FormClosedEventArgs e) { timer.Stop(); if (logo != null) logo.Dispose(); if (avatar != null) avatar.Dispose(); base.OnFormClosed(e); }

        [STAThread] private static void Main(string[] args) {
            Application.EnableVisualStyles();
            string root = null, render = null;
            for (int i = 0; i < args.Length; i++) {
                if (args[i] == "--root" && i + 1 < args.Length) root = args[++i];
                else if (args[i] == "--render" && i + 1 < args.Length) render = args[++i];
            }
            using (Launcher form = new Launcher(root)) {
                if (render != null) {
                    using (Bitmap bitmap = new Bitmap(900, 560)) using (Graphics g = Graphics.FromImage(bitmap)) { form.Render(g, 900, 560); bitmap.Save(render, System.Drawing.Imaging.ImageFormat.Png); }
                } else Application.Run(form);
            }
        }
    }
}
