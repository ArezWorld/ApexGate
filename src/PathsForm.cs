using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace VpnZapretTray
{
    public class PathsForm : Form
    {
        private const string ZapretUrl = "https://github.com/Flowseal/zapret-discord-youtube/releases";
        private const string HappUrl = "https://github.com/Happ-proxy/happ-desktop/releases";

        private readonly TrayApp _app;
        private readonly SettingsForm _main;

        private TextBox _txtZapret;
        private TextBox _txtHapp;
        private Label _lblHint;
        private Label _lblZapretVersion;
        private Label _lblHappVersion;
        private Label _lblZapretStatus;
        private Label _lblHappStatus;
        private Button _btnCheckZapret;
        private Button _btnCheckHapp;
        private LogoButton _zapretLogo;
        private LogoButton _happLogo;
        private ToolTip _tip;

        public PathsForm(TrayApp app, SettingsForm main)
        {
            _app = app;
            _main = main;

            Text = "Настройки путей";
            ClientSize = new Size(560, 460);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Theme.Bg;
            ForeColor = Theme.Text;
            Font = new Font("Segoe UI", 10f);
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96f, 96f);
            DoubleBuffered = true;

            try
            {
                Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            }
            catch { }

            BuildUi();
            LoadValues();
        }

        private void BuildUi()
        {
            Controls.Add(SettingsForm.MakeLabel("Настройки путей", 24, 16, 380, 30, 14f, true, Theme.Text));
            Controls.Add(SettingsForm.MakeLabel(
                "Где лежат zapret и Happ. Стратегия выбирается в главном окне.",
                24, 48, 512, 20, 9f, false, Theme.Muted));

            AddSeparator(80);

            Controls.Add(SettingsForm.MakeLabel("Папка zapret (service.bat, bin\\winws.exe):", 24, 96, 480, 20, 9f, false, Theme.Muted));

            _txtZapret = SettingsForm.MakeText(24, 118, 404);
            _txtZapret.Leave += delegate
            {
                if (!string.Equals(_txtZapret.Text, _app.Settings.ZapretPath, StringComparison.OrdinalIgnoreCase))
                    ApplyZapretPath(_txtZapret.Text);
            };
            Controls.Add(_txtZapret);

            Button btnFolder = SettingsForm.MakeButton("Папка…", 434, 117, 102, 30);
            btnFolder.Click += delegate { BrowseZapretFolder(); };
            Controls.Add(btnFolder);

            _lblHint = SettingsForm.MakeLabel("", 24, 150, 512, 20, 8.5f, false, Color.FromArgb(108, 114, 128));
            Controls.Add(_lblHint);

            _lblZapretVersion = SettingsForm.MakeLabel("Версия: —", 24, 174, 140, 22, 9f, false, Theme.Muted);
            Controls.Add(_lblZapretVersion);

            _btnCheckZapret = SettingsForm.MakeButton("Проверить", 174, 172, 100, 26);
            _btnCheckZapret.Font = new Font("Segoe UI", 8.5f);
            _btnCheckZapret.Click += delegate { CheckZapret(); };
            Controls.Add(_btnCheckZapret);

            _lblZapretStatus = SettingsForm.MakeLabel("—", 284, 174, 252, 22, 8.5f, false, Theme.Muted);
            Controls.Add(_lblZapretStatus);

            Controls.Add(SettingsForm.MakeLabel("Happ.exe:", 24, 210, 200, 20, 9f, false, Theme.Muted));

            _txtHapp = SettingsForm.MakeText(24, 232, 404);
            _txtHapp.Leave += delegate
            {
                string value = _txtHapp.Text.Trim();
                if (value.Length > 0 && !string.Equals(value, _app.Settings.HappPath, StringComparison.OrdinalIgnoreCase))
                {
                    _app.Settings.HappPath = value;
                    _app.SaveSettings();
                    RefreshHapp();
                }
            };
            Controls.Add(_txtHapp);

            Button btnHappFile = SettingsForm.MakeButton("Файл…", 434, 231, 102, 30);
            btnHappFile.Click += delegate { BrowseHappFile(); };
            Controls.Add(btnHappFile);

            _lblHappVersion = SettingsForm.MakeLabel("Версия: —", 24, 264, 140, 22, 9f, false, Theme.Muted);
            Controls.Add(_lblHappVersion);

            _btnCheckHapp = SettingsForm.MakeButton("Проверить", 174, 262, 100, 26);
            _btnCheckHapp.Font = new Font("Segoe UI", 8.5f);
            _btnCheckHapp.Click += delegate { CheckHapp(); };
            Controls.Add(_btnCheckHapp);

            _lblHappStatus = SettingsForm.MakeLabel("—", 284, 264, 252, 22, 8.5f, false, Theme.Muted);
            Controls.Add(_lblHappStatus);

            Button btnOpenHapp = SettingsForm.MakeButton("Открыть Happ", 24, 300, 132, 30);
            btnOpenHapp.Click += delegate { OpenHapp(); };
            Controls.Add(btnOpenHapp);

            Button btnManager = SettingsForm.MakeButton("Менеджер service.bat", 166, 300, 190, 30);
            btnManager.Click += delegate { OpenServiceBat(); };
            Controls.Add(btnManager);

            AddSeparator(344);

            Controls.Add(SettingsForm.MakeLabel(
                "Изменения сохраняются сразу.",
                24, 356, 512, 20, 8.5f, false, Color.FromArgb(108, 114, 128)));

            Button btnClose = SettingsForm.MakeButton("Закрыть", 24, 404, 120, 34);
            btnClose.Click += delegate { Close(); };
            Controls.Add(btnClose);

            _zapretLogo = new LogoButton(ZapretUrl, "Z", Theme.BgSoft, Theme.Text);
            _zapretLogo.Location = new Point(474, 408);
            Controls.Add(_zapretLogo);

            _happLogo = new LogoButton(HappUrl, "H", Theme.BgSoft, Theme.Text);
            _happLogo.Location = new Point(510, 408);
            Controls.Add(_happLogo);

            _tip = new ToolTip();
            _tip.SetToolTip(_zapretLogo, "Открыть релизы zapret-discord-youtube");
            _tip.SetToolTip(_happLogo, "Открыть релизы Happ");
        }

        private void AddSeparator(int y)
        {
            Panel line = new Panel();
            line.Location = new Point(24, y);
            line.Size = new Size(512, 1);
            line.BackColor = Theme.Border;
            Controls.Add(line);
        }

        private void LoadValues()
        {
            _txtZapret.Text = _app.Settings.ZapretPath;
            _txtHapp.Text = _app.Settings.HappPath;

            UpdateHint();
            UpdateVersions();
            UpdateHappLogo();
        }

        private void UpdateHint()
        {
            if (_app.Zapret.IsValid)
            {
                _lblHint.ForeColor = Theme.Muted;
                _lblHint.Text = "Папка найдена: service.bat и bin\\winws.exe на месте.";
            }
            else
            {
                _lblHint.ForeColor = Theme.Danger;
                _lblHint.Text = "Не найдены service.bat или bin\\winws.exe.";
            }
        }

        private void UpdateVersions()
        {
            string zapret = UpdateChecker.GetZapretInstalled(_app.Zapret.Dir);
            string happ = UpdateChecker.GetHappInstalled(_app.Happ.ResolvePath());

            _lblZapretVersion.Text = "Версия: " + (zapret.Length > 0 ? zapret : "—");
            _lblHappVersion.Text = "Версия: " + (happ.Length > 0 ? happ : "—");
        }

        private void UpdateHappLogo()
        {
            try
            {
                string path = _app.Happ.ResolvePath();
                if (!string.IsNullOrEmpty(path) && File.Exists(path))
                {
                    using (Icon icon = Icon.ExtractAssociatedIcon(path))
                    {
                        if (icon != null)
                        {
                            _happLogo.SetImage(icon.ToBitmap());
                            return;
                        }
                    }
                }
            }
            catch { }

            _happLogo.SetImage(null);
        }

        private void BrowseZapretFolder()
        {
            using (FolderBrowserDialog dlg = new FolderBrowserDialog())
            {
                dlg.Description = "Выберите папку zapret (где лежит service.bat)";
                dlg.SelectedPath = SafeDir(_app.Settings.ZapretPath);
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                ApplyZapretPath(dlg.SelectedPath);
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
                {
                    dir = Path.GetDirectoryName(dir);
                }
                else if (name.EndsWith(".bat", StringComparison.OrdinalIgnoreCase) &&
                         !name.StartsWith("service", StringComparison.OrdinalIgnoreCase))
                {
                    strategy = name;
                }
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
            _txtZapret.Text = _app.Settings.ZapretPath;
            _app.SaveSettings();

            UpdateHint();
            UpdateVersions();
            _lblZapretStatus.Text = "—";
            _lblZapretStatus.ForeColor = Theme.Muted;

            _main.ReloadStrategies();
            _main.UpdateHint();
            _main.UpdateVersions();
        }

        private void BrowseHappFile()
        {
            using (OpenFileDialog dlg = new OpenFileDialog())
            {
                dlg.Title = "Выберите Happ.exe";
                dlg.Filter = "Happ.exe|Happ.exe|Программы (*.exe)|*.exe|Все файлы (*.*)|*.*";
                dlg.InitialDirectory = SafeDir(_app.Settings.HappPath);
                if (dlg.ShowDialog(this) != DialogResult.OK) return;

                _app.Settings.HappPath = dlg.FileName;
                _txtHapp.Text = dlg.FileName;
                _app.SaveSettings();
                RefreshHapp();
            }
        }

        private void RefreshHapp()
        {
            UpdateVersions();
            UpdateHappLogo();
            _lblHappStatus.Text = "—";
            _lblHappStatus.ForeColor = Theme.Muted;
            _main.UpdateVersions();
        }

        private void CheckZapret()
        {
            _btnCheckZapret.Enabled = false;
            _lblZapretStatus.ForeColor = Theme.Muted;
            _lblZapretStatus.Text = "Проверяю…";

            string installed = UpdateChecker.GetZapretInstalled(_app.Zapret.Dir);

            Thread t = new Thread(delegate()
            {
                string latest = UpdateChecker.CheckZapretLatest();

                try
                {
                    BeginInvoke(new Action(delegate()
                    {
                        if (IsDisposed) return;

                        _btnCheckZapret.Enabled = true;
                        ApplyCheckResult(_lblZapretStatus, latest, installed, Theme.AccentZapret);
                        _main.UpdateVersions();
                    }));
                }
                catch { }
            });
            t.IsBackground = true;
            t.Start();
        }

        private void CheckHapp()
        {
            _btnCheckHapp.Enabled = false;
            _lblHappStatus.ForeColor = Theme.Muted;
            _lblHappStatus.Text = "Проверяю…";

            string installed = UpdateChecker.GetHappInstalled(_app.Happ.ResolvePath());

            Thread t = new Thread(delegate()
            {
                string latest = UpdateChecker.CheckHappLatest();

                try
                {
                    BeginInvoke(new Action(delegate()
                    {
                        if (IsDisposed) return;

                        _btnCheckHapp.Enabled = true;
                        ApplyCheckResult(_lblHappStatus, latest, installed, Theme.AccentVpn);
                        _main.UpdateVersions();
                    }));
                }
                catch { }
            });
            t.IsBackground = true;
            t.Start();
        }

        private static void ApplyCheckResult(Label status, string latest, string installed, Color accent)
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
                status.Text = "Последняя: " + latest;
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
                status.Text = "Актуально";
            }
        }

        private void OpenServiceBat()
        {
            string bat = _app.Zapret.ServiceBatPath;
            if (bat == null || !File.Exists(bat))
            {
                MessageBox.Show(this, "Файл service.bat не найден. Проверьте путь к папке запрета.",
                    "Запрет", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(bat);
                psi.WorkingDirectory = Path.GetDirectoryName(bat);
                psi.UseShellExecute = true;
                Process.Start(psi);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Запрет", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OpenHapp()
        {
            Thread t = new Thread(delegate()
            {
                try
                {
                    _app.Happ.OpenOnly();
                }
                catch (Exception ex)
                {
                    ShowError(ex.Message);
                }
            });
            t.IsBackground = true;
            t.Start();
        }

        private void ShowError(string message)
        {
            try
            {
                if (!IsDisposed && IsHandleCreated)
                {
                    BeginInvoke(new Action(delegate()
                    {
                        MessageBox.Show(this, message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }));
                }
            }
            catch { }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);

            try
            {
                int dark = 1;
                if (Native.DwmSetWindowAttribute(Handle, 20, ref dark, sizeof(int)) != 0)
                {
                    Native.DwmSetWindowAttribute(Handle, 19, ref dark, sizeof(int));
                }
            }
            catch { }
        }
    }
}
