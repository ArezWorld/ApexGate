using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using Microsoft.Win32;

namespace VpnZapretTray
{
    public class ZapretManager
    {
        public const string ServiceName = "zapret";
        private readonly Settings _settings;

        public ZapretManager(Settings settings)
        {
            _settings = settings;
        }

        public string Dir
        {
            get
            {
                string p = _settings.ZapretPath;
                if (string.IsNullOrEmpty(p)) return null;
                p = p.Trim().Trim('"');

                if (Directory.Exists(p))
                {
                    string trimmed = p.TrimEnd('\\');
                    if (string.Equals(Path.GetFileName(trimmed), "bin", StringComparison.OrdinalIgnoreCase) &&
                        File.Exists(Path.Combine(trimmed, "winws.exe")))
                    {
                        return Path.GetDirectoryName(trimmed);
                    }
                    return trimmed;
                }

                if (File.Exists(p))
                {
                    string name = Path.GetFileName(p).ToLowerInvariant();
                    string dir = Path.GetDirectoryName(p);
                    if (name == "winws.exe")
                    {
                        dir = Path.GetDirectoryName(dir);
                    }
                    return dir.TrimEnd('\\');
                }

                return p.TrimEnd('\\');
            }
        }

        public string ServiceBatPath
        {
            get
            {
                string dir = Dir;
                if (dir == null) return null;
                return Path.Combine(dir, "service.bat");
            }
        }

        public string WinwsPath
        {
            get
            {
                string dir = Dir;
                if (dir == null) return null;
                return Path.Combine(Path.Combine(dir, "bin"), "winws.exe");
            }
        }

        public bool IsInstalled
        {
            get { return ServiceApi.Exists(ServiceName); }
        }

        public bool IsRunning
        {
            get { return ServiceApi.IsRunning(ServiceName); }
        }

        public bool IsValid
        {
            get
            {
                string dir = Dir;
                return dir != null && Directory.Exists(dir)
                    && File.Exists(WinwsPath)
                    && File.Exists(ServiceBatPath);
            }
        }

        public List<string> ListStrategies()
        {
            List<string> files = new List<string>();
            string dir = Dir;
            if (dir == null || !Directory.Exists(dir)) return files;

            try
            {
                foreach (string f in Directory.GetFiles(dir, "*.bat"))
                {
                    string name = Path.GetFileName(f);
                    if (name.StartsWith("service", StringComparison.OrdinalIgnoreCase)) continue;
                    files.Add(name);
                }
            }
            catch (Exception ex)
            {
                Log.Warn("Не удалось прочитать список стратегий: " + ex.Message);
            }

            files.Sort(delegate(string a, string b)
            {
                return string.Compare(PadKey(a), PadKey(b), StringComparison.InvariantCultureIgnoreCase);
            });

            return files;
        }

        private static string PadKey(string name)
        {
            return Regex.Replace(name, "[0-9]+", delegate(Match m) { return m.Value.PadLeft(8, '0'); });
        }

        public string ResolveStrategy()
        {
            string dir = Dir;
            if (dir == null || !Directory.Exists(dir)) return null;

            string name = _settings.Strategy;
            if (string.IsNullOrEmpty(name)) return null;

            name = name.Trim().Trim('"');

            string direct = Path.IsPathRooted(name) ? name : Path.Combine(dir, name);
            if (File.Exists(direct)) return direct;

            if (File.Exists(direct + ".bat")) return direct + ".bat";

            string noExt = Path.GetFileNameWithoutExtension(name);
            foreach (string f in ListStrategies())
            {
                if (string.Equals(Path.GetFileNameWithoutExtension(f), noExt, StringComparison.OrdinalIgnoreCase))
                    return Path.Combine(dir, f);
            }

            return null;
        }

        public static string ReadInstalledStrategy()
        {
            try
            {
                using (RegistryKey k = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\zapret"))
                {
                    if (k == null) return null;
                    return k.GetValue("zapret-discord-youtube") as string;
                }
            }
            catch { return null; }
        }

        public static string DefaultStrategy(string dir)
        {
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return "";
            if (File.Exists(Path.Combine(dir, "general.bat"))) return "general.bat";
            try
            {
                string[] files = Directory.GetFiles(dir, "*.bat");
                foreach (string f in files)
                {
                    if (!Path.GetFileName(f).StartsWith("service", StringComparison.OrdinalIgnoreCase))
                        return Path.GetFileName(f);
                }
            }
            catch { }
            return "";
        }

        public void EnsureStrategy()
        {
            string dir = Dir;
            if (string.IsNullOrEmpty(_settings.Strategy) || ResolveStrategy() == null)
            {
                string installed = ReadInstalledStrategy();
                if (!string.IsNullOrEmpty(installed))
                {
                    string candidate = installed.EndsWith(".bat", StringComparison.OrdinalIgnoreCase) ? installed : installed + ".bat";
                    if (File.Exists(Path.Combine(dir ?? "", candidate))) _settings.Strategy = candidate;
                }
            }

            if (string.IsNullOrEmpty(_settings.Strategy) || ResolveStrategy() == null)
            {
                _settings.Strategy = DefaultStrategy(dir);
            }
        }

        public void Enable()
        {
            string dir = Dir;
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir))
                throw new Exception("Папка запрета не найдена. Укажите путь в настройках.");
            if (!File.Exists(WinwsPath))
                throw new Exception("Не найден winws.exe по пути:\n" + WinwsPath + "\nУкажите папку zapret в настройках.");

