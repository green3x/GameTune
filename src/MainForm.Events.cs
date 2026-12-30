using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace GameTune
{
    public sealed partial class MainForm
    {
        // ------------------------------------------------------------------
        // Editor events
        // ------------------------------------------------------------------

        private void OnSliderValueChanged(object sender, EventArgs e)
        {
            if (_syncing) return;
            ModernSlider slider = sender as ModernSlider;
            if (slider == null || SelectedProfile == null) return;
            MonitorInfo mon = GetSelectedMonitor();
            if (mon == null) return;
            MonitorSetting setting = _controller.GetMonitorSetting(SelectedProfile, mon);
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
            _controller.NotifyProfileEdited(SelectedProfile, true);
        }

        private void OnMonitorEnabledToggleChanged(object sender, EventArgs e)
        {
            if (_syncing || SelectedProfile == null) return;
            MonitorInfo mon = GetSelectedMonitor();
            if (mon == null) return;
            MonitorSetting setting = _controller.GetMonitorSetting(SelectedProfile, mon);
            setting.Enabled = _tglMonitorEnabled.Checked;
            _controller.NotifyProfileEdited(SelectedProfile, true);
        }

        private void ApplyPreset(PresetDef preset)
        {
            if (_syncing || preset == null || SelectedProfile == null) return;
            MonitorInfo mon = GetSelectedMonitor();
            if (mon == null) return;
            MonitorSetting setting = _controller.GetMonitorSetting(SelectedProfile, mon);
            if (!setting.Enabled) return;
            preset.ApplyTo(setting);
            _controller.NotifyProfileEdited(SelectedProfile, true);
        }

        private void OnProfileEnabledToggleChanged(object sender, EventArgs e)
        {
            if (_syncing || SelectedProfile == null) return;
            _controller.SetProfileEnabled(SelectedProfile, _tglProfileEnabled.Checked);
        }

        private void OnAutoToggleChanged(object sender, EventArgs e)
        {
            if (_syncing) return;
            _controller.SetAutoEnabled(_tglAuto.Checked);
        }

        private void OnAutostartToggleChanged(object sender, EventArgs e)
        {
            if (_syncing) return;
            bool wanted = _tglAutostart.Checked;
            if (_controller.SetStartWithWindows(wanted)) return;

            _syncing = true;
            _tglAutostart.SetCheckedSilent(!wanted);
            _syncing = false;
            MessageBox.Show(this, "Не удалось изменить параметр автозапуска в реестре Windows.", "GameTune",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private void OnNameKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                CommitProfileName();
                _mainPanel.Focus();
            }
            else if (e.KeyCode == Keys.Escape)
            {
                e.SuppressKeyPress = true;
                if (SelectedProfile != null) _txtName.Text = SelectedProfile.Name;
                _mainPanel.Focus();
            }
        }

        private void CommitProfileName()
        {
            if (SelectedProfile == null || _txtName == null) return;
            string raw = (_txtName.Text ?? "").Trim();
            if (raw.Length == 0)
            {
                _txtName.Text = SelectedProfile.Name;
                return;
            }
            if (!string.Equals(raw, SelectedProfile.Name, StringComparison.Ordinal))
                _controller.RenameProfile(SelectedProfile, raw);
            if (!string.Equals(_txtName.Text, SelectedProfile.Name, StringComparison.Ordinal))
                _txtName.Text = SelectedProfile.Name;
        }

        // ------------------------------------------------------------------
        // Header buttons
        // ------------------------------------------------------------------

        private void OnAddProfileClick(object sender, EventArgs e)
        {
            _controller.AddProfile();
            ScrollSelectedProfileIntoView();
            BeginInvoke(new MethodInvoker(delegate
            {
                if (IsDisposed) return;
                _txtName.Focus();
                _txtName.SelectAll();
            }));
        }

        private void OnDeleteProfileClick(object sender, EventArgs e)
        {
            Profile profile = SelectedProfile;
            if (profile == null) return;
            bool last = _controller.Settings.Profiles.Count <= 1;
            string message = last
                ? "Удалить профиль «" + profile.Name + "»?\nВместо него будет создан пустой профиль."
                : "Удалить профиль «" + profile.Name + "»?\nЕго настройки для всех мониторов будут потеряны.";
            DialogResult result = MessageBox.Show(this, message, "GameTune", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
            if (result != DialogResult.Yes) return;
            _controller.DeleteProfile(profile);
            ScrollSelectedProfileIntoView();
        }

        private void OnAddExeClick(object sender, EventArgs e)
        {
            Profile profile = SelectedProfile;
            if (profile == null) return;
            string firstAdded = "";
            bool addedAny = false;
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Title = "Выберите исполняемый файл игры";
                dialog.Filter = "Исполняемые файлы игры (*.exe)|*.exe|Все файлы (*.*)|*.*";
                dialog.Multiselect = true;
                dialog.CheckFileExists = true;
                if (dialog.ShowDialog(this) != DialogResult.OK) return;

                for (int i = 0; i < dialog.FileNames.Length; i++)
                {
                    string file = dialog.FileNames[i];
                    string exe = Path.GetFileName(file);
                    Profile owner;
                    if (_controller.AddExecutable(profile, exe, out owner))
                    {
                        addedAny = true;
                        if (firstAdded.Length == 0) firstAdded = exe;
                        continue;
                    }
                    if (owner != null && owner != profile)
                    {
                        string question = "Файл «" + exe + "» уже привязан к профилю «" + owner.Name + "».\nПеренести его в профиль «" + profile.Name + "»?";
                        DialogResult answer = MessageBox.Show(this, question, "GameTune", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
                        if (answer == DialogResult.Yes)
                        {
                            _controller.MoveExecutable(owner, profile, exe);
                            addedAny = true;
                            if (firstAdded.Length == 0) firstAdded = exe;
                        }
                    }
                }
            }

            if (addedAny && firstAdded.Length > 0 && profile.Name.StartsWith("Новая игра", StringComparison.OrdinalIgnoreCase))
            {
                string baseName = Path.GetFileNameWithoutExtension(firstAdded);
                if (!string.IsNullOrEmpty(baseName)) _controller.RenameProfile(profile, baseName);
            }
        }

        // ------------------------------------------------------------------
        // Controller events
        // ------------------------------------------------------------------

        private void OnProfilesListChanged(object sender, EventArgs e)
        {
            if (_disposedOrDisposing()) return;
            RebuildProfileList();
            if (SelectedProfile != null)
            {
                if (!_txtName.Focused && !string.Equals(_txtName.Text, SelectedProfile.Name, StringComparison.Ordinal))
                    _txtName.Text = SelectedProfile.Name;
                bool oldSync = _syncing;
                _syncing = true;
                _tglProfileEnabled.SetCheckedSilent(SelectedProfile.Enabled);
                _syncing = oldSync;
            }
            RefreshExeChips();
            RefreshEditorValues();
            RefreshStateUi();
        }

        private void OnSelectionChanged(object sender, EventArgs e)
        {
            if (_disposedOrDisposing()) return;
            EnsureSelectedMonitor();
            if (SelectedProfile != null) _txtName.Text = SelectedProfile.Name;
            RefreshHeader();
            RefreshEditorValues();
            RefreshStateUi();
            ScrollSelectedProfileIntoView();
        }

        private void OnProfileEdited(object sender, ProfileEventArgs e)
        {
            if (_disposedOrDisposing()) return;
            if (e.Profile == SelectedProfile) RefreshEditorValues();
            UpdateMonitorTabStates();
            UpdateProfileItemStates();
        }

        private void OnStateChanged(object sender, EventArgs e)
        {
            if (_disposedOrDisposing()) return;
            RefreshStateUi();
        }

        private void OnMonitorsChanged(object sender, EventArgs e)
        {
            if (_disposedOrDisposing()) return;
            EnsureSelectedMonitor();
            RebuildMonitorTabs();
            RefreshEditorValues();
            RefreshStateUi();
        }

        private void OnSettingsChanged(object sender, EventArgs e)
        {
            if (_disposedOrDisposing()) return;
            bool oldSync = _syncing;
            _syncing = true;
            _tglAutostart.SetCheckedSilent(_controller.Settings.StartWithWindows);
            _syncing = oldSync;
        }

        // ------------------------------------------------------------------
        // Tray, hotkey, window lifecycle
        // ------------------------------------------------------------------

        private ContextMenuStrip _trayMenu;

        private void BuildTray()
        {
            _trayMenu = new ContextMenuStrip();
            _trayMenu.Renderer = new DarkMenuRenderer();
            _trayMenu.BackColor = Theme.Panel;
            _trayMenu.ForeColor = Theme.Text;
            _trayMenu.ShowImageMargin = false;
            _trayMenu.ShowCheckMargin = true;
            _trayMenu.Font = Theme.Body;

            ToolStripMenuItem open = new ToolStripMenuItem("Открыть GameTune");
            open.Font = Theme.BodyBold;
            open.Click += delegate { ShowMainWindow(); };
            _trayMenu.Items.Add(open);
            _trayMenu.Items.Add(new ToolStripSeparator());

            _trayAuto = new ToolStripMenuItem("Автонастройка");
            _trayAuto.Click += delegate { _controller.SetAutoEnabled(!_controller.Settings.AutoEnabled); };
            _trayMenu.Items.Add(_trayAuto);

            ToolStripMenuItem quick = new ToolStripMenuItem("Быстрая панель   Ctrl+Shift+O");
            quick.Click += delegate { ToggleQuickPanel(); };
            _trayMenu.Items.Add(quick);

            ToolStripMenuItem reset = new ToolStripMenuItem("Сбросить эффект и выключить авто");
            reset.Click += delegate
            {
                _controller.PanicReset();
                if (_tray != null) _tray.ShowBalloonTip(2000, "GameTune", "Эффект сброшен, автонастройка выключена.", ToolTipIcon.Info);
            };
            _trayMenu.Items.Add(reset);
            _trayMenu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem exit = new ToolStripMenuItem("Выход");
            exit.Click += delegate { ExitApplication(); };
            _trayMenu.Items.Add(exit);

            _tray = new NotifyIcon();
            _tray.Icon = _appIcon ?? SystemIcons.Application;
            _tray.Text = "GameTune";
            _tray.ContextMenuStrip = _trayMenu;
            _tray.DoubleClick += delegate { ShowMainWindow(); };
            _tray.Visible = true;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Native.EnableDarkTitleBar(Handle);
            if (!_hotkeyRegistered && !_allowExit)
            {
                uint mods = Native.MOD_CONTROL | Native.MOD_SHIFT | Native.MOD_NOREPEAT;
                _hotkeyRegistered = Native.RegisterHotKey(Handle, Native.HOTKEY_QUICK_PANEL, mods, (uint)Keys.O);
                if (!_hotkeyRegistered)
                    _hotkeyRegistered = Native.RegisterHotKey(Handle, Native.HOTKEY_QUICK_PANEL, Native.MOD_CONTROL | Native.MOD_SHIFT, (uint)Keys.O);
            }
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            if (_hotkeyRegistered)
            {
                try { Native.UnregisterHotKey(Handle, Native.HOTKEY_QUICK_PANEL); } catch { }
                _hotkeyRegistered = false;
            }
            base.OnHandleDestroyed(e);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == Native.WM_HOTKEY && m.WParam.ToInt32() == Native.HOTKEY_QUICK_PANEL)
            {
                ToggleQuickPanel();
                return;
            }
            if (m.Msg == Native.WM_DISPLAYCHANGE)
            {
                base.WndProc(ref m);
                if (!_disposedOrDisposing() && !_displayChangeQueued)
                {
                    _displayChangeQueued = true;
                    try
                    {
                        BeginInvoke(new MethodInvoker(delegate
                        {
                            _displayChangeQueued = false;
                            if (!_disposedOrDisposing()) _controller.HandleDisplayChange();
                        }));
                    }
                    catch { _displayChangeQueued = false; }
                }
                return;
            }
            base.WndProc(ref m);
        }

        public void ToggleQuickPanel()
        {
            if (_quickPanel != null && !_disposedOrDisposing()) _quickPanel.TogglePanel();
        }

        public void ShowMainWindow()
        {
            if (_disposedOrDisposing()) return;
            if (!Visible)
            {
                ShowInTaskbar = true;
                Visible = true;
            }
            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            Show();
            Activate();
            BringToFront();
            TopMost = true;
            TopMost = false;
            Focus();
        }

        public void StartHiddenInTray()
        {
            ShowInTaskbar = false;
            WindowState = FormWindowState.Normal;
            Hide();
        }

        private void HideToTray(bool showBalloon)
        {
            if (_hidingToTray || _allowExit) return;
            _hidingToTray = true;
            try
            {
                Hide();
                ShowInTaskbar = false;
                if (showBalloon && !_trayBalloonShown && _tray != null)
                {
                    _trayBalloonShown = true;
                    _tray.ShowBalloonTip(2500, "GameTune", "Программа свёрнута в трей и продолжает следить за играми.", ToolTipIcon.Info);
                }
            }
            finally { _hidingToTray = false; }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (WindowState == FormWindowState.Minimized && !_allowExit && Visible && !_hidingToTray)
            {
                BeginInvoke(new MethodInvoker(delegate
                {
                    if (!_allowExit && Visible && WindowState == FormWindowState.Minimized) HideToTray(true);
                }));
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!_allowExit && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                HideToTray(true);
                return;
            }
            base.OnFormClosing(e);
        }

        public void ExitApplication()
        {
            if (_allowExit) return;
            _allowExit = true;
            try { _controller.SaveNow(); } catch { }
            if (_quickPanel != null) _quickPanel.CloseForExit();
            if (_tray != null) _tray.Visible = false;
            Close();
            Application.ExitThread();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                try
                {
                    _controller.ProfilesListChanged -= OnProfilesListChanged;
                    _controller.SelectionChanged -= OnSelectionChanged;
                    _controller.ProfileEdited -= OnProfileEdited;
                    _controller.StateChanged -= OnStateChanged;
                    _controller.MonitorsChanged -= OnMonitorsChanged;
                    _controller.SettingsChanged -= OnSettingsChanged;
                }
                catch { }
                if (_quickPanel != null) { try { _quickPanel.Dispose(); } catch { } }
                if (_tray != null) { try { _tray.Visible = false; _tray.Dispose(); } catch { } }
                if (_trayMenu != null) { try { _trayMenu.Dispose(); } catch { } }
                if (_tips != null) { try { _tips.Dispose(); } catch { } }
            }
            base.Dispose(disposing);
        }
    }

    public sealed class BrandMark : Control
    {
        public BrandMark()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            Theme.Configure(g);
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            using (System.Drawing.Drawing2D.GraphicsPath path = Theme.RoundedPath(r, 11f))
            using (System.Drawing.Drawing2D.LinearGradientBrush brush = new System.Drawing.Drawing2D.LinearGradientBrush(
                new RectangleF(0, 0, Width, Height), Theme.AccentHover, Color.FromArgb(104, 196, 62), 55f))
            {
                g.FillPath(brush, path);
            }
            using (Pen pen = new Pen(Color.FromArgb(13, 24, 8), 2.2f))
            {
                pen.StartCap = System.Drawing.Drawing2D.LineCap.Round;
                pen.EndCap = System.Drawing.Drawing2D.LineCap.Round;
                float x1 = Width * 0.28f, x2 = Width * 0.72f;
                float y1 = Height * 0.32f, y2 = Height * 0.5f, y3 = Height * 0.68f;
                g.DrawLine(pen, x1, y1, x2, y1);
                g.DrawLine(pen, x1, y2, x2, y2);
                g.DrawLine(pen, x1, y3, x2, y3);
                using (SolidBrush b = new SolidBrush(Color.FromArgb(13, 24, 8)))
                {
                    g.FillEllipse(b, Width * 0.62f - 3.2f, y1 - 3.2f, 6.4f, 6.4f);
                    g.FillEllipse(b, Width * 0.38f - 3.2f, y2 - 3.2f, 6.4f, 6.4f);
                    g.FillEllipse(b, Width * 0.55f - 3.2f, y3 - 3.2f, 6.4f, 6.4f);
                    g.FillEllipse(b, Width * 0.62f - 1.3f, y1 - 1.3f, 2.6f, 2.6f);
                    g.FillEllipse(b, Width * 0.38f - 1.3f, y2 - 1.3f, 2.6f, 2.6f);
                    g.FillEllipse(b, Width * 0.55f - 1.3f, y3 - 1.3f, 2.6f, 2.6f);
                }
            }
        }
    }

    internal sealed class DarkMenuRenderer : ToolStripProfessionalRenderer
    {
        public DarkMenuRenderer() : base(new DarkMenuColors())
        {
            RoundedEdges = false;
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item.Enabled ? Theme.Text : Theme.TextMuted;
            base.OnRenderItemText(e);
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            using (Pen pen = new Pen(Theme.Border))
                e.Graphics.DrawRectangle(pen, 0, 0, e.AffectedBounds.Width - 1, e.AffectedBounds.Height - 1);
        }

        private sealed class DarkMenuColors : ProfessionalColorTable
        {
            public override Color ToolStripDropDownBackground { get { return Theme.Panel; } }
            public override Color MenuBorder { get { return Theme.Border; } }
            public override Color MenuItemBorder { get { return Color.Transparent; } }
            public override Color MenuItemSelected { get { return Theme.PanelHover; } }
            public override Color MenuItemSelectedGradientBegin { get { return Theme.PanelHover; } }
            public override Color MenuItemSelectedGradientEnd { get { return Theme.PanelHover; } }
            public override Color MenuItemPressedGradientBegin { get { return Theme.PanelHover; } }
            public override Color MenuItemPressedGradientMiddle { get { return Theme.PanelHover; } }
            public override Color MenuItemPressedGradientEnd { get { return Theme.PanelHover; } }
            public override Color ImageMarginGradientBegin { get { return Theme.Panel; } }
            public override Color ImageMarginGradientMiddle { get { return Theme.Panel; } }
            public override Color ImageMarginGradientEnd { get { return Theme.Panel; } }
            public override Color SeparatorDark { get { return Theme.Border; } }
            public override Color SeparatorLight { get { return Theme.Border; } }
            public override Color CheckBackground { get { return Theme.Panel; } }
            public override Color CheckSelectedBackground { get { return Theme.PanelHover; } }
            public override Color CheckPressedBackground { get { return Theme.PanelHover; } }
        }
    }
}
