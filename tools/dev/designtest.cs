using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

namespace VpnZapretTray
{
    internal static class DesignTest
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Ui.Scale = 1f;
            Log.Init();
            File.Delete(Path.Combine(Path.GetTempPath(), "vpnz_menutest.txt"));

            Mutex mutex = new Mutex(true, "VpnZapretTray.DesignTest");
            TrayApp app = new TrayApp(mutex, true);

            FieldInfo pingField = typeof(PingMonitor).GetField("_lastPing",
                BindingFlags.Instance | BindingFlags.NonPublic);
            if (pingField != null) pingField.SetValue(app.Ping, 37);

            MainForm form = app.Window;
            form.TopMost = true;
            form.Location = new Point(120, 120);
            form.ShowFromTray();
            Pump(400);

            Cursor.Position = new Point(900, 500);
            Pump(350);

            Capture(form, "strip_off");

            form.UpdateState(Mode.Zapret, false, "работает", "—", "");
            Pump(320);
            Capture(form, "strip_zapret");

            form.UpdateState(Mode.Vpn, false, "—", "подключён", "");
            Pump(320);
            Capture(form, "strip_vpn");

            Cursor.Position = form.PointToScreen(new Point(300, 40));
            Pump(650);
            Capture(form, "menu_open");

            form.ShowSheet(SheetKind.Settings);
            Pump(560);
            Capture(form, "sheet_settings");
            TestOpacity(form);
            TestStrategyMenu(form);

            form.ShowSheet(SheetKind.Components);
            Pump(300);
            Capture(form, "sheet_components");

            form.ShowSheet(SheetKind.Logs);
            Pump(300);
            Capture(form, "sheet_logs");

            form.ShowSheet(SheetKind.Help);
            Pump(300);
            Capture(form, "sheet_help");

            TestFontReload(app);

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

        private static object GetSettingsSheet(MainForm form)
        {
            FieldInfo field = typeof(MainForm).GetField("_settingsSheet",
                BindingFlags.Instance | BindingFlags.NonPublic);
            return field.GetValue(form);
        }

        private static void TestStrategyMenu(MainForm form)
        {
            string log = Path.Combine(Path.GetTempPath(), "vpnz_menutest.txt");

            try
            {
                object sheet = GetSettingsSheet(form);
                MethodInfo show = sheet.GetType().GetMethod("ShowStrategies",
                    BindingFlags.Instance | BindingFlags.NonPublic);

                FieldInfo menuField = sheet.GetType().GetField("_strategyMenu",
                    BindingFlags.Instance | BindingFlags.NonPublic);

                show.Invoke(sheet, null);
                Pump(250);
                ContextMenuStrip first = menuField.GetValue(sheet) as ContextMenuStrip;
                bool firstVisible = first != null && first.Visible;

                show.Invoke(sheet, null);
                Pump(250);
                ContextMenuStrip second = menuField.GetValue(sheet) as ContextMenuStrip;
                bool secondVisible = second != null && second.Visible;

                Pump(300);
                show.Invoke(sheet, null);
                Pump(250);
                ContextMenuStrip third = menuField.GetValue(sheet) as ContextMenuStrip;
                bool thirdVisible = third != null && third.Visible;

                File.AppendAllText(log, "strategy menu open/close/open: " +
                    firstVisible + "/" + secondVisible + "/" + thirdVisible + Environment.NewLine);

                if (third != null && !third.IsDisposed) third.Close();
                Pump(200);
            }
            catch (Exception ex)
            {
                File.AppendAllText(log, "strategy menu error: " + ex + Environment.NewLine);
            }
        }

        private static void TestOpacity(MainForm form)
        {
            string log = Path.Combine(Path.GetTempPath(), "vpnz_menutest.txt");

            try
            {
                object sheet = GetSettingsSheet(form);
                MethodInfo setter = sheet.GetType().GetMethod("SetOpacity",
                    BindingFlags.Instance | BindingFlags.NonPublic);

                setter.Invoke(sheet, new object[] { 0.90f });
                Pump(120);
                File.AppendAllText(log, "opacity after 90: " + form.Opacity + Environment.NewLine);

                setter.Invoke(sheet, new object[] { 0.95f });
                Pump(120);
                File.AppendAllText(log, "opacity after 95: " + form.Opacity + Environment.NewLine);
            }
            catch (Exception ex)
            {
                File.AppendAllText(log, "opacity error: " + ex + Environment.NewLine);
            }
        }

        private static void TestFontReload(TrayApp app)
        {
            string log = Path.Combine(Path.GetTempPath(), "vpnz_menutest.txt");

            try
            {
                MainForm old = app.Window;
                object sheet = GetSettingsSheet(old);
                MethodInfo setter = sheet.GetType().GetMethod("SetTextScale",
                    BindingFlags.Instance | BindingFlags.NonPublic);

                setter.Invoke(sheet, new object[] { 1.15f });
                Pump(1200);

                MainForm big = app.Window;
                File.AppendAllText(log, "font reload: changed=" + !ReferenceEquals(old, big) +
                    ", visible=" + big.Visible +
                    ", sheet=" + big.CurrentSheet +
                    ", menu=" + big.IsMenuOpen +
                    ", scale=" + app.Settings.TextScale +
                    ", opacity=" + big.Opacity + Environment.NewLine);

                object bigSheet = GetSettingsSheet(big);
                MethodInfo setter2 = bigSheet.GetType().GetMethod("SetTextScale",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                setter2.Invoke(bigSheet, new object[] { 1.0f });
                Pump(1200);

                MainForm normal = app.Window;
                File.AppendAllText(log, "font back: changed=" + !ReferenceEquals(big, normal) +
                    ", visible=" + normal.Visible +
                    ", sheet=" + normal.CurrentSheet +
                    ", scale=" + app.Settings.TextScale + Environment.NewLine);
            }
            catch (Exception ex)
            {
                File.AppendAllText(log, "font reload error: " + ex + Environment.NewLine);
            }
        }

        private static void Capture(Form form, string name)
        {
            Application.DoEvents();
            form.Activate();
            Thread.Sleep(80);
            Application.DoEvents();

            using (Bitmap bitmap = new Bitmap(form.Width, form.Height))
            {
                using (Graphics graphics = Graphics.FromImage(bitmap))
                    graphics.CopyFromScreen(form.Location, Point.Empty, form.Size);

                string path = Path.Combine(Path.GetTempPath(), "vpnz_" + name + ".png");
                bitmap.Save(path, ImageFormat.Png);
                Console.WriteLine(path);
            }
        }
    }
}
