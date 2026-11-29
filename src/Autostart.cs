using System;
using System.Diagnostics;
using System.IO;
using System.Text;

namespace VpnZapretTray
{
    public static class Autostart
    {
        public const string TaskName = "VpnZapretTray";

        public static bool IsEnabled()
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo("schtasks.exe", "/Query /TN \"" + TaskName + "\"");
                psi.CreateNoWindow = true;
                psi.UseShellExecute = false;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                psi.WindowStyle = ProcessWindowStyle.Hidden;

                using (Process p = Process.Start(psi))
                {
                    p.StandardOutput.ReadToEnd();
                    p.StandardError.ReadToEnd();
                    p.WaitForExit(8000);
                    return p.ExitCode == 0;
                }
            }
            catch
            {
                return false;
            }
        }

        public static void SetEnabled(bool enabled)
        {
            string exe = System.Windows.Forms.Application.ExecutablePath;
            string args;

            if (enabled)
            {
                args = "/Create /TN \"" + TaskName + "\" /TR \"\\\"" + exe + "\\\" --autostart\" /SC ONLOGON /RL HIGHEST /F";
            }
            else
            {
                args = "/Delete /TN \"" + TaskName + "\" /F";
            }

            ProcessStartInfo psi = new ProcessStartInfo("schtasks.exe", args);
            psi.CreateNoWindow = true;
            psi.UseShellExecute = false;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;
            psi.WindowStyle = ProcessWindowStyle.Hidden;

            using (Process p = Process.Start(psi))
            {
                string output = p.StandardOutput.ReadToEnd();
                string error = p.StandardError.ReadToEnd();
                p.WaitForExit(15000);

                if (enabled && p.ExitCode != 0)
                    throw new Exception("Не удалось создать задачу автозапуска.\n" + output + "\n" + error);

                if (!enabled && p.ExitCode != 0 && p.ExitCode != 1)
                    throw new Exception("Не удалось удалить задачу автозапуска.\n" + output + "\n" + error);
            }

            Log.Info("Автозапуск: " + (enabled ? "включён" : "выключен"));
        }
    }
}