            string strategyFile = ResolveStrategy();
            if (strategyFile == null)
                throw new Exception("Не выбрана стратегия запрета. Выберите её в настройках.");

            string args = BuildArgs(strategyFile, dir);
            Log.Info("Включение запрета. Стратегия: " + Path.GetFileName(strategyFile));
            Log.Info("Аргументы winws: " + args);

            Disable();
            EnableTcpTimestamps();

            string binPath = Quote(WinwsPath);
            if (!string.IsNullOrEmpty(args)) binPath += " " + args;

            ServiceApi.Create(ServiceName, "zapret", binPath, "Zapret DPI bypass software");

            try
            {
                using (RegistryKey k = Registry.LocalMachine.OpenSubKey(
                    @"SYSTEM\CurrentControlSet\Services\zapret", true))
                {
                    if (k != null)
                    {
                        k.SetValue("zapret-discord-youtube",
                            Path.GetFileNameWithoutExtension(strategyFile),
                            RegistryValueKind.String);
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Warn("Не удалось записать имя стратегии в реестр: " + ex.Message);
            }

            ServiceApi.Start(ServiceName, 15000);
            Thread.Sleep(1200);

            if (!ServiceApi.IsRunning(ServiceName))
            {
                try { ServiceApi.StopAndDelete(ServiceName, 5000); } catch { }
                throw new Exception(
                    "Служба zapret создана, но не запустилась.\n" +
                    "Проверьте, что путь к папке правильный и стратегия рабочая.\n" +
                    "Лог: " + Log.LogFile);
            }

            Log.Info("Запрет включён.");
        }

        public void Disable()
        {
            Log.Info("Выключение запрета.");

            try { ServiceApi.StopAndDelete(ServiceName, 8000); }
            catch (Exception ex) { Log.Warn("Удаление службы zapret: " + ex.Message); }

            KillProcesses("winws");

            System.Threading.Thread.Sleep(500);

            try { ServiceApi.StopAndDelete("WinDivert", 5000); }
            catch (Exception ex) { Log.Warn("Удаление службы WinDivert: " + ex.Message); }

            try { ServiceApi.StopAndDelete("WinDivert14", 5000); }
            catch (Exception ex) { Log.Warn("Удаление службы WinDivert14: " + ex.Message); }

            KillProcesses("winws");
        }

        public string GetStatusText()
        {
            if (IsRunning) return "работает";
            if (IsInstalled) return "служба установлена, но остановлена";
            return "выключен";
        }

        private static void KillProcesses(string name)
        {
            try
            {
                foreach (Process p in Process.GetProcessesByName(name))
                {
                    try
                    {
                        if (!p.HasExited)
                        {
                            p.Kill();
                            p.WaitForExit(3000);
                        }
                    }
                    catch { }
                    finally { p.Dispose(); }
                }
            }
            catch { }
        }

        private static void EnableTcpTimestamps()
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo("netsh.exe",
                    "interface tcp set global timestamps=enabled");
                psi.CreateNoWindow = true;
                psi.UseShellExecute = false;
                psi.WindowStyle = ProcessWindowStyle.Hidden;
                using (Process p = Process.Start(psi))
                {
                    p.WaitForExit(4000);
                }
            }
            catch { }
        }

        public static string BuildArgs(string batPath, string dir)
        {
            string text = File.ReadAllText(batPath);

            string[] raw = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            List<string> logical = new List<string>();
            StringBuilder current = new StringBuilder();

            foreach (string line in raw)
            {
                string t = line.TrimEnd();
                if (t.EndsWith("^"))
                {
                    current.Append(t.Substring(0, t.Length - 1));
                    current.Append(' ');
                }
                else
                {
                    current.Append(t);
                    logical.Add(current.ToString());
                    current.Length = 0;
                }
            }
            if (current.Length > 0) logical.Add(current.ToString());

            string tail = null;
            foreach (string line in logical)
            {
                int i = line.IndexOf("winws.exe", StringComparison.OrdinalIgnoreCase);
                if (i >= 0)
                {
                    int end = i + "winws.exe".Length;
                    // В .bat путь записан как "%BIN%winws.exe" — закрывающую кавычку тоже убираем.
                    if (end < line.Length && line[end] == '"') end++;
                    tail = line.Substring(end);
                    break;
                }
            }

            if (tail == null)
                throw new Exception("В файле стратегии не найдена команда запуска winws.exe: " + Path.GetFileName(batPath));

            tail = Replace(tail, "%BIN%", Path.Combine(dir, "bin") + "\\");
            tail = Replace(tail, "%LISTS%", Path.Combine(dir, "lists") + "\\");
            tail = Replace(tail, "%~dp0", dir + "\\");

            string gameTcp;
            string gameUdp;
            ReadGameFilter(dir, out gameTcp, out gameUdp);
            tail = Replace(tail, "%GameFilterTCP%", gameTcp);
            tail = Replace(tail, "%GameFilterUDP%", gameUdp);
            tail = Replace(tail, "%GameFilter%", gameTcp);

            tail = Regex.Replace(tail, "%[^%\\s]+%", "");
            tail = UnescapeCarets(tail);

            List<string> tokens = Tokenize(tail);
            StringBuilder sb = new StringBuilder();

            foreach (string token in tokens)
            {
                string norm = NormalizeToken(token, dir);
                if (norm.Length == 0) continue;
                if (sb.Length > 0) sb.Append(' ');
                sb.Append(norm);
            }

            return sb.ToString();
        }

