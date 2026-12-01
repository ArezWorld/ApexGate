using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace VpnZapretTray
{
    public class SettingsForm : Form
    {
        private readonly TrayApp _app;

        private ModeSwitch _switch;
        private Label _lblZapretVersion;
        private Label _lblHappVersion;
        private ComboBox _cmbStrategy;
        private CheckBox _chkAutoConnect;
        private CheckBox _chkHideHapp;
        private CheckBox _chkAutoStart;
        private CheckBox _chkStartMin;
        private Label _lblHint;
        private Label _lblError;
        private Button _btnExit;
        private GearButton _btnPaths;
        private HelpButton _btnHelp;
        private ToolTip _tip;

        private bool _loading;
        private bool _forceClose;

        public SettingsForm(TrayApp app)
        {
            _app = app;

            Text = "VPN / Запрет";
            ClientSize = new Size(560, 490);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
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
            Controls.Add(MakeLabel("VPN / Запрет", 24, 14, 380, 34, 16f, true, Theme.Text));

            _lblZapretVersion = MakeLabel("Запрет —", 26, 52, 200, 18, 9f, false, Theme.Muted);
            _lblZapretVersion.TextAlign = ContentAlignment.MiddleCenter;
            Controls.Add(_lblZapretVersion);

            _lblHappVersion = MakeLabel("Happ —", 334, 52, 200, 18, 9f, false, Theme.Muted);
            _lblHappVersion.TextAlign = ContentAlignment.MiddleCenter;
            Controls.Add(_lblHappVersion);

            _btnPaths = new GearButton();
            _btnPaths.Location = new Point(506, 16);
            _btnPaths.Size = new Size(30, 30);
            _btnPaths.Click += delegate { OpenPaths(); };
            Controls.Add(_btnPaths);

            _btnHelp = new HelpButton();
            _btnHelp.Location = new Point(470, 16);
            _btnHelp.Size = new Size(30, 30);
            _btnHelp.Click += delegate { OpenHelp(); };
            Controls.Add(_btnHelp);

            _tip = new ToolTip();
            _tip.SetToolTip(_btnPaths, "Настройки путей");
            _tip.SetToolTip(_btnHelp, "Справка");

            _switch = new ModeSwitch();
            _switch.Location = new Point(24, 80);
            _switch.Size = new Size(512, 56);
            _switch.ValueChanged += delegate { _app.SetMode(_switch.Value); };
            Controls.Add(_switch);

            AddSeparator(150);

            Controls.Add(MakeLabel("Стратегия", 24, 164, 512, 24, 11f, true, Theme.Text));

            _cmbStrategy = new ComboBox();
            _cmbStrategy.Location = new Point(24, 188);
            _cmbStrategy.Size = new Size(512, 30);
            _cmbStrategy.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbStrategy.FlatStyle = FlatStyle.Flat;
            _cmbStrategy.BackColor = Theme.BgSoft;
            _cmbStrategy.ForeColor = Theme.Text;
            _cmbStrategy.DrawMode = DrawMode.OwnerDrawFixed;
            _cmbStrategy.ItemHeight = 22;
            _cmbStrategy.Font = new Font("Segoe UI", 9.5f);
            _cmbStrategy.DrawItem += StrategyDrawItem;
            _cmbStrategy.SelectedIndexChanged += delegate
            {
                if (_loading) return;
                if (_cmbStrategy.SelectedIndex < 0) return;

                _app.Settings.Strategy = _cmbStrategy.SelectedItem.ToString() + ".bat";
                _app.SaveSettings();
                UpdateHint();

                if (_app.CurrentMode == Mode.Zapret)
                    _app.SetMode(Mode.Zapret);
            };
            Controls.Add(_cmbStrategy);

            _lblHint = MakeLabel("", 24, 224, 512, 20, 8.5f, false, Color.FromArgb(108, 114, 128));
            Controls.Add(_lblHint);

            AddSeparator(256);

            _chkAutoConnect = MakeCheck("Автоматически подключать Happ (deep link)", 24, 272, 512, 26);
            _chkAutoConnect.CheckedChanged += delegate
            {
                if (_loading) return;
                _app.Settings.AutoConnectHapp = _chkAutoConnect.Checked;
                _app.SaveSettings();
            };
            Controls.Add(_chkAutoConnect);

            _chkHideHapp = MakeCheck("Не показывать окно Happ (запускать в трее)", 24, 300, 512, 26);
            _chkHideHapp.CheckedChanged += delegate
            {
                if (_loading) return;
                _app.Settings.HideHappWindow = _chkHideHapp.Checked;
                _app.SaveSettings();
            };
            Controls.Add(_chkHideHapp);

            _chkAutoStart = MakeCheck("Запускать при входе в Windows (без запроса UAC)", 24, 328, 512, 26);
            _chkAutoStart.CheckedChanged += AutoStartChanged;
            Controls.Add(_chkAutoStart);

            _chkStartMin = MakeCheck("При запуске открывать только в трее", 24, 356, 512, 26);
            _chkStartMin.CheckedChanged += delegate
            {
                if (_loading) return;
                _app.Settings.StartMinimized = _chkStartMin.Checked;
                _app.SaveSettings();
            };
            Controls.Add(_chkStartMin);

            _lblError = MakeLabel("", 24, 386, 512, 18, 8.5f, false, Theme.Danger);
            Controls.Add(_lblError);

            _btnExit = MakeButton("Выход", 180, 414, 200, 38);
            _btnExit.Font = new Font("Segoe UI", 10f);
            _btnExit.Click += delegate
            {
                _forceClose = true;
                _app.ExitApplication();
            };
            Controls.Add(_btnExit);

            Label version = MakeLabel("v1.7.2", 212, 466, 136, 18, 8f, false, Color.FromArgb(96, 102, 116));
            version.TextAlign = ContentAlignment.MiddleCenter;
            Controls.Add(version);
        }

        private void OpenHelp()
        {
            using (HelpForm help = new HelpForm())
            {
                help.ShowDialog(this);
            }
        }

        private void OpenPaths()
        {
            using (PathsForm dlg = new PathsForm(_app, this))
            {
                dlg.ShowDialog(this);
            }

            ReloadStrategies();
            UpdateHint();
            UpdateVersions();
        }

        private void AddSeparator(int y)
        {
            Panel line = new Panel();
            line.Location = new Point(24, y);
            line.Size = new Size(512, 1);
            line.BackColor = Theme.Border;
            Controls.Add(line);
        }

        private static void AddSectionLabel(string text, int y)
        {
            // Секционный заголовок рисуется отдельным Label на форме.
        }

        internal static Label MakeSection(string text, int y)
        {
            Label l = new Label();
            l.Text = text;
            l.Location = new Point(24, y);
            l.Size = new Size(512, 18);
            l.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            l.ForeColor = Color.FromArgb(108, 114, 128);
            l.BackColor = Color.Transparent;
            return l;
        }

        internal static Label MakeLabel(string text, int x, int y, int w, int h, float size, bool bold, Color color)
        {
            Label l = new Label();
            l.Text = text;
            l.Location = new Point(x, y);
            l.Size = new Size(w, h);
            l.Font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular);
            l.ForeColor = color;
            l.BackColor = Color.Transparent;
            l.AutoEllipsis = true;
            return l;
        }

        internal static TextBox MakeText(int x, int y, int w)
        {
            TextBox t = new TextBox();
            t.Location = new Point(x, y);
            t.Size = new Size(w, 28);
            t.BorderStyle = BorderStyle.FixedSingle;
            t.BackColor = Theme.BgSoft;
            t.ForeColor = Theme.Text;
            t.Font = new Font("Segoe UI", 9.5f);
            return t;
        }

        internal static Button MakeButton(string text, int x, int y, int w, int h)
        {
            Button b = new Button();
            b.Text = text;
            b.Location = new Point(x, y);
            b.Size = new Size(w, h);
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderColor = Theme.Border;
            b.FlatAppearance.MouseOverBackColor = Theme.CardHover;
            b.FlatAppearance.MouseDownBackColor = Theme.CardHover;
            b.BackColor = Theme.BgSoft;
            b.ForeColor = Theme.Text;
            b.Font = new Font("Segoe UI", 9f);
            b.Cursor = Cursors.Hand;
            return b;
        }

        internal static CheckBox MakeCheck(string text, int x, int y, int w, int h)
        {
            CheckBox c = new DarkCheckBox();
            c.Text = text;
            c.Location = new Point(x, y);
            c.Size = new Size(w, h);
            c.ForeColor = Theme.Text;
            c.Font = new Font("Segoe UI", 9f);
            c.Cursor = Cursors.Hand;
            return c;
        }

        private void StrategyDrawItem(object sender, DrawItemEventArgs e)
        {
            e.DrawBackground();

            Color bg = (e.State & DrawItemState.Selected) != 0 ? Theme.CardHover : Theme.BgSoft;
            using (SolidBrush b = new SolidBrush(bg))
                e.Graphics.FillRectangle(b, e.Bounds);

            if (e.Index >= 0)
            {
                string text = _cmbStrategy.Items[e.Index].ToString();
                Rectangle r = new Rectangle(e.Bounds.X + 6, e.Bounds.Y, e.Bounds.Width - 10, e.Bounds.Height);
                TextRenderer.DrawText(e.Graphics, text, new Font("Segoe UI", 9f), r, Theme.Text,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }
        }

        private void LoadValues()
        {
            _loading = true;

            _chkAutoConnect.Checked = _app.Settings.AutoConnectHapp;
            _chkHideHapp.Checked = _app.Settings.HideHappWindow;
            _chkStartMin.Checked = _app.Settings.StartMinimized;
            _chkAutoStart.Checked = Autostart.IsEnabled();

            _loading = false;

            ReloadStrategies();
            UpdateHint();
            UpdateVersions();
        }

        internal void UpdateVersions()
        {
            string zapret = UpdateChecker.GetZapretInstalled(_app.Zapret.Dir);
            string happ = UpdateChecker.GetHappInstalled(_app.Happ.ResolvePath());

            SetVersionLabel(_lblZapretVersion, "Запрет", zapret, UpdateChecker.ZapretLatest, Theme.AccentZapret, "");
            SetVersionLabel(_lblHappVersion, "Happ", happ, UpdateChecker.HappLatest, Theme.AccentVpn, _app.Ping.Display);
        }

        private static void SetVersionLabel(Label label, string name, string installed, string latest, Color accent, string suffix)
        {
            if (string.IsNullOrEmpty(installed))
            {
                label.Text = name + " —" + suffix;
                label.ForeColor = Theme.Muted;
                return;
            }

            if (!string.IsNullOrEmpty(latest) && UpdateChecker.IsNewer(latest, installed))
            {
                label.Text = name + " " + installed + " → " + latest + suffix;
                label.ForeColor = accent;
            }
            else
            {
                label.Text = name + " " + installed + suffix;
                label.ForeColor = Theme.Muted;
            }
        }

        public void ReloadStrategies()
        {
            _loading = true;

            _cmbStrategy.Items.Clear();
            foreach (string f in _app.Zapret.ListStrategies())
                _cmbStrategy.Items.Add(Path.GetFileNameWithoutExtension(f));

            string current = Path.GetFileNameWithoutExtension(_app.Settings.Strategy ?? "");
            int index = -1;
            for (int i = 0; i < _cmbStrategy.Items.Count; i++)
            {
                if (string.Equals(_cmbStrategy.Items[i].ToString(), current, StringComparison.OrdinalIgnoreCase))
                {
                    index = i;
                    break;
                }
            }

            if (index >= 0)
            {
                _cmbStrategy.SelectedIndex = index;
            }
            else if (_cmbStrategy.Items.Count > 0)
            {
                _cmbStrategy.SelectedIndex = 0;
                _app.Settings.Strategy = _cmbStrategy.Items[0].ToString() + ".bat";
                _app.SaveSettings();
            }

            _loading = false;
        }

        internal void UpdateHint()
        {
            if (!_app.Zapret.IsValid)
            {
                _lblHint.ForeColor = Theme.Danger;
                _lblHint.Text = "Папка zapret не найдена: укажите её в «Настройках путей».";
                return;
            }

            _lblHint.ForeColor = Color.FromArgb(108, 114, 128);
            _lblHint.Text = "Изменение стратегии перезапустит запрет, если он включён.";
        }

        private void AutoStartChanged(object sender, EventArgs e)
        {
            if (_loading) return;

            try
            {
                Autostart.SetEnabled(_chkAutoStart.Checked);
            }
            catch (Exception ex)
            {
                _loading = true;
                _chkAutoStart.Checked = Autostart.IsEnabled();
                _loading = false;
                MessageBox.Show(this, ex.Message, "Автозапуск", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        public void ShowFromTray()
        {
            _loading = true;
            _chkAutoConnect.Checked = _app.Settings.AutoConnectHapp;
            _chkHideHapp.Checked = _app.Settings.HideHappWindow;
            _chkStartMin.Checked = _app.Settings.StartMinimized;
            _chkAutoStart.Checked = Autostart.IsEnabled();
            _loading = false;

            ReloadStrategies();
            UpdateHint();
            UpdateVersions();

            if (!Visible) Show();
            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            Activate();
            BringToFront();
        }

        public void UpdateState(Mode mode, bool busy, string zapretStatus, string happStatus, string error)
        {
            _switch.Value = mode;
            _switch.Enabled = !busy;
            _switch.SetIndicators(zapretStatus == "работает", happStatus == "подключён");
            UpdateVersions();

            _lblError.Text = error ?? "";
            _btnExit.Enabled = !busy;
            _btnPaths.Enabled = !busy;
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

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!_forceClose && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                Hide();
                _app.NotifyHiddenToTray();
                return;
            }
            base.OnFormClosing(e);
        }

        public void CloseForExit()
        {
            _forceClose = true;
            Close();
        }
    }
}
