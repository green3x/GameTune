using System;
using System.Collections.Generic;

namespace GameTune
{
    /// <summary>
    /// Applies picture settings independently to every physical display:
    /// brightness / contrast / gamma / color temperature through the display gamma ramp,
    /// digital vibrance through NVIDIA NVAPI when available.
    /// The engine remembers the original ramp and DVC level of each monitor and restores
    /// them when a profile is disabled or the application exits.
    /// </summary>
    public sealed class DisplayEngine : IDisposable
    {
        private readonly NvapiDvc _nvapi;
        private readonly Dictionary<string, ushort[]> _baselineRamps = new Dictionary<string, ushort[]>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, ushort[]> _linearRamps = new Dictionary<string, ushort[]>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, int> _baselineDvc = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, int> _lastDvc = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        private readonly List<MonitorInfo> _monitors = new List<MonitorInfo>();
        private string _signature = "";
        private bool _disposed;

        public string LastError { get; private set; }
        public string NvapiStatus { get { return _nvapi.StatusText; } }
        public bool IsNvapiAvailable { get { return _nvapi.IsAvailable; } }

        public DisplayEngine(bool recoverFromUncleanSession)
        {
            LastError = "";
            _nvapi = new NvapiDvc();

            DisplayBackup backup = DisplayBackupStore.Load();
            bool recovering = recoverFromUncleanSession && backup != null;
            if (recovering)
            {
                foreach (KeyValuePair<string, int[]> kv in backup.Ramps)
                {
                    int[] saved = kv.Value;
                    if (saved == null || saved.Length != 768) continue;
                    ushort[] ramp = new ushort[768];
                    for (int i = 0; i < 768; i++)
                        ramp[i] = (ushort)Limits.Clamp(saved[i], 0, 65535);
                    _baselineRamps[kv.Key] = ramp;
                }
                foreach (KeyValuePair<string, int> kv in backup.Dvc)
                    _baselineDvc[kv.Key] = Limits.Clamp(kv.Value, 0, Limits.DvcMaxLevel);
            }

            RefreshMonitors();

            if (recovering)
            {
                // Undo effects left behind by the previous abnormal termination.
                ResetAll();
                if (!string.IsNullOrEmpty(LastError)) SettingsStore.Log("Восстановление после сбоя: " + LastError);
                LastError = "";
                DisplayBackupStore.ClearSessionActive();
            }
        }

        /// <summary>
        /// Saves the original ramps and DVC levels of the currently connected monitors.
        /// Called after a clean shutdown (and after display layout changes).
        /// </summary>
        public void SaveBaselineBackup()
        {
            try
            {
                DisplayBackup backup = new DisplayBackup();
                for (int m = 0; m < _monitors.Count; m++)
                {
                    MonitorInfo mon = _monitors[m];
                    ushort[] ramp;
                    if (_baselineRamps.TryGetValue(mon.StableId, out ramp))
                    {
                        int[] ints = new int[768];
                        for (int i = 0; i < 768; i++) ints[i] = ramp[i];
                        backup.Ramps[mon.StableId] = ints;
                    }
                    if (mon.DvcSupported)
                    {
                        int level;
                        if (_baselineDvc.TryGetValue(mon.StableId, out level)) backup.Dvc[mon.StableId] = level;
                    }
                }
                DisplayBackupStore.Save(backup);
            }
            catch (Exception ex)
            {
                SettingsStore.Log("Не удалось сохранить резервную копию: " + ex.Message);
            }
        }

        public List<MonitorInfo> Monitors
        {
            get { return new List<MonitorInfo>(_monitors); }
        }

        public string Signature { get { return _signature; } }

        public MonitorInfo PrimaryMonitor
        {
            get
            {
                for (int i = 0; i < _monitors.Count; i++)
                    if (_monitors[i].IsPrimary) return _monitors[i];
                return _monitors.Count > 0 ? _monitors[0] : null;
            }
        }

        /// <summary>
        /// Re-enumerates active displays. Returns true when the display layout changed.
        /// Baselines of already known monitors are kept until they disappear.
        /// </summary>
        public bool RefreshMonitors()
        {
            Native.DisplaySnapshot snapshot = Native.EnumerateMonitors();
            bool changed = !string.Equals(snapshot.DisplaySignature, _signature, StringComparison.Ordinal);

            HashSet<string> currentIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < snapshot.Monitors.Count; i++)
                currentIds.Add(snapshot.Monitors[i].StableId);

            // Release DCs of monitors that are no longer present.
            List<string> stale = new List<string>();
            foreach (KeyValuePair<string, IntPtr> kv in _dcsByDevice)
            {
                bool stillThere = false;
                for (int i = 0; i < snapshot.Monitors.Count; i++)
                    if (string.Equals(snapshot.Monitors[i].DeviceName, kv.Key, StringComparison.OrdinalIgnoreCase)) { stillThere = true; break; }
                if (!stillThere) stale.Add(kv.Key);
            }
            for (int i = 0; i < stale.Count; i++) ReleaseDc(stale[i]);

