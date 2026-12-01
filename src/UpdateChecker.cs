using System;
using System.Globalization;
using System.IO;
using System.Net;
using System.Text;

namespace QrScan
{
    /// <summary>Сведения о последнем релизе на GitHub.</summary>
    internal sealed class UpdateInfo
    {
        public string Version;
        public string Url;
    }

    /// <summary>Проверка новых версий через GitHub Releases.</summary>
    internal static class UpdateChecker
    {
        private const string ApiUrl = "https://api.github.com/repos/MegeProgramist/Qr-Scanner";
        private const string RepoUrl = "https://github.com/MegeProgramist/Qr-Scanner";

        public static string CurrentVersion
        {
            get { return VersionInfo.Current; }
        }

        /// <summary>Запрашивает последний релиз. Возвращает false и текст ошибки при сбое.</summary>
        public static bool TryGetLatest(out UpdateInfo info, out string error)
        {
            info = null;
            error = null;
            try
            {
                // GitHub API отвечает только по TLS 1.2, а в старых версиях .NET он выключен.
                try { ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072; }
                catch { }

                HttpWebRequest request = (HttpWebRequest)WebRequest.Create(ApiUrl + "/releases/latest");
                request.UserAgent = "QrScan/" + CurrentVersion;
                request.Accept = "application/vnd.github+json";
                request.Timeout = 10000;
                request.ReadWriteTimeout = 10000;

                using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
                using (Stream stream = response.GetResponseStream())
                using (StreamReader reader = new StreamReader(stream, Encoding.UTF8))
                {
                    string json = reader.ReadToEnd();

                    string tag = ExtractValue(json, "tag_name");
                    if (tag == null)
                    {
                        error = "В ответе GitHub нет номера версии.";
                        return false;
                    }

                    tag = tag.Trim();
                    if (tag.StartsWith("v", StringComparison.OrdinalIgnoreCase))
                        tag = tag.Substring(1);

                    string page = ExtractValue(json, "html_url");

                    info = new UpdateInfo();
                    info.Version = tag;
                    info.Url = string.IsNullOrEmpty(page)
                        ? RepoUrl + "/releases/tag/" + tag
                        : page;
                    return true;
                }
            }
            catch (WebException ex)
            {
                HttpWebResponse response = ex.Response as HttpWebResponse;
                if (response != null && response.StatusCode == HttpStatusCode.NotFound)
                    error = "На GitHub пока нет ни одного релиза.";
                else
                    error = "Нет связи с GitHub. " + ex.Message;
                return false;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        /// <summary>Сравнивает версии вида 1.3. Возвращает true, если candidate новее current.</summary>
        public static bool IsNewer(string candidate, string current)
        {
            int[] a = ParseVersion(candidate);
            if (a == null)
                return false;

            int[] b = ParseVersion(current);
            if (b == null)
                return true;

            if (a[0] != b[0])
                return a[0] > b[0];
            return a[1] > b[1];
        }

        private static int[] ParseVersion(string version)
        {
            if (string.IsNullOrEmpty(version))
                return null;

            string[] parts = version.Trim().TrimStart('v', 'V').Split('.');
            if (parts.Length < 2)
                return null;

            int major;
            int minor;
            if (!int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out major))
                return null;
            if (!int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out minor))
                return null;

            return new int[] { major, minor };
        }

        /// <summary>Достаёт строковое значение поля из плоского JSON без внешних библиотек.</summary>
        private static string ExtractValue(string json, string name)
        {
            string key = "\"" + name + "\"";
            int pos = json.IndexOf(key, StringComparison.Ordinal);
            if (pos < 0)
                return null;

            int colon = json.IndexOf(':', pos + key.Length);
            if (colon < 0)
                return null;

            int start = colon + 1;
            while (start < json.Length && char.IsWhiteSpace(json[start]))
                start++;
            if (start >= json.Length || json[start] != '"')
                return null;

            start++;
            StringBuilder value = new StringBuilder();
            for (int i = start; i < json.Length; i++)
            {
                char c = json[i];
                if (c == '\\' && i + 1 < json.Length)
                {
                    value.Append(json[++i]);
                    continue;
                }
                if (c == '"')
                    break;
                value.Append(c);
            }
            return value.ToString();
        }
    }
}
