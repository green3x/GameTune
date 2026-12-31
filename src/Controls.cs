using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace GameTune
{
    public class RoundedPanel : Panel
    {
        private Color _fillColor = Theme.Panel;
        private Color _strokeColor = Theme.Border;
        private float _strokeWidth = 1f;
        private int _cornerRadius = 16;

        public Color FillColor { get { return _fillColor; } set { _fillColor = value; Invalidate(); } }
        public Color StrokeColor { get { return _strokeColor; } set { _strokeColor = value; Invalidate(); } }
        public float StrokeWidth { get { return _strokeWidth; } set { _strokeWidth = value; Invalidate(); } }
        public int CornerRadius { get { return _cornerRadius; } set { _cornerRadius = value; Invalidate(); } }

        public RoundedPanel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Bg;
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            // Background is painted in OnPaint to keep rounded corners smooth.
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            Theme.Configure(g);
            float sw = _strokeWidth;
            float half = sw / 2f;
            RectangleF r = new RectangleF(half, half, Width - sw, Height - sw);
            if (r.Width > 0 && r.Height > 0)
                Theme.DrawRounded(g, r, _cornerRadius, _fillColor, _strokeColor, sw);
            base.OnPaint(e);
        }
    }

    public class ModernSlider : Control
    {
        private int _minimum = 0;
        private int _maximum = 100;
        private int _value = 0;
        private int _defaultValue = 0;
        private bool _dragging;
        private bool _hover;

        public event EventHandler ValueChanged;
        public Color AccentColor = Theme.Accent;

        public ModernSlider()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            BackColor = Theme.Panel;
            Height = 30;
            TabStop = true;
            Cursor = Cursors.Hand;
        }

        public int Minimum
        {
            get { return _minimum; }
            set
            {
                _minimum = value;
                if (_maximum <= _minimum) _maximum = _minimum + 1;
                if (_defaultValue < _minimum) _defaultValue = _minimum;
                if (_defaultValue > _maximum) _defaultValue = _maximum;
                if (_value < _minimum) _value = _minimum;
                if (_value > _maximum) _value = _maximum;
                Invalidate();
            }
        }

        public int Maximum
        {
            get { return _maximum; }
            set
            {
                _maximum = value;
                if (_maximum <= _minimum) _minimum = _maximum - 1;
                if (_defaultValue < _minimum) _defaultValue = _minimum;
                if (_defaultValue > _maximum) _defaultValue = _maximum;
                if (_value < _minimum) _value = _minimum;
                if (_value > _maximum) _value = _maximum;
                Invalidate();
            }
        }

        public int DefaultValue
        {
            get { return _defaultValue; }
            set
            {
                _defaultValue = Math.Max(_minimum, Math.Min(_maximum, value));
                Invalidate();
            }
        }

        public int Value
        {
            get { return _value; }
            set
            {
                int v = Math.Max(_minimum, Math.Min(_maximum, value));
                if (v == _value) return;
                _value = v;
                Invalidate();
                EventHandler h = ValueChanged;
                if (h != null) h(this, EventArgs.Empty);
            }
        }

        public void SetValueSilent(int value)
        {
            _value = Math.Max(_minimum, Math.Min(_maximum, value));
            Invalidate();
        }

        public void ResetToDefault()
        {
            Value = _defaultValue;
        }

        private float ValueToX(int value)
        {
            float pad = 11f;
            float w = Math.Max(1f, Width - pad * 2f);
            double ratio = (value - _minimum) / (double)(_maximum - _minimum);
            return pad + (float)(ratio * w);
        }

        private int XToValue(int x)
        {
            float pad = 11f;
            float w = Math.Max(1f, Width - pad * 2f);
            double ratio = (x - pad) / w;
            if (ratio < 0) ratio = 0;
            if (ratio > 1) ratio = 1;
            return _minimum + (int)Math.Round(ratio * (_maximum - _minimum));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            Theme.Configure(g);

            float pad = 11f;
            float w = Math.Max(1f, Width - pad * 2f);
            float cy = Height / 2f;
            float trackH = 5f;
            bool enabled = Enabled;

            RectangleF trackRect = new RectangleF(pad, cy - trackH / 2f, w, trackH);
            Theme.FillRounded(g, trackRect, trackH / 2f, enabled ? Theme.Track : Color.FromArgb(29, 37, 50));

            float x = ValueToX(_value);
            float zeroX = ValueToX(_defaultValue);
            bool bipolar = _defaultValue > _minimum && _defaultValue < _maximum;
            float fillStart = bipolar ? zeroX : pad;
            float fillLeft = Math.Min(fillStart, x);
            float fillRight = Math.Max(fillStart, x);
            if (fillRight - fillLeft > 0.5f)
            {
                Color accent = enabled ? AccentColor : Color.FromArgb(76, 87, 106);
                if (enabled && (_hover || _dragging)) accent = Theme.AccentHover;
                RectangleF fillRect = new RectangleF(fillLeft, cy - trackH / 2f, fillRight - fillLeft, trackH);
                Theme.FillRounded(g, fillRect, trackH / 2f, accent);
            }

            if (bipolar)
            {
                using (Pen pen = new Pen(enabled ? Theme.Mix(Theme.Track, Theme.Text, 0.42) : Theme.Track, 1.5f))
                    g.DrawLine(pen, zeroX, cy - 5.5f, zeroX, cy + 5.5f);
            }

            float outer = (_dragging || _hover) && enabled ? 9.8f : 9f;
            Color outerColor = enabled ? ((_dragging || _hover) ? Theme.AccentHover : AccentColor) : Color.FromArgb(80, 91, 110);
            Theme.FillCircle(g, x, cy, outer, outerColor);
            Color innerColor = enabled ? Theme.Bg : Theme.Panel;
            Theme.FillCircle(g, x, cy, 4.9f, innerColor);

            if (Focused && enabled)
            {
                using (Pen pen = new Pen(Theme.Alpha(AccentColor, 90), 1f))
                    g.DrawEllipse(pen, x - 12.5f, cy - 12.5f, 25f, 25f);
            }
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left || !Enabled) return;
            Focus();
            _dragging = true;
            Capture = true;
            Value = XToValue(e.X);
            Invalidate();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_dragging) Value = XToValue(e.X);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (_dragging)
            {
                _dragging = false;
                Capture = false;
                Value = XToValue(e.X);
                Invalidate();
            }
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e);
            if (e.Button == MouseButtons.Left && Enabled) ResetToDefault();
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (!Enabled || !Focused) return;
            int delta = e.Delta > 0 ? 1 : -1;
            Value = _value + delta;
        }

        protected override bool IsInputKey(Keys keyData)
        {
            Keys code = keyData & Keys.KeyCode;
            if (code == Keys.Left || code == Keys.Right || code == Keys.Up || code == Keys.Down
                || code == Keys.Home || code == Keys.End || code == Keys.PageUp || code == Keys.PageDown
                || code == Keys.Delete) return true;
            return base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (!Enabled) return;
            int step = e.Shift ? 5 : 1;
            switch (e.KeyCode)
            {
                case Keys.Left:
                case Keys.Down:
                    Value = _value - step; e.Handled = true; break;
                case Keys.Right:
                case Keys.Up:
                    Value = _value + step; e.Handled = true; break;
                case Keys.PageDown:
                    Value = _value - 10; e.Handled = true; break;
                case Keys.PageUp:
                    Value = _value + 10; e.Handled = true; break;
                case Keys.Home:
                    Value = _minimum; e.Handled = true; break;
                case Keys.End:
                    Value = _maximum; e.Handled = true; break;
                case Keys.Delete:
                    Value = _defaultValue; e.Handled = true; break;
            }
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            Invalidate();
        }
    }

    public enum ButtonKind
    {
        Primary,
        Secondary,
        Ghost,
        Danger,
        Chip
    }

    public class FlatButton : Control
    {
        private ButtonKind _kind = ButtonKind.Secondary;
        private bool _hover;
        private bool _pressed;
        private bool _selected;

        public FlatButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw | ControlStyles.Selectable | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Theme.Bg;
            Font = Theme.BodyBold;
            Height = 38;
            TabStop = true;
            Cursor = Cursors.Hand;
        }

        public ButtonKind Kind
        {
            get { return _kind; }
            set { _kind = value; Invalidate(); }
        }

        public bool Selected
        {
            get { return _selected; }
            set { _selected = value; Invalidate(); }
        }

        public int CornerRadius { get; set; }
        public int CustomRadius { get { return CornerRadius; } set { CornerRadius = value; Invalidate(); } }

        protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); Invalidate(); }
        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _pressed = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); if (e.Button == MouseButtons.Left) { _pressed = true; Invalidate(); } }
        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); _pressed = false; Invalidate(); }
        protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }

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

            Color fill, border, text;
            ResolveColors(out fill, out border, out text);

            float radius = CornerRadius > 0 ? CornerRadius : (_kind == ButtonKind.Chip ? Height / 2f : 11f);
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            if (r.Width <= 0 || r.Height <= 0) return;
            Theme.DrawRounded(g, r, radius, fill, border, 1f);

            int pad = Width <= 44 ? 2 : 6;
            Rectangle textRect = new Rectangle(pad, 1, Width - pad * 2, Height - 2);
            TextRenderer.DrawText(g, Text ?? "", Font, textRect, text, Theme.CenterMiddle);
        }

        private void ResolveColors(out Color fill, out Color border, out Color text)
        {
            fill = Color.Transparent; border = Color.Transparent; text = Theme.Text;
            if (!Enabled)
            {
                fill = _kind == ButtonKind.Ghost ? Color.Transparent : Color.FromArgb(21, 28, 39);
                border = _kind == ButtonKind.Ghost ? Color.Transparent : Theme.BorderSoft;
                text = Color.FromArgb(88, 99, 117);
                return;
            }

            switch (_kind)
            {
                case ButtonKind.Primary:
                    fill = _pressed ? Theme.AccentPressed : (_hover ? Theme.AccentHover : Theme.Accent);
                    border = fill;
                    text = Theme.AccentText;
                    break;
                case ButtonKind.Secondary:
                    fill = _pressed ? Theme.PanelHover : (_hover ? Color.FromArgb(33, 45, 62) : Theme.PanelAlt);
                    border = _hover ? Color.FromArgb(52, 69, 92) : Theme.Border;
                    text = Theme.Text;
                    break;
                case ButtonKind.Ghost:
                    fill = _pressed ? Theme.PanelHover : (_hover ? Theme.PanelAlt : Color.Transparent);
                    border = Color.Transparent;
                    text = _hover ? Theme.Text : Theme.TextDim;
                    break;
                case ButtonKind.Danger:
                    fill = _pressed ? Color.FromArgb(66, 30, 38) : (_hover ? Color.FromArgb(58, 28, 35) : Theme.DangerSoft);
                    border = Color.FromArgb(94, 43, 53);
                    text = Theme.Danger;
                    break;
                case ButtonKind.Chip:
                    if (_selected)
                    {
                        fill = _hover ? Color.FromArgb(39, 56, 33) : Theme.AccentSoft;
                        border = Theme.Accent;
                        text = Theme.Accent;
                    }
                    else
                    {
                        fill = _hover ? Theme.PanelHover : Theme.PanelAlt;
                        border = _hover ? Color.FromArgb(52, 69, 92) : Theme.Border;
                        text = _hover ? Theme.Text : Theme.TextDim;
                    }
                    break;
            }
        }
    }

    /// <summary>
    /// Horizontal strip of chips with dark arrow buttons instead of a native scrollbar.
    /// Add chips to Flow, then call UpdateLayout(selectedIndex).
    /// </summary>
    public class ChipStrip : Control
    {
        private const int ArrowWidth = 28;
        private const int ChipGap = 6;
        private readonly Panel _viewport;
        private readonly FlowLayoutPanel _flow;
        private readonly FlatButton _btnLeft;
        private readonly FlatButton _btnRight;
        private int _offset;
        private int _selectedIndex = -1;

        public FlowLayoutPanel Flow { get { return _flow; } }

        public ChipStrip()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Panel;
            Height = 32;

            _viewport = new Panel();
            _viewport.BackColor = Theme.Panel;
            _viewport.Location = new Point(0, 0);
            _viewport.Size = new Size(10, 32);
            _viewport.Margin = new Padding(0);

            _flow = new FlowLayoutPanel();
            _flow.FlowDirection = FlowDirection.LeftToRight;
            _flow.WrapContents = false;
            _flow.AutoScroll = false;
            _flow.BackColor = Theme.Panel;
            _flow.Location = new Point(0, 0);
            _flow.Size = new Size(10, 32);
            _flow.Padding = new Padding(0);
            _flow.Margin = new Padding(0);
            _flow.TabStop = false;
            _viewport.Controls.Add(_flow);

            _btnLeft = MakeArrow("‹");
            _btnLeft.Click += delegate { ScrollBy(-150); };
            _btnRight = MakeArrow("›");
            _btnRight.Click += delegate { ScrollBy(150); };
            _btnLeft.Visible = false;
            _btnRight.Visible = false;

            Controls.Add(_viewport);
            Controls.Add(_btnLeft);
            Controls.Add(_btnRight);
            _btnLeft.BringToFront();
            _btnRight.BringToFront();
        }

        private FlatButton MakeArrow(string text)
        {
            FlatButton b = new FlatButton();
            b.Kind = ButtonKind.Ghost;
            b.Text = text;
            b.Font = Theme.H3;
            b.BackColor = Theme.Panel;
            b.Size = new Size(ArrowWidth, 32);
            b.TabStop = false;
            return b;
        }

        public void ClearChips()
        {
            _flow.SuspendLayout();
            while (_flow.Controls.Count > 0)
            {
                Control c = _flow.Controls[0];
                _flow.Controls.RemoveAt(0);
                c.Dispose();
            }
            _flow.ResumeLayout();
            _offset = 0;
            _selectedIndex = -1;
        }

        public void AddChip(Control chip)
        {
            if (chip == null) return;
            chip.Margin = new Padding(0, 0, ChipGap, 0);
            chip.Height = 30;
            _flow.Controls.Add(chip);
        }

        public void UpdateLayout(int selectedIndex)
        {
            _selectedIndex = selectedIndex;
            if (Width <= 0) return;

            int content = 0;
            for (int i = 0; i < _flow.Controls.Count; i++)
            {
                Control c = _flow.Controls[i];
                if (c.Visible) content += c.Width + c.Margin.Horizontal;
            }

            bool overflow = content > Width;
            _btnLeft.Visible = overflow;
            _btnRight.Visible = overflow;
            int viewLeft = overflow ? ArrowWidth + 2 : 0;
            int viewWidth = Math.Max(10, Width - (overflow ? (ArrowWidth + 2) * 2 : 0));

            if (selectedIndex >= 0 && selectedIndex < _flow.Controls.Count)
            {
                int selLeft = 0;
                for (int i = 0; i < selectedIndex; i++)
                {
                    Control c = _flow.Controls[i];
                    if (c.Visible) selLeft += c.Width + c.Margin.Horizontal;
                }
                Control sel = _flow.Controls[selectedIndex];
                int selRight = selLeft + sel.Width;
                if (selLeft < _offset) _offset = selLeft;
                else if (selRight > _offset + viewWidth) _offset = selRight - viewWidth;
            }

            int maxOffset = Math.Max(0, content - viewWidth);
            if (_offset < 0) _offset = 0;
            if (_offset > maxOffset) _offset = maxOffset;

            _viewport.Bounds = new Rectangle(viewLeft, 0, viewWidth, 32);
            _flow.Location = new Point(-_offset, 0);
            _flow.Size = new Size(Math.Max(10, content), 32);
            _btnLeft.Bounds = new Rectangle(0, 0, ArrowWidth, 32);
            _btnRight.Bounds = new Rectangle(Width - ArrowWidth, 0, ArrowWidth, 32);
            _btnLeft.Enabled = overflow && _offset > 0;
            _btnRight.Enabled = overflow && _offset < maxOffset;
        }

        private void ScrollBy(int delta)
        {
            if (Width <= 0) return;
            int content = 0;
            for (int i = 0; i < _flow.Controls.Count; i++)
            {
                Control c = _flow.Controls[i];
                if (c.Visible) content += c.Width + c.Margin.Horizontal;
            }
            bool overflow = content > Width;
            if (!overflow) return;
            int viewWidth = Math.Max(10, Width - (ArrowWidth + 2) * 2);
            int maxOffset = Math.Max(0, content - viewWidth);
            _offset += delta;
            if (_offset < 0) _offset = 0;
            if (_offset > maxOffset) _offset = maxOffset;
            _flow.Left = -_offset;
            _btnLeft.Enabled = _offset > 0;
            _btnRight.Enabled = _offset < maxOffset;
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            UpdateLayout(_selectedIndex);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            ScrollBy(e.Delta > 0 ? -120 : 120);
        }
    }

    public class ToggleSwitch : Control
    {
        private bool _checked;
        private bool _hover;

        public event EventHandler CheckedChanged;

        public ToggleSwitch()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            BackColor = Theme.Panel;
            Size = new Size(44, 24);
            TabStop = true;
            Cursor = Cursors.Hand;
        }

        public bool Checked
        {
            get { return _checked; }
            set
            {
                if (_checked == value) return;
                _checked = value;
                Invalidate();
                EventHandler h = CheckedChanged;
                if (h != null) h(this, EventArgs.Empty);
            }
        }

        public void SetCheckedSilent(bool value)
        {
            _checked = value;
            Invalidate();
        }

        protected override void OnClick(EventArgs e)
        {
            if (Enabled) Checked = !Checked;
            base.OnClick(e);
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter)
            {
                e.Handled = true;
                if (Enabled) Checked = !Checked;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            Theme.Configure(g);
            float h = Math.Min(Height, 24f);
            float w = Math.Min(Width, 44f);
            float top = (Height - h) / 2f;
            Color track;
            if (!Enabled) track = _checked ? Color.FromArgb(73, 103, 55) : Color.FromArgb(32, 41, 55);
            else if (_checked) track = _hover ? Theme.AccentHover : Theme.Accent;
            else track = _hover ? Color.FromArgb(52, 66, 88) : Color.FromArgb(42, 54, 73);

            Theme.FillRounded(g, new RectangleF(0, top, w, h), h / 2f, track);
            float knob = h - 6f;
            float kx = _checked ? w - 3f - knob : 3f;
            Theme.FillCircle(g, kx + knob / 2f, top + h / 2f, knob / 2f, Enabled ? Color.White : Color.FromArgb(150, 160, 175));
        }
    }

    public class ExeChip : Control
    {
        private bool _hover;
        private bool _closeHover;

        public event EventHandler RemoveClicked;
        public string ExeName { get; private set; }

        public ExeChip(string exeName)
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw, true);
            ExeName = exeName;
            BackColor = Theme.Panel;
            Font = Theme.Small;
            Height = 28;
            Size measured = TextRenderer.MeasureText(exeName, Font);
            Width = Math.Max(74, measured.Width + 38);
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            bool nowHover = true;
            bool nowClose = e.X >= Width - 25;
            if (nowHover != _hover || nowClose != _closeHover)
            {
                _hover = nowHover; _closeHover = nowClose;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hover = false; _closeHover = false; Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (e.Button == MouseButtons.Left && e.X >= Width - 25)
            {
                EventHandler h = RemoveClicked;
                if (h != null) h(this, EventArgs.Empty);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            Theme.Configure(g);
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            Theme.DrawRounded(g, r, 14f, _hover ? Theme.PanelAlt : Color.FromArgb(27, 36, 50), _closeHover ? Theme.Danger : Theme.Border, 1f);
            Rectangle textRect = new Rectangle(11, 0, Width - 36, Height);
            TextRenderer.DrawText(g, ExeName, Font, textRect, Theme.Text, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            Rectangle closeRect = new Rectangle(Width - 25, 0, 20, Height);
            TextRenderer.DrawText(g, "×", Theme.BodyBold, closeRect, _closeHover ? Theme.Danger : Theme.TextMuted, Theme.CenterMiddle);
        }
    }
}
