using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace GameTune
{
    public sealed class ProfileEventArgs : EventArgs
    {
        public Profile Profile { get; private set; }
        public ProfileEventArgs(Profile profile) { Profile = profile; }
    }

    /// <summary>
    /// Central application state: profiles, selected monitor values, automatic game detection,
    /// manual preview mode and persistence.
    /// </summary>
    public sealed class AppController : IDisposable
    {
        public AppSettings Settings { get; private set; }
        public DisplayEngine Engine { get; private set; }
        public Profile SelectedProfile { get; private set; }
        public Profile ActiveGameProfile { get; private set; }
        public Profile PreviewProfile { get; private set; }

        public Profile EffectiveProfile
        {
            get { return ActiveGameProfile ?? PreviewProfile; }
        }

        /// <summary>
        /// Session-level switch for the colour correction itself. When off, monitors are
        /// restored to their original state while profiles, game detection and previews
        /// keep tracking as usual; turning it on reapplies the effective profile.
        /// </summary>
        public bool ColorEnabled { get { return _colorEnabled; } }

        public ProfilePreset SelectedPreset
        {
            get { return SelectedProfile == null ? null : SelectedProfile.ActivePreset; }
        }

        public ProfilePreset EffectivePreset
        {
            get
            {
                Profile profile = EffectiveProfile;
                return profile == null ? null : profile.ActivePreset;
            }
        }

        public event EventHandler ProfilesListChanged;
        public event EventHandler SelectionChanged;
        public event EventHandler<ProfileEventArgs> ProfileEdited;
        public event EventHandler StateChanged;
        public event EventHandler MonitorsChanged;
        public event EventHandler SettingsChanged;

        private readonly Timer _pollTimer;
        private readonly Timer _saveTimer;
        private bool _quickPreviewOwned;
        private bool _colorEnabled = true;
        private bool _started;
        private bool _disposed;
        private string _lastGameSignature = "";

        public AppController()
        {
            bool hadUncleanSession = DisplayBackupStore.HasDirtySession();
            Engine = new DisplayEngine(hadUncleanSession);
            if (hadUncleanSession) DisplayBackupStore.ClearSessionActive();

            AppSettings loaded = SettingsStore.Load();
            if (loaded == null || loaded.Profiles == null || loaded.Profiles.Count == 0)
                Settings = DefaultData.Create(Engine.Monitors);
            else
                Settings = loaded;

            Settings.Normalize();
            EnsureMonitorSettings();
            SelectedProfile = Settings.FindProfile(Settings.SelectedProfileId);
            if (SelectedProfile == null && Settings.Profiles.Count > 0)
            {
                SelectedProfile = Settings.Profiles[0];
                Settings.SelectedProfileId = SelectedProfile.Id;
            }

            bool autostart = AutostartManager.IsEnabled();
            if (Settings.StartWithWindows != autostart)
            {
                Settings.StartWithWindows = autostart;
                SettingsStore.Save(Settings);
            }

            _pollTimer = new Timer();
            _pollTimer.Interval = 1000;
            _pollTimer.Tick += delegate { PollGames(); };

            _saveTimer = new Timer();
            _saveTimer.Interval = 650;
            _saveTimer.Tick += delegate { _saveTimer.Stop(); SaveNow(); };
        }

        public void Start()
        {
            if (_started) return;
            _started = true;
            // Save the untouched baselines BEFORE any effect can be applied, then mark the session.
            Engine.SaveBaselineBackup();
            DisplayBackupStore.MarkSessionActive();
            _pollTimer.Start();
            _saveTimer.Start();
            PollGames();
        }

        public void EnsureMonitorSettings()
        {
            for (int p = 0; p < Settings.Profiles.Count; p++)
            {
                Profile profile = Settings.Profiles[p];
                for (int s = 0; s < profile.Presets.Count; s++)
                {
                    ProfilePreset preset = profile.Presets[s];
                    for (int m = 0; m < Engine.Monitors.Count; m++)
                        preset.GetOrCreateMonitor(Engine.Monitors[m]);
                }
            }
        }

        public void SaveNow()
        {
            if (SelectedProfile != null) Settings.SelectedProfileId = SelectedProfile.Id;
            SettingsStore.Save(Settings);
        }

        public void SaveDebounced()
        {
            _saveTimer.Stop();
            _saveTimer.Start();
        }

        private void RaiseProfilesListChanged()
        {
            EventHandler h = ProfilesListChanged;
            if (h != null) h(this, EventArgs.Empty);
        }

        private void RaiseSelectionChanged()
        {
            EventHandler h = SelectionChanged;
            if (h != null) h(this, EventArgs.Empty);
        }

        private void RaiseStateChanged()
        {
            EventHandler h = StateChanged;
            if (h != null) h(this, EventArgs.Empty);
        }

        private void RaiseMonitorsChanged()
        {
            EventHandler h = MonitorsChanged;
            if (h != null) h(this, EventArgs.Empty);
        }

        private void RaiseSettingsChanged()
        {
            EventHandler h = SettingsChanged;
            if (h != null) h(this, EventArgs.Empty);
        }

        private void RaiseProfileEdited(Profile profile)
        {
            EventHandler<ProfileEventArgs> h = ProfileEdited;
            if (h != null) h(this, new ProfileEventArgs(profile));
        }

        // ------------------------------------------------------------------
        // Game detection and applying
        // ------------------------------------------------------------------

        public void PollGames()
        {
            if (_disposed) return;
            if (!Settings.AutoEnabled && ActiveGameProfile == null) return;
            List<string> runningList = Native.GetRunningExecutables();
            HashSet<string> running = new HashSet<string>(runningList, StringComparer.OrdinalIgnoreCase);

            string foregroundExe = Native.GetForegroundExecutable();
            Profile chosen = null;

            if (Settings.AutoEnabled)
            {
                Profile fg = FindEnabledProfileByExecutable(foregroundExe);
                if (fg != null) chosen = fg;
                else if (ActiveGameProfile != null && ActiveGameProfile.Enabled && AnyExecutableRunning(ActiveGameProfile, running))
                    chosen = ActiveGameProfile;
                else
                    chosen = FindFirstRunningProfile(running);
            }

            string signature = BuildRunningSignature(running, foregroundExe);
            if (chosen != null && chosen == ActiveGameProfile && signature == _lastGameSignature)
                return;

            if (chosen != ActiveGameProfile)
            {
                ActiveGameProfile = chosen;
                if (chosen != null)
                {
                    if (PreviewProfile != null)
                    {
                        PreviewProfile = null;
                        _quickPreviewOwned = false;
                    }
                }
                _lastGameSignature = signature;
                ReapplyEffective();
                RaiseStateChanged();
            }
            else
            {
                _lastGameSignature = signature;
            }
        }

        private static string BuildRunningSignature(HashSet<string> running, string foregroundExe)
        {
            List<string> names = new List<string>(running);
            names.Sort(StringComparer.OrdinalIgnoreCase);
            return (foregroundExe ?? "") + "|" + string.Join(",", names.ToArray());
        }

        private bool AnyExecutableRunning(Profile profile, HashSet<string> running)
        {
            for (int i = 0; i < profile.Executables.Count; i++)
                if (running.Contains(profile.Executables[i])) return true;
            return false;
        }

        private Profile FindEnabledProfileByExecutable(string exeName)
        {
            if (string.IsNullOrEmpty(exeName)) return null;
            for (int i = 0; i < Settings.Profiles.Count; i++)
            {
                Profile p = Settings.Profiles[i];
                if (p.Enabled && p.MatchesExecutable(exeName)) return p;
            }
            return null;
        }

        private Profile FindFirstRunningProfile(HashSet<string> running)
        {
            for (int i = 0; i < Settings.Profiles.Count; i++)
            {
                Profile p = Settings.Profiles[i];
                if (p.Enabled && AnyExecutableRunning(p, running)) return p;
            }
            return null;
        }

        private void ReapplyEffective()
        {
            Profile effective = _colorEnabled ? EffectiveProfile : null;
            if (effective != null) Engine.ApplyProfile(effective);
            else Engine.ResetAll();
            if (!string.IsNullOrEmpty(Engine.LastError))
                SettingsStore.Log(Engine.LastError);
        }

        public void NotifyProfileEdited(Profile profile, bool visual)
        {
            if (profile == null) return;
            if (visual && _colorEnabled && EffectiveProfile == profile)
            {
                Engine.ApplyProfile(profile);
                if (!string.IsNullOrEmpty(Engine.LastError)) SettingsStore.Log(Engine.LastError);
            }
            SaveDebounced();
            RaiseProfileEdited(profile);
        }

        public void ToggleColorEnabled()
        {
            SetColorEnabled(!_colorEnabled);
        }

        public void SetColorEnabled(bool enabled)
        {
            if (_colorEnabled == enabled) return;
            _colorEnabled = enabled;
            ReapplyEffective();
            RaiseStateChanged();
        }

        // ------------------------------------------------------------------
        // Modes
        // ------------------------------------------------------------------

        public void SetAutoEnabled(bool enabled)
        {
            if (Settings.AutoEnabled == enabled) return;
            Settings.AutoEnabled = enabled;
            if (!enabled)
            {
                ActiveGameProfile = null;
                _quickPreviewOwned = false;
                ReapplyEffective();
            }
            SaveNow();
            RaiseStateChanged();
            if (enabled) PollGames();
        }

        public void TogglePreview()
        {
            if (ActiveGameProfile != null) return;
            if (PreviewProfile == null) PreviewProfile = SelectedProfile;
            else PreviewProfile = null;
            _quickPreviewOwned = false;
            ReapplyEffective();
            RaiseStateChanged();
        }

        public void StopPreview()
        {
            if (PreviewProfile == null) return;
            PreviewProfile = null;
            _quickPreviewOwned = false;
            ReapplyEffective();
            RaiseStateChanged();
        }

        /// <summary>
        /// Called when the in-game quick panel is opened. If no profile is active yet,
        /// the selected profile is previewed for the duration of the quick panel session.
        /// </summary>
        public Profile BeginQuickPanelSession(out bool startedPreview)
        {
            startedPreview = false;
            if (ActiveGameProfile == null && PreviewProfile == null && SelectedProfile != null)
            {
                PreviewProfile = SelectedProfile;
                _quickPreviewOwned = true;
                startedPreview = true;
                ReapplyEffective();
                RaiseStateChanged();
            }
            return EffectiveProfile ?? SelectedProfile;
        }

        public void EndQuickPanelSession()
        {
            if (!_quickPreviewOwned) return;
            _quickPreviewOwned = false;
            if (PreviewProfile != null && ActiveGameProfile == null)
            {
                PreviewProfile = null;
                ReapplyEffective();
                RaiseStateChanged();
            }
        }

        public bool QuickPreviewOwned { get { return _quickPreviewOwned; } }

        /// <summary>
        /// Emergency reset: turns automatic mode off, removes preview and restores every monitor.
        /// </summary>
        public void PanicReset()
        {
            Settings.AutoEnabled = false;
            ActiveGameProfile = null;
            PreviewProfile = null;
            _quickPreviewOwned = false;
            _colorEnabled = true;
            ReapplyEffective();
            SaveNow();
            RaiseStateChanged();
        }

        // ------------------------------------------------------------------
        // Profiles
        // ------------------------------------------------------------------

        public void SelectProfile(string profileId)
        {
            Profile p = Settings.FindProfile(profileId);
            if (p == null) return;
            bool changed = p != SelectedProfile;
            SelectedProfile = p;
            Settings.SelectedProfileId = p.Id;
            if (PreviewProfile != null && ActiveGameProfile == null)
            {
                PreviewProfile = p;
                ReapplyEffective();
            }
            SaveNow();
            if (changed) RaiseSelectionChanged();
            RaiseStateChanged();
        }

        // ------------------------------------------------------------------
        // Presets inside a game profile
        // ------------------------------------------------------------------

        public ProfilePreset AddPreset(Profile profile)
        {
            if (profile == null) return null;
            if (profile.Presets.Count >= Limits.MaxPresetsPerProfile) return null;
            ProfilePreset source = profile.ActivePreset;
            ProfilePreset preset = source != null ? source.Clone() : new ProfilePreset();
            preset.Id = Guid.NewGuid().ToString("N");
            preset.Name = MakeUniquePresetName(profile);
            if (preset.Monitors == null) preset.Monitors = new List<MonitorSetting>();
            for (int m = 0; m < Engine.Monitors.Count; m++)
                preset.GetOrCreateMonitor(Engine.Monitors[m]);
            profile.Presets.Add(preset);
            profile.ActivePresetId = preset.Id;
            if (EffectiveProfile == profile) ReapplyEffective();
            SaveNow();
            if (profile == SelectedProfile) RaiseSelectionChanged();
            RaiseProfileEdited(profile);
            RaiseStateChanged();
            return preset;
        }

        public bool DeletePreset(Profile profile, ProfilePreset preset)
        {
            if (profile == null || preset == null) return false;
            if (profile.Presets.Count <= 1) return false;
            int index = profile.Presets.IndexOf(preset);
            if (index < 0) return false;
            bool wasActive = string.Equals(profile.ActivePresetId, preset.Id, StringComparison.Ordinal)
                || profile.ActivePreset == preset;
            profile.Presets.RemoveAt(index);
            if (wasActive)
            {
                if (index >= profile.Presets.Count) index = profile.Presets.Count - 1;
                profile.ActivePresetId = profile.Presets[index].Id;
            }
            if (wasActive && EffectiveProfile == profile) ReapplyEffective();
            SaveNow();
            if (profile == SelectedProfile) RaiseSelectionChanged();
            RaiseProfileEdited(profile);
            RaiseStateChanged();
            return true;
        }

        public bool RenamePreset(Profile profile, ProfilePreset preset, string newName)
        {
            if (profile == null || preset == null) return false;
            string name = (newName ?? "").Trim();
            if (name.Length == 0) return false;
            if (preset.Name == name) return true;
            preset.Name = name;
            SaveDebounced();
            RaiseProfileEdited(profile);
            RaiseStateChanged();
            return true;
        }

        public bool SetActivePreset(Profile profile, string presetId)
        {
            if (profile == null) return false;
            ProfilePreset preset = profile.FindPreset(presetId);
            if (preset == null) return false;
            if (string.Equals(profile.ActivePresetId, preset.Id, StringComparison.Ordinal)) return false;
            profile.ActivePresetId = preset.Id;
            if (EffectiveProfile == profile) ReapplyEffective();
            SaveNow();
            if (profile == SelectedProfile) RaiseSelectionChanged();
            RaiseProfileEdited(profile);
            RaiseStateChanged();
            return true;
        }

        /// <summary>
        /// Switches the active preset of the currently effective profile (active game or test preview)
        /// by its zero-based slot. Called from the Ctrl+1..Ctrl+9 global hotkeys.
        /// </summary>
        public bool ActivatePresetSlot(int slot)
        {
            if (slot < 0 || slot >= Limits.PresetSlots) return false;
            Profile target = EffectiveProfile;
            if (target == null || slot >= target.Presets.Count) return false;
            ProfilePreset preset = target.Presets[slot];
            if (preset == null) return false;
            return SetActivePreset(target, preset.Id);
        }

        private string MakeUniquePresetName(Profile profile)
        {
            int n = 2;
            while (PresetNameExists(profile, "Пресет " + n.ToString())) n++;
            return "Пресет " + n.ToString();
        }

        private static bool PresetNameExists(Profile profile, string name)
        {
            if (profile == null || profile.Presets == null) return false;
            for (int i = 0; i < profile.Presets.Count; i++)
            {
                if (profile.Presets[i] != null && string.Equals(profile.Presets[i].Name, name, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        private Profile CreateBlankProfile(string name)
        {
            Profile p = new Profile();
            p.Id = Guid.NewGuid().ToString("N");
            p.Name = name;
            p.Enabled = true;
            ProfilePreset preset = new ProfilePreset();
            preset.Id = Guid.NewGuid().ToString("N");
            preset.Name = "Основной";
            for (int m = 0; m < Engine.Monitors.Count; m++)
            {
                MonitorSetting ms = new MonitorSetting();
                ms.MonitorId = Engine.Monitors[m].StableId;
                ms.Enabled = true;
                preset.Monitors.Add(ms);
            }
            p.ActivePresetId = preset.Id;
            p.Presets.Add(preset);
            return p;
        }

        public Profile AddProfile()
        {
            Profile p = CreateBlankProfile(MakeUniqueProfileName("Новая игра"));
            Settings.Profiles.Insert(0, p);
            SelectedProfile = p;
            Settings.SelectedProfileId = p.Id;
            if (PreviewProfile != null && ActiveGameProfile == null)
            {
                PreviewProfile = p;
                ReapplyEffective();
            }
            SaveNow();
            RaiseProfilesListChanged();
            RaiseSelectionChanged();
            RaiseStateChanged();
            return p;
        }

        public void DeleteProfile(Profile profile)
        {
            if (profile == null) return;
            int index = Settings.Profiles.IndexOf(profile);
            if (index < 0) return;

            bool wasActive = ActiveGameProfile == profile;
            bool wasPreview = PreviewProfile == profile;
            Settings.Profiles.RemoveAt(index);

            if (Settings.Profiles.Count == 0)
            {
                Profile blank = CreateBlankProfile("Новая игра");
                Settings.Profiles.Add(blank);
                index = 0;
            }

            if (index >= Settings.Profiles.Count) index = Settings.Profiles.Count - 1;
            SelectedProfile = Settings.Profiles[index];
            Settings.SelectedProfileId = SelectedProfile.Id;

            if (wasActive) ActiveGameProfile = null;
            if (wasPreview)
            {
                PreviewProfile = null;
                _quickPreviewOwned = false;
            }
            if (PreviewProfile != null && ActiveGameProfile == null)
                PreviewProfile = SelectedProfile;

            ReapplyEffective();
            SaveNow();
            RaiseProfilesListChanged();
            RaiseSelectionChanged();
            RaiseStateChanged();
            if (Settings.AutoEnabled) PollGames();
        }

        public bool RenameProfile(Profile profile, string newName)
        {
            if (profile == null) return false;
            string name = (newName ?? "").Trim();
            if (name.Length == 0) return false;
            if (profile.Name == name) return true;
            profile.Name = name;
            SaveDebounced();
            RaiseProfilesListChanged();
            return true;
        }

        public void SetProfileEnabled(Profile profile, bool enabled)
        {
            if (profile == null || profile.Enabled == enabled) return;
            profile.Enabled = enabled;
            SaveDebounced();
            RaiseProfilesListChanged();
            if (ActiveGameProfile == profile && !enabled) PollGames();
            else if (enabled && Settings.AutoEnabled) PollGames();
            RaiseStateChanged();
        }

        private string MakeUniqueProfileName(string baseName)
        {
            string candidate = baseName;
            int n = 2;
            while (ProfileNameExists(candidate))
            {
                candidate = baseName + " " + n.ToString();
                n++;
            }
            return candidate;
        }

        private bool ProfileNameExists(string name)
        {
            for (int i = 0; i < Settings.Profiles.Count; i++)
                if (string.Equals(Settings.Profiles[i].Name, name, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        public Profile FindProfileByExecutable(string exe)
        {
            if (string.IsNullOrEmpty(exe)) return null;
            for (int i = 0; i < Settings.Profiles.Count; i++)
                if (Settings.Profiles[i].MatchesExecutable(exe)) return Settings.Profiles[i];
            return null;
        }

        /// <summary>
        /// Adds an executable to the profile. Returns false if it is already bound to another profile
        /// (conflictOwner is set in that case) or already present in this profile.
        /// </summary>
        public bool AddExecutable(Profile profile, string rawName, out Profile conflictOwner)
        {
            conflictOwner = null;
            string exe = Profile.NormalizeExecutableName(rawName);
            if (profile == null || exe.Length == 0) return false;
            Profile owner = FindProfileByExecutable(exe);
            if (owner != null && owner != profile)
            {
                conflictOwner = owner;
                return false;
            }
            if (profile.MatchesExecutable(exe)) return false;
            profile.Executables.Add(exe);
            SaveNow();
            RaiseProfilesListChanged();
            RaiseProfileEdited(profile);
            if (Settings.AutoEnabled) PollGames();
            return true;
        }

        public void MoveExecutable(Profile from, Profile to, string exe)
        {
            if (from == null || to == null || from == to) return;
            for (int i = from.Executables.Count - 1; i >= 0; i--)
                if (string.Equals(from.Executables[i], exe, StringComparison.OrdinalIgnoreCase)) from.Executables.RemoveAt(i);
            if (!to.MatchesExecutable(exe)) to.Executables.Add(exe);
            SaveNow();
            RaiseProfilesListChanged();
            RaiseProfileEdited(from);
            RaiseProfileEdited(to);
            if (Settings.AutoEnabled) PollGames();
        }

        public void RemoveExecutable(Profile profile, string exe)
        {
            if (profile == null || string.IsNullOrEmpty(exe)) return;
            for (int i = profile.Executables.Count - 1; i >= 0; i--)
                if (string.Equals(profile.Executables[i], exe, StringComparison.OrdinalIgnoreCase)) profile.Executables.RemoveAt(i);
            SaveNow();
            RaiseProfilesListChanged();
            RaiseProfileEdited(profile);
            if (Settings.AutoEnabled) PollGames();
        }

        public MonitorSetting GetMonitorSetting(Profile profile, MonitorInfo monitor)
        {
            if (profile == null || monitor == null) return null;
            return profile.GetOrCreateMonitor(monitor);
        }

        // ------------------------------------------------------------------
        // System events and settings
        // ------------------------------------------------------------------

        public void HandleDisplayChange()
        {
            if (_disposed) return;
            Engine.RefreshMonitors();
            EnsureMonitorSettings();
            ReapplyEffective();
            Engine.SaveBaselineBackup();
            SaveNow();
            RaiseMonitorsChanged();
            RaiseProfilesListChanged();
            RaiseStateChanged();
            if (Settings.AutoEnabled) PollGames();
        }

        public bool SetStartWithWindows(bool enabled)
        {
            if (!AutostartManager.SetEnabled(enabled)) return false;
            Settings.StartWithWindows = enabled;
            SaveNow();
            RaiseSettingsChanged();
            return true;
        }

        public void SetGlobalHotkeys(Hotkey quickPanel, Hotkey colorToggle, List<Hotkey> presetHotkeys)
        {
            Settings.QuickPanelHotkey = Hotkey.CloneValid(quickPanel);
            Settings.ColorToggleHotkey = Hotkey.CloneValid(colorToggle);
            Settings.PresetHotkeys = new List<Hotkey>();
            for (int i = 0; i < Limits.PresetSlots; i++)
            {
                Hotkey h = presetHotkeys != null && i < presetHotkeys.Count ? presetHotkeys[i] : null;
                Settings.PresetHotkeys.Add(Hotkey.CloneValid(h));
            }
            SaveNow();
            RaiseSettingsChanged();
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            try { _pollTimer.Stop(); _saveTimer.Stop(); } catch { }
            try { SaveNow(); } catch { }
            try { _pollTimer.Dispose(); _saveTimer.Dispose(); } catch { }
            try { Engine.Dispose(); } catch { }
            try { DisplayBackupStore.ClearSessionActive(); } catch { }
        }
    }
}
