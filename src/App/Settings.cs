using System;
using System.Globalization;
using System.IO;

namespace VpnZapretTray
{
    public class Settings
    {
        public string ZapretPath = "";
        public string Strategy = "";
        public string HappPath = "";
        public string V2rayNPath = "";
        public string V2rayNExpectedIp = "93.115.27.127";
        public int LastMode = 0;
        public bool AutoConnectHapp = true;
        public bool StartMinimized = false;
        public bool HideHappWindow = true;
        public float TextScale = 1f;
        public float WindowOpacity = 0.95f;

        public static string DataDir
        {
            get
            {
                string dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "ApexGate");

                string oldDir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "VpnZapretTray");

                try { Directory.CreateDirectory(dir); } catch { }

                try
                {
                    if (Directory.Exists(oldDir))
                    {
                        string oldSettings = Path.Combine(oldDir, "settings.ini");
                        string newSettings = Path.Combine(dir, "settings.ini");

                        if (!File.Exists(newSettings) && File.Exists(oldSettings))
                            File.Copy(oldSettings, newSettings, false);

                        string oldLog = Path.Combine(oldDir, "app.log");
                        string newLog = Path.Combine(dir, "app.log");

                        if (!File.Exists(newLog) && File.Exists(oldLog))
                            File.Copy(oldLog, newLog, false);
                    }
                }
                catch { }

                return dir;
            }
        }

        public static string FilePath
        {
            get { return Path.Combine(DataDir, "settings.ini"); }
        }

        public static Settings Load()
        {
            Settings s = new Settings();

            try
            {
                if (File.Exists(FilePath))
                {
                    foreach (string raw in File.ReadAllLines(FilePath))
                    {
                        string line = raw.Trim();
                        if (line.Length == 0 || line.StartsWith("#") || line.StartsWith(";")) continue;

                        int i = line.IndexOf('=');
                        if (i <= 0) continue;

                        string key = line.Substring(0, i).Trim();
                        string val = line.Substring(i + 1).Trim();

                        if (key.Equals("ZapretPath", StringComparison.OrdinalIgnoreCase)) s.ZapretPath = val;
                        else if (key.Equals("Strategy", StringComparison.OrdinalIgnoreCase)) s.Strategy = val;
                        else if (key.Equals("HappPath", StringComparison.OrdinalIgnoreCase)) s.HappPath = val;
                        else if (key.Equals("V2rayNPath", StringComparison.OrdinalIgnoreCase)) s.V2rayNPath = val;
                        else if (key.Equals("V2rayNExpectedIp", StringComparison.OrdinalIgnoreCase)) s.V2rayNExpectedIp = val;
                        else if (key.Equals("LastMode", StringComparison.OrdinalIgnoreCase))
                        {
                            int mode;
                            if (int.TryParse(val, out mode) && mode >= 0 && mode <= 3)
                                s.LastMode = mode;
                        }
                        else if (key.Equals("AutoConnectHapp", StringComparison.OrdinalIgnoreCase)) s.AutoConnectHapp = val == "1";
                        else if (key.Equals("StartMinimized", StringComparison.OrdinalIgnoreCase)) s.StartMinimized = val == "1";
                        else if (key.Equals("HideHappWindow", StringComparison.OrdinalIgnoreCase)) s.HideHappWindow = val == "1";
                        else if (key.Equals("TextScale", StringComparison.OrdinalIgnoreCase))
                        {
                            float scale;
                            if (float.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out scale) &&
                                scale >= 0.85f && scale <= 1.3f)
                                s.TextScale = scale;
                        }
                        else if (key.Equals("Opacity", StringComparison.OrdinalIgnoreCase))
                        {
                            float opacity;
                            if (float.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out opacity) &&
                                opacity >= 0.75f && opacity <= 1f)
                                s.WindowOpacity = opacity;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Warn("Не удалось прочитать settings.ini: " + ex.Message);
            }

            if (string.IsNullOrEmpty(s.ZapretPath)) s.ZapretPath = Detect.ZapretDir();
            if (string.IsNullOrEmpty(s.HappPath)) s.HappPath = Detect.HappExe();
            if (string.IsNullOrEmpty(s.V2rayNPath)) s.V2rayNPath = Detect.V2rayNExe();
            if (string.IsNullOrEmpty(s.V2rayNExpectedIp)) s.V2rayNExpectedIp = "93.115.27.127";

            return s;
        }

        public void Save()
        {
            try
            {
                using (StreamWriter w = new StreamWriter(FilePath, false, System.Text.Encoding.UTF8))
                {
                    w.WriteLine("# VPN / Запрет — настройки");
                    w.WriteLine("ZapretPath=" + ZapretPath);
                    w.WriteLine("Strategy=" + Strategy);
                    w.WriteLine("HappPath=" + HappPath);
                    w.WriteLine("V2rayNPath=" + V2rayNPath);
                    w.WriteLine("V2rayNExpectedIp=" + V2rayNExpectedIp);
                    w.WriteLine("LastMode=" + LastMode);
                    w.WriteLine("AutoConnectHapp=" + (AutoConnectHapp ? "1" : "0"));
                    w.WriteLine("StartMinimized=" + (StartMinimized ? "1" : "0"));
                    w.WriteLine("HideHappWindow=" + (HideHappWindow ? "1" : "0"));
                    w.WriteLine("TextScale=" + TextScale.ToString("0.##", CultureInfo.InvariantCulture));
                    w.WriteLine("Opacity=" + WindowOpacity.ToString("0.##", CultureInfo.InvariantCulture));
                }
            }
            catch (Exception ex)
            {
                Log.Error("Не удалось сохранить settings.ini", ex);
            }
        }
    }
}
