using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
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
    /// Horizontal strip of chips shown page by page: only whole chips are displayed,
    /// arrows switch pages instead of clipping chips at the edges or using a native scrollbar.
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
        private int _page;
        private int _pageCount = 1;
        private int _selectedIndex = -1;

        public FlowLayoutPanel Flow { get { return _flow; } }
        public int PageIndex { get { return _page; } }
        public int PageCount { get { return _pageCount; } }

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

            _btnLeft = MakeArrow("‹", "Предыдущие пресеты");
            _btnLeft.Click += delegate { ChangePage(-1); };
            _btnRight = MakeArrow("›", "Следующие пресеты");
            _btnRight.Click += delegate { ChangePage(1); };
            _btnLeft.Visible = false;
            _btnRight.Visible = false;

            Controls.Add(_viewport);
            Controls.Add(_btnLeft);
            Controls.Add(_btnRight);
            _btnLeft.BringToFront();
            _btnRight.BringToFront();
        }

        private FlatButton MakeArrow(string text, string tooltip)
        {
            FlatButton b = new FlatButton();
            b.Kind = ButtonKind.Ghost;
            b.Text = text;
            b.Font = Theme.H3;
            b.BackColor = Theme.Panel;
            b.Size = new Size(ArrowWidth, 32);
            b.TabStop = false;
            ToolTip tip = new ToolTip();
            tip.SetToolTip(b, tooltip);
            b.Disposed += delegate { try { tip.Dispose(); } catch { } };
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
            _page = 0;
            _pageCount = 1;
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
            LayoutPages(true);
        }

        private int MeasureContent()
        {
            int content = 0;
            int visibleCount = 0;
            for (int i = 0; i < _flow.Controls.Count; i++)
            {
                content += _flow.Controls[i].Width;
                visibleCount++;
            }
            if (visibleCount > 1) content += ChipGap * (visibleCount - 1);
            return content;
        }

        private void LayoutPages(bool snapToSelected)
        {
            if (Width <= 0) return;
            int count = _flow.Controls.Count;
            _btnLeft.Bounds = new Rectangle(0, 0, ArrowWidth, 32);
            _btnRight.Bounds = new Rectangle(Width - ArrowWidth, 0, ArrowWidth, 32);
            if (count == 0)
            {
                _page = 0;
                _pageCount = 1;
                _btnLeft.Visible = false;
                _btnRight.Visible = false;
                _viewport.Bounds = new Rectangle(0, 0, Width, 32);
                _flow.Bounds = new Rectangle(0, 0, Math.Max(10, Width), 32);
                return;
            }

            int content = MeasureContent();
            if (content <= Width)
            {
                _page = 0;
                _pageCount = 1;
                _btnLeft.Visible = false;
                _btnRight.Visible = false;
                _viewport.Bounds = new Rectangle(0, 0, Width, 32);
                for (int i = 0; i < count; i++) _flow.Controls[i].Visible = true;
                _flow.Bounds = new Rectangle(0, 0, Math.Max(10, Width), 32);
                _flow.PerformLayout();
                return;
            }

            int viewLeft = ArrowWidth + 2;
            int viewWidth = Math.Max(10, Width - (ArrowWidth + 2) * 2);

            // Split chips into pages of whole chips that fully fit into the viewport.
            List<int> starts = new List<int>();
            List<int> ends = new List<int>();
            int index = 0;
            while (index < count)
            {
                int start = index;
                int used = 0;
                while (index < count)
                {
                    int w = _flow.Controls[index].Width + (index > start ? ChipGap : 0);
                    if (index > start && used + w > viewWidth) break;
                    used += w;
                    index++;
                }
                starts.Add(start);
                ends.Add(index);
            }

            _pageCount = starts.Count;
            if (snapToSelected && _selectedIndex >= 0)
            {
                for (int p = 0; p < _pageCount; p++)
                {
                    if (_selectedIndex >= starts[p] && _selectedIndex < ends[p]) { _page = p; break; }
                }
            }
            if (_page < 0) _page = 0;
            if (_page >= _pageCount) _page = _pageCount - 1;

            int first = starts[_page];
            int last = ends[_page];
            _btnLeft.Visible = true;
            _btnRight.Visible = true;
            _viewport.Bounds = new Rectangle(viewLeft, 0, viewWidth, 32);
            for (int i = 0; i < count; i++)
                _flow.Controls[i].Visible = (i >= first && i < last);
            _flow.Bounds = new Rectangle(0, 0, viewWidth, 32);
            _flow.PerformLayout();
            _btnLeft.Enabled = _page > 0;
            _btnRight.Enabled = _page < _pageCount - 1;
        }

        private void ChangePage(int delta)
        {
            if (Width <= 0) return;
            _page += delta;
            LayoutPages(false);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutPages(false);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            ChangePage(e.Delta > 0 ? -1 : 1);
        }
    }

    public enum SliderValueKind
    {
        Signed,
        Gamma,
        Percent
    }

    /// <summary>
    /// Compact editable numeric field shown next to a slider.
    /// Click and type a value; Enter or focus loss commits, Esc cancels, Up/Down steps by 1.
    /// </summary>
    public class NumericValueBox : Control
    {
        private const TextFormatFlags RightMiddle = TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix;
        private int _minimum = 0;
        private int _maximum = 100;
        private int _defaultValue = 0;
        private int _value = 0;
        private SliderValueKind _kind = SliderValueKind.Signed;
        private string _placeholder;
        private bool _editing;
        private bool _selectAll;
        private bool _invalid;
        private bool _hover;
        private string _buffer = "";

        public event EventHandler ValueCommitted;

        public NumericValueBox()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            BackColor = Theme.Panel;
            Font = Theme.Value;
            Height = 26;
            TabStop = true;
            Cursor = Cursors.IBeam;
        }

        public int Minimum
        {
            get { return _minimum; }
            set { _minimum = value; _value = Clamp(_value); _defaultValue = Clamp(_defaultValue); Invalidate(); }
        }

        public int Maximum
        {
            get { return _maximum; }
            set { _maximum = value; _value = Clamp(_value); _defaultValue = Clamp(_defaultValue); Invalidate(); }
        }

        public int DefaultValue
        {
            get { return _defaultValue; }
            set { _defaultValue = Clamp(value); Invalidate(); }
        }

        public SliderValueKind Kind
        {
            get { return _kind; }
            set { _kind = value; Invalidate(); }
        }

        public int Value { get { return _value; } }
        public bool IsEditing { get { return _editing; } }
        public bool IsPlaceholder { get { return _placeholder != null; } }
        public string PlaceholderText { get { return _placeholder; } }

        public string DisplayText
        {
            get
            {
                if (_placeholder != null) return _placeholder;
                if (_editing) return _buffer;
                return FormatValue(_value);
            }
        }

        private int Clamp(int value)
        {
            int lo = Math.Min(_minimum, _maximum);
            int hi = Math.Max(_minimum, _maximum);
            if (value < lo) return lo;
            if (value > hi) return hi;
            return value;
        }

        public void SetValueSilent(int value)
        {
            _value = Clamp(value);
            _invalid = false;
            if (!_editing) _buffer = "";
            Invalidate();
        }

        public void SetPlaceholder(string text)
        {
            _placeholder = text ?? "";
            _editing = false;
            _selectAll = false;
            _invalid = false;
            Invalidate();
        }

        public void ClearPlaceholder()
        {
            if (_placeholder == null) return;
            _placeholder = null;
            Invalidate();
        }

        public string FormatValue(int value)
        {
            switch (_kind)
            {
                case SliderValueKind.Gamma:
                    return (value / 100.0).ToString("0.00", CultureInfo.InvariantCulture);
                case SliderValueKind.Percent:
                    return value > 0 ? "+" + value.ToString() + "%" : value.ToString() + "%";
                default:
                    return value > 0 ? "+" + value.ToString() : value.ToString();
            }
        }

        private string GetEditText(int value)
        {
            if (_kind == SliderValueKind.Gamma) return (value / 100.0).ToString("0.00", CultureInfo.InvariantCulture);
            return value.ToString();
        }

        private bool TryParseBuffer(out int parsed)
        {
            parsed = _value;
            string text = (_buffer ?? "").Trim();
            if (text.Length == 0) return false;

            if (_kind == SliderValueKind.Gamma)
            {
                text = text.Replace(',', '.');
                double d;
                if (!double.TryParse(text, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out d)) return false;
                if (double.IsNaN(d) || double.IsInfinity(d)) return false;
                // Accept both displayed fractions (0.50..2.00) and raw hundredths (50..300).
                int raw = (d >= 50.0 && d <= 300.0) ? (int)Math.Round(d) : (int)Math.Round(d * 100.0);
                parsed = Clamp(raw);
                return true;
            }

            if (_kind == SliderValueKind.Percent)
            {
                if (text.EndsWith("%")) text = text.Substring(0, text.Length - 1).Trim();
                if (text.StartsWith("+")) text = text.Substring(1);
            }
            int value;
            if (!int.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value)) return false;
            parsed = Clamp(value);
            return true;
        }

        public void BeginEdit()
        {
            if (!Enabled || _placeholder != null || _editing) return;
            Focus();
            _editing = true;
            _invalid = false;
            _selectAll = true;
            _buffer = GetEditText(_value);
            Invalidate();
        }

        private void CancelEdit()
        {
            _editing = false;
            _selectAll = false;
            _invalid = false;
            _buffer = "";
            Invalidate();
        }

        private void RaiseCommitted()
        {
            EventHandler h = ValueCommitted;
            if (h != null) h(this, EventArgs.Empty);
        }

        private void CommitFromEnter()
        {
            if (!_editing) return;
            int parsed;
            if (!TryParseBuffer(out parsed))
            {
                _invalid = true;
                _selectAll = false;
                Invalidate();
                return;
            }
            bool changed = parsed != _value;
            _value = parsed;
            _editing = false;
            _selectAll = false;
            _invalid = false;
            _buffer = "";
            Invalidate();
            if (changed) RaiseCommitted();
        }

        private void CommitOnBlur()
        {
            if (!_editing) return;
            int parsed;
            bool valid = TryParseBuffer(out parsed);
            bool changed = valid && parsed != _value;
            if (valid) _value = parsed;
            _editing = false;
            _selectAll = false;
            _invalid = false;
            _buffer = "";
            Invalidate();
            if (changed) RaiseCommitted();
        }

        private void Adjust(int delta)
        {
            if (!Enabled || _placeholder != null) return;
            int next = Clamp(_value + delta);
            if (next == _value) return;
            _value = next;
            Invalidate();
            RaiseCommitted();
        }

        private void AdjustInEdit(int delta)
        {
            int current;
            if (!TryParseBuffer(out current)) current = _value;
            _buffer = GetEditText(Clamp(current + delta));
            _selectAll = false;
            _invalid = false;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left || !Enabled || _placeholder != null) return;
            Focus();
            if (_editing)
            {
                _selectAll = true;
                _invalid = false;
                Invalidate();
            }
            else
            {
                BeginEdit();
            }
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            CommitOnBlur();
            Invalidate();
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            if (!Enabled) { _editing = false; _selectAll = false; _invalid = false; _buffer = ""; }
            Invalidate();
        }

        protected override bool IsInputKey(Keys keyData)
        {
            Keys code = keyData & Keys.KeyCode;
            if (code == Keys.Up || code == Keys.Down || code == Keys.Left || code == Keys.Right || code == Keys.Home || code == Keys.End)
                return true;
            return base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (!Enabled || _placeholder != null) return;

            if (!_editing)
            {
                if (e.KeyCode == Keys.Up || e.KeyCode == Keys.Down)
                {
                    Adjust(e.KeyCode == Keys.Up ? 1 : -1);
                    e.Handled = true;
                    return;
                }
                if (e.KeyCode == Keys.Back || e.KeyCode == Keys.Delete)
                {
                    BeginEdit();
                    _buffer = "";
                    _selectAll = false;
                    Invalidate();
                    e.Handled = true;
                    return;
                }
                if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space)
                {
                    BeginEdit();
                    e.Handled = true;
                    return;
                }
                return;
            }

            switch (e.KeyCode)
            {
                case Keys.Enter:
                    CommitFromEnter();
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                    break;
                case Keys.Escape:
                    CancelEdit();
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                    break;
                case Keys.Back:
                    if (_selectAll) { _buffer = ""; _selectAll = false; }
                    else if (_buffer.Length > 0) _buffer = _buffer.Substring(0, _buffer.Length - 1);
                    _invalid = false;
                    Invalidate();
                    e.Handled = true;
                    break;
                case Keys.Delete:
                    _buffer = "";
                    _selectAll = false;
                    _invalid = false;
                    Invalidate();
                    e.Handled = true;
                    break;
                case Keys.Up:
                    AdjustInEdit(1);
                    e.Handled = true;
                    break;
                case Keys.Down:
                    AdjustInEdit(-1);
                    e.Handled = true;
                    break;
            }
        }

        protected override void OnKeyPress(KeyPressEventArgs e)
        {
            base.OnKeyPress(e);
            if (!Enabled || _placeholder != null) return;
            char c = e.KeyChar;
            bool allowed = char.IsDigit(c) || c == '+' || c == '-' || c == '.' || c == ',' || c == '%';
            if (!_editing)
            {
                if (!allowed) return;
                BeginEdit();
                _buffer = "";
                _selectAll = false;
                _buffer = c.ToString();
                _invalid = false;
                Invalidate();
                e.Handled = true;
                return;
            }
            if (allowed)
            {
                if (_selectAll) { _buffer = ""; _selectAll = false; }
                if (_buffer.Length < 8) _buffer += c;
                _invalid = false;
                Invalidate();
            }
            e.Handled = true;
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (!Enabled || _placeholder != null || !Focused || _editing) return;
            Adjust(e.Delta > 0 ? 1 : -1);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            Theme.Configure(g);
            if (Width <= 4 || Height <= 4) return;

            bool hasPlaceholder = _placeholder != null;
            if (!hasPlaceholder)
            {
                RectangleF r = new RectangleF(0.75f, 0.75f, Width - 1.5f, Height - 1.5f);
                Color fill = _editing ? Theme.PanelAlt : (_hover && Enabled ? Theme.PanelHover : Theme.PanelAlt);
                Color border;
                if (!Enabled) border = Theme.BorderSoft;
                else if (_invalid) border = Theme.Danger;
                else if (_editing || Focused) border = Theme.Accent;
                else border = _hover ? Color.FromArgb(56, 74, 98) : Theme.Border;
                Theme.DrawRounded(g, r, 8f, fill, border, _editing ? 1.5f : 1f);
            }

            string text;
            Color color;
            if (hasPlaceholder)
            {
                text = _placeholder;
                color = Theme.TextMuted;
            }
            else if (_editing)
            {
                text = _buffer;
                color = _invalid ? Theme.Danger : Theme.Text;
            }
            else
            {
                text = FormatValue(_value);
                if (!Enabled) color = Theme.TextMuted;
                else color = _value == _defaultValue ? Theme.TextDim : Theme.Accent;
            }

            if (_editing)
            {
                Size measured = TextRenderer.MeasureText(g, text, Font, new Size(1000, 100), TextFormatFlags.NoPadding);
                int textW = text.Length == 0 ? 0 : measured.Width;
                int x = Width - 9 - textW;
                if (x < 5) x = 5;
                if (_selectAll && text.Length > 0)
                {
                    using (SolidBrush brush = new SolidBrush(Theme.AccentSoft))
                    {
                        int top = (Height - Font.Height) / 2 - 1;
                        g.FillRectangle(brush, x - 2, top, textW + 4, Font.Height + 2);
                    }
                }
                TextRenderer.DrawText(g, text, Font, new Rectangle(x, 0, textW + 6, Height), color,
                    TextFormatFlags.NoPadding | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                int caretX = x + textW + 1;
                if (caretX > Width - 3) caretX = Width - 3;
                using (Pen pen = new Pen(Theme.Accent, 1.5f))
                    g.DrawLine(pen, caretX, (Height - 14) / 2, caretX, (Height + 14) / 2);
            }
            else
            {
                Rectangle textRect = new Rectangle(6, 0, Width - 14, Height);
                TextRenderer.DrawText(g, text, Font, textRect, color, RightMiddle);
            }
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
