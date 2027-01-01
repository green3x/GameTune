using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace GameTune
{
    public sealed partial class MainForm
    {
        private readonly Font _nameFont = new Font("Segoe UI Semibold", 15f, FontStyle.Regular, GraphicsUnit.Point);

        private Profile SelectedProfile
        {
            get { return _controller.SelectedProfile; }
        }

        private void BuildHeaderCard()
        {
            int w = _headerCard.Width;

            _txtName = new TextBox();
            _txtName.BorderStyle = BorderStyle.None;
            _txtName.BackColor = Theme.Panel;
            _txtName.ForeColor = Theme.Text;
            _txtName.Font = _nameFont;
            _txtName.Bounds = new Rectangle(22, 15, Math.Max(200, w - 330), 32);
            _txtName.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            _txtName.MaxLength = 48;
            _txtName.TextChanged += delegate { _txtName.Invalidate(); };
            _txtName.KeyDown += OnNameKeyDown;
            _txtName.LostFocus += delegate { CommitProfileName(); };
            _headerCard.Controls.Add(_txtName);

            _tglProfileEnabled = new ToggleSwitch();
            _tglProfileEnabled.Bounds = new Rectangle(w - 24 - 44, 20, 44, 24);
            _tglProfileEnabled.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _tglProfileEnabled.BackColor = Theme.Panel;
            _tglProfileEnabled.CheckedChanged += OnProfileEnabledToggleChanged;
            _headerCard.Controls.Add(_tglProfileEnabled);

            Label enabledCaption = MakeLabel("Профиль включён", Theme.Small, Theme.TextDim,
                w - 24 - 44 - 138, 17, 130, 30, Theme.Panel);
            enabledCaption.TextAlign = ContentAlignment.MiddleRight;
            enabledCaption.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _headerCard.Controls.Add(enabledCaption);

            _exeFlow = new FlowLayoutPanel();
            _exeFlow.FlowDirection = FlowDirection.LeftToRight;
            _exeFlow.WrapContents = false;
            _exeFlow.AutoScroll = false;
            _exeFlow.BackColor = Theme.Panel;
            _exeFlow.Bounds = new Rectangle(21, 59, Math.Max(160, w - 300), 32);
            _exeFlow.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            _exeFlow.Padding = new Padding(0);
            _headerCard.Controls.Add(_exeFlow);

            _lblNoExe = MakeLabel("Добавьте .exe игры — профиль будет включаться автоматически", Theme.Small, Theme.TextMuted,
                23, 61, 430, 28, Theme.Panel);
            _headerCard.Controls.Add(_lblNoExe);

            _btnAddExe = new FlatButton();
            _btnAddExe.Kind = ButtonKind.Secondary;
            _btnAddExe.Text = "+  Добавить .exe";
            _btnAddExe.Font = Theme.SmallBold;
            _btnAddExe.BackColor = Theme.Panel;
            _btnAddExe.Bounds = new Rectangle(w - 24 - 86 - 8 - 148, 57, 148, 34);
            _btnAddExe.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _btnAddExe.Click += OnAddExeClick;
            _headerCard.Controls.Add(_btnAddExe);

            _btnDelete = new FlatButton();
            _btnDelete.Kind = ButtonKind.Danger;
            _btnDelete.Text = "Удалить";
            _btnDelete.Font = Theme.SmallBold;
            _btnDelete.BackColor = Theme.Panel;
            _btnDelete.Bounds = new Rectangle(w - 24 - 86, 57, 86, 34);
            _btnDelete.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _btnDelete.Click += OnDeleteProfileClick;
            _headerCard.Controls.Add(_btnDelete);
        }

        private void BuildEditorCard()
        {
            int w = _editorCard.Width;
            int h = _editorCard.Height;

            _lblMonitorTitle = MakeLabel("Монитор", Theme.H2, Theme.Text, 22, 9, 470, 28, Theme.Panel);
            _editorCard.Controls.Add(_lblMonitorTitle);
            _lblMonitorSub = MakeLabel("", Theme.Small, Theme.TextDim, 23, 36, 470, 20, Theme.Panel);
            _editorCard.Controls.Add(_lblMonitorSub);

            _tglMonitorEnabled = new ToggleSwitch();
            _tglMonitorEnabled.Bounds = new Rectangle(w - 24 - 44, 18, 44, 24);
            _tglMonitorEnabled.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _tglMonitorEnabled.BackColor = Theme.Panel;
            _tglMonitorEnabled.CheckedChanged += OnMonitorEnabledToggleChanged;
            _editorCard.Controls.Add(_tglMonitorEnabled);

            _lblMonitorApply = MakeLabel("Применять к этому монитору", Theme.Small, Theme.TextDim,
                w - 24 - 44 - 208, 15, 200, 30, Theme.Panel);
            _lblMonitorApply.TextAlign = ContentAlignment.MiddleRight;
            _lblMonitorApply.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _editorCard.Controls.Add(_lblMonitorApply);

            Panel divider = new Panel();
            divider.Bounds = new Rectangle(22, 62, w - 44, 1);
            divider.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            divider.BackColor = Theme.BorderSoft;
            _editorCard.Controls.Add(divider);

            BuildPresetRow();

            _lblHdrWarning = MakeLabel("HDR включён: гамма-коррекция в этом режиме обычно не действует.",
                Theme.SmallBold, Theme.Warning, 24, h - 104, Math.Max(200, w - 48), 28, Theme.Panel);
            _lblHdrWarning.AutoEllipsis = false;
            _lblHdrWarning.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            _lblHdrWarning.Visible = false;
            _editorCard.Controls.Add(_lblHdrWarning);

            string[] names = new string[] { "Яркость", "Контрастность", "Гамма", "Температура", "Digital Vibrance" };
            for (int i = 0; i < 5; i++)
            {
                int y = 120 + i * 50;
                _rowLabels[i] = MakeLabel(names[i], Theme.Body, Theme.Text, 23, y - 2, 240, 22, Theme.Panel);
                _editorCard.Controls.Add(_rowLabels[i]);

                NumericValueBox box = new NumericValueBox();
                box.BackColor = Theme.Panel;
                box.Bounds = new Rectangle(w - 24 - 96, y - 3, 96, 26);
                box.Anchor = AnchorStyles.Top | AnchorStyles.Right;
                box.Tag = i;
                box.TabIndex = i * 2 + 1;
                if (i == IndexVibrance) box.Kind = SliderValueKind.Percent;
                else if (i == IndexGamma) box.Kind = SliderValueKind.Gamma;
                else box.Kind = SliderValueKind.Signed;
                if (i == IndexVibrance)
                {
                    box.Minimum = Limits.VibranceMin;
                    box.Maximum = Limits.VibranceMax;
                    box.DefaultValue = 0;
                }
                else if (i == IndexGamma)
                {
                    box.Minimum = Limits.GammaMin;
                    box.Maximum = Limits.GammaMax;
                    box.DefaultValue = Limits.GammaNeutral;
                }
                else
                {
                    box.Minimum = -50;
                    box.Maximum = 50;
                    box.DefaultValue = 0;
                }
                box.ValueCommitted += OnValueBoxCommitted;
                _tips.SetToolTip(box, "Нажмите, чтобы ввести значение вручную · Enter — применить, Esc — отмена");
                _valueBoxes[i] = box;
                _editorCard.Controls.Add(box);

                ModernSlider s = new ModernSlider();
                s.BackColor = Theme.Panel;
                s.Bounds = new Rectangle(23, y + 20, w - 46, 28);
                s.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
                s.TabIndex = i * 2 + 2;
                if (i == IndexVibrance)
                {
                    s.Minimum = Limits.VibranceMin;
                    s.Maximum = Limits.VibranceMax;
                    s.DefaultValue = 0;
                }
                else if (i == IndexGamma)
                {
                    s.Minimum = Limits.GammaMin;
                    s.Maximum = Limits.GammaMax;
                    s.DefaultValue = Limits.GammaNeutral;
                }
                else
                {
                    s.Minimum = -50;
                    s.Maximum = 50;
                    s.DefaultValue = 0;
                }
                s.Tag = i;
                s.ValueChanged += OnSliderValueChanged;
                _sliders[i] = s;
                _editorCard.Controls.Add(s);
            }

            int presetY = h - 48;
            Label presetsCaption = MakeLabel("БЫСТРЫЕ СТИЛИ ДЛЯ МОНИТОРА", Theme.TinyBold, Theme.TextMuted,
                24, presetY - 18, 300, 15, Theme.Panel);
            presetsCaption.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            _editorCard.Controls.Add(presetsCaption);

            int[] widths = new int[] { 84, 102, 116, 70 };
            int x = 24;
            for (int i = 0; i < AppPresets.All.Length; i++)
            {
                PresetDef preset = AppPresets.All[i];
                FlatButton b = new FlatButton();
                b.Kind = ButtonKind.Chip;
                b.Text = preset.Name;
                b.Font = Theme.SmallBold;
                b.BackColor = Theme.Panel;
                b.CornerRadius = 15;
                b.Bounds = new Rectangle(x, presetY, widths[i], 30);
                b.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
                b.Click += delegate { ApplyPreset(preset); };
                _presetButtons[i] = b;
                _editorCard.Controls.Add(b);
                x += widths[i] + 6;
            }

            _btnResetMonitor = new FlatButton();
            _btnResetMonitor.Kind = ButtonKind.Ghost;
            _btnResetMonitor.Text = "Сбросить монитор";
            _btnResetMonitor.Font = Theme.SmallBold;
            _btnResetMonitor.BackColor = Theme.Panel;
            _btnResetMonitor.Bounds = new Rectangle(w - 24 - 152, presetY, 152, 30);
            _btnResetMonitor.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            _btnResetMonitor.Click += delegate { ApplyPreset(AppPresets.All[0]); };
            _editorCard.Controls.Add(_btnResetMonitor);
        }

        private void BuildPresetRow()
        {
            _lblPresetCaption = MakeLabel("ПРЕСЕТЫ ИГРЫ", Theme.TinyBold, Theme.TextMuted, 24, 77, 98, 20, Theme.Panel);
            _editorCard.Controls.Add(_lblPresetCaption);

            _presetStrip = new ChipStrip();
            _presetStrip.BackColor = Theme.Panel;
            _presetStrip.Bounds = new Rectangle(126, 71, 300, 32);
            _editorCard.Controls.Add(_presetStrip);

            _btnAddPreset = new FlatButton();
            _btnAddPreset.Kind = ButtonKind.Secondary;
            _btnAddPreset.Text = "+  Пресет";
            _btnAddPreset.Font = Theme.SmallBold;
            _btnAddPreset.BackColor = Theme.Panel;
            _btnAddPreset.Size = new Size(92, 30);
            _btnAddPreset.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _btnAddPreset.Click += OnAddPresetClick;
            _editorCard.Controls.Add(_btnAddPreset);

            _btnRenamePreset = new FlatButton();
            _btnRenamePreset.Kind = ButtonKind.Ghost;
            _btnRenamePreset.Text = "Переименовать";
            _btnRenamePreset.Font = Theme.SmallBold;
            _btnRenamePreset.BackColor = Theme.Panel;
            _btnRenamePreset.Size = new Size(108, 30);
            _btnRenamePreset.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _btnRenamePreset.Click += OnRenamePresetClick;
            _editorCard.Controls.Add(_btnRenamePreset);

            _btnDeletePreset = new FlatButton();
            _btnDeletePreset.Kind = ButtonKind.Ghost;
            _btnDeletePreset.Text = "Удалить";
            _btnDeletePreset.Font = Theme.SmallBold;
            _btnDeletePreset.BackColor = Theme.Panel;
            _btnDeletePreset.Size = new Size(70, 30);
            _btnDeletePreset.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _btnDeletePreset.Click += OnDeletePresetClick;
            _editorCard.Controls.Add(_btnDeletePreset);

            _editorCard.Resize += delegate { LayoutPresetRow(); };
            LayoutPresetRow();
        }

        private void LayoutPresetRow()
        {
            if (_editorCard == null || _presetStrip == null || _btnAddPreset == null) return;
            int w = _editorCard.ClientSize.Width;
            _btnDeletePreset.Location = new Point(w - 24 - _btnDeletePreset.Width, 72);
            _btnRenamePreset.Location = new Point(_btnDeletePreset.Left - 6 - _btnRenamePreset.Width, 72);
            _btnAddPreset.Location = new Point(_btnRenamePreset.Left - 6 - _btnAddPreset.Width, 72);
            int left = 126;
            int right = _btnAddPreset.Left - 10;
            _presetStrip.Bounds = new Rectangle(left, 71, Math.Max(120, right - left), 32);
        }

        private void BuildBottomBar()
        {
            _lblInfoTitle = MakeLabel("Файлы игры не изменяются", Theme.BodyBold, Theme.Text, 30, 9, 520, 24, Theme.Bg);
            _bottomBar.Controls.Add(_lblInfoTitle);
            _lblInfoDetail = MakeLabel("Настройки применяются отдельно к каждому монитору",
                Theme.Small, Theme.TextDim, 30, 33, 620, 20, Theme.Bg);
            _bottomBar.Controls.Add(_lblInfoDetail);

            _btnSettings = new FlatButton();
            _btnSettings.Kind = ButtonKind.Ghost;
            _btnSettings.Text = "Настройки";
            _btnSettings.Font = Theme.SmallBold;
            _btnSettings.BackColor = Theme.Bg;
            _btnSettings.Height = 42;
            _btnSettings.Width = 96;
            _btnSettings.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _btnSettings.Click += delegate { ShowSettingsDialog(); };
            _bottomBar.Controls.Add(_btnSettings);

            _btnQuick = new FlatButton();
            _btnQuick.Kind = ButtonKind.Ghost;
            _btnQuick.Text = "Быстрая панель";
            _btnQuick.Font = Theme.SmallBold;
            _btnQuick.BackColor = Theme.Bg;
            _btnQuick.Height = 42;
            _btnQuick.Width = 150;
            _btnQuick.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _btnQuick.Click += delegate { ToggleQuickPanel(); };
            _bottomBar.Controls.Add(_btnQuick);

            _btnTest = new FlatButton();
            _btnTest.Kind = ButtonKind.Primary;
            _btnTest.Text = "Тест на экране";
            _btnTest.Font = Theme.BodyBold;
            _btnTest.BackColor = Theme.Bg;
            _btnTest.Height = 42;
            _btnTest.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _btnTest.Click += delegate { _controller.TogglePreview(); };
            _bottomBar.Controls.Add(_btnTest);

            _bottomBar.Resize += delegate { LayoutBottomButtons(); };
        }

        // ------------------------------------------------------------------
        // Model -> UI synchronisation
        // ------------------------------------------------------------------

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
            MonitorInfo current = GetSelectedMonitor();
            if (current != null) return;
            MonitorInfo primary = _controller.Engine.PrimaryMonitor;
            _selectedMonitorId = primary != null ? primary.StableId : monitors[0].StableId;
        }

        private void SelectMonitor(string monitorId)
        {
            if (string.Equals(_selectedMonitorId, monitorId, StringComparison.OrdinalIgnoreCase)) return;
            _selectedMonitorId = monitorId;
            UpdateMonitorTabStates();
            RefreshEditorValues();
        }

        private void RefreshHeader()
        {
            if (SelectedProfile == null || _txtName == null) return;
            if (!string.Equals(_txtName.Text ?? "", SelectedProfile.Name ?? "", StringComparison.Ordinal))
                _txtName.Text = SelectedProfile.Name;
            bool oldSync = _syncing;
            _syncing = true;
            _tglProfileEnabled.SetCheckedSilent(SelectedProfile.Enabled);
            _syncing = oldSync;
            RefreshExeChips();
        }

        private void RefreshExeChips()
        {
            if (_exeFlow == null || SelectedProfile == null) return;
            _exeFlow.SuspendLayout();
            while (_exeFlow.Controls.Count > 0)
            {
                Control c = _exeFlow.Controls[0];
                _exeFlow.Controls.RemoveAt(0);
                c.Dispose();
            }
            Profile profile = SelectedProfile;
            for (int i = 0; i < profile.Executables.Count; i++)
            {
                string exe = profile.Executables[i];
                ExeChip chip = new ExeChip(exe);
                chip.BackColor = Theme.Panel;
                chip.Margin = new Padding(0, 0, 6, 0);
                chip.RemoveClicked += delegate
                {
                    BeginInvoke(new MethodInvoker(delegate { _controller.RemoveExecutable(profile, exe); }));
                };
                _tips.SetToolTip(chip, exe + " — нажмите на ×, чтобы отвязать");
                _exeFlow.Controls.Add(chip);
            }
            _exeFlow.Visible = SelectedProfile.Executables.Count > 0;
            _lblNoExe.Visible = SelectedProfile.Executables.Count == 0;
            _exeFlow.ResumeLayout();
        }

        private void RebuildProfileList()
        {
            if (_profileFlow == null) return;
            _profileFlow.SuspendLayout();
            while (_profileFlow.Controls.Count > 0)
            {
                Control c = _profileFlow.Controls[0];
                _profileFlow.Controls.RemoveAt(0);
                c.Dispose();
            }
            for (int i = 0; i < _controller.Settings.Profiles.Count; i++)
            {
                Profile profile = _controller.Settings.Profiles[i];
                ProfileItem item = new ProfileItem(profile);
                item.Width = 242;
                item.BackColor = Theme.Sidebar;
                item.Click += delegate { _controller.SelectProfile(profile.Id); };
                _profileFlow.Controls.Add(item);
            }
            _profileFlow.Size = new Size(244, Math.Max(1, _controller.Settings.Profiles.Count * 72));
            _profileFlow.ResumeLayout();
            UpdateProfileItemStates();
            _lblProfileCount.Text = "ПРОФИЛИ · " + _controller.Settings.Profiles.Count.ToString();
        }

        private void UpdateProfileItemStates()
        {
            if (_profileFlow == null) return;
            for (int i = 0; i < _profileFlow.Controls.Count; i++)
            {
                ProfileItem item = _profileFlow.Controls[i] as ProfileItem;
                if (item == null) continue;
                bool selected = item.Profile == SelectedProfile;
                bool active = item.Profile == _controller.ActiveGameProfile;
                bool preview = item.Profile == _controller.PreviewProfile && _controller.ActiveGameProfile == null;
                item.UpdateState(selected, active, preview);
            }
        }

        private void ScrollSelectedProfileIntoView()
        {
            for (int i = 0; i < _profileFlow.Controls.Count; i++)
            {
                ProfileItem item = _profileFlow.Controls[i] as ProfileItem;
                if (item != null && item.Profile == SelectedProfile)
                {
                    try { _profileListHost.ScrollControlIntoView(item); } catch { }
                    break;
                }
            }
        }

        private void RebuildMonitorTabs()
        {
            if (_monitorFlow == null) return;
            _monitorFlow.SuspendLayout();
            while (_monitorFlow.Controls.Count > 0)
            {
                Control c = _monitorFlow.Controls[0];
                _monitorFlow.Controls.RemoveAt(0);
                c.Dispose();
            }
            List<MonitorInfo> monitors = _controller.Engine.Monitors;
            int available = Math.Max(200, _monitorFlow.ClientSize.Width);
            int count = monitors.Count;
            int tabWidth = 248;
            if (count > 0)
            {
                tabWidth = (available - 10 * (count - 1)) / count;
                if (tabWidth > 248) tabWidth = 248;
                if (tabWidth < 156) tabWidth = 156;
            }
            for (int i = 0; i < count; i++)
            {
                MonitorInfo monitor = monitors[i];
                MonitorTab tab = new MonitorTab(monitor);
                tab.Width = tabWidth;
                tab.BackColor = Theme.Bg;
                tab.Click += delegate { SelectMonitor(monitor.StableId); };
                _monitorFlow.Controls.Add(tab);
            }
            _monitorFlow.ResumeLayout();
            UpdateMonitorTabStates();
        }

        private void UpdateMonitorTabStates()
        {
            if (_monitorFlow == null) return;
            Profile effective = _controller.EffectiveProfile;
            for (int i = 0; i < _monitorFlow.Controls.Count; i++)
            {
                MonitorTab tab = _monitorFlow.Controls[i] as MonitorTab;
                if (tab == null) continue;
                bool selected = string.Equals(tab.Monitor.StableId, _selectedMonitorId, StringComparison.OrdinalIgnoreCase);
                bool active = false;
                if (effective != null)
                {
                    MonitorSetting ms = effective.FindMonitor(tab.Monitor.StableId);
                    active = ms != null && ms.Enabled;
                }
                tab.UpdateState(selected, active);
            }
        }

        private void ApplySelectionToEditor()
        {
            EnsureSelectedMonitor();
            RefreshHeader();
            RefreshEditorValues();
            UpdateMonitorTabStates();
        }

        private void RefreshEditorValues()
        {
            if (_editorCard == null || _lblMonitorTitle == null) return;
            bool oldSync = _syncing;
            _syncing = true;
            try
            {
                MonitorInfo mon = GetSelectedMonitor();
                MonitorSetting setting = mon == null || SelectedProfile == null ? null : _controller.GetMonitorSetting(SelectedProfile, mon);
                bool hasMonitor = mon != null && setting != null;
                bool monitorEnabled = hasMonitor && setting.Enabled;
                if (_lblHdrWarning != null) _lblHdrWarning.Visible = hasMonitor && mon.HdrEnabled;

                if (!hasMonitor)
                {
                    _lblMonitorTitle.Text = "Нет активных мониторов";
                    _lblMonitorSub.Text = "Подключите монитор и повторите попытку";
                    _tglMonitorEnabled.Enabled = false;
                    _tglMonitorEnabled.SetCheckedSilent(false);
                    for (int i = 0; i < 5; i++)
                    {
                        _sliders[i].Enabled = false;
                        _sliders[i].SetValueSilent(_sliders[i].DefaultValue);
                        _rowLabels[i].ForeColor = Theme.TextMuted;
                        _valueBoxes[i].Enabled = false;
                        _valueBoxes[i].SetPlaceholder("—");
                        _valueBoxes[i].SetValueSilent(_valueBoxes[i].DefaultValue);
                    }
                    for (int i = 0; i < _presetButtons.Length; i++) { _presetButtons[i].Enabled = false; _presetButtons[i].Selected = false; }
                    _btnResetMonitor.Enabled = false;
                    return;
                }

                _lblMonitorTitle.Text = mon.Title + "  ·  " + mon.Resolution;
                string sub = (string.IsNullOrEmpty(mon.ModelCode) ? (string.IsNullOrEmpty(mon.FriendlyName) ? "" : mon.FriendlyName) : mon.ModelCode)
                    + " · " + (mon.IsPrimary ? "основной" : "дополнительный")
                    + (mon.DvcSupported ? " · NVIDIA Digital Vibrance доступен" : " · Digital Vibrance недоступен");
                _lblMonitorSub.Text = sub;

                _tglMonitorEnabled.Enabled = true;
                _tglMonitorEnabled.SetCheckedSilent(setting.Enabled);
                _lblMonitorApply.ForeColor = setting.Enabled ? Theme.TextDim : Theme.TextMuted;

                int[] values = new int[] { setting.Brightness, setting.Contrast, setting.Gamma, setting.Temperature, setting.Vibrance };
                for (int i = 0; i < 5; i++)
                {
                    bool dvcUnavailable = i == IndexVibrance && !mon.DvcSupported;
                    _sliders[i].SetValueSilent(values[i]);
                    _sliders[i].Enabled = monitorEnabled && !dvcUnavailable;
                    _sliders[i].BackColor = Theme.Panel;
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
                _btnResetMonitor.Enabled = setting.Enabled;
            }
            finally
            {
                _syncing = oldSync;
            }
        }

        private Hotkey[] GetPresetHotkeys()
        {
            Hotkey[] result = new Hotkey[Limits.PresetSlots];
            List<Hotkey> configured = _controller.Settings.PresetHotkeys;
            for (int i = 0; i < result.Length; i++)
                result[i] = configured != null && i < configured.Count ? configured[i] : null;
            return result;
        }

        private void RebuildPresetBar()
        {
            if (_presetStrip == null || _btnAddPreset == null) return;
            _presetStrip.SuspendLayout();
            _presetStrip.ClearChips();
            Profile profile = SelectedProfile;
            int selectedIndex = -1;
            if (profile != null)
            {
                ProfilePreset active = profile.ActivePreset;
                Hotkey[] hotkeys = GetPresetHotkeys();
                for (int i = 0; i < profile.Presets.Count; i++)
                {
                    ProfilePreset preset = profile.Presets[i];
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
                    chip.Click += delegate { _controller.SetActivePreset(profile, preset.Id); };
                    chip.DoubleClick += delegate
                    {
                        if (_controller.SetActivePreset(profile, preset.Id)) return;
                        OnRenamePresetClick(chip, EventArgs.Empty);
                    };
                    string tip = "Пресет «" + preset.Name + "»";
                    if (hasHotkey)
                    {
                        tip += " · " + hotkeys[slot].ToDisplayString();
                        if (_presetHotkeysActive && !_presetHotkeyRegistered[slot])
                            tip += " (сочетание занято другой программой)";
                        else
                            tip += " · переключение при активном профиле игры или тесте";
                    }
                    _tips.SetToolTip(chip, tip);
                    _presetStrip.AddChip(chip);
                }
            }
            _presetStrip.UpdateLayout(selectedIndex);
            _presetStrip.ResumeLayout();

            bool hasProfile = profile != null;
            _btnAddPreset.Enabled = hasProfile && profile.Presets.Count < Limits.MaxPresetsPerProfile;
            _btnRenamePreset.Enabled = hasProfile && profile.ActivePreset != null;
            _btnDeletePreset.Enabled = hasProfile && profile.Presets.Count > 1;
            _tips.SetToolTip(_btnAddPreset, _btnAddPreset.Enabled
                ? "Создать новый пресет на основе текущего"
                : "Достигнут лимит: до " + Limits.MaxPresetsPerProfile + " пресетов для одной игры");
            _tips.SetToolTip(_btnRenamePreset, "Переименовать активный пресет (или двойной щелчок по нему)");
            _tips.SetToolTip(_btnDeletePreset, "Удалить активный пресет");
        }

        private void UpdateHotkeyUi()
        {
            if (_disposedOrDisposing()) return;
            Hotkey quick = _controller.Settings.QuickPanelHotkey;
            bool valid = quick != null && quick.IsValid;
            string full = valid ? quick.ToDisplayString() : "";
            if (_btnHotkey != null) _btnHotkey.Text = valid ? quick.ToDisplayString(true) : "Не задано";

            if (_btnQuick != null)
            {
                string tip;
                if (!valid) tip = "Быстрая панель · сочетание не назначено, задайте его в «Настройках»";
                else if (_hotkeyRegistered) tip = "Открыть компактную панель настроек поверх игры (" + full + ")";
                else tip = "Сочетание " + full + " занято другой программой — измените его в «Настройках»";
                _tips.SetToolTip(_btnQuick, tip);
            }
            if (_btnHotkey != null)
            {
                string tip;
                if (!valid) tip = "Сочетание для быстрой панели не назначено · измените в «Настройках»";
                else if (_hotkeyRegistered) tip = "Глобальное сочетание клавиш для быстрой панели · измените в «Настройках»";
                else tip = "Сочетание " + full + " занято другой программой · измените в «Настройках»";
                _tips.SetToolTip(_btnHotkey, tip);
            }
            if (_trayQuick != null)
                _trayQuick.Text = valid ? "Быстрая панель   " + full : "Быстрая панель (сочетание не назначено)";

            Hotkey color = _controller.Settings.ColorToggleHotkey;
            bool colorValid = color != null && color.IsValid;
            if (_trayColor != null)
            {
                string colorName = _controller.ColorEnabled ? "Цветокоррекция" : "Цветокоррекция выключена";
                _trayColor.Text = colorValid ? colorName + "   " + color.ToDisplayString() : colorName;
            }
        }

        private void LayoutBottomButtons()
        {
            if (_bottomBar == null || _btnTest == null || _btnQuick == null || _btnSettings == null) return;
            int right = _bottomBar.ClientSize.Width - 26;
            _btnTest.Location = new Point(right - _btnTest.Width, 13);
            _btnQuick.Location = new Point(_btnTest.Left - 10 - _btnQuick.Width, 13);
            _btnSettings.Location = new Point(_btnQuick.Left - 6 - _btnSettings.Width, 13);
            int infoWidth = Math.Max(120, _btnSettings.Left - 30 - 16);
            _lblInfoTitle.Width = infoWidth;
            _lblInfoDetail.Width = infoWidth;
        }

        private void RefreshStateUi()
        {
            if (_bottomBar == null || _btnTest == null || _disposedOrDisposing()) return;
            bool oldSync = _syncing;
            _syncing = true;
            try
            {
                _tglAuto.SetCheckedSilent(_controller.Settings.AutoEnabled);
                _tglAutostart.SetCheckedSilent(_controller.Settings.StartWithWindows);
            }
            finally { _syncing = oldSync; }

            Profile active = _controller.ActiveGameProfile;
            Profile preview = _controller.PreviewProfile;
            string activePresetName = active != null && active.ActivePreset != null ? active.ActivePreset.Name : "Основной";
            string previewPresetName = preview != null && preview.ActivePreset != null ? preview.ActivePreset.Name : "Основной";
            string statusShort;

            if (active != null)
            {
                _lblStatusTitle.Text = "В игре: " + active.Name;
                _lblStatusTitle.ForeColor = Theme.Accent;
                _lblStatusDetail.Text = "Пресет «" + activePresetName + "» применён."
                    + (_controller.Settings.ApplyOnlyWhenFocused
                        ? " Профиль действует, пока окно игры в фокусе."
                        : " После выхода из игры изображение вернётся к исходному.");
                _lblInfoDetail.Text = "«" + active.Name + "» · пресет «" + activePresetName + "» применён · после выхода — исходные настройки";
                _btnTest.Enabled = false;
                _btnTest.Kind = ButtonKind.Secondary;
                _btnTest.Font = Theme.SmallBold;
                _btnTest.Text = "Игра запущена · профиль активен";
                _btnTest.Width = 250;
                statusShort = "в игре: " + active.Name + " · " + activePresetName;
            }
            else if (preview != null)
            {
                _lblStatusTitle.Text = "Тест: " + preview.Name;
                _lblStatusTitle.ForeColor = Theme.Blue;
                _lblStatusDetail.Text = "Пресет «" + previewPresetName + "» временно применён к рабочему столу. Остановите тест или запустите игру.";
                _lblInfoDetail.Text = "Тест · пресет «" + previewPresetName + "» применяется сразу · остановите тест, чтобы вернуть исходное";
                _btnTest.Enabled = true;
                _btnTest.Kind = ButtonKind.Secondary;
                _btnTest.Font = Theme.BodyBold;
                _btnTest.Text = "Остановить тест";
                _btnTest.Width = 160;
                statusShort = "тест: " + preview.Name + " · " + previewPresetName;
            }
            else if (!_controller.Settings.AutoEnabled)
            {
                _lblStatusTitle.Text = "Автонастройка выключена";
                _lblStatusTitle.ForeColor = Theme.TextDim;
                _lblStatusDetail.Text = "Профили не переключаются сами. Любой профиль можно проверить кнопкой «Тест на экране».";
                _lblInfoDetail.Text = "Автонастройка выключена · включите её для автопереключения профилей";
                _btnTest.Enabled = true;
                _btnTest.Kind = ButtonKind.Primary;
                _btnTest.Font = Theme.BodyBold;
                _btnTest.Text = "Тест на экране";
                _btnTest.Width = 160;
                statusShort = "авто выключено";
            }
            else
            {
                _lblStatusTitle.Text = "Ожидание игры";
                _lblStatusTitle.ForeColor = Theme.Text;
                _lblStatusDetail.Text = _controller.Settings.ApplyOnlyWhenFocused
                    ? "Профиль действует, только пока окно игры в фокусе; при Alt+Tab вернётся исходное изображение."
                    : "Профиль включится при запуске игры и выключится после выхода.";
                _lblInfoDetail.Text = "Настройки применяются отдельно к каждому монитору";
                _btnTest.Enabled = true;
                _btnTest.Kind = ButtonKind.Primary;
                _btnTest.Font = Theme.BodyBold;
                _btnTest.Text = "Тест на экране";
                _btnTest.Width = 160;
                statusShort = "ожидание игры";
            }

            if (!_controller.ColorEnabled)
            {
                Hotkey toggle = _controller.Settings.ColorToggleHotkey;
                bool hasToggle = toggle != null && toggle.IsValid;
                _lblStatusTitle.Text = "Цветокоррекция выключена";
                _lblStatusTitle.ForeColor = Theme.Warning;
                _lblStatusDetail.Text = "Изображение возвращено к исходному."
                    + (hasToggle
                        ? " Нажмите " + toggle.ToDisplayString() + ", чтобы включить снова."
                        : " Включить можно в меню трея или сочетанием из «Настроек».");
                _lblInfoDetail.Text = "Цветокоррекция выключена"
                    + (active != null ? " · в игре: " + active.Name : (preview != null ? " · тест: " + preview.Name : ""))
                    + (hasToggle ? " · " + toggle.ToDisplayString() : "");
                statusShort = "цветокоррекция выключена";
            }

            _lblInfoDetail.ForeColor = Theme.TextDim;
            LayoutBottomButtons();
            UpdateHotkeyUi();
            RebuildPresetBar();

            UpdateProfileItemStates();
            UpdateMonitorTabStates();
            UpdateTrayState(statusShort);
            _lblProfileCount.Text = "ПРОФИЛИ · " + _controller.Settings.Profiles.Count.ToString();
        }

        private bool _disposedOrDisposing()
        {
            return Disposing || IsDisposed;
        }

        private void UpdateTrayAutoChecked()
        {
            if (_trayAuto != null) _trayAuto.Checked = _controller.Settings.AutoEnabled;
        }

        private void UpdateTrayState(string statusShort)
        {
            if (_trayAuto != null) _trayAuto.Checked = _controller.Settings.AutoEnabled;
            if (_trayColor != null) _trayColor.Checked = _controller.ColorEnabled;
            if (_tray != null)
            {
                string text = "GameTune — " + statusShort;
                if (text.Length > 62) text = text.Substring(0, 62);
                _tray.Text = text;
            }
        }
    }
}
