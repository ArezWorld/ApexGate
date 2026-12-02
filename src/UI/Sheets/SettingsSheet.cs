using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace VpnZapretTray
{
    public class SettingsSheet : SheetContent
    {
        private readonly TrayApp _app;

        private FlatButton _strategy;
        private Label _hint;
        private Label _note;
        private Toggle _autoConnect;
        private Toggle _hideHapp;
        private Toggle _autoStart;
        private Toggle _startMin;
        private FlatButton _scaleSmall;
        private FlatButton _scaleNormal;
        private FlatButton _scaleLarge;
        private FlatButton _opacity100;
        private FlatButton _opacity95;
        private FlatButton _opacity90;
        private ContextMenuStrip _strategyMenu;
        private DateTime _strategyMenuClosedAt = DateTime.MinValue;
        private readonly ToolTip _tip = new ToolTip();

        private bool _loading;

        public bool IsStrategyMenuOpen
        {
            get { return _strategyMenu != null && _strategyMenu.Visible; }
        }

        public SettingsSheet(TrayApp app)
        {
            _app = app;

            AddLabel("СТРАТЕГИЯ", 0, 0, 200, 14, 8.5f, true, Theme.Dim);

            _strategy = AddButton("—", 0, 17, 388, 34, ButtonStyle.Normal);
            _strategy.ShowChevron = true;
            _strategy.Click += delegate { ShowStrategies(); };

            _hint = AddLabel("", 2, 54, 384, 16, 9f, false, Theme.Muted);

            AddSeparator(76);

            _autoConnect = AddToggle("Подключать Happ", 0, 80, 190);
            _autoConnect.CheckedChanged += delegate
            {
                if (_loading) return;
                _app.Settings.AutoConnectHapp = _autoConnect.Checked;
                _app.SaveSettings();
            };

            _hideHapp = AddToggle("Скрыть окно Happ", 198, 80, 190);
            _hideHapp.CheckedChanged += delegate
            {
                if (_loading) return;
                _app.Settings.HideHappWindow = _hideHapp.Checked;
                _app.SaveSettings();
            };

            _autoStart = AddToggle("Автозапуск", 0, 110, 190);
            _autoStart.CheckedChanged += AutoStartChanged;

            _startMin = AddToggle("Старт в трее", 198, 110, 190);
            _startMin.CheckedChanged += delegate
            {
                if (_loading) return;
                _app.Settings.StartMinimized = _startMin.Checked;
                _app.SaveSettings();
            };

            AddSeparator(142);

            AddLabel("Шрифт", 0, 148, 70, 20, 10f, false, Theme.Text);

            _scaleSmall = AddButton("Мелкий", 76, 145, 96, 26, ButtonStyle.Normal);
            _scaleSmall.CenterText = true;
            _scaleSmall.Click += delegate { SetTextScale(0.9f); };

            _scaleNormal = AddButton("Обычный", 178, 145, 96, 26, ButtonStyle.Normal);
            _scaleNormal.CenterText = true;
            _scaleNormal.Click += delegate { SetTextScale(1.0f); };

            _scaleLarge = AddButton("Крупный", 280, 145, 96, 26, ButtonStyle.Normal);
            _scaleLarge.CenterText = true;
            _scaleLarge.Click += delegate { SetTextScale(1.15f); };

            AddLabel("Прозрачность", 0, 176, 120, 20, 10f, false, Theme.Text);

            _opacity100 = AddButton("100%", 124, 173, 80, 26, ButtonStyle.Normal);
            _opacity100.CenterText = true;
            _opacity100.Click += delegate { SetOpacity(1f); };

            _opacity95 = AddButton("95%", 210, 173, 80, 26, ButtonStyle.Normal);
            _opacity95.CenterText = true;
            _opacity95.Click += delegate { SetOpacity(0.95f); };

            _opacity90 = AddButton("90%", 296, 173, 80, 26, ButtonStyle.Normal);
            _opacity90.CenterText = true;
            _opacity90.Click += delegate { SetOpacity(0.90f); };

            _note = AddLabel("Шрифт и прозрачность — сразу.",
                0, 202, 388, 16, 8.5f, false, Theme.Muted);

            FlatButton hide = AddButton("В трей", 150, 222, 80, 24, ButtonStyle.Ghost);
            hide.Click += delegate
            {
                Form form = FindForm();
                if (form != null) form.Hide();
                _app.NotifyHiddenToTray();
            };

            FlatButton exit = AddButton("Выход", 236, 222, 152, 24, ButtonStyle.Ghost);
            exit.ForeColor = Theme.Danger;
            exit.Click += delegate
            {
                if (MessageBox.Show(FindForm(), "Закрыть приложение?", "ApexGate · VPN / Запрет",
                        MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

                _app.ExitApplication();
            };
        }

        public override void RefreshData()
        {
            _loading = true;

            _autoConnect.SetCheckedSilent(_app.Settings.AutoConnectHapp);
            _hideHapp.SetCheckedSilent(_app.Settings.HideHappWindow);
            _startMin.SetCheckedSilent(_app.Settings.StartMinimized);

            try { _autoStart.SetCheckedSilent(Autostart.IsEnabled()); }
            catch { _autoStart.SetCheckedSilent(false); }

            _loading = false;

            _note.ForeColor = Theme.Muted;
            _note.Text = "Шрифт и прозрачность — сразу.";

            UpdateScaleButtons();
            UpdateOpacityButtons();
            ReloadStrategies();
            UpdateHint();
        }

        public void ReloadStrategies()
        {
            string current = Path.GetFileNameWithoutExtension(_app.Settings.Strategy ?? "");
            _strategy.Text = current.Length > 0 ? current : "Стратегия не выбрана";
            _tip.SetToolTip(_strategy, _strategy.Text);
            UpdateHint();
        }

        private void UpdateHint()
        {
            if (!_app.Zapret.IsValid)
            {
                _hint.ForeColor = Theme.Danger;
                _hint.Text = "Папка zapret не найдена — откройте «Компоненты».";
                return;
            }

            _hint.ForeColor = Theme.Muted;
            _hint.Text = "Смена стратегии перезапустит запрет, если он включён.";
        }

        private void UpdateScaleButtons()
        {
            float scale = _app.Settings.TextScale;

            SetStyle(_scaleSmall, Math.Abs(scale - 0.9f) < 0.01f);
            SetStyle(_scaleNormal, Math.Abs(scale - 1.0f) < 0.01f);
            SetStyle(_scaleLarge, Math.Abs(scale - 1.15f) < 0.01f);
        }

        private void UpdateOpacityButtons()
        {
            float opacity = _app.Settings.WindowOpacity;

            SetStyle(_opacity100, Math.Abs(opacity - 1f) < 0.01f);
            SetStyle(_opacity95, Math.Abs(opacity - 0.95f) < 0.01f);
            SetStyle(_opacity90, Math.Abs(opacity - 0.90f) < 0.01f);
        }

        private static void SetStyle(FlatButton button, bool selected)
        {
            button.Style = selected ? ButtonStyle.Accent : ButtonStyle.Normal;
            button.Invalidate();
        }

        private void SetTextScale(float scale)
        {
            if (Math.Abs(_app.Settings.TextScale - scale) < 0.001f)
            {
                UpdateScaleButtons();
                return;
            }

            _app.Settings.TextScale = scale;
            _app.SaveSettings();
            UpdateScaleButtons();

            _note.ForeColor = Theme.Muted;
            _note.Text = "Применяю размер…";
            _app.ScheduleUiReload();
        }

        private void SetOpacity(float opacity)
        {
            _app.Settings.WindowOpacity = opacity;
            _app.SaveSettings();
            _app.ApplyOpacity();
            UpdateOpacityButtons();

            _note.ForeColor = Theme.Muted;
            _note.Text = "Прозрачность применена.";
        }

        private void ShowStrategies()
        {
            if (_strategyMenu != null)
            {
                if (_strategyMenu.Visible)
                {
                    try { _strategyMenu.Close(); } catch { }
                    _strategyMenuClosedAt = DateTime.UtcNow;
                    return;
                }

                _strategyMenu.Dispose();
                _strategyMenu = null;
            }

            // Меню могло закрыться само от повторного клика по кнопке.
            if ((DateTime.UtcNow - _strategyMenuClosedAt).TotalMilliseconds < 250)
                return;

            ContextMenuStrip menu = MenuTheme.Create();
            List<string> strategies = _app.Zapret.ListStrategies();
            string current = Path.GetFileNameWithoutExtension(_app.Settings.Strategy ?? "");

            if (strategies.Count == 0)
            {
                ToolStripMenuItem empty = new ToolStripMenuItem("Стратегии не найдены");
                empty.Enabled = false;
                menu.Items.Add(empty);
            }
            else
            {
                foreach (string file in strategies)
                {
                    string name = Path.GetFileNameWithoutExtension(file);
                    ToolStripMenuItem item = new ToolStripMenuItem(
                        (string.Equals(name, current, StringComparison.OrdinalIgnoreCase) ? "✓  " : "    ") + name);
                    item.ForeColor = Theme.Text;
                    item.Click += delegate { ApplyStrategy(name); };
                    menu.Items.Add(item);
                }
            }

            menu.Closed += delegate { _strategyMenuClosedAt = DateTime.UtcNow; };

            _strategyMenu = menu;
            menu.MinimumSize = new Size(_strategy.Width, 0);
            menu.Show(_strategy, new Point(0, _strategy.Height + 4));
        }

        private void ApplyStrategy(string name)
        {
            _app.Settings.Strategy = name + ".bat";
            _app.SaveSettings();

            if (_app.CurrentMode == Mode.Zapret)
                _app.SetMode(Mode.Zapret);
            else
                _app.RefreshNow();

            ReloadStrategies();
        }

        private void AutoStartChanged(object sender, EventArgs e)
        {
            if (_loading) return;

            try
            {
                Autostart.SetEnabled(_autoStart.Checked);
            }
            catch (Exception ex)
            {
                _loading = true;
                try { _autoStart.SetCheckedSilent(Autostart.IsEnabled()); }
                catch { _autoStart.SetCheckedSilent(false); }
                _loading = false;

                MessageBox.Show(FindForm(), ex.Message, "Автозапуск",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _tip.Dispose();
                if (_strategyMenu != null)
                {
                    _strategyMenu.Dispose();
                    _strategyMenu = null;
                }
            }

            base.Dispose(disposing);
        }
    }
}
