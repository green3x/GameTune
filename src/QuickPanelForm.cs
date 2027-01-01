using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace GameTune
{
    /// <summary>
    /// Compact always-on-top panel shown over a game by Ctrl+Shift+O or from the tray.
    /// Edits the profile that is currently effective and switches between monitors independently.
    /// </summary>
    public sealed class QuickPanelForm : Form
    {
        private const int IndexBrightness = 0;
        private const int IndexContrast = 1;
        private const int IndexGamma = 2;
        private const int IndexTemperature = 3;
        private const int IndexVibrance = 4;

        private readonly AppController _controller;
        private readonly ToolTip _tips = new ToolTip();
        private Panel _header;
        private Label _lblBrand;
        private Label _lblHeader;
        private Label _lblStatus;
        private Label _lblPresetCaption;
        private Label _lblMonitorInfo;
        private FlowLayoutPanel _monitorFlow;
        private ChipStrip _presetStrip;
        private readonly Label[] _rowLabels = new Label[5];
        private readonly NumericValueBox[] _valueBoxes = new NumericValueBox[5];
        private readonly ModernSlider[] _sliders = new ModernSlider[5];
        private readonly FlatButton[] _presetButtons = new FlatButton[4];
        private FlatButton _btnReset;
        private FlatButton _btnDone;
        private FlatButton _btnClose;

        private bool _syncing;
        private bool _allowClose;
        private bool _sessionActive;
        private bool _startedPreview;
        private bool _dragging;
        private Point _dragOffset;
        private string _selectedMonitorId = "";

        public QuickPanelForm(AppController controller)
        {
            _controller = controller;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            ClientSize = new Size(408, 592);
            BackColor = Theme.Panel;
            ForeColor = Theme.Text;
            Font = Theme.Body;
            AutoScaleMode = AutoScaleMode.None;
            KeyPreview = true;
            DoubleBuffered = true;
            Text = "GameTune — быстрая панель";
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            BuildUi();

            _controller.ProfilesListChanged += OnControllerChanged;
            _controller.SelectionChanged += OnControllerChanged;
            _controller.ProfileEdited += OnProfileEdited;
            _controller.StateChanged += OnStateChanged;
            _controller.MonitorsChanged += OnControllerChanged;
        }

        private void BuildUi()
        {
            _header = new Panel();
            _header.Bounds = new Rectangle(0, 0, ClientSize.Width, 78);
            _header.BackColor = Theme.Panel;
            Controls.Add(_header);

            _lblBrand = MakeLabel("GameTune  ·  быстрая настройка", Theme.TinyBold, Theme.Accent, 20, 11, 300, 16, Theme.Panel);
            _header.Controls.Add(_lblBrand);

            _lblHeader = MakeLabel("", Theme.H3, Theme.Text, 20, 27, 320, 23, Theme.Panel);
            _header.Controls.Add(_lblHeader);

            _lblStatus = MakeLabel("", Theme.Small, Theme.TextDim, 20, 51, 366, 18, Theme.Panel);
            _header.Controls.Add(_lblStatus);

            _btnClose = new FlatButton();
            _btnClose.Kind = ButtonKind.Ghost;
            _btnClose.Text = "×";
            _btnClose.Font = Theme.H2;
            _btnClose.BackColor = Theme.Panel;
            _btnClose.Bounds = new Rectangle(358, 12, 36, 32);
            _btnClose.Click += delegate { HidePanel(); };
            _header.Controls.Add(_btnClose);

            Control[] dragTargets = new Control[] { _header, _lblBrand, _lblHeader, _lblStatus };
            for (int i = 0; i < dragTargets.Length; i++)
            {
                dragTargets[i].MouseDown += OnDragMouseDown;
                dragTargets[i].MouseMove += OnDragMouseMove;
                dragTargets[i].MouseUp += OnDragMouseUp;
            }

            Panel sep = new Panel();
            sep.Bounds = new Rectangle(20, 77, ClientSize.Width - 40, 1);
            sep.BackColor = Theme.BorderSoft;
            Controls.Add(sep);

            _lblPresetCaption = MakeLabel("ПРЕСЕТЫ ИГРЫ", Theme.TinyBold, Theme.TextMuted, 21, 84, 200, 16, Theme.Panel);
            Controls.Add(_lblPresetCaption);

            _presetStrip = new ChipStrip();
            _presetStrip.BackColor = Theme.Panel;
            _presetStrip.Bounds = new Rectangle(20, 102, ClientSize.Width - 40, 32);
            Controls.Add(_presetStrip);

            _monitorFlow = new FlowLayoutPanel();
            _monitorFlow.FlowDirection = FlowDirection.LeftToRight;
            _monitorFlow.WrapContents = false;
            _monitorFlow.AutoScroll = false;
            _monitorFlow.BackColor = Theme.Panel;
            _monitorFlow.Bounds = new Rectangle(20, 140, ClientSize.Width - 40, 30);
            Controls.Add(_monitorFlow);

            _lblMonitorInfo = MakeLabel("", Theme.Small, Theme.TextMuted, 21, 173, ClientSize.Width - 42, 18, Theme.Panel);
            Controls.Add(_lblMonitorInfo);

            string[] names = new string[] { "Яркость", "Контрастность", "Гамма", "Температура", "Digital Vibrance" };
            for (int i = 0; i < 5; i++)
            {
                int y = 196 + i * 57;
                _rowLabels[i] = MakeLabel(names[i], Theme.Body, Theme.Text, 22, y - 1, 240, 21, Theme.Panel);
                Controls.Add(_rowLabels[i]);

                NumericValueBox box = new NumericValueBox();
                box.BackColor = Theme.Panel;
                box.Bounds = new Rectangle(ClientSize.Width - 22 - 88, y - 3, 88, 26);
                box.Tag = i;
                box.TabIndex = i * 2 + 1;
                if (i == IndexVibrance) box.Kind = SliderValueKind.Percent;
                else if (i == IndexGamma) box.Kind = SliderValueKind.Gamma;
                else box.Kind = SliderValueKind.Signed;
                if (i == IndexVibrance)
                {
                    box.Minimum = Limits.VibranceMin; box.Maximum = Limits.VibranceMax; box.DefaultValue = 0;
                }
                else if (i == IndexGamma)
                {
                    box.Minimum = Limits.GammaMin; box.Maximum = Limits.GammaMax; box.DefaultValue = Limits.GammaNeutral;
                }
                else
                {
                    box.Minimum = -50; box.Maximum = 50; box.DefaultValue = 0;
                }
                box.ValueCommitted += OnValueBoxCommitted;
                _tips.SetToolTip(box, "Нажмите, чтобы ввести значение вручную · Enter — применить, Esc — отмена");
                _valueBoxes[i] = box;
                Controls.Add(box);

                ModernSlider s = new ModernSlider();
                s.BackColor = Theme.Panel;
                s.Bounds = new Rectangle(22, y + 19, ClientSize.Width - 44, 28);
                s.TabIndex = i * 2 + 2;
                if (i == IndexVibrance)
                {
                    s.Minimum = Limits.VibranceMin; s.Maximum = Limits.VibranceMax; s.DefaultValue = 0;
                    _tips.SetToolTip(s, "Digital Vibrance доступен только на дисплеях NVIDIA");
                }
                else if (i == IndexGamma)
                {
                    s.Minimum = Limits.GammaMin; s.Maximum = Limits.GammaMax; s.DefaultValue = Limits.GammaNeutral;
                }
                else
                {
                    s.Minimum = -50; s.Maximum = 50; s.DefaultValue = 0;
                }
                s.Tag = i;
                s.ValueChanged += OnSliderValueChanged;
                _sliders[i] = s;
                Controls.Add(s);
            }

            int[] widths = new int[] { 80, 96, 108, 62 };
            int x = 22;
            for (int i = 0; i < AppPresets.All.Length; i++)
            {
                PresetDef preset = AppPresets.All[i];
                FlatButton b = new FlatButton();
                b.Kind = ButtonKind.Chip;
                b.Text = preset.Name;
                b.Font = Theme.SmallBold;
                b.BackColor = Theme.Panel;
                b.CornerRadius = 15;
                b.Bounds = new Rectangle(x, 488, widths[i], 30);
                b.Click += delegate { ApplyPreset(preset); };
                _presetButtons[i] = b;
                Controls.Add(b);
                x += widths[i] + 6;
            }

            _btnReset = new FlatButton();
            _btnReset.Kind = ButtonKind.Secondary;
            _btnReset.Text = "Сбросить монитор";
            _btnReset.Font = Theme.SmallBold;
            _btnReset.BackColor = Theme.Panel;
            _btnReset.Bounds = new Rectangle(22, 534, 172, 38);
            _btnReset.Click += delegate { ApplyPreset(AppPresets.All[0]); };
            Controls.Add(_btnReset);

            _btnDone = new FlatButton();
            _btnDone.Kind = ButtonKind.Primary;
            _btnDone.Text = "Готово";
            _btnDone.Font = Theme.BodyBold;
            _btnDone.BackColor = Theme.Panel;
            _btnDone.Bounds = new Rectangle(ClientSize.Width - 22 - 120, 534, 120, 38);
            _btnDone.Click += delegate { HidePanel(); };
            Controls.Add(_btnDone);

            _tips.SetToolTip(_btnClose, "Закрыть быструю панель (Esc)");
            _tips.SetToolTip(_btnReset, "Вернуть яркость, контраст, гамму, температуру и Vibrance к нейтральным значениям для этого монитора");
        }

        private Label MakeLabel(string text, Font font, Color color, int x, int y, int w, int h, Color backColor)
        {
            Label l = new Label();
            l.Text = text;
            l.Font = font;
            l.ForeColor = color;
            l.BackColor = backColor;
            l.AutoSize = false;
            l.AutoEllipsis = true;
            l.UseMnemonic = false;
            l.Bounds = new Rectangle(x, y, w, h);
            l.TextAlign = ContentAlignment.MiddleLeft;
            return l;
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            Native.ApplyRoundedRegion(this, 16);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Theme.Configure(e.Graphics);
            RectangleF r = new RectangleF(0.75f, 0.75f, Width - 1.5f, Height - 1.5f);
            using (System.Drawing.Drawing2D.GraphicsPath path = Theme.RoundedPath(r, 16f))
            using (Pen pen = new Pen(Theme.Border, 1.5f))
                e.Graphics.DrawPath(pen, path);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape)
            {
                e.Handled = true;
                HidePanel();
            }
        }

        public void TogglePanel()
        {
            if (Visible) HidePanel();
            else ShowPanel();
        }

        public void ShowPanel()
        {
            if (_allowClose) return;
            _sessionActive = true;
            bool started = false;
            Profile target = _controller.BeginQuickPanelSession(out started);
            _startedPreview = started && _controller.QuickPreviewOwned;
            if (target == null) { _sessionActive = false; return; }

            Rectangle area = Screen.FromPoint(Cursor.Position).WorkingArea;
            int px = area.Right - Width - 20;
            int py = area.Top + 20;
            if (px < area.Left) px = area.Left;
            if (py < area.Top) py = area.Top;
            Location = new Point(px, py);

            EnsureSelectedMonitor();
            RefreshAll(true);
            Show();
            Activate();
            BringToFront();
            TopMost = true;
            Invalidate();
        }

        public void HidePanel()
        {
            if (!Visible) return;
            _sessionActive = false;
            _startedPreview = false;
            Hide();
            _controller.EndQuickPanelSession();
        }

        public void CloseForExit()
        {
            _allowClose = true;
            _sessionActive = false;
            try { Hide(); } catch { }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!_allowClose)
            {
                e.Cancel = true;
                HidePanel();
                return;
            }
            base.OnFormClosing(e);
        }

        private void OnDragMouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            _dragging = true;
            _dragOffset = new Point(Cursor.Position.X - Left, Cursor.Position.Y - Top);
        }

        private void OnDragMouseMove(object sender, MouseEventArgs e)
        {
            if (!_dragging) return;
            Location = new Point(Cursor.Position.X - _dragOffset.X, Cursor.Position.Y - _dragOffset.Y);
        }

        private void OnDragMouseUp(object sender, MouseEventArgs e)
        {
            _dragging = false;
        }

        // ------------------------------------------------------------------
        // Model <-> UI
        // ------------------------------------------------------------------

        private Profile TargetProfile
        {
            get { return _controller.EffectiveProfile ?? _controller.SelectedProfile; }
        }

        private MonitorInfo GetSelectedMonitor()
        {
            List<MonitorInfo> monitors = _controller.Engine.Monitors;
            for (int i = 0; i < monitors.Count; i++)
                if (string.Equals(monitors[i].StableId, _selectedMonitorId, StringComparison.OrdinalIgnoreCase)) return monitors[i];
            return null;
        }

        private void EnsureSelectedMonitor()
        {
            List<MonitorInfo> monitors = _controller.Engine.Monitors;
            if (monitors.Count == 0) { _selectedMonitorId = ""; return; }
            if (GetSelectedMonitor() != null) return;
            MonitorInfo primary = _controller.Engine.PrimaryMonitor;
            _selectedMonitorId = primary != null ? primary.StableId : monitors[0].StableId;
        }

        private void RebuildMonitorChips()
        {
            _monitorFlow.SuspendLayout();
            while (_monitorFlow.Controls.Count > 0)
            {
                Control c = _monitorFlow.Controls[0];
                _monitorFlow.Controls.RemoveAt(0);
                c.Dispose();
            }
            List<MonitorInfo> monitors = _controller.Engine.Monitors;
            for (int i = 0; i < monitors.Count; i++)
            {
                MonitorInfo monitor = monitors[i];
                FlatButton chip = new FlatButton();
                chip.Kind = ButtonKind.Chip;
                chip.Text = monitor.Title;
                chip.Font = Theme.SmallBold;
                chip.BackColor = Theme.Panel;
                chip.CornerRadius = 15;
                chip.Selected = string.Equals(monitor.StableId, _selectedMonitorId, StringComparison.OrdinalIgnoreCase);
                chip.Size = new Size(88, 30);
                // FlowLayoutPanel adds Margin.Top by default (3 px) and would clip the chip's rounded bottom edge.
                chip.Margin = new Padding(0, 0, 6, 0);
                chip.Click += delegate
                {
                    _selectedMonitorId = monitor.StableId;
                    RefreshAll();
                };
                _monitorFlow.Controls.Add(chip);
            }
            _monitorFlow.ResumeLayout();
        }

        private Hotkey[] GetPresetHotkeys()
        {
            Hotkey[] result = new Hotkey[Limits.PresetSlots];
            List<Hotkey> configured = _controller.Settings.PresetHotkeys;
            for (int i = 0; i < result.Length; i++)
                result[i] = configured != null && i < configured.Count ? configured[i] : null;
            return result;
        }

        private void RebuildPresetChips(Profile target)
        {
            _presetStrip.SuspendLayout();
            _presetStrip.ClearChips();
            int selectedIndex = -1;
            if (target != null)
            {
                ProfilePreset active = target.ActivePreset;
                Hotkey[] hotkeys = GetPresetHotkeys();
                for (int i = 0; i < target.Presets.Count; i++)
                {
                    ProfilePreset preset = target.Presets[i];
                    if (preset == null) continue;
                    int slot = i;
                    bool hasHotkey = slot < Limits.PresetSlots && hotkeys[slot] != null && hotkeys[slot].IsValid;
                    string shortcut = hasHotkey ? hotkeys[slot].ToDisplayString(true) : "";
                    string text = string.IsNullOrEmpty(shortcut) ? preset.Name : preset.Name + "  " + shortcut;
                    FlatButton chip = new FlatButton();
                    chip.Kind = ButtonKind.Chip;
                    chip.Text = text;
                    chip.Font = Theme.SmallBold;
                    chip.BackColor = Theme.Panel;
                    chip.CornerRadius = 15;
                    chip.Height = 30;
                    Size measured = TextRenderer.MeasureText(text, chip.Font);
                    chip.Width = Math.Max(84, Math.Min(230, measured.Width + 26));
                    bool isSelected = preset == active;
                    chip.Selected = isSelected;
                    if (isSelected) selectedIndex = i;
                    chip.Click += delegate { _controller.SetActivePreset(target, preset.Id); };
                    string tip = "Пресет «" + preset.Name + "»";
                    if (hasHotkey) tip += " · " + hotkeys[slot].ToDisplayString() + " · переключение при активной игре или тесте";
                    _tips.SetToolTip(chip, tip);
                    _presetStrip.AddChip(chip);
                }
            }
            _presetStrip.UpdateLayout(selectedIndex);
            _presetStrip.ResumeLayout();
        }

        private void RefreshAll(bool rebuildPresetChips = false)
        {
            if (_syncing) return;
            _syncing = true;
            try
            {
                EnsureSelectedMonitor();
                Profile target = TargetProfile;
                MonitorInfo mon = GetSelectedMonitor();
                MonitorSetting setting = target == null || mon == null ? null : _controller.GetMonitorSetting(target, mon);
                bool has = target != null && mon != null && setting != null;
                bool monitorEnabled = has && setting.Enabled;

                RebuildMonitorChips();
                if (rebuildPresetChips) RebuildPresetChips(target);

                string presetName = target != null && target.ActivePreset != null ? target.ActivePreset.Name : "Основной";
                _lblHeader.Text = target != null ? target.Name : "Нет профиля";
                if (!_controller.ColorEnabled)
                    _lblStatus.Text = "Цветокоррекция выключена · эффекты не применяются";
                else if (_controller.ActiveGameProfile != null)
                    _lblStatus.Text = "В игре · пресет «" + presetName + "» · изменения применяются сразу";
                else if (_startedPreview || _controller.QuickPreviewOwned)
                    _lblStatus.Text = "Тест · пресет «" + presetName + "» · при закрытии панели настройки вернутся";
                else
                    _lblStatus.Text = "Тест · пресет «" + presetName + "» · изменения применяются сразу";
                if (_controller.ColorEnabled && mon != null && mon.HdrEnabled)
                {
                    _lblStatus.Text = "HDR включён: гамма-коррекция обычно не действует";
                    _lblStatus.ForeColor = Theme.Warning;
                }
                else
                {
                    _lblStatus.ForeColor = Theme.TextDim;
                }
                _tips.SetToolTip(_lblStatus, _lblStatus.Text);

                if (!has)
                {
                    _lblMonitorInfo.Text = mon == null ? "Активные мониторы не найдены" : "Монитор не найден в профиле";
                    for (int i = 0; i < 5; i++)
                    {
                        _sliders[i].SetValueSilent(_sliders[i].DefaultValue);
                        _sliders[i].Enabled = false;
                        _rowLabels[i].ForeColor = Theme.TextMuted;
                        _valueBoxes[i].Enabled = false;
                        _valueBoxes[i].SetPlaceholder("—");
                        _valueBoxes[i].SetValueSilent(_valueBoxes[i].DefaultValue);
                    }
                    for (int i = 0; i < _presetButtons.Length; i++) { _presetButtons[i].Enabled = false; _presetButtons[i].Selected = false; }
                    _btnReset.Enabled = false;
                    return;
                }

                string info = mon.Title + " · " + mon.Resolution
                    + (string.IsNullOrEmpty(mon.ModelCode) ? "" : " · " + mon.ModelCode)
                    + (mon.IsPrimary ? " · основной" : " · дополнительный");
                if (!setting.Enabled) info += " · отключён в профиле";
                else if (!mon.DvcSupported) info += " · DVC недоступен";
                _lblMonitorInfo.Text = info;

                int[] values = new int[] { setting.Brightness, setting.Contrast, setting.Gamma, setting.Temperature, setting.Vibrance };
                for (int i = 0; i < 5; i++)
                {
                    bool dvcUnavailable = i == IndexVibrance && !mon.DvcSupported;
                    _sliders[i].SetValueSilent(values[i]);
                    _sliders[i].Enabled = monitorEnabled && !dvcUnavailable;
                    _rowLabels[i].ForeColor = (monitorEnabled && !dvcUnavailable) ? Theme.Text : Theme.TextMuted;
                    if (dvcUnavailable)
                    {
                        _valueBoxes[i].Enabled = false;
                        _valueBoxes[i].SetPlaceholder("н/д");
                    }
                    else
                    {
                        _valueBoxes[i].ClearPlaceholder();
                        _valueBoxes[i].Enabled = monitorEnabled;
                        _valueBoxes[i].SetValueSilent(values[i]);
                    }
                }

                for (int i = 0; i < _presetButtons.Length; i++)
                {
                    _presetButtons[i].Selected = AppPresets.All[i].Matches(setting);
                    _presetButtons[i].Enabled = setting.Enabled;
                }
                _btnReset.Enabled = setting.Enabled;
            }
            finally
            {
                _syncing = false;
            }
        }

        private void OnValueBoxCommitted(object sender, EventArgs e)
        {
            if (_syncing) return;
            NumericValueBox box = sender as NumericValueBox;
            Profile target = TargetProfile;
            MonitorInfo mon = GetSelectedMonitor();
            if (box == null || target == null || mon == null) return;
            MonitorSetting setting = _controller.GetMonitorSetting(target, mon);
            if (setting == null || !setting.Enabled) return;
            int index = box.Tag is int ? (int)box.Tag : -1;
            switch (index)
            {
                case IndexBrightness: setting.Brightness = box.Value; break;
                case IndexContrast: setting.Contrast = box.Value; break;
                case IndexGamma: setting.Gamma = box.Value; break;
                case IndexTemperature: setting.Temperature = box.Value; break;
                case IndexVibrance: setting.Vibrance = box.Value; break;
                default: return;
            }
            _sliders[index].SetValueSilent(box.Value);
            _controller.NotifyProfileEdited(target, true);
        }

        private void OnSliderValueChanged(object sender, EventArgs e)
        {
            if (_syncing) return;
            ModernSlider slider = sender as ModernSlider;
            Profile target = TargetProfile;
            MonitorInfo mon = GetSelectedMonitor();
            if (slider == null || target == null || mon == null) return;
            MonitorSetting setting = _controller.GetMonitorSetting(target, mon);
            if (!setting.Enabled) return;
            int index = slider.Tag is int ? (int)slider.Tag : -1;
            switch (index)
            {
                case IndexBrightness: setting.Brightness = slider.Value; break;
                case IndexContrast: setting.Contrast = slider.Value; break;
                case IndexGamma: setting.Gamma = slider.Value; break;
                case IndexTemperature: setting.Temperature = slider.Value; break;
                case IndexVibrance: setting.Vibrance = slider.Value; break;
                default: return;
            }
            _controller.NotifyProfileEdited(target, true);
        }

        private void ApplyPreset(PresetDef preset)
        {
            if (_syncing || preset == null) return;
            Profile target = TargetProfile;
            MonitorInfo mon = GetSelectedMonitor();
            if (target == null || mon == null) return;
            MonitorSetting setting = _controller.GetMonitorSetting(target, mon);
            if (!setting.Enabled) return;
            preset.ApplyTo(setting);
            _controller.NotifyProfileEdited(target, true);
        }

        // ------------------------------------------------------------------
        // Controller events
        // ------------------------------------------------------------------

        private void OnControllerChanged(object sender, EventArgs e)
        {
            if (!Visible || _syncing) return;
            RefreshAll(true);
        }

        private void OnProfileEdited(object sender, ProfileEventArgs e)
        {
            if (!Visible || _syncing) return;
            if (e.Profile == TargetProfile) RefreshAll(false);
        }

        private void OnStateChanged(object sender, EventArgs e)
        {
            if (!Visible || !_sessionActive) return;
            if (_controller.EffectiveProfile == null)
            {
                HidePanel();
                return;
            }
            RefreshAll(true);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                try
                {
                    _controller.ProfilesListChanged -= OnControllerChanged;
                    _controller.SelectionChanged -= OnControllerChanged;
                    _controller.ProfileEdited -= OnProfileEdited;
                    _controller.StateChanged -= OnStateChanged;
                    _controller.MonitorsChanged -= OnControllerChanged;
                }
                catch { }
                if (_tips != null) { try { _tips.Dispose(); } catch { } }
            }
            base.Dispose(disposing);
        }
    }
}
