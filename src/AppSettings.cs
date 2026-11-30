using System;
using System.IO;

namespace QrScan
{
    internal sealed class AppSettings
    {
        public string Hotkey = "Ctrl+Shift+Q";
        public bool AutoCopy = true;
        public bool FirstRunTipShown = false;

        private static string FilePath
        {
            get
            {
                string dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "QrScan");
                return Path.Combine(dir, "settings.ini");
            }
        }

        public static AppSettings Load()
        {
            AppSettings settings = new AppSettings();
            try
            {
                if (!File.Exists(FilePath))
                    return settings;

                string[] lines = File.ReadAllLines(FilePath);
                foreach (string line in lines)
                {
                    int eq = line.IndexOf('=');
                    if (eq <= 0)
                        continue;

                    string key = line.Substring(0, eq).Trim().ToLowerInvariant();
                    string value = line.Substring(eq + 1).Trim();

                    if (key == "hotkey" && value.Length > 0)
                        settings.Hotkey = value;
                    else if (key == "autocopy")
                        settings.AutoCopy = value == "1" || value.Equals("true", StringComparison.OrdinalIgnoreCase);
                    else if (key == "firstruntip")
                        settings.FirstRunTipShown = value == "1" || value.Equals("true", StringComparison.OrdinalIgnoreCase);
                }
            }
            catch
            {
                // Повреждённый файл настроек не должен мешать запуску.
            }
            return settings;
        }

        public void Save()
        {
            try
            {
                string dir = Path.GetDirectoryName(FilePath);
                Directory.CreateDirectory(dir);
                File.WriteAllLines(FilePath, new string[]
                {
                    "hotkey=" + Hotkey,
                    "autocopy=" + (AutoCopy ? "1" : "0"),
                    "firstruntip=" + (FirstRunTipShown ? "1" : "0")
                });
            }
            catch
            {
                // Настройки не критичны для работы.
            }
        }
    }
}
