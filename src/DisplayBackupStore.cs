using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;

namespace GameTune
{
    public class DisplayBackup
    {
        public Dictionary<string, int[]> Ramps = new Dictionary<string, int[]>(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, int> Dvc = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Keeps a copy of the original gamma ramps / Digital Vibrance levels and a session marker.
    /// If the application was terminated abnormally, the next start restores these baselines
    /// instead of treating the leftover effect as the normal display state.
    /// </summary>
    public static class DisplayBackupStore
    {
        private static readonly JavaScriptSerializer Serializer = new JavaScriptSerializer();

        public static string BackupPath
        {
            get { return Path.Combine(SettingsStore.DataDirectory, "display-baseline.json"); }
        }

        public static string SessionLockPath
        {
            get { return Path.Combine(SettingsStore.DataDirectory, "session.lock"); }
        }

        public static bool HasDirtySession()
        {
            try { return File.Exists(SessionLockPath); }
            catch { return false; }
        }

        public static void MarkSessionActive()
        {
            try
            {
                Directory.CreateDirectory(SettingsStore.DataDirectory);
                File.WriteAllText(SessionLockPath, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"), Encoding.UTF8);
            }
            catch (Exception ex)
            {
                SettingsStore.Log("Не удалось создать маркер сессии: " + ex.Message);
            }
        }

        public static void ClearSessionActive()
        {
            try { if (File.Exists(SessionLockPath)) File.Delete(SessionLockPath); }
            catch (Exception ex) { SettingsStore.Log("Не удалось удалить маркер сессии: " + ex.Message); }
        }

        public static DisplayBackup Load()
        {
            try
            {
                if (!File.Exists(BackupPath)) return null;
                string json = File.ReadAllText(BackupPath, Encoding.UTF8);
                if (string.IsNullOrWhiteSpace(json)) return null;
                DisplayBackup backup = Serializer.Deserialize<DisplayBackup>(json);
                if (backup == null) return null;
                if (backup.Ramps == null) backup.Ramps = new Dictionary<string, int[]>(StringComparer.OrdinalIgnoreCase);
                if (backup.Dvc == null) backup.Dvc = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                return backup;
            }
            catch (Exception ex)
            {
                SettingsStore.Log("Не удалось прочитать резервную копию настроек дисплея: " + ex.Message);
                return null;
            }
        }

        public static bool Save(DisplayBackup backup)
        {
            if (backup == null) return false;
            try
            {
                Directory.CreateDirectory(SettingsStore.DataDirectory);
                string json = Serializer.Serialize(backup);
                string temp = BackupPath + ".tmp";
                File.WriteAllText(temp, json, new UTF8Encoding(false));
                if (File.Exists(BackupPath))
                {
                    try { File.Replace(temp, BackupPath, null); }
                    catch { File.Copy(temp, BackupPath, true); File.Delete(temp); }
                }
                else
                {
                    File.Move(temp, BackupPath);
                }
                return true;
            }
            catch (Exception ex)
            {
                SettingsStore.Log("Не удалось сохранить резервную копию настроек дисплея: " + ex.Message);
                return false;
            }
        }
    }
}
