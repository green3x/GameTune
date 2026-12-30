using System;
using System.Windows.Forms;
using Microsoft.Win32;

namespace GameTune
{
    public static class AutostartManager
    {
        private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string ValueName = "GameTune";

        private static string ExpectedCommand
        {
            get { return "\"" + Application.ExecutablePath + "\" --minimized"; }
        }

        public static bool IsEnabled()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, false))
                {
                    if (key == null) return false;
                    string value = key.GetValue(ValueName) as string;
                    return !string.IsNullOrEmpty(value) && string.Equals(value, ExpectedCommand, StringComparison.OrdinalIgnoreCase);
                }
            }
            catch
            {
                return false;
            }
        }

        public static bool SetEnabled(bool enabled)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, true))
                {
                    if (key == null) return false;
                    if (enabled) key.SetValue(ValueName, ExpectedCommand, RegistryValueKind.String);
                    else key.DeleteValue(ValueName, false);
                }
                return true;
            }
            catch (Exception ex)
            {
                SettingsStore.Log("Автозапуск: " + ex.Message);
                return false;
            }
        }
    }
}
