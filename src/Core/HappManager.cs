using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32;

namespace VpnZapretTray
{
    public class HappManager
    {
        private const string ConnectUri = "happ://connect";
        private const string DisconnectUri = "happ://disconnect";
        private const string OpenUri = "happ://open";
        private const string CloseUri = "happ://close";

        private const string HappAdvancedSettings =
            @"Software\Happ\OrganizationDefaults\Preferences\AdvancedSettings";

        private const string HappPreferences =
            @"Software\Happ\OrganizationDefaults\Preferences";

        private const string HappServiceName = "HappService";

        private readonly Settings _settings;

        public HappManager(Settings settings)
        {
            _settings = settings;
        }

        public static string LastServerName()
        {
            return ReadPreference("lastServerName");
        }

        public static string LastServerHost()
        {
            return ReadPreference("lastServerHost");
        }

        private static string ReadPreference(string name)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(HappPreferences))
                {
                    if (key == null) return "";
                    string value = (key.GetValue(name) as string) ?? "";
                    return value.Trim();
                }
            }
            catch { return ""; }
        }

        /// <summary>
        /// Название профиля (сервера), выбранного в Happ для текущего подключения.
        /// Если Happ не сохранил название, используется адрес сервера.
        /// </summary>
        public string ActiveVpnName()
        {
            string name = LastServerName();
            if (name.Length > 0) return name;
            return LastServerHost();
        }

        public string ResolvePath()
        {
            string p = _settings.HappPath;
            if (string.IsNullOrEmpty(p)) return null;
            p = p.Trim().Trim('"');

            if (Directory.Exists(p))
            {
                string exe = Path.Combine(p, "Happ.exe");
                if (File.Exists(exe)) return exe;
            }

            return p;
        }

        public string HappDir
        {
            get
            {
                string p = ResolvePath();
                if (string.IsNullOrEmpty(p)) return null;
                try { return Path.GetDirectoryName(p); }
                catch { return null; }
            }
        }

        public bool IsRunning()
        {
            try
            {
                Process[] ps = Process.GetProcessesByName("Happ");
                bool result = ps.Length > 0;
                foreach (Process p in ps) p.Dispose();
                return result;
            }
            catch { return false; }
        }

        /// <summary>
        /// VPN считается включённым, когда работает ядро Happ (xray/sing-box/tun2proxy)
        /// или SOCKS-порт принадлежит процессу Happ. Порт 10808 сам по себе не признак:
        /// его использует и v2rayN.
        /// </summary>
        public bool IsTunnelUp()
        {
            if (IsSocksOwnedByHapp()) return true;
            if (HasHappTunnelAdapter()) return true;
            return false;
        }

        private bool IsSocksOwnedByHapp()
        {
            try
            {
                int pid;
                if (!TryGetTcpListenerPid(10808, out pid)) return false;
                if (pid <= 0) return false;

                using (Process p = Process.GetProcessById(pid))
                {
                    string path = null;
                    try { path = p.MainModule.FileName; } catch { }
                    if (path == null) return false;

                    string dir = HappDir;
                    if (dir != null && path.StartsWith(dir, StringComparison.OrdinalIgnoreCase)) return true;
                    if (path.IndexOf("FlyFrogLLC", StringComparison.OrdinalIgnoreCase) >= 0) return true;
                    return path.IndexOf("\\Happ\\", StringComparison.OrdinalIgnoreCase) >= 0;
                }
            }
            catch { }

            return false;
        }

        private bool HasHappTunnelAdapter()
        {
            try
            {
                foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus != OperationalStatus.Up) continue;

                    string desc = ni.Description ?? "";
                    string name = ni.Name ?? "";

                    bool tunnel =
                        name.IndexOf("happ-tun", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        desc.IndexOf("Happ", StringComparison.OrdinalIgnoreCase) >= 0;

                    if (!tunnel) continue;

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

                        if (a.AddressFamily == AddressFamily.InterNetworkV6)
                        {
                            if (a.IsIPv6LinkLocal || a.IsIPv6SiteLocal) continue;
                            return true;
                        }
                    }
                }
            }
            catch { }

            return false;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MIB_TCPROW_OWNER_PID
        {
            public uint state;
            public uint localAddress;
            public uint localPort;
            public uint remoteAddress;
            public uint remotePort;
            public uint owningPid;
        }

        [DllImport("iphlpapi.dll", SetLastError = true)]
        private static extern int GetExtendedTcpTable(IntPtr table, ref int size,
            bool order, int addressFamily, int tableClass, int reserved);

        private static bool TryGetTcpListenerPid(int port, out int pid)
        {
            pid = 0;

            const int AF_INET = 2;
            const int TCP_TABLE_OWNER_PID_LISTENER = 3;
            const int ERROR_INSUFFICIENT_BUFFER = 122;

            int size = 0;
            int result = GetExtendedTcpTable(IntPtr.Zero, ref size, false, AF_INET,
                TCP_TABLE_OWNER_PID_LISTENER, 0);

            if (result != ERROR_INSUFFICIENT_BUFFER || size <= 0) return false;

            IntPtr table = Marshal.AllocHGlobal(size);

            try
            {
                result = GetExtendedTcpTable(table, ref size, false, AF_INET,
                    TCP_TABLE_OWNER_PID_LISTENER, 0);

                if (result != 0) return false;

                int count = Marshal.ReadInt32(table, 0);
                int rowSize = Marshal.SizeOf(typeof(MIB_TCPROW_OWNER_PID));
                int offset = 4;

                for (int i = 0; i < count; i++)
                {
                    MIB_TCPROW_OWNER_PID row = (MIB_TCPROW_OWNER_PID)Marshal.PtrToStructure(
                        new IntPtr(table.ToInt64() + offset), typeof(MIB_TCPROW_OWNER_PID));

                    int rowPort = (int)(((row.localPort & 0xFF) << 8) | ((row.localPort >> 8) & 0xFF));

                    if (rowPort == port && row.owningPid > 0)
                    {
                        pid = (int)row.owningPid;
                        return true;
                    }

                    offset += rowSize;
                }
            }
            finally
            {
                Marshal.FreeHGlobal(table);
            }

            return false;
        }

        public string GetStatusText()
        {
            if (IsTunnelUp()) return "подключён";
            if (IsRunning()) return "запущен, подключения нет";
            return "закрыт";
        }

        public void OpenOnly()
        {
            if (IsRunning())
            {
                SendToRunning(OpenUri);
                return;
            }

            LaunchVisible();
        }

        /// <summary>
        /// Включает VPN штатным deep link Happ. Happ сам покажет подтверждение
        /// (если оно включено) и подключится к последнему выбранному серверу.
        /// </summary>
        public void Connect()
        {
            if (IsTunnelUp()) return;

            EnsureService();

            if (!_settings.AutoConnectHapp)
            {
                if (!IsRunning()) LaunchVisible();
                else SendToRunning(OpenUri);
                return;
            }

            if (TryConnect(ConnectUri, _settings.HideHappWindow, 25)) return;

            // Happ мог остаться в старом состоянии после смены режимов — перезапускаем.
            Log.Warn("Happ: deep link не подключил, перезапуск приложения");
            CloseRunning();
            Thread.Sleep(1000);

            if (TryConnect(ConnectUri, false, 25)) return;

            throw new Exception(
                "Happ не подключился. Откройте Happ, выберите сервер и повторите переключение.");
        }

        private void EnsureService()
        {
            try
            {
                string state = RunSc("query " + HappServiceName);
                if (string.IsNullOrEmpty(state) ||
                    state.IndexOf("SERVICE_NAME", StringComparison.OrdinalIgnoreCase) < 0)
                    return;

                if (state.IndexOf("RUNNING", StringComparison.OrdinalIgnoreCase) >= 0)
                    return;

                Log.Info("Happ: служба " + HappServiceName + " не запущена — запускаю");
                string start = RunSc("start " + HappServiceName);

                bool disabled = start != null &&
                    (start.IndexOf("1058", StringComparison.Ordinal) >= 0 ||
                     start.IndexOf("FAILED", StringComparison.OrdinalIgnoreCase) >= 0);

                if (!disabled) return;

                Log.Warn("Happ: служба отключена — включаю ручной запуск");
                RunSc("config " + HappServiceName + " start= demand");
                Thread.Sleep(700);
                RunSc("start " + HappServiceName);
            }
            catch (Exception ex)
            {
                Log.Warn("Happ: не удалось проверить службу: " + ex.Message);
            }
        }

        private static string RunSc(string arguments)
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo("sc.exe", arguments);
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;

                using (Process process = Process.Start(psi))
                {
                    if (process == null) return null;

                    string output = process.StandardOutput.ReadToEnd();
                    string error = process.StandardError.ReadToEnd();

                    if (!process.WaitForExit(8000))
                    {
                        try { process.Kill(); } catch { }
                        return output;
                    }

                    return output + error;
                }
            }
            catch { return null; }
        }

        private bool TryConnect(string uri, bool hidden, int timeoutSeconds)
        {
            bool sent;

            if (IsRunning())
                sent = SendToRunning(uri);
            else
                sent = StartWithUri(uri, hidden);

            if (!sent) return false;

            for (int i = 0; i < timeoutSeconds * 2; i++)
            {
                if (IsTunnelUp()) return true;
                Thread.Sleep(500);
            }

            return false;
        }

        private void CloseRunning()
        {
            if (!IsRunning()) return;

            SendToRunning(CloseUri);

            for (int i = 0; i < 20; i++)
            {
                if (!IsRunning()) return;
                Thread.Sleep(250);
            }

            foreach (Process p in Process.GetProcessesByName("Happ"))
            {
                try
                {
                    p.Kill();
                    p.WaitForExit(2000);
                }
                catch { }
                finally { p.Dispose(); }
            }
        }

        /// <summary>
        /// Выключает VPN штатным deep link Happ. Программа Happ остаётся открытой.
        /// </summary>
        public void Disconnect()
        {
            if (!IsRunning())
            {
                if (IsTunnelUp()) KillOrphanCores();
                return;
            }

            if (!IsTunnelUp()) return;

            if (!SendToRunning(DisconnectUri))
                throw new Exception("Не удалось отправить команду отключения в Happ.");

            for (int i = 0; i < 40; i++)
            {
                if (!IsTunnelUp()) return;
                Thread.Sleep(500);
            }

            throw new Exception(
                "Happ не отключился. Подтвердите отключение в окне Happ и попробуйте снова.");
        }

        private void LaunchVisible()
        {
            string path = ResolvePath();
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
                throw new Exception("Не найден Happ.exe. Укажите путь к файлу в настройках.");

            if (IsRunning()) return;

            Log.Info("Запуск Happ (с окном): " + path);

            if (ProcessLauncher.TryStartAsUser(path, null))
            {
                Log.Info("Happ запущен от имени пользователя.");
                return;
            }

            Process.Start(path);
        }

        /// <summary>
        /// Запускает Happ с deep link. Если hidden=true, добавляет --autostart
        /// и включает в Happ настройку startMinimized — окно не появляется на экране.
        /// </summary>
        private bool StartWithUri(string uri, bool hidden)
        {
            try
            {
                string path = ResolvePath();
                if (string.IsNullOrEmpty(path) || !File.Exists(path)) return false;

                if (hidden)
                {
                    EnsureStartMinimized();
                    Log.Info("Happ: запуск в трее (--autostart)");

                    if (!StartProcess(path, "--autostart")) return false;

                    for (int i = 0; i < 40; i++)
                    {
                        if (IsRunning()) break;
                        Thread.Sleep(250);
                    }

                    // Даём single-instance-серверу Happ подняться, затем отправляем deep link.
                    Thread.Sleep(2500);
                    return SendToRunning(uri);
                }

                Log.Info("Happ: запуск с окном и deep link " + uri);
                return StartProcess(path, "\"" + uri + "\"");
            }
            catch (Exception ex)
            {
                Log.Error("Happ: не удалось запустить с " + uri, ex);
                return false;
            }
        }

        private bool StartProcess(string path, string arguments)
        {
            if (ProcessLauncher.TryStartAsUser(path, arguments))
                return true;

            ProcessStartInfo psi = new ProcessStartInfo(path, arguments);
            psi.UseShellExecute = false;
            Process.Start(psi);
            return true;
        }

        private bool SendToRunning(string uri)
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(uri);
                psi.UseShellExecute = true;
                Process.Start(psi);
                Log.Info("Happ: отправлен deep link " + uri);
                return true;
            }
            catch (Exception ex)
            {
                Log.Warn("Happ: оболочка не открыла " + uri + ": " + ex.Message);
            }

            try
            {
                string path = ResolvePath();
                if (string.IsNullOrEmpty(path) || !File.Exists(path)) return false;

                ProcessStartInfo psi = new ProcessStartInfo(path, "\"" + uri + "\"");
                psi.UseShellExecute = false;
                Process.Start(psi);
                Log.Info("Happ: deep link передан вторым экземпляром " + uri);
                return true;
            }
            catch (Exception ex)
            {
                Log.Error("Happ: не удалось отправить " + uri, ex);
                return false;
            }
        }

        private void EnsureStartMinimized()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(HappAdvancedSettings))
                {
                    if (key != null)
                        key.SetValue("startMinimized", "true", RegistryValueKind.String);
                }
                Log.Info("Happ: включена настройка startMinimized=true");
            }
            catch (Exception ex)
            {
                Log.Warn("Happ: не удалось записать startMinimized: " + ex.Message);
            }
        }

        private void KillOrphanCores()
        {
            string dir = HappDir;
            string[] names = new string[]
            {
                "xray", "sing-box", "sing-box-tun",
                "tun2proxy", "xray-tun", "xraytun",
                "happ-tun", "happtun", "tun2socks"
            };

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
                            if (path == null || dir == null) continue;
                            if (!path.StartsWith(dir, StringComparison.OrdinalIgnoreCase)) continue;

                            if (!p.HasExited)
                            {
                                Log.Info("Завершаю осиротевшее ядро Happ: " + path);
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
