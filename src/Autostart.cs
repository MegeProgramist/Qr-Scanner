using System;
using System.Windows.Forms;
using Microsoft.Win32;

namespace QrScan
{
    /// <summary>Автозапуск при входе в Windows через раздел Run текущего пользователя.</summary>
    internal static class Autostart
    {
        private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string ValueName = "QrScan";

        /// <summary>Включён ли автозапуск именно для этого файла программы.</summary>
        public static bool IsEnabled()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, false))
                {
                    if (key == null)
                        return false;

                    string value = key.GetValue(ValueName, null) as string;
                    if (string.IsNullOrEmpty(value))
                        return false;

                    return string.Equals(
                        Unquote(value), Application.ExecutablePath, StringComparison.OrdinalIgnoreCase);
                }
            }
            catch
            {
                return false;
            }
        }

        /// <summary>Включает или выключает автозапуск. Возвращает false и текст ошибки при сбое.</summary>
        public static bool SetEnabled(bool enabled, out string error)
        {
            error = null;
            try
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKeyPath))
                {
                    if (key == null)
                    {
                        error = "Не удалось открыть раздел автозапуска в реестре.";
                        return false;
                    }

                    if (enabled)
                    {
                        key.SetValue(ValueName,
                            "\"" + Application.ExecutablePath + "\"",
                            RegistryValueKind.String);
                    }
                    else
                    {
                        key.DeleteValue(ValueName, false);
                    }
                }
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        private static string Unquote(string value)
        {
            string trimmed = value.Trim();
            if (trimmed.Length >= 2 && trimmed[0] == '"' && trimmed[trimmed.Length - 1] == '"')
                return trimmed.Substring(1, trimmed.Length - 2);
            return trimmed;
        }
    }
}
