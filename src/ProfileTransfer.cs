using System;
using System.Collections.Generic;
using System.Web.Script.Serialization;

namespace GameTune
{
    /// <summary>Monitor description stored in an exported profile bundle for remapping on another PC.</summary>
    public class ExportMonitor
    {
        public string StableId = "";
        public string ModelCode = "";
        public string FriendlyName = "";
        public string DisplayNumber = "";
        public bool IsPrimary;
    }

    /// <summary>Portable JSON container with all profiles and monitor descriptors.</summary>
    public class ProfileExport
    {
        public int FormatVersion = 1;
        public string App = "GameTune";
        public List<ExportMonitor> Monitors = new List<ExportMonitor>();
        public List<Profile> Profiles = new List<Profile>();
    }

    /// <summary>
    /// Serializes profiles to a portable JSON file and maps their per-monitor settings onto
    /// the monitors of the current PC during import.
    /// </summary>
    public static class ProfileTransfer
    {
        public static string Serialize(List<Profile> profiles, List<MonitorInfo> monitors)
        {
            ProfileExport export = new ProfileExport();
            if (monitors != null)
            {
                for (int i = 0; i < monitors.Count; i++)
                {
                    MonitorInfo m = monitors[i];
                    ExportMonitor em = new ExportMonitor();
                    em.StableId = m.StableId ?? "";
                    em.ModelCode = m.ModelCode ?? "";
                    em.FriendlyName = m.FriendlyName ?? "";
                    em.DisplayNumber = m.DisplayNumber ?? "";
                    em.IsPrimary = m.IsPrimary;
                    export.Monitors.Add(em);
                }
            }
            if (profiles != null) export.Profiles = new List<Profile>(profiles);
            JavaScriptSerializer serializer = CreateSerializer();
            return serializer.Serialize(export);
        }

        public static List<Profile> Deserialize(string json, out List<ExportMonitor> exportedMonitors)
        {
            exportedMonitors = new List<ExportMonitor>();
            if (string.IsNullOrWhiteSpace(json))
                throw new FormatException("Файл пуст.");

            JavaScriptSerializer serializer = CreateSerializer();
            ProfileExport export = null;
            try { export = serializer.Deserialize<ProfileExport>(json); }
            catch { export = null; }

            if (export != null && export.Profiles != null && export.Profiles.Count > 0)
            {
                if (export.Monitors != null) exportedMonitors = export.Monitors;
                return export.Profiles;
            }

            // Also accept a bare JSON array of profiles.
            List<Profile> raw = null;
            try { raw = serializer.Deserialize<List<Profile>>(json); }
            catch { raw = null; }
            if (raw != null && raw.Count > 0) return raw;

            if (export != null && export.Profiles != null && export.Profiles.Count == 0 && export.Monitors != null && export.Monitors.Count > 0)
                throw new FormatException("В файле нет профилей.");

            throw new FormatException("В файле не найдены профили GameTune.");
        }

        /// <summary>
        /// Rewrites monitor IDs of every preset to the local monitors. Matching order:
        /// exact stable ID, monitor model (+ primary flag), display number, exported order.
        /// Unknown monitors are dropped; local monitors missing in the file get neutral entries.
        /// </summary>
        public static void RemapMonitors(Profile profile, List<ExportMonitor> exportedMonitors, List<MonitorInfo> localMonitors)
        {
            if (profile == null || profile.Presets == null) return;
            if (localMonitors == null || localMonitors.Count == 0) return;

            for (int p = 0; p < profile.Presets.Count; p++)
            {
                ProfilePreset preset = profile.Presets[p];
                if (preset == null) continue;
                List<MonitorSetting> oldSettings = preset.Monitors ?? new List<MonitorSetting>();
                List<MonitorSetting> remapped = new List<MonitorSetting>();
                HashSet<string> used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                for (int i = 0; i < oldSettings.Count; i++)
                {
                    MonitorSetting old = oldSettings[i];
                    if (old == null || string.IsNullOrEmpty(old.MonitorId)) continue;
                    MonitorInfo target = MatchMonitor(old.MonitorId, exportedMonitors, localMonitors);
                    if (target == null || used.Contains(target.StableId)) continue;
                    MonitorSetting copy = old.Clone();
                    copy.MonitorId = target.StableId;
                    copy.ClampAll();
                    remapped.Add(copy);
                    used.Add(target.StableId);
                }

                if (remapped.Count == 0)
                {
                    // Profiles from the same monitor layout usually still have at least one entry:
                    // map the first setting to the primary local monitor as a sensible fallback.
                    for (int i = 0; i < oldSettings.Count; i++)
                    {
                        MonitorSetting old = oldSettings[i];
                        if (old == null || string.IsNullOrEmpty(old.MonitorId)) continue;
                        MonitorInfo primary = FindPrimary(localMonitors);
                        if (primary == null) break;
                        MonitorSetting copy = old.Clone();
                        copy.MonitorId = primary.StableId;
                        copy.ClampAll();
                        remapped.Add(copy);
                        used.Add(primary.StableId);
                        break;
                    }
                }

                for (int i = 0; i < localMonitors.Count; i++)
                {
                    MonitorInfo local = localMonitors[i];
                    if (used.Contains(local.StableId)) continue;
                    MonitorSetting neutral = new MonitorSetting();
                    neutral.MonitorId = local.StableId;
                    neutral.Enabled = true;
                    remapped.Add(neutral);
                    used.Add(local.StableId);
                }
                preset.Monitors = remapped;
            }
        }

