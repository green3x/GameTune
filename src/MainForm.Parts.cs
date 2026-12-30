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

            _lblMonitorTitle = MakeLabel("Монитор", Theme.H2, Theme.Text, 22, 11, 470, 28, Theme.Panel);
            _editorCard.Controls.Add(_lblMonitorTitle);
            _lblMonitorSub = MakeLabel("", Theme.Small, Theme.TextDim, 23, 39, 470, 20, Theme.Panel);
            _editorCard.Controls.Add(_lblMonitorSub);

            _tglMonitorEnabled = new ToggleSwitch();
            _tglMonitorEnabled.Bounds = new Rectangle(w - 24 - 44, 20, 44, 24);
            _tglMonitorEnabled.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _tglMonitorEnabled.BackColor = Theme.Panel;
            _tglMonitorEnabled.CheckedChanged += OnMonitorEnabledToggleChanged;
            _editorCard.Controls.Add(_tglMonitorEnabled);

            _lblMonitorApply = MakeLabel("Применять к этому монитору", Theme.Small, Theme.TextDim,
                w - 24 - 44 - 208, 17, 200, 30, Theme.Panel);
            _lblMonitorApply.TextAlign = ContentAlignment.MiddleRight;
            _lblMonitorApply.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _editorCard.Controls.Add(_lblMonitorApply);

            Panel divider = new Panel();
            divider.Bounds = new Rectangle(22, 66, w - 44, 1);
            divider.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            divider.BackColor = Theme.BorderSoft;
            _editorCard.Controls.Add(divider);

            string[] names = new string[] { "Яркость", "Контрастность", "Гамма", "Температура", "Digital Vibrance" };
            for (int i = 0; i < 5; i++)
            {
                int y = 82 + i * 50;
                _rowLabels[i] = MakeLabel(names[i], Theme.Body, Theme.Text, 23, y - 2, 240, 22, Theme.Panel);
                _editorCard.Controls.Add(_rowLabels[i]);

                _valueLabels[i] = MakeLabel("", Theme.Value, Theme.TextDim, w - 24 - 140, y - 2, 140, 22, Theme.Panel);
                _valueLabels[i].TextAlign = ContentAlignment.MiddleRight;
                _valueLabels[i].Anchor = AnchorStyles.Top | AnchorStyles.Right;
                _editorCard.Controls.Add(_valueLabels[i]);

                ModernSlider s = new ModernSlider();
                s.BackColor = Theme.Panel;
                s.Bounds = new Rectangle(23, y + 20, w - 46, 28);
                s.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
                s.TabIndex = i + 1;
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
            Label presetsCaption = MakeLabel("ПРЕСЕТЫ ДЛЯ ЭТОГО МОНИТОРА", Theme.TinyBold, Theme.TextMuted,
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

        private void BuildBottomBar()
        {
            _lblInfoTitle = MakeLabel("Файлы игры не изменяются", Theme.BodyBold, Theme.Text, 30, 9, 520, 24, Theme.Bg);
            _bottomBar.Controls.Add(_lblInfoTitle);
            _lblInfoDetail = MakeLabel("Настройки применяются драйвером дисплея отдельно для каждого монитора",
                Theme.Small, Theme.TextDim, 30, 33, 620, 20, Theme.Bg);
            _bottomBar.Controls.Add(_lblInfoDetail);

            _btnQuick = new FlatButton();
            _btnQuick.Kind = ButtonKind.Ghost;
            _btnQuick.Text = "Быстрая панель";
            _btnQuick.Font = Theme.SmallBold;
            _btnQuick.BackColor = Theme.Bg;
            _btnQuick.Height = 42;
            _btnQuick.Width = 158;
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
                        _valueLabels[i].Text = "—";
                        _valueLabels[i].ForeColor = Theme.TextMuted;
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
                        _valueLabels[i].Text = "н/д";
                        _valueLabels[i].ForeColor = Theme.TextMuted;
                    }
                    else
                    {
                        _valueLabels[i].Text = FormatSliderValue(i, values[i]);
                        bool isDefault = values[i] == _sliders[i].DefaultValue;
                        if (!monitorEnabled) _valueLabels[i].ForeColor = Theme.TextMuted;
                        else _valueLabels[i].ForeColor = isDefault ? Theme.TextDim : Theme.Accent;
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

        private string FormatSliderValue(int index, int value)
        {
            switch (index)
            {
                case IndexBrightness:
                case IndexContrast:
                case IndexTemperature:
                    return Theme.FormatSigned(value);
                case IndexGamma:
                    return (value / 100.0).ToString("0.00", CultureInfo.InvariantCulture);
                case IndexVibrance:
                    return value > 0 ? "+" + value.ToString() + "%" : "0%";
                default:
                    return value.ToString();
            }
        }

        private void LayoutBottomButtons()
        {
            if (_bottomBar == null || _btnTest == null || _btnQuick == null) return;
            int right = _bottomBar.ClientSize.Width - 26;
            _btnTest.Location = new Point(right - _btnTest.Width, 13);
            _btnQuick.Location = new Point(_btnTest.Left - 10 - _btnQuick.Width, 13);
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
            string statusShort;

            if (active != null)
            {
                _lblStatusTitle.Text = "В игре: " + active.Name;
                _lblStatusTitle.ForeColor = Theme.Accent;
                _lblStatusDetail.Text = "Профиль применён. После выхода из игры изображение вернётся к исходному.";
                _lblInfoDetail.Text = "Профиль «" + active.Name + "» применён автоматически · после выхода — исходные настройки";
                _btnTest.Enabled = false;
                _btnTest.Kind = ButtonKind.Secondary;
                _btnTest.Font = Theme.SmallBold;
                _btnTest.Text = "Игра запущена · профиль активен";
                _btnTest.Width = 250;
                statusShort = "в игре: " + active.Name;
            }
            else if (preview != null)
            {
                _lblStatusTitle.Text = "Тест: " + preview.Name;
                _lblStatusTitle.ForeColor = Theme.Blue;
                _lblStatusDetail.Text = "Профиль временно применён к рабочему столу. Остановите тест или запустите игру.";
                _lblInfoDetail.Text = "Изменения применяются сразу · остановите тест, чтобы вернуть исходное изображение";
                _btnTest.Enabled = true;
                _btnTest.Kind = ButtonKind.Secondary;
                _btnTest.Font = Theme.BodyBold;
                _btnTest.Text = "Остановить тест";
                _btnTest.Width = 170;
                statusShort = "тест: " + preview.Name;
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
                _btnTest.Width = 170;
                statusShort = "авто выключено";
            }
            else
            {
                _lblStatusTitle.Text = "Ожидание игры";
                _lblStatusTitle.ForeColor = Theme.Text;
                _lblStatusDetail.Text = "Профиль включится при запуске игры и выключится после выхода.";
                _lblInfoDetail.Text = "Настройки применяются драйвером дисплея отдельно для каждого монитора";
                _btnTest.Enabled = true;
                _btnTest.Kind = ButtonKind.Primary;
                _btnTest.Font = Theme.BodyBold;
                _btnTest.Text = "Тест на экране";
                _btnTest.Width = 170;
                statusShort = "ожидание игры";
            }

            _lblInfoDetail.ForeColor = Theme.TextDim;
            LayoutBottomButtons();
            _tips.SetToolTip(_btnQuick, _hotkeyRegistered
                ? "Открыть компактную панель настроек поверх игры (Ctrl + Shift + O)"
                : "Открыть компактную панель настроек поверх игры");
            _tips.SetToolTip(_btnHotkey, _hotkeyRegistered
                ? "Глобальное сочетание клавиш для быстрой панели"
                : "Сочетание Ctrl + Shift + O занято другой программой — открывайте панель из трея");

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
            if (_tray != null)
            {
                string text = "GameTune — " + statusShort;
                if (text.Length > 62) text = text.Substring(0, 62);
                _tray.Text = text;
            }
        }
    }
}
