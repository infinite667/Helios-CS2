using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Reflection;

namespace Helios {
    internal static class Theme {
        public static readonly Color Bg = Color.FromArgb(12, 8, 23);
        public static readonly Color Side = Color.FromArgb(20, 15, 35);
        public static readonly Color Card = Color.FromArgb(27, 21, 45);
        public static readonly Color Card2 = Color.FromArgb(38, 29, 61);
        public static readonly Color Border = Color.FromArgb(67, 53, 92);
        public static readonly Color White = Color.FromArgb(247, 245, 255);
        public static readonly Color Muted = Color.FromArgb(169, 159, 189);
        public static readonly Color Lilac = Color.FromArgb(216, 203, 255);
        public static readonly Color Violet = Color.FromArgb(164, 130, 235);
        public static readonly Color Good = Color.FromArgb(195, 224, 198);
        public static readonly Font Small = new Font("Segoe UI", 9f, FontStyle.Regular);
        public static readonly Font Body = new Font("Segoe UI", 10f, FontStyle.Regular);
        public static readonly Font Bold = new Font("Segoe UI", 10f, FontStyle.Bold);
        public static readonly Font Tiny = new Font("Consolas", 8f, FontStyle.Regular);
        public static readonly Font TinyBold = new Font("Consolas", 8f, FontStyle.Bold);
        public static readonly Font H1 = new Font("Arial Narrow", 31f, FontStyle.Bold);
        public static readonly Font H2 = new Font("Arial Narrow", 20f, FontStyle.Bold);
        public static readonly Font H3 = new Font("Arial Narrow", 14f, FontStyle.Bold);

        public static Image Image(string resource) {
            Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resource);
            if (stream == null) return null;
            using (stream) using (Image image = System.Drawing.Image.FromStream(stream)) return new Bitmap(image);
        }

        public static GraphicsPath Round(RectangleF rect, float radius) {
            GraphicsPath path = new GraphicsPath();
            float d = radius * 2;
            if (d <= 0) { path.AddRectangle(rect); return path; }
            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static void Box(Graphics g, RectangleF r, Color fill, Color stroke, float radius) {
            using (GraphicsPath p = Round(r, radius)) {
                using (SolidBrush b = new SolidBrush(fill)) g.FillPath(b, p);
                if (stroke.A != 0) using (Pen pen = new Pen(stroke, 1f)) g.DrawPath(pen, p);
            }
        }

        public static void Line(Graphics g, float x1, float y1, float x2, float y2, Color color) {
            using (Pen pen = new Pen(color, 1f)) g.DrawLine(pen, x1, y1, x2, y2);
        }

        public static void Text(Graphics g, string text, Font font, Color color, float x, float y) {
            using (Brush b = new SolidBrush(color)) g.DrawString(text, font, b, x, y, StringFormat.GenericTypographic);
        }

        public static void FitImage(Graphics g, Image image, RectangleF box) {
            if (image == null) return;
            float scale = Math.Min(box.Width / image.Width, box.Height / image.Height);
            float w = image.Width * scale, h = image.Height * scale;
            g.DrawImage(image, box.X + (box.Width - w) / 2, box.Y + (box.Height - h) / 2, w, h);
        }

        public static void Button(Graphics g, RectangleF r, string label, bool primary, bool hover) {
            Color fill = primary ? (hover ? White : Lilac) : (hover ? Card2 : Card);
            Box(g, r, fill, primary ? White : Border, 5);
            Text(g, label, Bold, primary ? Side : White, r.X + 17, r.Y + 11);
        }

        public static void Setup(Graphics g) {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        }
    }
}