        private static MonitorInfo FindPrimary(List<MonitorInfo> monitors)
        {
            for (int i = 0; i < monitors.Count; i++)
                if (monitors[i].IsPrimary) return monitors[i];
            return monitors.Count > 0 ? monitors[0] : null;
        }

        private static MonitorInfo MatchMonitor(string monitorId, List<ExportMonitor> exported, List<MonitorInfo> local)
        {
            for (int i = 0; i < local.Count; i++)
                if (string.Equals(local[i].StableId, monitorId, StringComparison.OrdinalIgnoreCase))
                    return local[i];

            ExportMonitor meta = null;
            int metaIndex = -1;
            if (exported != null)
            {
                for (int i = 0; i < exported.Count; i++)
                {
                    if (exported[i] != null && string.Equals(exported[i].StableId, monitorId, StringComparison.OrdinalIgnoreCase))
                    {
                        meta = exported[i];
                        metaIndex = i;
                        break;
                    }
                }
            }

            if (meta != null)
            {
                if (!string.IsNullOrEmpty(meta.ModelCode))
                {
                    MonitorInfo sameModelPrimary = null;
                    MonitorInfo sameModelAny = null;
                    int sameModelCount = 0;
                    for (int i = 0; i < local.Count; i++)
                    {
                        if (!string.Equals(local[i].ModelCode, meta.ModelCode, StringComparison.OrdinalIgnoreCase)) continue;
                        sameModelCount++;
                        if (sameModelAny == null) sameModelAny = local[i];
                        if (local[i].IsPrimary == meta.IsPrimary && sameModelPrimary == null) sameModelPrimary = local[i];
                    }
                    if (sameModelPrimary != null) return sameModelPrimary;
                    if (sameModelCount == 1) return sameModelAny;
                }
                if (!string.IsNullOrEmpty(meta.DisplayNumber))
                {
                    for (int i = 0; i < local.Count; i++)
                    {
                        if (!string.Equals(local[i].DisplayNumber, meta.DisplayNumber, StringComparison.OrdinalIgnoreCase)) continue;
                        if (string.IsNullOrEmpty(meta.ModelCode) || string.Equals(local[i].ModelCode, meta.ModelCode, StringComparison.OrdinalIgnoreCase))
                            return local[i];
                    }
                }
                if (meta.IsPrimary)
                {
                    for (int i = 0; i < local.Count; i++)
                        if (local[i].IsPrimary) return local[i];
                }
                if (metaIndex >= 0 && metaIndex < local.Count) return local[metaIndex];
            }

            string model = ExtractModelCode(monitorId);
            if (!string.IsNullOrEmpty(model))
            {
                MonitorInfo any = null;
                int count = 0;
                for (int i = 0; i < local.Count; i++)
                {
                    if (!string.Equals(local[i].ModelCode, model, StringComparison.OrdinalIgnoreCase)) continue;
                    count++;
                    any = local[i];
                }
                if (count == 1) return any;
            }
            return null;
        }

        private static string ExtractModelCode(string monitorId)
        {
            if (string.IsNullOrEmpty(monitorId)) return "";
            string[] parts = monitorId.Split('#');
            if (parts.Length >= 2 && parts[1].Length > 0) return parts[1].Trim();
            return "";
        }

        private static JavaScriptSerializer CreateSerializer()
        {
            JavaScriptSerializer serializer = new JavaScriptSerializer();
            serializer.MaxJsonLength = int.MaxValue;
            serializer.RecursionLimit = 100;
            return serializer;
        }
    }
}
