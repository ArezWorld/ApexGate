using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace VpnZapretTray
{
    public class SettingsSheet : SheetContent
    {
        private readonly TrayApp _app;

        private FlatButton _strategy;
        private FlatButton _auto;
        private Label _hint;
        private Label _note;
        private CancellationTokenSource _autoCts;
        private bool _autoRunning;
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

            CardPanel zapret = AddCard("Запрет", 8, 8, 346, 104);
            _strategy = CardButton(zapret, "—", 12, 36, 206, 32, ButtonStyle.Normal);
            _strategy.ShowChevron = true;
            _strategy.Click += delegate { ShowStrategies(); };
            _hint = CardLabel(zapret, "", 12, 74, 322, 16, 12f, false, Theme.Muted);

            _auto = CardButton(zapret, "Подбор", 226, 36, 108, 32, ButtonStyle.Normal);
            _auto.Click += delegate { OnAutoClicked(); };
            _tip.SetToolTip(_auto, "Автоматически выбрать самую быструю стратегию zapret");

            CardPanel happ = AddCard("Happ", 366, 8, 346, 104);
            _autoConnect = CardToggle(happ, "Подключать Happ", 12, 36, 322);
            _autoConnect.CheckedChanged += delegate
            {
                if (_loading) return;
                _app.Settings.AutoConnectHapp = _autoConnect.Checked;
                _app.SaveSettings();
            };

            _hideHapp = CardToggle(happ, "Скрыть окно Happ", 12, 70, 322);
            _hideHapp.CheckedChanged += delegate
            {
                if (_loading) return;
                _app.Settings.HideHappWindow = _hideHapp.Checked;
                _app.SaveSettings();
            };

            CardPanel ui = AddCard("Интерфейс", 8, 120, 346, 156);
            CardLabel(ui, "Шрифт", 12, 32, 140, 18, 12f, false, Theme.Soft);

            _scaleSmall = CardButton(ui, "Мелкий", 12, 52, 96, 26, ButtonStyle.Normal);
            _scaleSmall.CenterText = true;
            _scaleSmall.Click += delegate { SetTextScale(0.9f); };

            _scaleNormal = CardButton(ui, "Обычный", 114, 52, 96, 26, ButtonStyle.Normal);
            _scaleNormal.CenterText = true;
            _scaleNormal.Click += delegate { SetTextScale(1.0f); };

            _scaleLarge = CardButton(ui, "Крупный", 216, 52, 96, 26, ButtonStyle.Normal);
            _scaleLarge.CenterText = true;
            _scaleLarge.Click += delegate { SetTextScale(1.15f); };

            CardLabel(ui, "Прозрачность", 12, 86, 140, 18, 12f, false, Theme.Soft);

            _opacity100 = CardButton(ui, "100%", 12, 106, 96, 26, ButtonStyle.Normal);
            _opacity100.CenterText = true;
            _opacity100.Click += delegate { SetOpacity(1f); };

            _opacity95 = CardButton(ui, "95%", 114, 106, 96, 26, ButtonStyle.Normal);
            _opacity95.CenterText = true;
            _opacity95.Click += delegate { SetOpacity(0.95f); };

            _opacity90 = CardButton(ui, "90%", 216, 106, 96, 26, ButtonStyle.Normal);
            _opacity90.CenterText = true;
            _opacity90.Click += delegate { SetOpacity(0.90f); };

            _note = CardLabel(ui, "Размер и прозрачность — сразу.", 12, 134, 322, 18, 11f, false, Theme.Muted);

            CardPanel manage = AddCard("Управление", 366, 120, 346, 156);
            _autoStart = CardToggle(manage, "Автозапуск", 12, 36, 322);
            _autoStart.CheckedChanged += AutoStartChanged;

            _startMin = CardToggle(manage, "Старт в трее", 12, 72, 322);
            _startMin.CheckedChanged += delegate
            {
                if (_loading) return;
                _app.Settings.StartMinimized = _startMin.Checked;
                _app.SaveSettings();
            };

            FlatButton hide = CardButton(manage, "Свернуть в трей", 12, 112, 180, 28, ButtonStyle.Normal);
            hide.Click += delegate
            {
                Form form = FindForm();
                if (form != null) form.Hide();
                _app.NotifyHiddenToTray();
            };

            CardPanel danger = AddCard("Опасные действия", 8, 284, 704, 74);
            CardLabel(danger,
                "Выключает режим или закрывает приложение.",
                12, 34, 310, 28, 11f, false, Theme.Muted);

            FlatButton off = CardButton(danger, "Выключить всё", 342, 30, 170, 32, ButtonStyle.DangerHover);
            off.Click += delegate
            {
                _app.SetMode(Mode.Off);
                _note.ForeColor = Theme.Muted;
                _note.Text = "Все режимы выключаются…";
            };

            FlatButton exit = CardButton(danger, "Выход", 522, 30, 170, 32, ButtonStyle.DangerHover);
            exit.Click += delegate
            {
                if (MessageBox.Show(FindForm(), "Закрыть приложение?", "ApexGate · VPN / Запрет",
                        MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

                _app.ExitApplication();
            };
        }

        private CardPanel AddCard(string title, int x, int y, int w, int h)
        {
            CardPanel card = new CardPanel();
            card.Location = new Point(Ui.S(x), Ui.S(y));
            card.Size = new Size(Ui.S(w), Ui.S(h));
            Controls.Add(card);

            CardLabel(card, title, 12, 8, w - 24, 20, 14f, true, Theme.Text);
            return card;
        }

        private Label CardLabel(Control parent, string text, int x, int y, int w, int h,
            float size, bool bold, Color color)
        {
            Label label = new Label();
            label.Text = text;
            label.Location = new Point(Ui.S(x), Ui.S(y));
            label.Size = new Size(Ui.S(w), h);
            label.Font = Theme.FontPx(size, bold);
            label.Size = new Size(Ui.S(w), Math.Max(Ui.S(h), label.Font.Height + 2));
            label.ForeColor = color;
            label.BackColor = Color.Transparent;
            label.AutoEllipsis = true;
            label.UseMnemonic = false;
            parent.Controls.Add(label);
            return label;
        }

        private FlatButton CardButton(Control parent, string text, int x, int y, int w, int h,
            ButtonStyle style)
        {
            FlatButton button = new FlatButton();
            button.Text = text;
            button.Style = style;
            button.Location = new Point(Ui.S(x), Ui.S(y));
            button.Size = new Size(Ui.S(w), Ui.S(h));
            parent.Controls.Add(button);
            return button;
        }

        private Toggle CardToggle(Control parent, string text, int x, int y, int w)
        {
            Toggle toggle = new Toggle();
            toggle.Text = text;
            toggle.Location = new Point(Ui.S(x), Ui.S(y));
            toggle.Size = new Size(Ui.S(w), Ui.S(32));
            parent.Controls.Add(toggle);
            return toggle;
        }

        public override void RefreshData()
        {
            if (_autoRunning) return;

            _loading = true;

            _autoConnect.SetCheckedSilent(_app.Settings.AutoConnectHapp);
            _hideHapp.SetCheckedSilent(_app.Settings.HideHappWindow);
            _startMin.SetCheckedSilent(_app.Settings.StartMinimized);

            try { _autoStart.SetCheckedSilent(Autostart.IsEnabled()); }
            catch { _autoStart.SetCheckedSilent(false); }

            _loading = false;

            _note.ForeColor = Theme.Muted;
            _note.Text = "Размер и прозрачность — сразу.";

            UpdateScaleButtons();
            UpdateOpacityButtons();
            ReloadStrategies();
            UpdateHint();
        }

        public void ReloadStrategies()
        {
            if (_autoRunning) return;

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
            _hint.Text = "Смена стратегии перезапустит запрет.";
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

        private void OnAutoClicked()
        {
            if (_autoRunning)
            {
                CancelAutoSelect();
                return;
            }

            AutoSelect();
        }

        private void CancelAutoSelect()
        {
            if (!_autoRunning) return;

            try
            {
                if (_autoCts != null) _autoCts.Cancel();
            }
            catch { }

            _auto.Enabled = false;
            _hint.ForeColor = Theme.Warn;
            _hint.Text = "Останавливаю…";
        }

        private void AutoSelect()
        {
            if (_autoRunning) return;

            if (_app.CurrentMode == Mode.Vpn || _app.CurrentMode == Mode.V2rayN)
            {
                MessageBox.Show(FindForm(),
                    "Автоподбор работает только с zapret. Сначала выключите VPN.",
                    "Автоподбор", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            List<string> strategies = _app.Zapret.ListStrategies();
            if (strategies.Count == 0)
            {
                MessageBox.Show(FindForm(),
                    "Стратегии zapret не найдены. Проверьте папку в «Компонентах».",
                    "Автоподбор", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (MessageBox.Show(FindForm(),
                    "Проверить " + strategies.Count + " стратегий? Это займёт несколько минут " +
                    "и временно перезапустит zapret.",
                    "Автоподбор", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            if (!_app.BeginExclusiveAction())
            {
                MessageBox.Show(FindForm(), "Сейчас выполняется другая операция. Подождите.",
                    "Автоподбор", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            _autoRunning = true;
            _auto.Text = "Стоп";
            _auto.Style = ButtonStyle.Danger;
            _auto.Enabled = true;
            _auto.Invalidate();
            _tip.SetToolTip(_auto, "Остановить подбор стратегии");
            _strategy.Enabled = false;
            _hint.ForeColor = Theme.Soft;
            _hint.Text = "Подготовка…";

            _autoCts = new CancellationTokenSource();
            CancellationToken token = _autoCts.Token;

            Thread worker = new Thread(delegate()
            {
                AutoSelectResult result = null;

                try
                {
                    result = ZapretAutoSelector.Run(_app.Settings, _app.Zapret,
                        delegate(int index, int total, string name, double mbps)
                        {
                            try
                            {
                                BeginInvoke(new Action(delegate()
                                {
                                    if (!_autoRunning) return;
                                    _strategy.Text = name;
                                    _hint.Text = index + "/" + total + " · " +
                                        mbps.ToString("0.0") + " Мбит/с";
                                }));
                            }
                            catch { }
                        }, token);
                }
                catch (Exception ex)
                {
                    result = new AutoSelectResult();
                    result.Error = ex.Message;
                }

                try
                {
                    BeginInvoke(new Action(delegate()
                    {
                        _autoRunning = false;
                        _auto.Text = "Подбор";
                        _auto.Style = ButtonStyle.Normal;
                        _auto.Enabled = true;
                        _auto.Invalidate();
                        _tip.SetToolTip(_auto,
                            "Автоматически выбрать самую быструю стратегию zapret");
                        _strategy.Enabled = true;

                        if (_autoCts != null)
                        {
                            _autoCts.Dispose();
                            _autoCts = null;
                        }

                        _app.EndExclusiveAction();
                        ReloadStrategies();

                        if (result == null)
                        {
                            _hint.ForeColor = Theme.Danger;
                            _hint.Text = "Автоподбор не завершён.";
                            return;
                        }

                        if (result.Cancelled)
                        {
                            _hint.ForeColor = Theme.Soft;
                            _hint.Text = "Подбор остановлен.";
                            return;
                        }

                        if (result.Success)
                        {
                            _hint.ForeColor = Theme.Soft;
                            _hint.Text = "Лучшая: " + result.Strategy + " · " +
                                result.Mbps.ToString("0.0") + " Мбит/с";

                            MessageBox.Show(FindForm(),
                                "Лучшая стратегия: " + result.Strategy + "\n" +
                                "Скорость: " + result.Mbps.ToString("0.0") + " Мбит/с",
                                "Автоподбор завершён", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        }
                        else
                        {
                            _hint.ForeColor = Theme.Danger;
                            _hint.Text = result.Error;

                            MessageBox.Show(FindForm(), result.Error,
                                "Автоподбор", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        }
                    }));
                }
                catch { }
            });

            worker.IsBackground = true;
            worker.Name = "ZapretAutoSelect";
            worker.Start();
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
                if (_autoCts != null)
                {
                    try { _autoCts.Cancel(); } catch { }
                    _autoCts.Dispose();
                    _autoCts = null;
                }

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
