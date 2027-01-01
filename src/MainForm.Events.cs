using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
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

        private void OnValueBoxCommitted(object sender, EventArgs e)
        {
            if (_syncing || SelectedProfile == null) return;
            NumericValueBox box = sender as NumericValueBox;
            if (box == null) return;
            MonitorInfo mon = GetSelectedMonitor();
            if (mon == null) return;
            MonitorSetting setting = _controller.GetMonitorSetting(SelectedProfile, mon);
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
            if (_disposedOrDisposing()) return;
            List<RunningWindowProcess> running = _controller.GetRunningProcessesForNewProfile();
            using (ProcessPickerDialog picker = new ProcessPickerDialog(running))
            {
                if (picker.ShowDialog(this) != DialogResult.OK) return;
                if (picker.SelectedProcess != null) _controller.AddProfileForExecutable(picker.SelectedProcess.Executable);
                else _controller.AddProfile();
            }
            ScrollSelectedProfileIntoView();
            BeginInvoke(new MethodInvoker(delegate
            {
                if (IsDisposed) return;
                _txtName.Focus();
                _txtName.SelectAll();
            }));
        }

        private void OnExportProfilesClick(object sender, EventArgs e)
        {
            if (_disposedOrDisposing()) return;
            using (SaveFileDialog dialog = new SaveFileDialog())
            {
                dialog.Title = "Экспорт профилей GameTune";
                dialog.Filter = "Профили GameTune (*.json)|*.json|Все файлы (*.*)|*.*";
                dialog.FileName = "GameTune-profiles.json";
                dialog.AddExtension = true;
                dialog.OverwritePrompt = true;
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    string json = _controller.ExportProfilesJson();
                    File.WriteAllText(dialog.FileName, json, new UTF8Encoding(false));
                    int count = _controller.Settings.Profiles.Count;
                    MessageBox.Show(this, "Экспортировано профилей: " + count.ToString() + ".\nФайл: " + dialog.FileName,
                        "GameTune", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, "Не удалось экспортировать профили:\n" + ex.Message,
                        "GameTune", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }

        private void OnImportProfilesClick(object sender, EventArgs e)
        {
            if (_disposedOrDisposing()) return;
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Title = "Импорт профилей GameTune";
                dialog.Filter = "Профили GameTune (*.json)|*.json|Все файлы (*.*)|*.*";
                dialog.CheckFileExists = true;
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    string json = File.ReadAllText(dialog.FileName, Encoding.UTF8);
                    int added, updated;
                    int total = _controller.ImportProfilesJson(json, out added, out updated);
                    ScrollSelectedProfileIntoView();
                    MessageBox.Show(this, "Импортировано профилей: " + total.ToString()
                            + " (добавлено: " + added.ToString() + ", обновлено: " + updated.ToString() + ").\n"
                            + "Настройки мониторов подстроены под подключённые сейчас мониторы.",
                        "GameTune", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, "Не удалось импортировать профили:\n" + ex.Message,
                        "GameTune", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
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
            UpdatePresetHotkeyRegistration();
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
            UpdateHotkeyUi();
        }

        // ------------------------------------------------------------------
        // Presets inside a game profile
        // ------------------------------------------------------------------

        private void OnAddPresetClick(object sender, EventArgs e)
        {
            Profile profile = SelectedProfile;
            if (profile == null) return;
            if (_controller.AddPreset(profile) == null)
            {
                MessageBox.Show(this, "Для одной игры можно создать не более " + Limits.MaxPresetsPerProfile + " пресетов.",
                    "GameTune", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void OnRenamePresetClick(object sender, EventArgs e)
        {
            Profile profile = SelectedProfile;
            if (profile == null) return;
            ProfilePreset preset = profile.ActivePreset;
            if (preset == null) return;
            using (PromptDialog dialog = new PromptDialog("GameTune — переименовать пресет", "Название пресета", preset.Name, 40))
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                _controller.RenamePreset(profile, preset, dialog.ResultText);
            }
        }

        private void OnDeletePresetClick(object sender, EventArgs e)
        {
            Profile profile = SelectedProfile;
            if (profile == null) return;
            ProfilePreset preset = profile.ActivePreset;
            if (preset == null || profile.Presets.Count <= 1) return;
            string message = "Удалить пресет «" + preset.Name + "»?\nЕго настройки для всех мониторов будут потеряны.";
            DialogResult result = MessageBox.Show(this, message, "GameTune", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
            if (result != DialogResult.Yes) return;
            _controller.DeletePreset(profile, preset);
        }

        // ------------------------------------------------------------------
        // Settings dialog and global hotkeys
        // ------------------------------------------------------------------

        private bool _settingsOpen;

        private void ShowSettingsDialog()
        {
            if (_disposedOrDisposing()) return;
            using (SettingsForm dialog = new SettingsForm(_controller))
            {
                // Free our hotkeys so that already assigned keys can be captured in the dialog.
                UnregisterAllHotkeys();
                _settingsOpen = true;
                DialogResult answer = dialog.ShowDialog(this);
                _settingsOpen = false;
                if (answer != DialogResult.OK)
                {
                    RegisterAllHotkeys();
                    return;
                }

                bool auto = dialog.ResultAutoEnabled;
                bool autostart = dialog.ResultStartWithWindows;
                bool focusOnly = dialog.ResultApplyOnlyWhenFocused;
                bool autoCheckUpdates = dialog.ResultAutoCheckUpdates;

                _controller.SetGlobalHotkeys(dialog.ResultQuickHotkey, dialog.ResultColorToggleHotkey, dialog.ResultPresetHotkeys);
                if (_controller.Settings.AutoEnabled != auto) _controller.SetAutoEnabled(auto);
                if (_controller.Settings.ApplyOnlyWhenFocused != focusOnly) _controller.SetApplyOnlyWhenFocused(focusOnly);
                if (_controller.Settings.AutoCheckUpdates != autoCheckUpdates) _controller.SetAutoCheckUpdates(autoCheckUpdates);
                if (_controller.Settings.StartWithWindows != autostart)
                {
                    if (!_controller.SetStartWithWindows(autostart))
                    {
                        MessageBox.Show(this, "Не удалось изменить параметр автозапуска в реестре Windows.", "GameTune",
                            MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                }

                List<string> failures = RegisterAllHotkeys();
                RefreshStateUi();
                if (failures.Count > 0)
                {
                    string text = "Некоторые сочетания уже заняты другой программой и не будут работать:\n\n"
                        + string.Join("\n", failures.ToArray())
                        + "\n\nВыберите для них другие сочетания в «Настройках».";
                    MessageBox.Show(this, text, "GameTune", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }

        /// <summary>
        /// Registers the quick panel hotkey and (only while a game profile is effective or a test preview is active)
        /// the preset slot hotkeys. Returns human-readable failures.
        /// </summary>
        private List<string> RegisterAllHotkeys()
        {
            List<string> failures = new List<string>();
            if (_disposedOrDisposing() || _allowExit || !IsHandleCreated) return failures;

            UnregisterAllHotkeys();

            Hotkey quick = _controller.Settings.QuickPanelHotkey;
            if (quick != null && quick.IsValid)
            {
                _hotkeyRegistered = TryRegisterHotkey(Native.HOTKEY_QUICK_PANEL, quick);
                if (!_hotkeyRegistered) failures.Add("Быстрая панель — " + quick.ToDisplayString());
            }

            Hotkey color = _controller.Settings.ColorToggleHotkey;
            if (color != null && color.IsValid)
            {
                _colorHotkeyRegistered = TryRegisterHotkey(Native.HOTKEY_COLOR_TOGGLE, color);
                if (!_colorHotkeyRegistered) failures.Add("Цветокоррекция — " + color.ToDisplayString());
            }

            if (_controller.EffectiveProfile != null)
            {
                _presetHotkeysActive = true;
                RegisterPresetHotkeys(failures);
            }
            return failures;
        }

        private void UpdatePresetHotkeyRegistration()
        {
            if (_disposedOrDisposing() || !IsHandleCreated || _settingsOpen) return;
            bool wanted = !_allowExit && _controller.EffectiveProfile != null;
            if (wanted == _presetHotkeysActive) return;
            UnregisterPresetHotkeys();
            if (!wanted) return;
            _presetHotkeysActive = true;
            RegisterPresetHotkeys(null);
        }

        private void RegisterPresetHotkeys(List<string> failures)
        {
            Hotkey[] hotkeys = GetPresetHotkeys();
            for (int slot = 0; slot < Limits.PresetSlots; slot++)
            {
                Hotkey hotkey = hotkeys[slot];
                if (hotkey == null || !hotkey.IsValid) continue;
                int id = Native.HOTKEY_PRESET_BASE + slot;
                if (TryRegisterHotkey(id, hotkey))
                {
                    _presetHotkeyRegistered[slot] = true;
                }
                else if (failures != null)
                {
                    failures.Add("Пресет " + (slot + 1) + " — " + hotkey.ToDisplayString());
                }
            }
        }

        private bool TryRegisterHotkey(int id, Hotkey hotkey)
        {
            if (hotkey == null || !hotkey.IsValid) return false;
            uint mods = hotkey.NativeModifiers;
            uint vk = (uint)hotkey.Key;
            if (Native.RegisterHotKey(Handle, id, mods | Native.MOD_NOREPEAT, vk)) return true;
            return Native.RegisterHotKey(Handle, id, mods, vk);
        }

        private void UnregisterPresetHotkeys()
        {
            if (IsHandleCreated)
            {
                for (int slot = 0; slot < Limits.PresetSlots; slot++)
                {
                    if (!_presetHotkeyRegistered[slot]) continue;
                    try { Native.UnregisterHotKey(Handle, Native.HOTKEY_PRESET_BASE + slot); } catch { }
                    _presetHotkeyRegistered[slot] = false;
                }
            }
            else
            {
                for (int slot = 0; slot < Limits.PresetSlots; slot++) _presetHotkeyRegistered[slot] = false;
            }
            _presetHotkeysActive = false;
        }

        private void UnregisterAllHotkeys()
        {
            if (_hotkeyRegistered && IsHandleCreated)
            {
                try { Native.UnregisterHotKey(Handle, Native.HOTKEY_QUICK_PANEL); } catch { }
            }
            _hotkeyRegistered = false;
            if (_colorHotkeyRegistered && IsHandleCreated)
            {
                try { Native.UnregisterHotKey(Handle, Native.HOTKEY_COLOR_TOGGLE); } catch { }
            }
            _colorHotkeyRegistered = false;
            UnregisterPresetHotkeys();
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

            _trayColor = new ToolStripMenuItem("Цветокоррекция");
            _trayColor.Click += delegate { _controller.ToggleColorEnabled(); };
            _trayMenu.Items.Add(_trayColor);

            _trayQuick = new ToolStripMenuItem("Быстрая панель");
            _trayQuick.Click += delegate { ToggleQuickPanel(); };
            _trayMenu.Items.Add(_trayQuick);

            ToolStripMenuItem reset = new ToolStripMenuItem("Сбросить эффект и выключить авто");
            reset.Click += delegate
            {
                _controller.PanicReset();
                if (_tray != null) _tray.ShowBalloonTip(2000, "GameTune", "Эффект сброшен, автонастройка выключена.", ToolTipIcon.Info);
            };
            _trayMenu.Items.Add(reset);

            _traySettings = new ToolStripMenuItem("Настройки…");
            _traySettings.Click += delegate
            {
                ShowMainWindow();
                ShowSettingsDialog();
            };
            _trayMenu.Items.Add(_traySettings);

            ToolStripMenuItem update = new ToolStripMenuItem("Проверить обновления");
            update.Click += delegate { CheckForUpdates(true); };
            _trayMenu.Items.Add(update);
            _trayMenu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem exit = new ToolStripMenuItem("Выход");
            exit.Click += delegate { ExitApplication(); };
            _trayMenu.Items.Add(exit);

            _tray = new NotifyIcon();
            _tray.Icon = _appIcon ?? SystemIcons.Application;
            _tray.Text = "GameTune";
            _tray.ContextMenuStrip = _trayMenu;
            _tray.DoubleClick += delegate { ShowMainWindow(); };
            _tray.BalloonTipClicked += delegate
            {
                if (_updateBalloon) OpenReleasesPage();
                _updateBalloon = false;
            };
            _tray.BalloonTipClosed += delegate { _updateBalloon = false; };
            _tray.Visible = true;
        }

        private bool _updateChecked;
        private bool _updateBalloon;

        private void CheckForUpdates(bool manual)
        {
            UpdateChecker.CheckAsync(delegate(UpdateResult result)
            {
                if (_disposedOrDisposing() || !IsHandleCreated) return;
                try { BeginInvoke(new MethodInvoker(delegate { ShowUpdateResult(result, manual); })); }
                catch (InvalidOperationException) { }
            });
        }

        private void ShowUpdateResult(UpdateResult result, bool manual)
        {
            if (_disposedOrDisposing() || _allowExit) return;

            if (!manual)
            {
                // Startup check: stay silent unless there is something new, and never steal focus from a game.
                if (result.IsNewer && _tray != null)
                {
                    _updateBalloon = true;
                    _tray.ShowBalloonTip(5000, "GameTune", "Доступна версия " + result.Latest + ". Нажмите, чтобы открыть страницу загрузки.", ToolTipIcon.Info);
                }
                return;
            }

            if (result.Error != null)
            {
                MessageBox.Show(result.Error, "GameTune", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            else if (!result.IsNewer)
            {
                MessageBox.Show("Установлена актуальная версия " + UpdateChecker.Current + ".", "GameTune", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else if (MessageBox.Show("Доступна версия " + result.Latest + " (у вас " + UpdateChecker.Current + "). Открыть страницу загрузки?",
                "GameTune", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                OpenReleasesPage();
            }
        }

        private static void OpenReleasesPage()
        {
            try { System.Diagnostics.Process.Start(UpdateChecker.ReleasesPage); }
            catch (Exception ex) { SettingsStore.Log("Не удалось открыть страницу релизов: " + ex.Message); }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Native.EnableDarkTitleBar(Handle);
            try { Native.WTSRegisterSessionNotification(Handle, Native.NOTIFY_FOR_THIS_SESSION); } catch { }
            if (!_allowExit) RegisterAllHotkeys();
            if (!_updateChecked)
            {
                _updateChecked = true;
                if (_controller.Settings.AutoCheckUpdates) CheckForUpdates(false);
            }
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            try { Native.WTSUnRegisterSessionNotification(Handle); } catch { }
            UnregisterAllHotkeys();
            base.OnHandleDestroyed(e);
        }

        private void ScheduleResumeReapply()
        {
            if (_disposedOrDisposing() || _resumeQueued || !IsHandleCreated) return;
            _resumeQueued = true;
            try
            {
                BeginInvoke(new MethodInvoker(delegate
                {
                    _resumeQueued = false;
                    if (_disposedOrDisposing()) return;
                    _controller.HandleResume();
                    // Driver resets can arrive slightly after the resume/unlock notification,
                    // so verify once more shortly afterwards.
                    if (_resumeTimer == null)
                    {
                        _resumeTimer = new Timer();
                        _resumeTimer.Interval = 1500;
                        _resumeTimer.Tick += delegate
                        {
                            _resumeTimer.Stop();
                            if (!_disposedOrDisposing()) _controller.HandleResume();
                        };
                    }
                    _resumeTimer.Stop();
                    _resumeTimer.Start();
                }));
            }
            catch { _resumeQueued = false; }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == Native.WM_HOTKEY)
            {
                int id = m.WParam.ToInt32();
                if (id == Native.HOTKEY_QUICK_PANEL)
                {
                    ToggleQuickPanel();
                    return;
                }
                if (id == Native.HOTKEY_COLOR_TOGGLE)
                {
                    _controller.ToggleColorEnabled();
                    return;
                }
                int slot = id - Native.HOTKEY_PRESET_BASE;
                if (slot >= 0 && slot < Limits.PresetSlots)
                {
                    _controller.ActivatePresetSlot(slot);
                    return;
                }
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
            if (m.Msg == Native.WM_POWERBROADCAST)
            {
                base.WndProc(ref m);
                int ev = m.WParam.ToInt32();
                if (ev == Native.PBT_APMRESUMEAUTOMATIC || ev == Native.PBT_APMRESUMESUSPEND
                    || ev == Native.PBT_APMRESUMECRITICAL)
                    ScheduleResumeReapply();
                return;
            }
            if (m.Msg == Native.WM_WTSSESSION_CHANGE)
            {
                base.WndProc(ref m);
                if (m.WParam.ToInt32() == Native.WTS_SESSION_UNLOCK) ScheduleResumeReapply();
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
            // Create the window handle even when starting in the tray so global hotkeys are registered.
            if (!IsHandleCreated)
            {
                IntPtr handle = Handle;
            }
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
                if (_resumeTimer != null) { try { _resumeTimer.Stop(); _resumeTimer.Dispose(); } catch { } }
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
