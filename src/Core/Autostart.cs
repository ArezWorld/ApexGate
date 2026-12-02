using System;
using System.Diagnostics;
using System.IO;
using System.Text;

namespace VpnZapretTray
{
    public static class Autostart
    {
        public const string TaskName = "ApexGate";
        private const string LegacyTaskName = "VpnZapretTray";

        public static bool IsEnabled()
        {
            return TaskExists(TaskName);
        }

        public static void SetEnabled(bool enabled)
        {
            string exe = System.Windows.Forms.Application.ExecutablePath;

            if (enabled)
            {
                CreateTask(exe);
                DeleteTask(LegacyTaskName);
            }
            else
            {
                DeleteTask(TaskName);
                DeleteTask(LegacyTaskName);
            }

            Log.Info("Автозапуск: " + (enabled ? "включён" : "выключен"));
        }

        /// <summary>
        /// Переносит старую задачу VpnZapretTray на новый ApexGate.exe.
        /// </summary>
        public static void Migrate()
        {
            try
            {
                bool hasNew = TaskExists(TaskName);
                bool hasOld = TaskExists(LegacyTaskName);

                if (hasOld && !hasNew)
                {
                    CreateTask(System.Windows.Forms.Application.ExecutablePath);
                    Log.Info("Автозапуск перенесён на ApexGate");
                }

                if (hasOld) DeleteTask(LegacyTaskName);
            }
            catch (Exception ex)
            {
                Log.Warn("Не удалось перенести автозапуск: " + ex.Message);
            }
        }

        private static bool TaskExists(string name)
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo("schtasks.exe", "/Query /TN \"" + name + "\"");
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

        private static void CreateTask(string exe)
        {
            string args = "/Create /TN \"" + TaskName + "\" /TR \"\\\"" + exe + "\\\" --autostart\" /SC ONLOGON /RL HIGHEST /F";
            RunSchtasks(args, true, "создать");
        }

        private static void DeleteTask(string name)
        {
            if (!TaskExists(name)) return;
            RunSchtasks("/Delete /TN \"" + name + "\" /F", false, "удалить");
        }

        private static void RunSchtasks(string args, bool failOnError, string action)
        {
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

                if (failOnError && p.ExitCode != 0)
                    throw new Exception("Не удалось " + action + " задачу автозапуска.\n" + output + "\n" + error);

                if (!failOnError && p.ExitCode != 0 && p.ExitCode != 1)
                    throw new Exception("Не удалось " + action + " задачу автозапуска.\n" + output + "\n" + error);
            }
        }
    }
}
