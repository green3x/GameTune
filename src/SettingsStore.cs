using System;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;

namespace GameTune
{
    public static class SettingsStore
    {
        private static readonly JavaScriptSerializer Serializer = new JavaScriptSerializer();

        public static string DataDirectory
        {
            get
            {
                string overrideDir = Environment.GetEnvironmentVariable("GAMETUNE_DATA_DIR");
                if (!string.IsNullOrEmpty(overrideDir)) return overrideDir;
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "GamePictureTuner");
            }
        }

        public static string SettingsPath
        {
            get { return Path.Combine(DataDirectory, "settings.json"); }
        }

        public static string LogPath
        {
            get { return Path.Combine(DataDirectory, "app.log"); }
        }

        public static AppSettings Load()
        {
            try
            {
                if (!File.Exists(SettingsPath)) return null;
                string json = File.ReadAllText(SettingsPath, Encoding.UTF8);
                if (string.IsNullOrWhiteSpace(json)) return null;
                AppSettings settings = Serializer.Deserialize<AppSettings>(json);
                if (settings == null) return null;
                settings.Normalize();
                return settings;
            }
            catch (Exception ex)
            {
                Log("Не удалось прочитать настройки: " + ex.Message);
                try
                {
                    string backup = SettingsPath + ".broken-" + DateTime.Now.ToString("yyyyMMdd-HHmmss");
                    if (File.Exists(SettingsPath)) File.Copy(SettingsPath, backup, true);
                }
                catch { }
                return null;
            }
        }

        public static bool Save(AppSettings settings)
        {
            try
            {
                Directory.CreateDirectory(DataDirectory);
                string json = Serializer.Serialize(settings);
                string temp = SettingsPath + ".tmp";
                File.WriteAllText(temp, json, new UTF8Encoding(false));
                if (File.Exists(SettingsPath))
                {
                    try { File.Replace(temp, SettingsPath, null); }
                    catch { File.Copy(temp, SettingsPath, true); File.Delete(temp); }
                }
                else
                {
                    File.Move(temp, SettingsPath);
                }
                return true;
            }
            catch (Exception ex)
            {
                Log("Не удалось сохранить настройки: " + ex.Message);
                return false;
            }
        }

        public static void Log(string message)
        {
            try
            {
                Directory.CreateDirectory(DataDirectory);
                File.AppendAllText(LogPath, "[" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "] " + message + Environment.NewLine, Encoding.UTF8);
            }
            catch { }
        }
    }
}
