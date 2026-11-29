using System;
using System.Threading;
using System.Windows.Forms;

namespace VpnZapretTray
{
    internal static class PathsTest
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Log.Init();

            Mutex mutex = new Mutex(true, "VpnZapretTray.PathsTest");
            TrayApp app = new TrayApp(mutex, true);
            SettingsForm main = new SettingsForm(app);
            PathsForm dlg = new PathsForm(app, main);
            dlg.ShowDialog();
        }
    }
}
