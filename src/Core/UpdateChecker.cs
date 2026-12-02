using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Text.RegularExpressions;

namespace VpnZapretTray
{
    public static class UpdateChecker
    {
        private const string ZapretVersionUrl =
            "https://raw.githubusercontent.com/Flowseal/zapret-discord-youtube/main/.service/version.txt";

        private const string ZapretApiUrl =
            "https://api.github.com/repos/Flowseal/zapret-discord-youtube/releases/latest";

        private const string HappApiUrl =
            "https://api.github.com/repos/Happ-proxy/happ-desktop/releases/latest";

        public static string ZapretLatest = "";
        public static string HappLatest = "";

        public static string GetZapretInstalled(string dir)
        {
            if (string.IsNullOrEmpty(dir)) return "";

            try
            {
                string service = Path.Combine(dir, "service.bat");
                if (File.Exists(service))
                {
                    foreach (string line in File.ReadAllLines(service))
                    {
                        Match m = Regex.Match(line, "LOCAL_VERSION\\s*=\\s*([0-9][0-9.]*)",
                            RegexOptions.IgnoreCase);
                        if (m.Success) return Normalize(m.Groups[1].Value);
                    }
                }
            }
            catch { }

            try
            {
                Match m = Regex.Match(Path.GetFileName(dir.TrimEnd('\\')), "([0-9]+(?:\\.[0-9]+)+)");
                if (m.Success) return Normalize(m.Groups[1].Value);
            }
            catch { }

            return "";
        }

        public static string GetHappInstalled(string path)
        {
            try
            {
                if (string.IsNullOrEmpty(path) || !File.Exists(path)) return "";

                FileVersionInfo info = FileVersionInfo.GetVersionInfo(path);
                string v = info.FileVersion;
                if (string.IsNullOrEmpty(v)) v = info.ProductVersion;
                return Normalize(v);
            }
            catch { return ""; }
        }

        public static string GetV2rayNInstalled(string path)
        {
            try
            {
                if (string.IsNullOrEmpty(path) || !File.Exists(path)) return "";

                FileVersionInfo info = FileVersionInfo.GetVersionInfo(path);
                string v = info.FileVersion;
                if (string.IsNullOrEmpty(v)) v = info.ProductVersion;
                return Normalize(v);
            }
            catch { return ""; }
        }

        public static string CheckZapretLatest()
        {
            string v = TryDownloadText(ZapretVersionUrl);
            if (!string.IsNullOrEmpty(v))
            {
                v = Normalize(Regex.Replace(v, "\\s+", ""));
                if (v.Length > 0)
                {
                    ZapretLatest = v;
                    return v;
                }
            }

            v = TryGithubTag(ZapretApiUrl);
            if (!string.IsNullOrEmpty(v)) ZapretLatest = v;
            return v;
        }

        public static string CheckHappLatest()
        {
            string v = TryGithubTag(HappApiUrl);
            if (!string.IsNullOrEmpty(v)) HappLatest = v;
            return v;
        }

        public static bool IsNewer(string latest, string installed)
        {
            if (string.IsNullOrEmpty(latest) || string.IsNullOrEmpty(installed)) return false;

            int[] a = Numbers(latest);
            int[] b = Numbers(installed);
            int n = Math.Max(a.Length, b.Length);

            for (int i = 0; i < n; i++)
            {
                int x = i < a.Length ? a[i] : 0;
                int y = i < b.Length ? b[i] : 0;
                if (x != y) return x > y;
            }

            return false;
        }

        public static string Normalize(string version)
        {
            if (string.IsNullOrEmpty(version)) return "";

            version = version.Trim();
            if (version.StartsWith("v", StringComparison.OrdinalIgnoreCase))
                version = version.Substring(1);

            string[] parts = version.Split('.');
            if (parts.Length > 3)
                return parts[0] + "." + parts[1] + "." + parts[2];

            return version;
        }

        private static int[] Numbers(string version)
        {
            string[] parts = version.Split('.');
            int[] result = new int[parts.Length];

            for (int i = 0; i < parts.Length; i++)
            {
                int value;
                int.TryParse(parts[i], out value);
                result[i] = value;
            }

            return result;
        }

        private static string TryGithubTag(string url)
        {
            string json = TryDownloadText(url);
            if (string.IsNullOrEmpty(json)) return "";

            Match m = Regex.Match(json, "\"tag_name\"\\s*:\\s*\"([^\"]+)\"");
            return m.Success ? Normalize(m.Groups[1].Value) : "";
        }

        private static string TryDownloadText(string url)
        {
            try
            {
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;

                HttpWebRequest request = (HttpWebRequest)WebRequest.Create(url);
                request.UserAgent = "ApexGate/1.9.1";
                request.Timeout = 10000;
                request.ReadWriteTimeout = 10000;
                request.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;

                using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
                using (StreamReader reader = new StreamReader(response.GetResponseStream()))
                {
                    return reader.ReadToEnd().Trim();
                }
            }
            catch (Exception ex)
            {
                Log.Warn("Проверка обновлений " + url + ": " + ex.Message);
                return "";
            }
        }
    }
}