            HashSet<string> hdrDisplays = Native.GetHdrEnabledDisplays();
            _monitors.Clear();
            for (int i = 0; i < snapshot.Monitors.Count; i++)
            {
                MonitorInfo m = snapshot.Monitors[i];
                m.HdrEnabled = hdrDisplays.Contains(m.StableId ?? "") || hdrDisplays.Contains(m.DeviceName ?? "");
                EnsureBaseline(m);
                AttachNvapi(m);
                _monitors.Add(m);
            }

            // Drop NVAPI handles of removed displays.
            List<string> known = new List<string>(_nvapiHandles.Keys);
            for (int i = 0; i < known.Count; i++)
            {
                if (!currentIds.Contains(known[i]))
                {
                    _nvapi.ForgetMonitor(known[i]);
                    _nvapiHandles.Remove(known[i]);
                }
            }

            _signature = snapshot.DisplaySignature;
            return changed;
        }

        // Kept separate from _dcs so a display with the same name but new stable ID gets fresh state.
        private readonly Dictionary<string, IntPtr> _dcsByDevice = new Dictionary<string, IntPtr>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, string> _nvapiHandles = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        private void EnsureBaseline(MonitorInfo m)
        {
            if (!_baselineRamps.ContainsKey(m.StableId))
            {
                ushort[] ramp = new ushort[768];
                IntPtr dc = GetDc(m.DeviceName);
                bool ok = dc != IntPtr.Zero && Native.GetDeviceGammaRamp(dc, ramp);
                if (!ok) ramp = CreateLinearRamp();
                _baselineRamps[m.StableId] = ramp;
                _linearRamps[m.StableId] = CreateLinearRamp();
            }
        }

        private void AttachNvapi(MonitorInfo m)
        {
            int current, min, max;
            string error;
            bool ok = _nvapi.AttachMonitor(m, out current, out min, out max, out error);
            m.DvcSupported = ok;
            m.DvcError = ok ? "" : error;
            if (ok)
            {
                m.DvcMinLevel = min;
                m.DvcMaxLevel = max;
                if (!_baselineDvc.ContainsKey(m.StableId)) _baselineDvc[m.StableId] = current;
                m.DvcBaselineLevel = _baselineDvc[m.StableId];
                if (!_lastDvc.ContainsKey(m.StableId)) _lastDvc[m.StableId] = current;
                _nvapiHandles[m.StableId] = m.DeviceName;
            }
            else
            {
                m.DvcMinLevel = 0;
                m.DvcMaxLevel = Limits.DvcMaxLevel;
                m.DvcBaselineLevel = 0;
            }
        }

        /// <summary>
        /// Drops cached display contexts and applied DVC levels so the next apply forces the
        /// driver to accept the ramp and vibrance again (used after sleep and workstation unlock,
        /// when Windows or the display driver may have reset them behind our back).
        /// </summary>
        public void InvalidateCachedState()
        {
            _lastDvc.Clear();
            List<string> names = new List<string>(_dcsByDevice.Keys);
            for (int i = 0; i < names.Count; i++) ReleaseDc(names[i]);
        }

        public MonitorSetting GetAppliedSetting(Profile profile, MonitorInfo m)
        {
            return profile == null ? null : profile.FindMonitor(m.StableId);
        }

        /// <summary>
        /// Applies all monitors of a profile. Disabled or missing monitor entries are restored to baseline.
        /// </summary>
        public void ApplyProfile(Profile profile)
        {
            LastError = "";
            for (int i = 0; i < _monitors.Count; i++)
            {
                MonitorInfo m = _monitors[i];
                MonitorSetting setting = profile == null ? null : profile.FindMonitor(m.StableId);
                if (setting != null && setting.Enabled)
                    ApplyMonitor(m, setting);
                else
                    RestoreBaseline(m);
            }
        }

        public void ApplyMonitor(MonitorInfo m, MonitorSetting setting)
        {
            if (setting == null) { RestoreBaseline(m); return; }
            setting.ClampAll();
            if (setting.IsNeutral)
            {
                // Still need DVC neutral (0%), which may differ from the driver baseline.
                RestoreRampOnly(m);
                ApplyDvc(m, setting);
                return;
            }

            ushort[] baseline = GetBaseline(m);
            ushort[] ramp = BuildRamp(setting, baseline);
            IntPtr dc = GetDc(m.DeviceName);
            if (dc == IntPtr.Zero || !Native.SetDeviceGammaRamp(dc, ramp))
            {
                LastError = "Не удалось применить настройки изображения к " + m.Title;
            }
            ApplyDvc(m, setting);
        }

        public void ResetAll()
        {
            for (int i = 0; i < _monitors.Count; i++) RestoreBaseline(_monitors[i]);
        }

        private void ApplyDvc(MonitorInfo m, MonitorSetting setting)
        {
            if (!m.DvcSupported) return;
            int min, max;
            GetDvcRange(m, out min, out max);
            int target = (int)Math.Round(setting.Vibrance / 100.0 * max);
            if (target < min) target = min;
            if (target > max) target = max;

            int last;
            if (_lastDvc.TryGetValue(m.StableId, out last) && last == target) return;

            string error;
            if (_nvapi.SetLevel(m.StableId, target, out error))
                _lastDvc[m.StableId] = target;
            else
            {
                m.DvcError = error;
                LastError = error + " (" + m.Title + ")";
            }
        }

