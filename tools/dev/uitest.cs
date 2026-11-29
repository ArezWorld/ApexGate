using System;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

namespace VpnZapretTray
{
    internal static class UiTest
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Ui.Scale = 1f;
            Log.Init();

            Cursor.Position = new Point(900, 500);

            Mutex mutex = new Mutex(true, "VpnZapretTray.UiTest");
            TrayApp app = new TrayApp(mutex, false);
            app.ShowSettings();

            System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
            timer.Interval = 3000;
            timer.Tick += delegate
            {
                timer.Stop();
                Screen screen = Screen.PrimaryScreen;
                Rectangle wa = screen.WorkingArea;
                Cursor.Position = new Point(wa.Right - 80, wa.Bottom - 30);
                app.ShowPanel();
            };
            timer.Start();

            Application.Run(app);
        }
    }
}
