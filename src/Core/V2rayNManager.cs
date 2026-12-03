using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace VpnZapretTray
{
    /// <summary>
    /// Управление v2rayN: запуск от имени ApexGate (уже elevated), ожидание TUN xray_tun,
    /// проверка SOCKS 10808 и выходного IP, аккуратное закрытие процесса.
    /// Профиль v2rayN не меняется; при необходимости включается только флаг EnableTun.
    /// </summary>
    public class V2rayNManager
    {
        private const string ProcessName = "v2rayN";
        private const string TunName = "xray_tun";
        private const int SocksPort = 10808;

        private readonly Settings _settings;
        private string _lastExitIp = "";
        private int _ipChecking;
        private DateTime _lastIpAttempt = DateTime.MinValue;

        public V2rayNManager(Settings settings)
        {
            _settings = settings;
        }

        public string ResolvePath()
        {
            string p = _settings.V2rayNPath;
            if (string.IsNullOrEmpty(p)) return null;

            p = p.Trim().Trim('"');

            if (Directory.Exists(p))
            {
                string exe = Path.Combine(p, "v2rayN.exe");
                if (File.Exists(exe)) return exe;
            }

            return p;
        }

        public string Dir
        {
            get
            {
                string path = ResolvePath();
                if (string.IsNullOrEmpty(path)) return null;

                try { return Path.GetDirectoryName(path); }
                catch { return null; }
            }
        }

        public string Version
        {
            get { return UpdateChecker.GetV2rayNInstalled(ResolvePath()); }
        }

        public string LastExitIp
        {
            get { return _lastExitIp; }
        }

        /// <summary>
        /// Ленивая проверка IP для уже запущенного v2rayN (не блокирует UI).
        /// </summary>
        public void RefreshExitIpAsync()
        {
            if (!string.IsNullOrEmpty(_lastExitIp)) return;

            DateTime now = DateTime.UtcNow;
            if ((now - _lastIpAttempt).TotalSeconds < 30.0) return;

            if (Interlocked.CompareExchange(ref _ipChecking, 1, 0) != 0) return;
            _lastIpAttempt = now;

            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    string ip = GetExitIp();
                    if (!string.IsNullOrEmpty(ip)) _lastExitIp = ip;
                }
                finally
                {
                    Interlocked.Exchange(ref _ipChecking, 0);
                }
            });
        }

        public bool IsRunning()
        {
            try
            {
                Process[] ps = Process.GetProcessesByName(ProcessName);
                bool result = ps.Length > 0;
                foreach (Process p in ps) p.Dispose();
                return result;
            }
            catch { return false; }
        }

        /// <summary>
        /// TUN поднят, только если есть адаптер xray_tun с рабочим IP и слушается SOCKS.
        /// </summary>
        public bool IsTunUp()
        {
            return IsRunning() && HasXrayTunAdapter() && IsSocksListening();
        }

        public string GetStatusText()
        {
            if (IsRunning() && IsTunUp()) return "подключён";
            if (IsRunning()) return "запущен, подключения нет";
            return "закрыт";
        }

        /// <summary>
        /// Открывает окно v2rayN без переключения режима и без скрытия в трей.
        /// </summary>
        public void OpenOnly()
        {
            string path = ResolvePath();
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
                throw new Exception("Не найден v2rayN.exe. Укажите путь в «Компонентах».");

            if (IsRunning())
            {
                ShowRunningWindows();
                return;
            }

            Log.Info("v2rayN: открытие приложения: " + path);

            ProcessStartInfo psi = new ProcessStartInfo(path);
            psi.WorkingDirectory = Path.GetDirectoryName(path);
            psi.UseShellExecute = true;
            Process.Start(psi);
        }

        private static void ShowRunningWindows()
        {
            foreach (Process p in Process.GetProcessesByName(ProcessName))
            {
                try
                {
                    for (int i = 0; i < 20; i++)
                    {
                        p.Refresh();
                        IntPtr handle = p.MainWindowHandle;
                        if (handle != IntPtr.Zero)
                        {
                            Native.ShowWindow(handle, Native.SW_RESTORE);
                            Native.SetForegroundWindow(handle);
                            break;
                        }
                        Thread.Sleep(150);
                    }
                }
                catch { }
                finally { p.Dispose(); }
            }
        }

        /// <summary>
        /// ApexGate запущен elevated, поэтому дочерний v2rayN тоже получит права администратора
        /// и не отключит TUN. Если v2rayN уже запущен без TUN — перезапускаем его.
        /// </summary>
        public void Start()
        {
            string path = ResolvePath();
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
                throw new Exception("Не найден v2rayN.exe. Укажите путь в «Компонентах».");

            if (IsRunning())
            {
                if (IsTunUp())
                {
                    HideRunningWindows();
                    return;
                }

                Log.Info("v2rayN: процесс есть, но TUN не поднят — перезапуск");
                Stop();
            }

            WaitTunGone(3000);
            EnsureTunEnabled();

            Log.Info("v2rayN: запуск " + path);

            ProcessStartInfo psi = new ProcessStartInfo(path);
            psi.WorkingDirectory = Path.GetDirectoryName(path);
            psi.UseShellExecute = false;
            psi.CreateNoWindow = false;
            psi.WindowStyle = ProcessWindowStyle.Minimized;

            Process process = Process.Start(psi);

            // v2rayN должен работать из трея, а не открывать окно на весь экран.
            HideMainWindow(process);

            WaitReady(30000);
            HideMainWindow(process);
        }

        /// <summary>
        /// Включает EnableTun в guiNConfig.json. Меняется только этот флаг,
        /// профиль/сервер/UUID не трогаются. Перед изменением делается бэкап.
        /// </summary>
        private void EnsureTunEnabled()
        {
            try
            {
                string dir = Dir;
                if (string.IsNullOrEmpty(dir)) return;

                string config = Path.Combine(Path.Combine(dir, "guiConfigs"), "guiNConfig.json");
                if (!File.Exists(config)) return;

                string text = File.ReadAllText(config);
                Match match = Regex.Match(text, "\"EnableTun\"\\s*:\\s*false",
                    RegexOptions.IgnoreCase);

                if (!match.Success) return;

                string backup = config + ".apexgate.bak";
                if (!File.Exists(backup))
                    File.Copy(config, backup, false);

                text = text.Substring(0, match.Index) +
                       "\"EnableTun\": true" +
                       text.Substring(match.Index + match.Length);

                File.WriteAllText(config, text, new UTF8Encoding(false));
                Log.Info("v2rayN: EnableTun включён (guiNConfig.json)");
            }
            catch (Exception ex)
            {
                Log.Warn("v2rayN: не удалось включить EnableTun: " + ex.Message);
            }
        }

        private static void HideMainWindow(Process process)
        {
            if (process == null) return;

            for (int i = 0; i < 20; i++)
            {
                try { process.Refresh(); } catch { }
                if (process.HasExited) return;

                IntPtr handle = process.MainWindowHandle;
                if (handle != IntPtr.Zero)
                {
                    try { Native.ShowWindow(handle, 0); } catch { } // SW_HIDE
                    return;
                }

                Thread.Sleep(200);
            }
        }

        private static void HideRunningWindows()
        {
            foreach (Process p in Process.GetProcessesByName(ProcessName))
            {
                try { HideMainWindow(p); }
                catch { }
                finally { p.Dispose(); }
            }
        }

        /// <summary>
        /// Закрывает v2rayN, дочерний xray и ждёт исчезновения xray_tun.
        /// </summary>
        public void Stop()
        {
            _lastExitIp = "";

            Process[] ps = Process.GetProcessesByName(ProcessName);

            foreach (Process p in ps)
            {
                try
                {
                    bool closed = false;

                    try { closed = p.CloseMainWindow(); }
                    catch { }

                    if (closed && p.WaitForExit(3000))
                        continue;

                    if (!p.HasExited)
                    {
                        p.Kill();
                        p.WaitForExit(3000);
                    }
                }
                catch { }
                finally { p.Dispose(); }
            }

            KillOrphanXray();
            WaitTunGone(8000);

            if (IsSocksListening()) WaitPortClosed(5000);

            if (HasXrayTunAdapter())
                throw new Exception("v2rayN: адаптер " + TunName + " всё ещё активен после закрытия.");
        }

        public void WaitReady(int timeoutMs)
        {
            Stopwatch sw = Stopwatch.StartNew();

            while (sw.ElapsedMilliseconds < timeoutMs)
            {
                if (IsRunning() && HasXrayTunAdapter() && IsSocksListening())
                {
                    Thread.Sleep(1500);
                    CheckExitIp();
                    Log.Info("v2rayN: TUN готов, IP=" + (_lastExitIp.Length > 0 ? _lastExitIp : "не проверен"));
                    return;
                }

                Thread.Sleep(400);
            }

            throw new Exception("v2rayN не поднял TUN " + TunName + " и SOCKS " + SocksPort +
                " за " + (timeoutMs / 1000) + " с.");
        }

        private void CheckExitIp()
        {
            string ip = GetExitIp();
            _lastExitIp = ip ?? "";

            if (ip == null)
            {
                Log.Warn("v2rayN: не удалось проверить выходной IP — подключение продолжает работать");
                return;
            }

            Log.Info("v2rayN: выходной IP " + ip);
        }

        public string GetExitIp()
        {
            try
            {
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;

                HttpWebRequest request = (HttpWebRequest)WebRequest.Create("https://api.ipify.org");
                request.Proxy = null;
                request.Timeout = 8000;
                request.ReadWriteTimeout = 8000;
                request.UserAgent = "ApexGate";

                using (WebResponse response = request.GetResponse())
                using (StreamReader reader = new StreamReader(response.GetResponseStream()))
                    return reader.ReadToEnd().Trim();
            }
            catch (Exception ex)
            {
                Log.Warn("v2rayN: проверка IP: " + ex.Message);
                return null;
            }
        }

        private static bool HasXrayTunAdapter()
        {
            try
            {
                foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus != OperationalStatus.Up) continue;

                    string name = ni.Name ?? "";
                    string desc = ni.Description ?? "";

                    bool match =
                        name.IndexOf(TunName, StringComparison.OrdinalIgnoreCase) >= 0 ||
                        desc.IndexOf(TunName, StringComparison.OrdinalIgnoreCase) >= 0;

                    if (!match) continue;

                    foreach (UnicastIPAddressInformation ua in ni.GetIPProperties().UnicastAddresses)
                    {
                        IPAddress a = ua.Address;
                        if (a == null || IPAddress.IsLoopback(a)) continue;

                        if (a.AddressFamily == AddressFamily.InterNetwork)
                        {
                            byte[] b = a.GetAddressBytes();
                            if (b.Length >= 2 && b[0] == 169 && b[1] == 254) continue;
                            return true;
                        }

                        if (a.AddressFamily == AddressFamily.InterNetworkV6 &&
                            !a.IsIPv6LinkLocal && !a.IsIPv6SiteLocal)
                            return true;
                    }
                }
            }
            catch { }

            return false;
        }

        private static bool IsSocksListening()
        {
            try
            {
                IPGlobalProperties ip = IPGlobalProperties.GetIPGlobalProperties();

                foreach (IPEndPoint c in ip.GetActiveTcpListeners())
                {
                    if (c.Port == SocksPort) return true;
                }
            }
            catch { }

            return false;
        }

        private static void WaitTunGone(int timeoutMs)
        {
            Stopwatch sw = Stopwatch.StartNew();

            while (sw.ElapsedMilliseconds < timeoutMs && HasXrayTunAdapter())
                Thread.Sleep(300);
        }

        private static void WaitPortClosed(int timeoutMs)
        {
            Stopwatch sw = Stopwatch.StartNew();

            while (sw.ElapsedMilliseconds < timeoutMs && IsSocksListening())
                Thread.Sleep(200);
        }

        private void KillOrphanXray()
        {
            string dir = Dir;
            if (string.IsNullOrEmpty(dir)) return;

            string[] names = new string[] { "xray", "sing-box" };

            foreach (string name in names)
            {
                try
                {
                    foreach (Process p in Process.GetProcessesByName(name))
                    {
                        try
                        {
                            string path = null;
                            try { path = p.MainModule.FileName; } catch { }
                            if (path == null) continue;
                            if (!path.StartsWith(dir, StringComparison.OrdinalIgnoreCase)) continue;

                            if (!p.HasExited)
                            {
                                Log.Info("v2rayN: завершаю дочерний " + Path.GetFileName(path));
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
        }
    }
}
