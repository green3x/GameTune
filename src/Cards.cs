using System;
using System.Drawing;
using System.Windows.Forms;

namespace GameTune
{
    public class ProfileItem : Control
    {
        private bool _hover;
        private bool _selected;
        private bool _active;
        private bool _preview;

        public Profile Profile { get; private set; }

        public ProfileItem(Profile profile)
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            Profile = profile;
            BackColor = Theme.Sidebar;
            Height = 64;
            Width = 254;
            Margin = new Padding(0, 0, 0, 8);
            Cursor = Cursors.Hand;
            TabStop = true;
        }

        public void UpdateState(bool selected, bool active, bool preview)
        {
            if (_selected == selected && _active == active && _preview == preview) return;
            _selected = selected; _active = active; _preview = preview;
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space)
            {
                e.Handled = true;
                OnClick(EventArgs.Empty);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            Theme.Configure(g);

            Color fill, border;
            if (_selected)
            {
                fill = Color.FromArgb(27, 39, 55);
                border = Color.FromArgb(86, 122, 60);
            }
            else if (_hover)
            {
                fill = Color.FromArgb(22, 30, 42);
                border = Theme.Border;
            }
            else
            {
                fill = Theme.Sidebar;
                border = Theme.Sidebar;
            }

            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            Theme.DrawRounded(g, r, 12f, fill, border, 1f);

            // Accent marker on the left edge of the selected card.
            if (_selected)
            {
                using (SolidBrush b = new SolidBrush(Theme.Accent))
                    g.FillRectangle(b, 0, 16, 3, Height - 32);
            }

            bool disabled = !Profile.Enabled && !_active && !_preview;
            Color dotColor = _active ? Theme.Accent : (_preview ? Theme.Blue : (disabled ? Color.FromArgb(75, 87, 105) : Theme.Mix(Theme.Accent, Theme.Panel, 0.15)));
            Theme.FillCircle(g, 19f, 21f, 4f, dotColor);
            if (_active)
                Theme.FillCircle(g, 19f, 21f, 7f, Theme.Alpha(Theme.Accent, 38));

            string badge = _active ? "В ИГРЕ" : (_preview ? "ТЕСТ" : (disabled ? "ВЫКЛ" : ""));
            int badgeWidth = 0;
            if (badge.Length > 0)
            {
                badgeWidth = badge == "В ИГРЕ" ? 56 : 42;
                Color badgeFill = _active ? Theme.AccentSoft : (_preview ? Theme.BlueSoft : Color.FromArgb(24, 31, 42));
                Color badgeText = _active ? Theme.Accent : (_preview ? Theme.Blue : Theme.TextMuted);
                RectangleF br = new RectangleF(Width - badgeWidth - 10, 10, badgeWidth, 20);
                Theme.DrawRounded(g, br, 10f, badgeFill, Color.Transparent, 0f);
                TextRenderer.DrawText(g, badge, Theme.TinyBold, Rectangle.Round(br), badgeText, Theme.CenterMiddle);
            }

            Color nameColor = disabled ? Theme.TextMuted : (_selected ? Theme.Text : Color.FromArgb(226, 233, 243));
            Rectangle nameRect = new Rectangle(30, 10, Width - 44 - badgeWidth, 24);
            TextRenderer.DrawText(g, Profile.Name, _selected ? Theme.BodyBold : Theme.Body, nameRect, nameColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);

            Color exeColor = disabled ? Color.FromArgb(82, 94, 113) : Theme.TextMuted;
            Rectangle exeRect = new Rectangle(30, 34, Width - 42, 20);
            TextRenderer.DrawText(g, Profile.ExecutablesSummary, Theme.Small, exeRect, exeColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }
    }

    public class MonitorTab : Control
    {
        private bool _hover;
        private bool _selected;
        private bool _active;

        public MonitorInfo Monitor { get; private set; }

        public MonitorTab(MonitorInfo monitor)
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            Monitor = monitor;
            BackColor = Theme.Bg;
            Size = new Size(248, 68);
            Margin = new Padding(0, 0, 10, 0);
            Cursor = Cursors.Hand;
            TabStop = true;
        }

        public void UpdateState(bool selected, bool active)
        {
            if (_selected == selected && _active == active) return;
            _selected = selected; _active = active;
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space)
            {
                e.Handled = true;
                OnClick(EventArgs.Empty);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            Theme.Configure(g);

            Color fill = _selected ? Color.FromArgb(26, 38, 54) : (_hover ? Color.FromArgb(24, 33, 46) : Theme.Panel);
            Color border = _selected ? Theme.Accent : (_hover ? Color.FromArgb(48, 64, 86) : Theme.Border);
            float borderWidth = _selected ? 1.5f : 1f;
            float half = borderWidth / 2f;
            RectangleF r = new RectangleF(half, half, Width - borderWidth, Height - borderWidth);
            Theme.DrawRounded(g, r, 14f, fill, border, borderWidth);

            // Small monitor pictogram.
            RectangleF screen = new RectangleF(15f, 15f, 18f, 12f);
            using (Pen pen = new Pen(_selected ? Theme.Accent : Theme.TextDim, 1.5f))
            {
                g.DrawRoundedRectangle(pen, screen, 2f);
                g.DrawLine(pen, 24f, 27f, 24f, 30f);
                g.DrawLine(pen, 19f, 30.5f, 29f, 30.5f);
            }

            int badgeWidth = 0;
            if (_active)
            {
                badgeWidth = 74;
                RectangleF br = new RectangleF(Width - badgeWidth - 12, 12, badgeWidth, 20);
                Theme.FillRounded(g, br, 10f, Theme.AccentSoft);
                Theme.FillCircle(g, br.X + 11f, br.Y + 10f, 3f, Theme.Accent);
                TextRenderer.DrawText(g, "АКТИВЕН", Theme.TinyBold, new Rectangle((int)br.X + 17, (int)br.Y, badgeWidth - 18, 20), Theme.Accent, Theme.CenterMiddle);
            }

            Rectangle titleRect = new Rectangle(42, 10, Width - 54 - badgeWidth, 23);
            TextRenderer.DrawText(g, Monitor.Title, Theme.H3, titleRect, _selected ? Theme.Text : Color.FromArgb(226, 233, 243),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);

            string sub = Monitor.Resolution + (string.IsNullOrEmpty(Monitor.ModelCode) ? "" : " · " + Monitor.ModelCode)
                + (Monitor.IsPrimary ? " · основной" : "");
            Rectangle subRect = new Rectangle(15, 39, Width - 28, 18);
            TextRenderer.DrawText(g, sub, Theme.Small, subRect, _selected ? Theme.Mix(Theme.TextDim, Theme.Text, 0.35) : Theme.TextMuted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }
    }

    internal static class GraphicsExtensions
    {
        public static void DrawRoundedRectangle(this Graphics g, Pen pen, RectangleF r, float radius)
        {
            using (System.Drawing.Drawing2D.GraphicsPath path = Theme.RoundedPath(r, radius))
                g.DrawPath(pen, path);
        }
    }
}
