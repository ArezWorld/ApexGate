using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace VpnZapretTray
{
    public class ComponentsSheet : SheetContent
    {
        private const string ZapretUrl = "https://github.com/Flowseal/zapret-discord-youtube/releases";
        private const string HappUrl = "https://github.com/Happ-proxy/happ-desktop/releases";
        private const string V2rayNUrl = "https://github.com/2dust/v2rayN/releases";

        private readonly TrayApp _app;
        private readonly MainForm _main;

        private Label _zapretPath;
        private Label _zapretVersion;
        private Label _zapretStatus;
        private Label _happPath;
        private Label _happVersion;
        private Label _happStatus;
        private Label _v2rayPath;
        private Label _v2rayVersion;
        private Label _v2rayStatus;

        private FlatButton _btnZapretCheck;
        private FlatButton _btnHappCheck;
        private FlatButton _btnV2rayCheck;
        private readonly ToolTip _tip = new ToolTip();

        public ComponentsSheet(TrayApp app, MainForm main)
        {
            _app = app;
            _main = main;

            // --- zapret ---
            AddLabel("Запрет", 0, 0, 90, 20, 11.5f, true, Theme.Text);

            _zapretVersion = AddLabel("—", 92, 1, 110, 18, 9.5f, false, Theme.Muted);

            FlatButton zapretBrowse = AddButton("Папка", 204, 0, 84, 24, ButtonStyle.Normal);
            zapretBrowse.CenterText = true;
            zapretBrowse.Click += delegate { BrowseZapret(); };

            _btnZapretCheck = AddButton("Проверить", 292, 0, 96, 24, ButtonStyle.Normal);
            _btnZapretCheck.CenterText = true;
            _btnZapretCheck.Click += delegate { CheckZapret(); };

            _zapretPath = AddLabel("", 0, 22, 388, 18, 9.5f, false, Theme.Muted);
            _zapretStatus = AddLabel("", 0, 40, 388, 16, 9.5f, false, Theme.Muted);

            AddSeparator(60);

            // --- Happ ---
            AddLabel("Happ", 0, 66, 90, 20, 11.5f, true, Theme.Text);

            _happVersion = AddLabel("—", 92, 67, 110, 18, 9.5f, false, Theme.Muted);

            FlatButton happBrowse = AddButton("Файл", 204, 66, 84, 24, ButtonStyle.Normal);
            happBrowse.CenterText = true;
            happBrowse.Click += delegate { BrowseHapp(); };

            _btnHappCheck = AddButton("Проверить", 292, 66, 96, 24, ButtonStyle.Normal);
            _btnHappCheck.CenterText = true;
            _btnHappCheck.Click += delegate { CheckHapp(); };

            _happPath = AddLabel("", 0, 88, 388, 18, 9.5f, false, Theme.Muted);
            _happStatus = AddLabel("", 0, 106, 388, 16, 9.5f, false, Theme.Muted);

            AddSeparator(122);

            // --- v2rayN ---
            AddLabel("v2rayN", 0, 126, 90, 20, 11.5f, true, Theme.Text);

            _v2rayVersion = AddLabel("—", 92, 127, 110, 18, 9.5f, false, Theme.Muted);

            FlatButton v2rayBrowse = AddButton("Файл", 204, 126, 84, 24, ButtonStyle.Normal);
            v2rayBrowse.CenterText = true;
            v2rayBrowse.Click += delegate { BrowseV2rayN(); };

            _btnV2rayCheck = AddButton("Проверить", 292, 126, 96, 24, ButtonStyle.Normal);
            _btnV2rayCheck.CenterText = true;
            _btnV2rayCheck.Click += delegate { CheckV2rayN(); };

            _v2rayPath = AddLabel("", 0, 150, 388, 18, 9.5f, false, Theme.Muted);
            _v2rayStatus = AddLabel("", 0, 168, 388, 16, 9.5f, false, Theme.Muted);

            AddSeparator(186);

            // --- действия ---
            FlatButton service = AddButton("service.bat", 0, 192, 120, 28, ButtonStyle.Normal);
            service.Click += delegate { OpenServiceBat(); };

            FlatButton openHapp = AddButton("Открыть Happ", 128, 192, 130, 28, ButtonStyle.Normal);
            openHapp.Click += delegate { OpenHapp(); };

            FlatButton v2rayLink = AddButton("V", 264, 192, 28, 28, ButtonStyle.Normal);
            v2rayLink.CenterText = true;

            FlatButton zapretLink = AddButton("Z", 300, 192, 28, 28, ButtonStyle.Normal);
            zapretLink.CenterText = true;

            FlatButton happLink = AddButton("H", 332, 192, 28, 28, ButtonStyle.Normal);
            happLink.CenterText = true;

            zapretLink.Click += delegate { OpenUrl(ZapretUrl); };
            happLink.Click += delegate { OpenUrl(HappUrl); };
            v2rayLink.Click += delegate { OpenUrl(V2rayNUrl); };

            _tip.SetToolTip(service, "Открыть менеджер service.bat");
            _tip.SetToolTip(zapretLink, "Релизы zapret-discord-youtube");
            _tip.SetToolTip(happLink, "Релизы Happ");
            _tip.SetToolTip(v2rayLink, "Релизы v2rayN");

            AddLabel("Изменения сохраняются сразу.", 0, 226, 388, 18, 9.5f, false, Theme.Muted);
        }

        public override void RefreshData()
        {
            _zapretPath.Text = string.IsNullOrEmpty(_app.Settings.ZapretPath)
                ? "Путь не задан"
                : _app.Settings.ZapretPath;

            _happPath.Text = string.IsNullOrEmpty(_app.Settings.HappPath)
                ? "Путь не задан"
                : _app.Settings.HappPath;

            _v2rayPath.Text = string.IsNullOrEmpty(_app.Settings.V2rayNPath)
                ? "Путь не задан"
                : _app.Settings.V2rayNPath;

            _tip.SetToolTip(_zapretPath, _zapretPath.Text);
            _tip.SetToolTip(_happPath, _happPath.Text);
            _tip.SetToolTip(_v2rayPath, _v2rayPath.Text);

            UpdateVersions();
        }

        public void UpdateVersions()
        {
            string zapretDir = _app.Zapret.Dir;
            string zapret = UpdateChecker.GetZapretInstalled(zapretDir);
            string happ = UpdateChecker.GetHappInstalled(_app.Happ.ResolvePath());
            string v2ray = UpdateChecker.GetV2rayNInstalled(_app.V2rayN.ResolvePath());

            _zapretVersion.Text = zapret.Length > 0 ? "v" + zapret : "не найдена";
            _zapretVersion.ForeColor = zapret.Length > 0 ? Theme.Muted : Theme.Danger;

            _happVersion.Text = happ.Length > 0 ? "v" + happ : "не найдена";
            _happVersion.ForeColor = happ.Length > 0 ? Theme.Muted : Theme.Danger;

            _v2rayVersion.Text = v2ray.Length > 0 ? "v" + v2ray : "не найден";
            _v2rayVersion.ForeColor = v2ray.Length > 0 ? Theme.Muted : Theme.Danger;

            if (!_app.Zapret.IsValid)
            {
                _zapretStatus.ForeColor = Theme.Danger;
                _zapretStatus.Text = "Нет service.bat или bin\\winws.exe";
            }
            else
            {
                _zapretStatus.ForeColor = Theme.Good;
                _zapretStatus.Text = "Папка найдена";
            }

            if (!File.Exists(_app.Happ.ResolvePath()))
            {
                _happStatus.ForeColor = Theme.Danger;
                _happStatus.Text = "Happ.exe не найден";
            }
            else
            {
                _happStatus.ForeColor = Theme.Good;
                _happStatus.Text = "Happ.exe найден";
            }

            string v2rayPath = _app.V2rayN.ResolvePath();

            if (string.IsNullOrEmpty(v2rayPath) || !File.Exists(v2rayPath))
            {
                _v2rayStatus.ForeColor = Theme.Danger;
                _v2rayStatus.Text = "v2rayN.exe не найден";
            }
            else if (_app.V2rayN.IsTunUp())
            {
                _v2rayStatus.ForeColor = Theme.Good;
                _v2rayStatus.Text = "TUN xray_tun · подключён";
            }
            else if (_app.V2rayN.IsRunning())
            {
                _v2rayStatus.ForeColor = Theme.Muted;
                _v2rayStatus.Text = "Запущен, TUN не поднят";
            }
            else
            {
                _v2rayStatus.ForeColor = Theme.Good;
                _v2rayStatus.Text = "v2rayN.exe найден";
            }
        }

        private void BrowseZapret()
        {
            using (FolderBrowserDialog dialog = new FolderBrowserDialog())
            {
                dialog.Description = "Выберите папку zapret (где лежит service.bat)";
                dialog.SelectedPath = SafeDir(_app.Settings.ZapretPath);

                if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return;
                ApplyZapretPath(dialog.SelectedPath);
            }
        }

        private void ApplyZapretPath(string path)
        {
            string dir;
            string strategy = null;

            if (Directory.Exists(path))
            {
                dir = path;
            }
            else
            {
                string name = Path.GetFileName(path);
                dir = Path.GetDirectoryName(path);
                if (name.Equals("winws.exe", StringComparison.OrdinalIgnoreCase))
                    dir = Path.GetDirectoryName(dir);
                else if (name.EndsWith(".bat", StringComparison.OrdinalIgnoreCase) &&
                         !name.StartsWith("service", StringComparison.OrdinalIgnoreCase))
                    strategy = name;
            }

            _app.Settings.ZapretPath = dir;

            if (strategy == null)
            {
                string current = _app.Settings.Strategy;
                bool exists = !string.IsNullOrEmpty(current) &&
                              (File.Exists(current) || File.Exists(Path.Combine(dir ?? "", current)));
                strategy = exists ? current : ZapretManager.DefaultStrategy(dir);
            }

            _app.Settings.Strategy = strategy ?? "";
            _app.SaveSettings();

            _main.ReloadStrategies();
            _main.UpdateVersions();
            _app.RefreshNow();
            RefreshData();
        }

        private void BrowseHapp()
        {
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Title = "Выберите Happ.exe";
                dialog.Filter = "Happ.exe|Happ.exe|Программы (*.exe)|*.exe|Все файлы (*.*)|*.*";
                dialog.InitialDirectory = SafeDir(_app.Settings.HappPath);

                if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return;

                _app.Settings.HappPath = dialog.FileName;
                _app.SaveSettings();

                _main.UpdateVersions();
                _app.RefreshNow();
                RefreshData();
            }
        }

        private void BrowseV2rayN()
        {
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Title = "Выберите v2rayN.exe";
                dialog.Filter = "v2rayN.exe|v2rayN.exe|Программы (*.exe)|*.exe|Все файлы (*.*)|*.*";
                dialog.InitialDirectory = SafeDir(_app.Settings.V2rayNPath);

                if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return;

                _app.Settings.V2rayNPath = dialog.FileName;
                _app.SaveSettings();

                _main.UpdateVersions();
                _app.RefreshNow();
                RefreshData();
            }
        }

        private void CheckV2rayN()
        {
            RefreshData();
            _main.UpdateVersions();
        }

        private static string SafeDir(string path)
        {
            try
            {
                if (string.IsNullOrEmpty(path)) return "";
                if (Directory.Exists(path)) return path;

                string dir = Path.GetDirectoryName(path);
                return Directory.Exists(dir) ? dir : "";
            }
            catch { return ""; }
        }

        private void CheckZapret()
        {
            _btnZapretCheck.Enabled = false;
            _zapretStatus.ForeColor = Theme.Muted;
            _zapretStatus.Text = "Проверяю на GitHub…";

            string installed = UpdateChecker.GetZapretInstalled(_app.Zapret.Dir);

            Thread thread = new Thread(delegate()
            {
                string latest = UpdateChecker.CheckZapretLatest();

                try
                {
                    BeginInvoke(new Action(delegate()
                    {
                        if (IsDisposed) return;
                        _btnZapretCheck.Enabled = true;
                        ApplyCheck(_zapretStatus, latest, installed, Theme.AccentZapret);
                        _zapretVersion.Text = installed.Length > 0 ? "v" + installed : "не найдена";
                        _main.UpdateVersions();
                    }));
                }
                catch { }
            });

            thread.IsBackground = true;
            thread.Start();
        }

        private void CheckHapp()
        {
            _btnHappCheck.Enabled = false;
            _happStatus.ForeColor = Theme.Muted;
            _happStatus.Text = "Проверяю на GitHub…";

            string installed = UpdateChecker.GetHappInstalled(_app.Happ.ResolvePath());

            Thread thread = new Thread(delegate()
            {
                string latest = UpdateChecker.CheckHappLatest();

                try
                {
                    BeginInvoke(new Action(delegate()
                    {
                        if (IsDisposed) return;
                        _btnHappCheck.Enabled = true;
                        ApplyCheck(_happStatus, latest, installed, Theme.AccentVpn);
                        _happVersion.Text = installed.Length > 0 ? "v" + installed : "не найдена";
                        _main.UpdateVersions();
                    }));
                }
                catch { }
            });

            thread.IsBackground = true;
            thread.Start();
        }

        private static void ApplyCheck(Label status, string latest, string installed, Color accent)
        {
            if (string.IsNullOrEmpty(latest))
            {
                status.ForeColor = Theme.Danger;
                status.Text = "Не удалось проверить";
                return;
            }

            if (installed.Length == 0)
            {
                status.ForeColor = Theme.Muted;
                status.Text = "Последняя версия: " + latest;
                return;
            }

            if (UpdateChecker.IsNewer(latest, installed))
            {
                status.ForeColor = accent;
                status.Text = "Доступна " + latest;
            }
            else
            {
                status.ForeColor = Theme.Good;
                status.Text = "Актуально · " + latest;
            }
        }

        private void OpenServiceBat()
        {
            string bat = _app.Zapret.ServiceBatPath;
            if (bat == null || !File.Exists(bat))
            {
                MessageBox.Show(FindForm(), "Файл service.bat не найден. Проверьте путь к папке запрета.",
                    "Запрет", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                ProcessStartInfo info = new ProcessStartInfo(bat);
                info.WorkingDirectory = Path.GetDirectoryName(bat);
                info.UseShellExecute = true;
                Process.Start(info);
            }
            catch (Exception ex)
            {
                MessageBox.Show(FindForm(), ex.Message, "Запрет",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OpenHapp()
        {
            Thread thread = new Thread(delegate()
            {
                try { _app.Happ.OpenOnly(); }
                catch (Exception ex)
                {
                    try
                    {
                        BeginInvoke(new Action(delegate()
                        {
                            MessageBox.Show(FindForm(), ex.Message, "Happ",
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
                        }));
                    }
                    catch { }
                }
            });

            thread.IsBackground = true;
            thread.Start();
        }

        private void OpenUrl(string url)
        {
            try
            {
                ProcessStartInfo info = new ProcessStartInfo(url);
                info.UseShellExecute = true;
                Process.Start(info);
            }
            catch (Exception ex)
            {
                Log.Warn("Не удалось открыть ссылку " + url + ": " + ex.Message);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _tip.Dispose();
            base.Dispose(disposing);
        }
    }
}
