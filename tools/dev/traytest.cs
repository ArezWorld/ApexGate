using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace VpnZapretTray
{
    internal static class TrayTest
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Ui.Scale = 1f;
            Log.Init();

            Mutex mutex = new Mutex(true, "VpnZapretTray.TrayTest");
            TrayApp app = new TrayApp(mutex, true);

            Cursor.Position = new Point(900, 500);
            app.ShowPanel();
            Pump(400);

            TrayPanel panel = null;
            foreach (Form form in Application.OpenForms)
            {
                if (form is TrayPanel)
                {
                    panel = (TrayPanel)form;
                    break;
                }
            }

            if (panel != null)
            {
                panel.TopMost = true;
                panel.Location = new Point(100, 100);
                panel.Activate();
                Pump(200);

                using (Bitmap bitmap = new Bitmap(panel.Width, panel.Height))
                {
                    using (Graphics graphics = Graphics.FromImage(bitmap))
                        graphics.CopyFromScreen(panel.Location, Point.Empty, panel.Size);

                    string path = Path.Combine(Path.GetTempPath(), "vpnz_tray_panel.png");
                    bitmap.Save(path, ImageFormat.Png);
                    Console.WriteLine(path);
                }
            }

            app.ExitApplication();
        }

        private static void Pump(int milliseconds)
        {
            DateTime end = DateTime.UtcNow.AddMilliseconds(milliseconds);
            while (DateTime.UtcNow < end)
            {
                Application.DoEvents();
                Thread.Sleep(15);
            }
        }
    }
}
