using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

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

    public class Profile
    {
        public string Id = "";
        public string Name = "Новая игра";
        public bool Enabled = true;
        public List<string> Executables = new List<string>();
        public List<MonitorSetting> Monitors = new List<MonitorSetting>();

        public MonitorSetting FindMonitor(string monitorId)
        {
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
            if (Monitors == null) Monitors = new List<MonitorSetting>();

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
        public int Version = 1;
        public bool AutoEnabled = true;
        public bool StartWithWindows = false;
        public string SelectedProfileId = "";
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
                    p.Monitors.Add(ms);
                }
                settings.Profiles.Add(p);
            }
            settings.SelectedProfileId = settings.Profiles[0].Id;
            return settings;
        }
    }
}
