using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace VpnZapretTray
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            bool startHidden = false;

            foreach (string a in args)
            {
                if (a.Equals("--autostart", StringComparison.OrdinalIgnoreCase)) startHidden = true;
            }

            Log.Init();
            Log.Info("Запуск. autostart=" + startHidden + ", exe=" + Application.ExecutablePath);

            KillOutdatedInstances();

            bool createdNew;
            Mutex mutex = new Mutex(true, "VpnZapretTray.SingleInstance", out createdNew);

            if (!createdNew)
            {
                try
                {
                    using (EventWaitHandle ev = EventWaitHandle.OpenExisting("VpnZapretTray.Show"))
                    {
                        ev.Set();
                    }
                }
                catch { }
                return;
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero))
            {
                Ui.Scale = g.DpiX / 96f;
                if (Ui.Scale < 1f) Ui.Scale = 1f;
                if (Ui.Scale > 2.5f) Ui.Scale = 2.5f;
            }

            try
            {
                TrayApp app = new TrayApp(mutex, startHidden);
                Application.Run(app);
            }
            catch (Exception ex)
            {
                Log.Error("Фатальная ошибка", ex);
                MessageBox.Show(ex.ToString(), "ApexGate · VPN / Запрет",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                try { mutex.ReleaseMutex(); } catch { }
                try { mutex.Dispose(); } catch { }
            }
        }

        /// <summary>
        /// Если запущен экземпляр, собранный раньше текущего exe (например, после обновления),
        /// закрываем его. Иначе он держит single-instance и новая версия не стартует.
        /// </summary>
        private static void KillOutdatedInstances()
        {
            DateTime exeTime;
            try
            {
                exeTime = File.GetLastWriteTime(Application.ExecutablePath);
            }
            catch
            {
                return;
            }

            int selfPid;
            try { selfPid = Process.GetCurrentProcess().Id; }
            catch { return; }

            string[] names = new string[] { "ApexGate", "ApexGate.old", "VpnZapretTray", "VpnZapretTray.old" };

            foreach (string name in names)
            {
                try
                {
                    foreach (Process p in Process.GetProcessesByName(name))
                    {
                        try
                        {
                            if (p.Id == selfPid) continue;

                            DateTime started;
                            try { started = p.StartTime; }
                            catch { continue; }

                            if (started < exeTime.AddSeconds(-2))
                            {
                                Log.Info("Закрываю устаревший экземпляр PID " + p.Id +
                                         " (запущен " + started.ToString("HH:mm:ss") + ")");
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

            // Переименованные при обновлении exe (VpnZapretTray.old_*.exe) тоже считаются
            // нашим экземпляром и должны быть закрыты, иначе они держат single-instance.
            try
            {
                foreach (Process p in Process.GetProcesses())
                {
                    try
                    {
                        if (p.Id == selfPid) continue;

                        string name;
                        try { name = p.ProcessName; }
                        catch { continue; }

                        if (!name.StartsWith("ApexGate", StringComparison.OrdinalIgnoreCase) &&
                            !name.StartsWith("VpnZapretTray", StringComparison.OrdinalIgnoreCase))
                            continue;

                        if (name.Equals("ApexGate", StringComparison.OrdinalIgnoreCase) ||
                            name.Equals("ApexGate.old", StringComparison.OrdinalIgnoreCase) ||
                            name.Equals("VpnZapretTray", StringComparison.OrdinalIgnoreCase) ||
                            name.Equals("VpnZapretTray.old", StringComparison.OrdinalIgnoreCase))
                            continue; // уже обработано выше

                        DateTime started;
                        try { started = p.StartTime; }
                        catch { continue; }

                        if (started < exeTime.AddSeconds(-2))
                        {
                            Log.Info("Закрываю переименованный экземпляр PID " + p.Id +
                                     " (" + name + ", запущен " + started.ToString("HH:mm:ss") + ")");
                            p.Kill();
                            p.WaitForExit(3000);
                        }
                    }
                    catch { }
                    finally { p.Dispose(); }
                }
            }
            catch { }

            try
            {
                string dir = Path.GetDirectoryName(Application.ExecutablePath);

                foreach (string old in Directory.GetFiles(dir, "VpnZapretTray*.exe"))
                {
                    try { File.Delete(old); } catch { }
                }

                foreach (string old in Directory.GetFiles(dir, "ApexGate.old*.exe"))
                {
                    try { File.Delete(old); } catch { }
                }
            }
            catch { }
        }
    }
}
