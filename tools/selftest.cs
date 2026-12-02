using System;
using System.IO;
using System.Text;

namespace VpnZapretTray
{
    internal static class SelfTest
    {
        private static void Main()
        {
            if (Environment.OSVersion.Version.Major >= 6)
            {
                try { Console.OutputEncoding = Encoding.UTF8; } catch { }
            }

            StringBuilder sb = new StringBuilder();
            Log.Init();

            sb.AppendLine("Лог: " + Log.LogFile);

            Settings s = Settings.Load();
            sb.AppendLine("ZapretPath: " + s.ZapretPath);
            sb.AppendLine("Strategy (settings): " + s.Strategy);
            sb.AppendLine("HappPath: " + s.HappPath);

            ZapretManager z = new ZapretManager(s);
            z.EnsureStrategy();

            sb.AppendLine("Zapret dir: " + (z.Dir ?? "<null>"));
            sb.AppendLine("service.bat: " + (z.ServiceBatPath ?? "<null>"));
            sb.AppendLine("winws.exe: " + (z.WinwsPath ?? "<null>"));
            sb.AppendLine("Valid: " + z.IsValid);
            sb.AppendLine("Service installed: " + z.IsInstalled + ", running: " + z.IsRunning);

            sb.AppendLine("Strategies:");
            foreach (string f in z.ListStrategies()) sb.AppendLine("  " + f);

            sb.AppendLine("Resolved strategy: " + (z.ResolveStrategy() ?? "<null>"));

            try
            {
                string args = ZapretManager.BuildArgs(z.ResolveStrategy(), z.Dir);
                sb.AppendLine("Args: " + args);
                sb.AppendLine("Args length: " + args.Length);
            }
            catch (Exception ex)
            {
                sb.AppendLine("ARGS ERROR: " + ex);
            }

            HappManager h = new HappManager(s);
            sb.AppendLine("Happ running: " + h.IsRunning());
            sb.AppendLine("Tunnel up: " + h.IsTunnelUp());
            sb.AppendLine("Happ status: " + h.GetStatusText());

            V2rayNManager v = new V2rayNManager(s);
            sb.AppendLine("v2rayN path: " + (v.ResolvePath() ?? "<null>"));
            sb.AppendLine("v2rayN version: " + v.Version);
            sb.AppendLine("v2rayN running: " + v.IsRunning());
            sb.AppendLine("v2rayN TUN up: " + v.IsTunUp());
            sb.AppendLine("v2rayN status: " + v.GetStatusText());
            if (v.IsTunUp()) sb.AppendLine("v2rayN exit IP: " + v.GetExitIp());

            sb.AppendLine("Autostart: " + Autostart.IsEnabled());
            sb.AppendLine("Zapret installed: " + UpdateChecker.GetZapretInstalled(z.Dir));
            sb.AppendLine("Happ installed: " + UpdateChecker.GetHappInstalled(s.HappPath));
            sb.AppendLine("Zapret latest: " + UpdateChecker.CheckZapretLatest());
            sb.AppendLine("Happ latest: " + UpdateChecker.CheckHappLatest());

            string text = sb.ToString();
            Console.WriteLine(text);

            try
            {
                File.WriteAllText(Path.Combine(Settings.DataDir, "selftest.txt"), text, Encoding.UTF8);
            }
            catch { }
        }
    }
}