        private static void ReadGameFilter(string dir, out string tcp, out string udp)
        {
            // Значения по умолчанию как в service.bat (:game_switch_status)
            tcp = "12";
            udp = "12";

            try
            {
                string flag = Path.Combine(Path.Combine(dir, "utils"), "game_filter.enabled");
                if (!File.Exists(flag)) return;

                string mode = "disabled";
                string tcpRange = "1024-65535";
                string udpRange = "1024-65535";

                foreach (string line in File.ReadAllLines(flag))
                {
                    int i = line.IndexOf('=');
                    if (i <= 0) continue;

                    string key = line.Substring(0, i).Trim().ToLowerInvariant();
                    string value = line.Substring(i + 1).Trim();

                    if (key == "mode") mode = value.ToLowerInvariant();
                    else if (key == "tcp" && value.Length > 0) tcpRange = value;
                    else if (key == "udp" && value.Length > 0) udpRange = value;
                }

                if (mode == "all")
                {
                    tcp = tcpRange;
                    udp = udpRange;
                }
                else if (mode == "tcp")
                {
                    tcp = tcpRange;
                }
                else if (mode == "udp")
                {
                    udp = udpRange;
                }
            }
            catch { }
        }

        private static string Replace(string input, string from, string to)
        {
            int index = 0;
            StringBuilder sb = new StringBuilder();
            while (true)
            {
                int i = input.IndexOf(from, index, StringComparison.OrdinalIgnoreCase);
                if (i < 0)
                {
                    sb.Append(input.Substring(index));
                    break;
                }
                sb.Append(input.Substring(index, i - index));
                sb.Append(to);
                index = i + from.Length;
            }
            return sb.ToString();
        }

        // В .bat символы экранируются ^: например, --dpi-desync-fake-tls=^!
        // означает пустой fake TLS и в winws должно уйти просто "!". Официальный
        // service.bat делает то же самое.
        private static string UnescapeCarets(string s)
        {
            StringBuilder sb = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                if (s[i] == '^' && i + 1 < s.Length)
                {
                    sb.Append(s[i + 1]);
                    i++;
                }
                else
                {
                    sb.Append(s[i]);
                }
            }
            return sb.ToString();
        }

        private static List<string> Tokenize(string s)
        {
            List<string> list = new List<string>();
            StringBuilder sb = new StringBuilder();
            bool quoted = false;

            foreach (char c in s)
            {
                if (c == '"')
                {
                    quoted = !quoted;
                    sb.Append(c);
                    continue;
                }
                if (!quoted && (c == ' ' || c == '\t'))
                {
                    if (sb.Length > 0)
                    {
                        list.Add(sb.ToString());
                        sb.Length = 0;
                    }
                    continue;
                }
                sb.Append(c);
            }

            if (sb.Length > 0) list.Add(sb.ToString());
            return list;
        }

        private static string NormalizeToken(string token, string dir)
        {
            if (token.Length == 0) return token;
            if (token == "^") return "";

            string prefix = "";
            string value = token;

            int eq = token.IndexOf('=');
            if (eq > 0 && token.StartsWith("--"))
            {
                prefix = token.Substring(0, eq + 1);
                value = token.Substring(eq + 1);
            }

            bool quoted = value.Length >= 2 && value[0] == '"' && value[value.Length - 1] == '"';
            string inner = quoted ? value.Substring(1, value.Length - 2) : value;
            if (inner.Length == 0) return token;

            bool looksLikePath = inner.IndexOf('\\') >= 0 || inner.IndexOf('/') >= 0;
            if (looksLikePath && inner.IndexOf(':') < 0)
            {
                try
                {
                    inner = Path.GetFullPath(Path.Combine(dir, inner));
                    quoted = true;
                }
                catch { }
            }

            return prefix + (quoted ? Quote(inner) : inner);
        }

        private static string Quote(string s)
        {
            return "\"" + s + "\"";
        }
    }
}
