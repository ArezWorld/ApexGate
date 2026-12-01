using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using Microsoft.Win32;

namespace VpnZapretTray
{
    public class PingMonitor
    {
        private readonly HappManager _happ;
        private readonly object _sync = new object();
        private DateTime _lastCheck = DateTime.MinValue;
        private bool _checking;
        private int _lastPing = -1;

        public PingMonitor(HappManager happ)
        {
            _happ = happ;
        }

        public int LastPing
        {
            get { lock (_sync) return _lastPing; }
        }

        public string Display
        {
            get
            {
                int ping = LastPing;
                return ping > 0 ? " · " + ping + " мс" : "";
            }
        }

        public void Tick(bool vpnConnected)
        {
            if (!vpnConnected)
            {
                lock (_sync) _lastPing = -1;
                return;
            }

            lock (_sync)
            {
                if (_checking) return;
                if ((DateTime.UtcNow - _lastCheck).TotalSeconds < 5) return;

                _checking = true;
                _lastCheck = DateTime.UtcNow;
            }

            ThreadPool.QueueUserWorkItem(delegate
            {
                int ping = Measure();
                lock (_sync)
                {
                    _lastPing = ping;
                    _checking = false;
                }
            });
        }

        private int Measure()
        {
            string host;
            int port;
            if (!ReadServer(out host, out port)) return -1;

            string dir = _happ.HappDir;
            if (!string.IsNullOrEmpty(dir))
            {
                string tool = Path.Combine(dir, "happ-tcping.exe");
                if (File.Exists(tool))
                {
                    int value = RunTool(tool, host, port);
                    if (value > 0) return value;
                }
            }

            return TcpPing(host, port);
        }

        private static int RunTool(string tool, string host, int port)
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(tool, "\"" + host + "\" " + port);
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.WindowStyle = ProcessWindowStyle.Hidden;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;

                using (Process p = Process.Start(psi))
                {
                    if (!p.WaitForExit(5000))
                    {
                        try { p.Kill(); } catch { }
                        return -1;
                    }

                    string output = p.StandardOutput.ReadToEnd().Trim();
                    int value;
                    if (int.TryParse(output, out value) && value > 0) return value;
                }
            }
            catch { }

            return -1;
        }

        private static int TcpPing(string host, int port)
        {
            try
            {
                Stopwatch sw = Stopwatch.StartNew();
                using (System.Net.Sockets.TcpClient client = new System.Net.Sockets.TcpClient())
                {
                    IAsyncResult ar = client.BeginConnect(host, port, null, null);
                    if (!ar.AsyncWaitHandle.WaitOne(2000)) return -1;

                    client.EndConnect(ar);
                    sw.Stop();
                    return (int)sw.ElapsedMilliseconds;
                }
            }
            catch
            {
                return -1;
            }
        }

        private static bool ReadServer(out string host, out int port)
        {
            host = "";
            port = 443;

            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(
                    @"Software\Happ\OrganizationDefaults\Preferences"))
                {
                    if (k == null) return false;

                    host = (k.GetValue("lastServerHost") as string) ?? "";

                    object p = k.GetValue("lastServerPort");
                    if (p != null) int.TryParse(Convert.ToString(p), out port);
                }
            }
            catch { }

            return host.Length > 0;
        }
    }
}
