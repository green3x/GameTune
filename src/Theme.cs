using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace GameTune
{
    public static class Theme
    {
        public static readonly Color Bg = Color.FromArgb(11, 14, 20);
        public static readonly Color Sidebar = Color.FromArgb(15, 19, 27);
        public static readonly Color Panel = Color.FromArgb(20, 26, 36);
        public static readonly Color PanelAlt = Color.FromArgb(25, 33, 46);
        public static readonly Color PanelHover = Color.FromArgb(31, 42, 58);
        public static readonly Color Track = Color.FromArgb(37, 48, 65);
        public static readonly Color Border = Color.FromArgb(35, 46, 62);
        public static readonly Color BorderSoft = Color.FromArgb(27, 36, 50);
        public static readonly Color Text = Color.FromArgb(241, 245, 251);
        public static readonly Color TextDim = Color.FromArgb(156, 168, 186);
        public static readonly Color TextMuted = Color.FromArgb(102, 114, 134);
        public static readonly Color Accent = Color.FromArgb(139, 224, 78);
        public static readonly Color AccentHover = Color.FromArgb(164, 236, 112);
        public static readonly Color AccentPressed = Color.FromArgb(117, 197, 62);
        public static readonly Color AccentSoft = Color.FromArgb(30, 44, 27);
        public static readonly Color AccentText = Color.FromArgb(10, 19, 6);
        public static readonly Color Blue = Color.FromArgb(88, 166, 255);
        public static readonly Color BlueSoft = Color.FromArgb(24, 41, 62);
        public static readonly Color Warning = Color.FromArgb(255, 180, 84);
        public static readonly Color Danger = Color.FromArgb(255, 108, 124);
        public static readonly Color DangerSoft = Color.FromArgb(48, 25, 31);

        private static Font _h1, _h2, _h3, _body, _bodyBold, _small, _smallBold, _tiny, _tinyBold, _value, _mono;

        public static Font H1 { get { if (_h1 == null) _h1 = new Font("Segoe UI Semibold", 19f, FontStyle.Regular, GraphicsUnit.Point); return _h1; } }
        public static Font H2 { get { if (_h2 == null) _h2 = new Font("Segoe UI Semibold", 13.5f, FontStyle.Regular, GraphicsUnit.Point); return _h2; } }
        public static Font H3 { get { if (_h3 == null) _h3 = new Font("Segoe UI Semibold", 11f, FontStyle.Regular, GraphicsUnit.Point); return _h3; } }
        public static Font Body { get { if (_body == null) _body = new Font("Segoe UI", 10f, FontStyle.Regular, GraphicsUnit.Point); return _body; } }
        public static Font BodyBold { get { if (_bodyBold == null) _bodyBold = new Font("Segoe UI Semibold", 10f, FontStyle.Regular, GraphicsUnit.Point); return _bodyBold; } }
        public static Font Small { get { if (_small == null) _small = new Font("Segoe UI", 9f, FontStyle.Regular, GraphicsUnit.Point); return _small; } }
        public static Font SmallBold { get { if (_smallBold == null) _smallBold = new Font("Segoe UI Semibold", 9f, FontStyle.Regular, GraphicsUnit.Point); return _smallBold; } }
        public static Font Tiny { get { if (_tiny == null) _tiny = new Font("Segoe UI", 8.25f, FontStyle.Regular, GraphicsUnit.Point); return _tiny; } }
        public static Font TinyBold { get { if (_tinyBold == null) _tinyBold = new Font("Segoe UI Semibold", 8.25f, FontStyle.Regular, GraphicsUnit.Point); return _tinyBold; } }
        public static Font Value { get { if (_value == null) _value = new Font("Segoe UI Semibold", 10.5f, FontStyle.Regular, GraphicsUnit.Point); return _value; } }
        public static Font Mono { get { if (_mono == null) _mono = new Font("Consolas", 9f, FontStyle.Regular, GraphicsUnit.Point); return _mono; } }

        public static Color Alpha(Color color, int alpha)
        {
            if (alpha < 0) alpha = 0;
            if (alpha > 255) alpha = 255;
            return Color.FromArgb(alpha, color.R, color.G, color.B);
        }

        public static Color Mix(Color a, Color b, double t)
        {
            if (t < 0) t = 0;
            if (t > 1) t = 1;
            return Color.FromArgb(
                (int)Math.Round(a.R + (b.R - a.R) * t),
                (int)Math.Round(a.G + (b.G - a.G) * t),
                (int)Math.Round(a.B + (b.B - a.B) * t));
        }

        public static GraphicsPath RoundedPath(RectangleF r, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            if (radius <= 0.01f) { path.AddRectangle(r); return path; }
            float d = radius * 2f;
            if (d > r.Width) d = r.Width;
            if (d > r.Height) d = r.Height;
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static void FillRounded(Graphics g, RectangleF r, float radius, Color fill)
        {
            using (GraphicsPath path = RoundedPath(r, radius))
            using (SolidBrush brush = new SolidBrush(fill))
                g.FillPath(brush, path);
        }

        public static void DrawRounded(Graphics g, RectangleF r, float radius, Color fill, Color border, float borderWidth)
        {
            using (GraphicsPath path = RoundedPath(r, radius))
            {
                if (fill.A > 0)
                {
                    using (SolidBrush brush = new SolidBrush(fill)) g.FillPath(brush, path);
                }
                if (borderWidth > 0 && border.A > 0)
                {
                    using (Pen pen = new Pen(border, borderWidth)) g.DrawPath(pen, path);
                }
            }
        }

        public static void FillCircle(Graphics g, float cx, float cy, float radius, Color color)
        {
            using (SolidBrush brush = new SolidBrush(color)) g.FillEllipse(brush, cx - radius, cy - radius, radius * 2f, radius * 2f);
        }

        public static void Configure(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        }

        public static void DrawText(Graphics g, string text, Font font, Color color, Rectangle bounds, TextFormatFlags flags)
        {
            TextRenderer.DrawText(g, text ?? "", font, bounds, color, flags);
        }

        public static TextFormatFlags LeftMiddle = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis;
        public static TextFormatFlags CenterMiddle = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis;

        public static string FormatSigned(int value)
        {
            if (value > 0) return "+" + value.ToString();
            return value.ToString();
        }
    }
}