        private void RestoreBaseline(MonitorInfo m)
        {
            RestoreRampOnly(m);
            if (!m.DvcSupported) return;
            int baseLevel;
            if (!_baselineDvc.TryGetValue(m.StableId, out baseLevel)) baseLevel = 0;
            int last;
            if (_lastDvc.TryGetValue(m.StableId, out last) && last == baseLevel) return;
            string error;
            if (_nvapi.SetLevel(m.StableId, baseLevel, out error)) _lastDvc[m.StableId] = baseLevel;
            else m.DvcError = error;
        }

        private void RestoreRampOnly(MonitorInfo m)
        {
            ushort[] baseline = GetBaseline(m);
            IntPtr dc = GetDc(m.DeviceName);
            if (dc == IntPtr.Zero || !Native.SetDeviceGammaRamp(dc, baseline))
                LastError = "Не удалось восстановить настройки " + m.Title;
        }

        private ushort[] GetBaseline(MonitorInfo m)
        {
            ushort[] ramp;
            if (_baselineRamps.TryGetValue(m.StableId, out ramp)) return ramp;
            EnsureBaseline(m);
            return _baselineRamps[m.StableId];
        }

        private static ushort[] CreateLinearRamp()
        {
            ushort[] ramp = new ushort[768];
            for (int i = 0; i < 256; i++)
            {
                ushort v = (ushort)(i * 256);
                ramp[i] = v;
                ramp[256 + i] = v;
                ramp[512 + i] = v;
            }
            return ramp;
        }

        /// <summary>
        /// Builds a 256-entry RGB ramp from the monitor baseline ramp.
        /// Pipeline: gamma -> contrast around 0.5 -> brightness -> color temperature gains -> baseline LUT.
        /// A neutral setting returns an exact copy of the baseline ramp.
        /// </summary>
        public static ushort[] BuildRamp(MonitorSetting s, ushort[] baseline)
        {
            ushort[] result = new ushort[768];
            if (s.IsNeutral)
            {
                Array.Copy(baseline, result, 768);
                return result;
            }

            double gamma = Limits.Clamp(s.Gamma, Limits.GammaMin, Limits.GammaMax) / 100.0;
            double contrastK = 1.0 + Limits.Clamp(s.Contrast, Limits.ContrastMin, Limits.ContrastMax) / 100.0;
            double brightnessOffset = Limits.Clamp(s.Brightness, Limits.BrightnessMin, Limits.BrightnessMax) * 0.005;
            double t = Limits.Clamp(s.Temperature, Limits.TemperatureMin, Limits.TemperatureMax) / 50.0;
            double gainR = 1.0 + 0.15 * t;
            double gainG = 1.0 + 0.02 * t;
            double gainB = 1.0 - 0.15 * t;

            for (int i = 0; i < 256; i++)
            {
                double x = i / 255.0;
                x = Math.Pow(x, 1.0 / gamma);
                x = (x - 0.5) * contrastK + 0.5;
                x += brightnessOffset;

                double r = x * gainR;
                double g = x * gainG;
                double b = x * gainB;

                int ir = (int)Math.Round(Clamp01(r) * 255.0);
                int ig = (int)Math.Round(Clamp01(g) * 255.0);
                int ib = (int)Math.Round(Clamp01(b) * 255.0);

                result[i] = baseline[ir];
                result[256 + i] = baseline[256 + ig];
                result[512 + i] = baseline[512 + ib];
            }
            return result;
        }

        private static double Clamp01(double v)
        {
            if (v < 0.0) return 0.0;
            if (v > 1.0) return 1.0;
            return v;
        }

        private void GetDvcRange(MonitorInfo m, out int min, out int max)
        {
            min = m.DvcMinLevel;
            max = m.DvcMaxLevel > 0 ? m.DvcMaxLevel : Limits.DvcMaxLevel;
            if (max <= 0) max = Limits.DvcMaxLevel;
            if (min < 0) min = 0;
            if (min > max) min = 0;
        }

        private IntPtr GetDc(string deviceName)
        {
            IntPtr dc;
            if (_dcsByDevice.TryGetValue(deviceName, out dc)) return dc;
            dc = Native.CreateDC("DISPLAY", deviceName, null, IntPtr.Zero);
            if (dc != IntPtr.Zero) _dcsByDevice[deviceName] = dc;
            return dc;
        }

        private void ReleaseDc(string deviceName)
        {
            IntPtr dc;
            if (_dcsByDevice.TryGetValue(deviceName, out dc))
            {
                if (dc != IntPtr.Zero) Native.DeleteDC(dc);
                _dcsByDevice.Remove(deviceName);
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            try { ResetAll(); } catch { }
            SaveBaselineBackup();
            List<string> names = new List<string>(_dcsByDevice.Keys);
            for (int i = 0; i < names.Count; i++) ReleaseDc(names[i]);
            _nvapi.Dispose();
        }
    }
}
