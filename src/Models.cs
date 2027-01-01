using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Web.Script.Serialization;

namespace GameTune
{
    public static class Limits
    {
        public const int BrightnessMin = -50, BrightnessMax = 50;
        public const int ContrastMin = -50, ContrastMax = 50;
        public const int GammaMin = 50, GammaMax = 200, GammaNeutral = 100;
        public const int TemperatureMin = -50, TemperatureMax = 50;
        public const int VibranceMin = 0, VibranceMax = 100;
        public const int DvcMaxLevel = 63;
        public const int PresetSlots = 9;
        public const int MaxPresetsPerProfile = 9;

        public static int Clamp(int value, int min, int max)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }
    }

    public class MonitorInfo
    {
        public string StableId;
        public string DeviceName;
        public string DisplayNumber;
        public string ModelCode;
        public string FriendlyName;
        public int Width;
        public int Height;
        public int X;
        public int Y;
        public bool IsPrimary;

        // Runtime-only state filled by DisplayEngine.
        public bool HdrEnabled;
        public bool DvcSupported;
        public int DvcMinLevel;
        public int DvcMaxLevel;
        public int DvcBaselineLevel;
        public string DvcError = "";

        public string Title
        {
            get { return "Монитор " + DisplayNumber; }
        }

        public string Resolution
        {
            get { return Width + " × " + Height; }
        }

        public string Subtitle
        {
            get
            {
                string model = string.IsNullOrEmpty(ModelCode) ? "" : ModelCode;
                string kind = IsPrimary ? "основной" : "дополнительный";
                if (string.IsNullOrEmpty(model)) return Resolution + " · " + kind;
                return Resolution + " · " + model + " · " + kind;
            }
        }

        public override string ToString()
        {
            return Title + " (" + Resolution + ")";
        }
    }

    public class MonitorSetting
    {
        public string MonitorId = "";
        public bool Enabled = true;
        public int Brightness = 0;
        public int Contrast = 0;
        public int Gamma = Limits.GammaNeutral;
        public int Temperature = 0;
        public int Vibrance = 0;

        [ScriptIgnore]
        public bool IsNeutral
        {
            get
            {
                return Brightness == 0 && Contrast == 0 && Gamma == Limits.GammaNeutral
                    && Temperature == 0 && Vibrance == 0;
            }
        }

        public MonitorSetting Clone()
        {
            return (MonitorSetting)MemberwiseClone();
        }

        public void CopyValuesFrom(MonitorSetting other)
        {
            Brightness = other.Brightness;
            Contrast = other.Contrast;
            Gamma = other.Gamma;
            Temperature = other.Temperature;
            Vibrance = other.Vibrance;
        }

        public void ResetValues()
        {
            Brightness = 0;
            Contrast = 0;
            Gamma = Limits.GammaNeutral;
            Temperature = 0;
            Vibrance = 0;
        }

        public void ClampAll()
        {
            Brightness = Limits.Clamp(Brightness, Limits.BrightnessMin, Limits.BrightnessMax);
            Contrast = Limits.Clamp(Contrast, Limits.ContrastMin, Limits.ContrastMax);
            Gamma = Limits.Clamp(Gamma, Limits.GammaMin, Limits.GammaMax);
            Temperature = Limits.Clamp(Temperature, Limits.TemperatureMin, Limits.TemperatureMax);
            Vibrance = Limits.Clamp(Vibrance, Limits.VibranceMin, Limits.VibranceMax);
        }
    }

    /// <summary>
    /// One picture preset (variant) inside a game profile. A game can have several presets,
    /// each with its own per-monitor settings and a slot hotkey (Ctrl+1 ... Ctrl+9 by default).
    /// </summary>
    public class ProfilePreset
    {
        public string Id = "";
        public string Name = "Основной";
        public List<MonitorSetting> Monitors = new List<MonitorSetting>();

        public MonitorSetting FindMonitor(string monitorId)
        {
            if (Monitors == null) return null;
            for (int i = 0; i < Monitors.Count; i++)
            {
                if (string.Equals(Monitors[i].MonitorId, monitorId, StringComparison.OrdinalIgnoreCase))
                    return Monitors[i];
            }
            return null;
        }

        public MonitorSetting GetOrCreateMonitor(MonitorInfo monitor)
        {
            MonitorSetting setting = FindMonitor(monitor.StableId);
            if (setting == null)
            {
                setting = new MonitorSetting();
                setting.MonitorId = monitor.StableId;
                Monitors.Add(setting);
            }
            return setting;
        }

        public ProfilePreset Clone()
        {
            ProfilePreset copy = new ProfilePreset();
            copy.Id = Id;
            copy.Name = Name;
            copy.Monitors = new List<MonitorSetting>();
            for (int i = 0; i < Monitors.Count; i++)
                copy.Monitors.Add(Monitors[i].Clone());
            return copy;
        }

        public void Normalize()
        {
            if (string.IsNullOrEmpty(Id)) Id = Guid.NewGuid().ToString("N");
            if (string.IsNullOrEmpty(Name)) Name = "Пресет";
            if (Monitors == null) Monitors = new List<MonitorSetting>();
            List<MonitorSetting> monitors = new List<MonitorSetting>();
            for (int i = 0; i < Monitors.Count; i++)
            {
                MonitorSetting ms = Monitors[i];
                if (ms == null || string.IsNullOrEmpty(ms.MonitorId)) continue;
                bool duplicate = false;
                for (int j = 0; j < monitors.Count; j++)
                {
                    if (string.Equals(monitors[j].MonitorId, ms.MonitorId, StringComparison.OrdinalIgnoreCase)) { duplicate = true; break; }
                }
                if (duplicate) continue;
                ms.ClampAll();
                monitors.Add(ms);
            }
            Monitors = monitors;
        }
    }

    public class Profile
    {
        public string Id = "";
        public string Name = "Новая игра";
        public bool Enabled = true;
        public List<string> Executables = new List<string>();
        public List<ProfilePreset> Presets = new List<ProfilePreset>();
        public string ActivePresetId = "";

        // Legacy settings (version 1) stored monitor settings directly in the profile.
        // Normalize migrates those values into the first preset and clears this list.
        public List<MonitorSetting> Monitors = new List<MonitorSetting>();

        [ScriptIgnore]
        public ProfilePreset ActivePreset
        {
            get
            {
                if (Presets != null)
                {
                    for (int i = 0; i < Presets.Count; i++)
                    {
                        if (Presets[i] != null && string.Equals(Presets[i].Id, ActivePresetId, StringComparison.Ordinal))
                            return Presets[i];
                    }
                    for (int i = 0; i < Presets.Count; i++)
                        if (Presets[i] != null) return Presets[i];
                }
                return null;
            }
        }

        public ProfilePreset FindPreset(string presetId)
        {
            if (Presets == null || string.IsNullOrEmpty(presetId)) return null;
            for (int i = 0; i < Presets.Count; i++)
            {
                if (Presets[i] != null && string.Equals(Presets[i].Id, presetId, StringComparison.Ordinal))
                    return Presets[i];
            }
            return null;
        }

        public MonitorSetting FindMonitor(string monitorId)
        {
            ProfilePreset active = ActivePreset;
            return active == null ? null : active.FindMonitor(monitorId);
        }

        public MonitorSetting GetOrCreateMonitor(MonitorInfo monitor)
        {
            ProfilePreset active = ActivePreset;
            if (active == null) return null;
            return active.GetOrCreateMonitor(monitor);
        }

        public bool MatchesExecutable(string exeName)
        {
            if (string.IsNullOrEmpty(exeName)) return false;
            for (int i = 0; i < Executables.Count; i++)
            {
                if (string.Equals(Executables[i], exeName, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        public void Normalize()
        {
            if (string.IsNullOrEmpty(Id)) Id = Guid.NewGuid().ToString("N");
            if (string.IsNullOrEmpty(Name)) Name = "Без названия";
            if (Executables == null) Executables = new List<string>();

            List<string> cleaned = new List<string>();
            for (int i = 0; i < Executables.Count; i++)
            {
                string exe = NormalizeExecutableName(Executables[i]);
                if (exe.Length == 0) continue;
                bool exists = false;
                for (int j = 0; j < cleaned.Count; j++)
                {
                    if (string.Equals(cleaned[j], exe, StringComparison.OrdinalIgnoreCase)) { exists = true; break; }
                }
                if (!exists) cleaned.Add(exe);
            }
            Executables = cleaned;

            if (Presets == null) Presets = new List<ProfilePreset>();

            // Migrate version 1 settings: profile.Monitors -> first preset.
            if (Presets.Count == 0 && Monitors != null && Monitors.Count > 0)
            {
                ProfilePreset legacy = new ProfilePreset();
                legacy.Id = Guid.NewGuid().ToString("N");
                legacy.Name = "Основной";
                legacy.Monitors = new List<MonitorSetting>(Monitors);
                Presets.Add(legacy);
            }
            Monitors = new List<MonitorSetting>();

            List<ProfilePreset> presets = new List<ProfilePreset>();
            HashSet<string> presetIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < Presets.Count; i++)
            {
                ProfilePreset preset = Presets[i];
                if (preset == null) continue;
                preset.Normalize();
                while (presetIds.Contains(preset.Id)) preset.Id = Guid.NewGuid().ToString("N");
                presetIds.Add(preset.Id);
                presets.Add(preset);
            }
            if (presets.Count == 0)
            {
                ProfilePreset fallback = new ProfilePreset();
                fallback.Id = Guid.NewGuid().ToString("N");
                fallback.Name = "Основной";
                presets.Add(fallback);
            }
            Presets = presets;

            if (string.IsNullOrEmpty(ActivePresetId) || FindPreset(ActivePresetId) == null)
                ActivePresetId = Presets[0].Id;
        }

        public static string NormalizeExecutableName(string raw)
        {
            if (raw == null) return "";
            string s = raw.Trim().Trim('"');
            if (s.Length == 0) return "";
            // Accept full paths, "C:\Game\game.exe", "game.exe" or just "game".
            int slash = Math.Max(s.LastIndexOf('\\'), s.LastIndexOf('/'));
            if (slash >= 0) s = s.Substring(slash + 1);
            s = s.Trim();
            if (s.Length == 0) return "";
            if (!s.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) s += ".exe";
            return s;
        }

        [ScriptIgnore]
        public string ExecutablesSummary
        {
            get
            {
                if (Executables == null || Executables.Count == 0) return "Не привязан к .exe";
                if (Executables.Count <= 2) return string.Join(", ", Executables.ToArray());
                return Executables[0] + " +" + (Executables.Count - 1).ToString();
            }
        }
    }

    public class AppSettings
    {
        public int Version = 2;
        public bool AutoEnabled = true;
        public bool ApplyOnlyWhenFocused = false;
        public bool AutoCheckUpdates = true;
        public bool StartWithWindows = false;
        public string SelectedProfileId = "";
        public Hotkey QuickPanelHotkey = Hotkey.DefaultQuickPanel();
        public Hotkey ColorToggleHotkey = null;
        public List<Hotkey> PresetHotkeys = new List<Hotkey>(Hotkey.CreateDefaultPresetHotkeys());
        public List<Profile> Profiles = new List<Profile>();

        public Profile FindProfile(string id)
        {
            for (int i = 0; i < Profiles.Count; i++)
            {
                if (Profiles[i].Id == id) return Profiles[i];
            }
            return null;
        }

        public void Normalize()
        {
            Version = 2;

            if (QuickPanelHotkey != null && !QuickPanelHotkey.IsValid) QuickPanelHotkey = null;
            if (ColorToggleHotkey != null && !ColorToggleHotkey.IsValid) ColorToggleHotkey = null;

            if (PresetHotkeys == null)
                PresetHotkeys = new List<Hotkey>(Hotkey.CreateDefaultPresetHotkeys());
            for (int i = PresetHotkeys.Count - 1; i >= Limits.PresetSlots; i--)
                PresetHotkeys.RemoveAt(i);
            while (PresetHotkeys.Count < Limits.PresetSlots) PresetHotkeys.Add(null);
            for (int i = 0; i < PresetHotkeys.Count; i++)
            {
                if (PresetHotkeys[i] != null && !PresetHotkeys[i].IsValid) PresetHotkeys[i] = null;
            }

            if (Profiles == null) Profiles = new List<Profile>();
            List<Profile> cleaned = new List<Profile>();
            for (int i = 0; i < Profiles.Count; i++)
            {
                Profile p = Profiles[i];
                if (p == null) continue;
                p.Normalize();
                bool duplicate = false;
                for (int j = 0; j < cleaned.Count; j++)
                {
                    if (cleaned[j].Id == p.Id) { duplicate = true; break; }
                }
                if (!duplicate) cleaned.Add(p);
            }
            Profiles = cleaned;
            if (FindProfile(SelectedProfileId) == null)
                SelectedProfileId = Profiles.Count > 0 ? Profiles[0].Id : "";
        }
    }

    public class PresetDef
    {
        public string Name;
        public int Brightness;
        public int Contrast;
        public int Gamma;
        public int Temperature;
        public int Vibrance;

        public PresetDef(string name, int brightness, int contrast, int gamma, int temperature, int vibrance)
        {
            Name = name;
            Brightness = brightness;
            Contrast = contrast;
            Gamma = gamma;
            Temperature = temperature;
            Vibrance = vibrance;
        }

        public void ApplyTo(MonitorSetting s)
        {
            s.Brightness = Brightness;
            s.Contrast = Contrast;
            s.Gamma = Gamma;
            s.Temperature = Temperature;
            s.Vibrance = Vibrance;
        }

        public bool Matches(MonitorSetting s)
        {
            return s.Brightness == Brightness && s.Contrast == Contrast && s.Gamma == Gamma
                && s.Temperature == Temperature && s.Vibrance == Vibrance;
        }
    }

    public static class AppPresets
    {
        public static readonly PresetDef[] All = new PresetDef[]
        {
            new PresetDef("Стандарт", 0, 0, 100, 0, 0),
            new PresetDef("Киберспорт", 5, 12, 108, -3, 35),
            new PresetDef("Кинематограф", 0, 12, 102, 8, 15),
            new PresetDef("Ночь", -6, 4, 96, 18, 0)
        };

        public static PresetDef Find(string name)
        {
            for (int i = 0; i < All.Length; i++)
                if (All[i].Name == name) return All[i];
            return null;
        }
    }

    public static class DefaultData
    {
        private class Seed
        {
            public string Name;
            public string[] Exes;
            public string PresetForPrimary;

            public Seed(string name, string[] exes, string preset)
            {
                Name = name; Exes = exes; PresetForPrimary = preset;
            }
        }

        public static AppSettings Create(List<MonitorInfo> monitors)
        {
            AppSettings settings = new AppSettings();
            settings.AutoEnabled = true;
            settings.SelectedProfileId = "";

            Seed[] seeds = new Seed[]
            {
                new Seed("Escape from Tarkov", new string[] { "EscapeFromTarkov.exe" }, "Тарков"),
                new Seed("Counter-Strike 2", new string[] { "cs2.exe" }, "Киберспорт"),
                new Seed("Dota 2", new string[] { "dota2.exe" }, "Киберспорт"),
                new Seed("Cyberpunk 2077", new string[] { "Cyberpunk2077.exe" }, "Кинематограф")
            };

            for (int i = 0; i < seeds.Length; i++)
            {
                Seed seed = seeds[i];
                Profile p = new Profile();
                p.Id = Guid.NewGuid().ToString("N");
                p.Name = seed.Name;
                p.Enabled = true;
                p.Executables = new List<string>(seed.Exes);

                ProfilePreset first = new ProfilePreset();
                first.Id = Guid.NewGuid().ToString("N");
                first.Name = "Основной";
                for (int m = 0; m < monitors.Count; m++)
                {
                    MonitorInfo mon = monitors[m];
                    MonitorSetting ms = new MonitorSetting();
                    ms.MonitorId = mon.StableId;
                    ms.Enabled = true;
                    if (mon.IsPrimary)
                    {
                        if (seed.PresetForPrimary == "Тарков")
                            new PresetDef("Тарков", 4, 10, 106, 0, 20).ApplyTo(ms);
                        else
                        {
                            PresetDef preset = AppPresets.Find(seed.PresetForPrimary);
                            if (preset != null) preset.ApplyTo(ms);
                        }
                    }
                    first.Monitors.Add(ms);
                }
                p.ActivePresetId = first.Id;
                p.Presets.Add(first);
                settings.Profiles.Add(p);
            }
            settings.SelectedProfileId = settings.Profiles[0].Id;
            return settings;
        }
    }
}
