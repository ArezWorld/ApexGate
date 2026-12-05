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

        private readonly ComponentCard _zapretCard;
        private readonly ComponentCard _happCard;
        private readonly ComponentCard _v2rayCard;

        public ComponentsSheet(TrayApp app, MainForm main)
        {
            _app = app;
            _main = main;

            _zapretCard = CreateCard("Запрет", "Выбрать папку", ZapretUrl, 8);
            _happCard = CreateCard("Happ", "Выбрать файл", HappUrl, 104);
            _v2rayCard = CreateCard("v2rayN", "Выбрать файл", V2rayNUrl, 200);

            _zapretCard.BrowseClicked += delegate { BrowseZapret(); };
            _zapretCard.CheckClicked += delegate { CheckZapret(); };
            _zapretCard.RepoClicked += delegate { OpenUrl(ZapretUrl); };

            _happCard.BrowseClicked += delegate { BrowseHapp(); };
            _happCard.CheckClicked += delegate { CheckHapp(); };
            _happCard.RepoClicked += delegate { OpenUrl(HappUrl); };

            _v2rayCard.BrowseClicked += delegate { BrowseV2rayN(); };
            _v2rayCard.CheckClicked += delegate { CheckV2rayN(); };
            _v2rayCard.RepoClicked += delegate { OpenUrl(V2rayNUrl); };

            FlatButton service = AddButton("service.bat", 8, 296, 150, 32, ButtonStyle.Normal);
            service.Click += delegate { OpenServiceBat(); };

            FlatButton openHapp = AddButton("Открыть Happ", 164, 296, 150, 32, ButtonStyle.Normal);
            openHapp.Click += delegate { OpenHapp(); };

            FlatButton openV2ray = AddButton("Открыть v2rayN", 322, 296, 170, 32, ButtonStyle.Normal);
            openV2ray.Click += delegate { OpenV2rayN(); };

            AddLabel("Изменения сохраняются сразу.", 8, 336, 704, 18, 12f, false, Theme.Muted);
        }

        private ComponentCard CreateCard(string title, string browseText, string url, int y)
        {
            ComponentCard card = new ComponentCard(title, browseText, url);
            card.Location = new Point(Ui.S(8), Ui.S(y));
            card.Size = new Size(Ui.S(704), Ui.S(88));
            Controls.Add(card);
            return card;
        }

        public override void RefreshData()
        {
            _zapretCard.SetPath(_app.Settings.ZapretPath);
            _happCard.SetPath(_app.Settings.HappPath);
            _v2rayCard.SetPath(_app.Settings.V2rayNPath);
            UpdateVersions();
        }

        public void UpdateVersions()
        {
            string zapret = UpdateChecker.GetZapretInstalled(_app.Zapret.Dir);
            string happ = UpdateChecker.GetHappInstalled(_app.Happ.ResolvePath());
            string v2ray = UpdateChecker.GetV2rayNInstalled(_app.V2rayN.ResolvePath());

            _zapretCard.SetVersion(zapret);
            _happCard.SetVersion(happ);
            _v2rayCard.SetVersion(v2ray);

            if (!_app.Zapret.IsValid)
                _zapretCard.SetStatus("Не найдено", false);
            else
                _zapretCard.SetStatus("Найдено", true);

            if (!File.Exists(_app.Happ.ResolvePath()))
                _happCard.SetStatus("Не найдено", false);
            else
                _happCard.SetStatus("Найдено", true);

            string v2Path = _app.V2rayN.ResolvePath();
            if (string.IsNullOrEmpty(v2Path) || !File.Exists(v2Path))
                _v2rayCard.SetStatus("Не найдено", false);
            else if (_app.V2rayN.IsTunUp())
                _v2rayCard.SetStatus("Найдено · TUN xray_tun", true);
            else
                _v2rayCard.SetStatus("Найдено", true);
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
                if (name.Equals("winws.exe", StringComparison.OrdinalIgnoreCase) ||
                    name.Equals("winws2.exe", StringComparison.OrdinalIgnoreCase))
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
            _zapretCard.CheckButton.Enabled = false;
            _zapretCard.StatusLabel.ForeColor = Theme.Muted;
            _zapretCard.StatusLabel.Text = "Проверяю на GitHub…";

            string installed = UpdateChecker.GetZapretInstalled(_app.Zapret.Dir);

            Thread thread = new Thread(delegate()
            {
                string latest = UpdateChecker.CheckZapretLatest();

                try
                {
                    BeginInvoke(new Action(delegate()
                    {
                        if (IsDisposed) return;
                        _zapretCard.CheckButton.Enabled = true;
                        ApplyCheck(_zapretCard.StatusLabel, latest, installed, Theme.AccentZapret);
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
            _happCard.CheckButton.Enabled = false;
            _happCard.StatusLabel.ForeColor = Theme.Muted;
            _happCard.StatusLabel.Text = "Проверяю на GitHub…";

            string installed = UpdateChecker.GetHappInstalled(_app.Happ.ResolvePath());

            Thread thread = new Thread(delegate()
            {
                string latest = UpdateChecker.CheckHappLatest();

                try
                {
                    BeginInvoke(new Action(delegate()
                    {
                        if (IsDisposed) return;
                        _happCard.CheckButton.Enabled = true;
                        ApplyCheck(_happCard.StatusLabel, latest, installed, Theme.AccentVpn);
                        _main.UpdateVersions();
                    }));
                }
                catch { }
            });

            thread.IsBackground = true;
            thread.Start();
        }

        private void CheckV2rayN()
        {
            RefreshData();
            _main.UpdateVersions();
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

        private void OpenV2rayN()
        {
            Thread thread = new Thread(delegate()
            {
                try { _app.V2rayN.OpenOnly(); }
                catch (Exception ex)
                {
                    try
                    {
                        BeginInvoke(new Action(delegate()
                        {
                            MessageBox.Show(FindForm(), ex.Message, "v2rayN",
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
    }
}
