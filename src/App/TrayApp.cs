using System;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

namespace VpnZapretTray
{
    public class TrayApp : ApplicationContext
    {
        private readonly Settings _settings;
        private readonly ZapretManager _zapret;
        private readonly HappManager _happ;
        private readonly V2rayNManager _v2ray;
        private readonly PingMonitor _ping;
        private readonly IconFactory _icons;
        private readonly NotifyIcon _notify;
        private TrayPanel _panel;
        private MainForm _window;
        private readonly System.Windows.Forms.Timer _timer;
        private System.Windows.Forms.Timer _reloadTimer;
        private readonly EventWaitHandle _showEvent;
        private readonly Thread _showThread;
        private readonly Mutex _mutex;

        private volatile bool _busy;
        private Mode _mode = Mode.Off;
        private string _lastError = "";
        private string _v2rayStatus = "—";
        private bool _exiting;

        public TrayApp(Mutex mutex, bool startHidden)
        {
            _mutex = mutex;

            _settings = Settings.Load();
            Ui.TextScale = _settings.TextScale;
            _zapret = new ZapretManager(_settings);
            _happ = new HappManager(_settings);
            _v2ray = new V2rayNManager(_settings);
            _ping = new PingMonitor(_happ);

            _zapret.EnsureStrategy();
            _settings.Save();

            try { Autostart.Migrate(); }
            catch (Exception ex) { Log.Warn("Автозапуск: " + ex.Message); }

            _icons = new IconFactory();
            _panel = new TrayPanel(this);
            _window = new MainForm(this);
            ApplyOpacity();

            _notify = new NotifyIcon();
            _notify.Text = "ApexGate · VPN / Запрет";
            _notify.Icon = _icons.Get(Mode.Off);
            _notify.Visible = true;
            _notify.MouseUp += NotifyMouseUp;

            _timer = new System.Windows.Forms.Timer();
            _timer.Interval = 3000;
            _timer.Tick += delegate { RefreshState(); };
            _timer.Start();

            _showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, "VpnZapretTray.Show");
            _showThread = new Thread(ShowEventLoop);
            _showThread.IsBackground = true;
            _showThread.Start();

            RefreshState();
            RestoreLastMode(startHidden);

            if (!startHidden && !_settings.StartMinimized)
            {
                _window.ShowFromTray();
            }
        }

        public Settings Settings
        {
            get { return _settings; }
        }

        public ZapretManager Zapret
        {
            get { return _zapret; }
        }

        public HappManager Happ
        {
            get { return _happ; }
        }

        public V2rayNManager V2rayN
        {
            get { return _v2ray; }
        }

        public PingMonitor Ping
        {
            get { return _ping; }
        }

        public MainForm Window
        {
            get { return _window; }
        }

        public Mode CurrentMode
        {
            get { return _mode; }
        }

        public bool IsBusy
        {
            get { return _busy; }
        }

        public bool BeginExclusiveAction()
        {
            if (_busy || _exiting) return false;

            _busy = true;
            _lastError = "";
            RefreshState();
            return true;
        }

        public void EndExclusiveAction()
        {
            _busy = false;
            RefreshState();
        }

        public void SaveSettings()
        {
            _settings.Save();
        }

        public void ApplyOpacity()
        {
            float value = _settings.WindowOpacity;
            if (value < 0.75f) value = 0.75f;
            if (value > 1f) value = 1f;

            try { _window.SetOpacity(value); } catch { }
            try { _panel.Opacity = value; _panel.RefreshRegion(); } catch { }
        }

        public void ScheduleUiReload()
        {
            if (_exiting) return;

            if (_reloadTimer == null)
            {
                _reloadTimer = new System.Windows.Forms.Timer();
                _reloadTimer.Interval = 80;
                _reloadTimer.Tick += delegate
                {
                    _reloadTimer.Stop();
                    ReloadForFontScale();
                };
            }

            _reloadTimer.Start();
        }

        /// <summary>
        /// Пересобирает окна с новым масштабом шрифта. Приложение при этом не перезапускается.
        /// </summary>
        private void ReloadForFontScale()
        {
            if (_exiting) return;

            Ui.TextScale = _settings.TextScale;

            MainForm oldWindow = _window;
            TrayPanel oldPanel = _panel;

            bool visible = oldWindow.Visible;
            bool minimized = oldWindow.WindowState == FormWindowState.Minimized;
            bool menuOpen = oldWindow.IsMenuOpen;
            Point location = oldWindow.Location;
            SheetKind sheet = oldWindow.CurrentSheet;

            _panel = new TrayPanel(this);
            _window = new MainForm(this);
            _window.StartPosition = FormStartPosition.Manual;
            _window.Location = location;

            ApplyOpacity();
            RefreshState();

            if (visible)
            {
                _window.Show();

                if (sheet != SheetKind.None) _window.ShowSheet(sheet);
                else if (menuOpen) _window.OpenMenu();

                if (minimized) _window.WindowState = FormWindowState.Minimized;

                _window.Activate();
                _window.BringToFront();
            }

            try { oldWindow.Dispose(); } catch { }
            try { oldPanel.Dispose(); } catch { }
        }

        public void SetMode(Mode mode)
        {
            if (_busy || _exiting) return;

            _busy = true;
            _mode = mode;
            _lastError = "";
            UpdateUi();

            Thread worker = new Thread(delegate() { Apply(mode, false); });
            worker.IsBackground = true;
            worker.Name = "ApplyMode";
            worker.Start();
        }

        /// <summary>
        /// Поднимает последний режим при автозапуске. Для v2rayN важно сделать это
        /// после входа в систему, когда ApexGate уже elevated.
        /// </summary>
        private void RestoreLastMode(bool startHidden)
        {
            if (!startHidden) return;
            if (_settings.LastMode != (int)Mode.V2rayN) return;
            if (_mode != Mode.Off) return; // уже работает другой/этот режим

            Thread worker = new Thread(delegate()
            {
                try
                {
                    Log.Info("Автозапуск: поднимаю v2rayN");
                    _v2ray.Start();
                    Log.Info("Автозапуск: v2rayN готов");
                }
                catch (Exception ex)
                {
                    Log.Error("Автозапуск v2rayN", ex);
                }
                finally
                {
                    try { _panel.BeginInvoke(new Action(delegate() { RefreshState(); })); }
                    catch { }
                }
            });

            worker.IsBackground = true;
            worker.Name = "RestoreV2rayN";
            worker.Start();
        }

        private void Apply(Mode mode, bool silent)
        {
            string error = null;
            bool manualHapp = mode == Mode.Vpn && !_settings.AutoConnectHapp;

            try
            {
                Log.Info("=== Переключение в режим: " + ModeInfo.Name(mode) + " ===");

                if (mode == Mode.V2rayN)
                {
                    _zapret.Disable();
                    _happ.Disconnect();
                    _v2ray.Start();
                }
                else if (mode == Mode.Zapret)
                {
                    _v2ray.Stop();
                    _happ.Disconnect();
                    _zapret.Enable();
                }
                else if (mode == Mode.Vpn)
                {
                    _v2ray.Stop();
                    _zapret.Disable();
                    _happ.Connect();
                }
                else
                {
                    _v2ray.Stop();
                    _zapret.Disable();
                    _happ.Disconnect();
                }

                _settings.LastMode = (int)mode;
                _settings.Save();

                Log.Info("Режим применён: " + ModeInfo.Name(mode));
            }
            catch (Exception ex)
            {
                error = ex.Message;
                Log.Error("Ошибка при переключении в " + ModeInfo.Name(mode), ex);

                if (mode == Mode.V2rayN)
                {
                    try { _v2ray.Stop(); } catch { }
                }
            }

            _busy = false;

            try
            {
                _panel.BeginInvoke(new Action(delegate()
                {
                    _lastError = error ?? "";
                    RefreshState();

                    if (silent) return;

                    if (error != null)
                    {
                        _notify.ShowBalloonTip(7000, "Ошибка переключения", Shorten(error, 200), ToolTipIcon.Error);
                    }
                    else if (manualHapp)
                    {
                        _notify.ShowBalloonTip(3500, "Happ запущен",
                            "Нажмите «Подключить» в окне Happ.", ToolTipIcon.Info);
                    }
                    else if (mode == Mode.V2rayN && _v2ray.LastExitIp.Length > 0)
                    {
                        _notify.ShowBalloonTip(2000, "v2rayN", "Подключено · " + _v2ray.LastExitIp,
                            ToolTipIcon.Info);
                    }
                    else if (mode == Mode.Vpn)
                    {
                        string happName = _happ.ActiveVpnName();
                        _notify.ShowBalloonTip(2000, "Happ",
                            happName.Length > 0 ? "Подключено · " + Shorten(happName, 40) : "Готово",
                            ToolTipIcon.Info);
                    }
                    else
                    {
                        _notify.ShowBalloonTip(2000, ModeInfo.Name(mode), "Готово", ToolTipIcon.Info);
                    }
                }));
            }
            catch { }
        }

        public void RefreshState()
        {
            if (_exiting) return;

            if (!_busy)
            {
                try
                {
                    if (_v2ray.IsTunUp()) _mode = Mode.V2rayN;
                    else if (_happ.IsTunnelUp()) _mode = Mode.Vpn;
                    else if (_zapret.IsRunning) _mode = Mode.Zapret;
                    else _mode = Mode.Off;

                    if (_mode != Mode.Off && _settings.LastMode != (int)_mode)
                    {
                        _settings.LastMode = (int)_mode;
                        _settings.Save();
                    }

                    if (_mode == Mode.Zapret && _zapret.SyncStrategyFromService())
                        _settings.Save();
                }
                catch (Exception ex)
                {
                    Log.Warn("Определение состояния: " + ex.Message);
                }
            }

            UpdateUi();
        }

        public void RefreshNow()
        {
            RefreshState();
        }

        private void UpdateUi()
        {
            if (_exiting) return;

            string zapretStatus = "—";
            string happStatus = "—";

            try { zapretStatus = _zapret.GetStatusText(); }
            catch (Exception ex) { Log.Warn("Статус запрета: " + ex.Message); }

            try { happStatus = _happ.GetStatusText(); }
            catch (Exception ex) { Log.Warn("Статус Happ: " + ex.Message); }

            try { _v2rayStatus = _v2ray.GetStatusText(); }
            catch (Exception ex) { Log.Warn("Статус v2rayN: " + ex.Message); }

            if (_mode == Mode.V2rayN) _v2ray.RefreshExitIpAsync();

            try { _ping.Tick(happStatus == "подключён"); }
            catch { }

            try { _notify.Icon = _icons.Get(_mode); }
            catch { }

            string tip = "VPN/Запрет: " + ModeInfo.Short(_mode);
            if (_mode == Mode.Vpn)
            {
                string happName = _happ.ActiveVpnName();
                if (happName.Length > 0) tip += " · " + happName;
                if (_ping.LastPing > 0) tip += " · " + _ping.LastPing + " мс";
            }
            if (_mode == Mode.V2rayN && _v2ray.LastExitIp.Length > 0) tip += " · " + _v2ray.LastExitIp;
            if (_busy) tip = "Переключаю…";
            _notify.Text = Shorten(tip, 63);

            _panel.SetState(_mode, _busy, _lastError);
            _window.UpdateState(_mode, _busy, zapretStatus, happStatus, _v2rayStatus, _lastError);
        }

        private bool _hiddenNotified;

        public void NotifyHiddenToTray()
        {
            if (_exiting || _hiddenNotified) return;
            _hiddenNotified = true;

            try
            {
                _notify.ShowBalloonTip(1500, "ApexGate · VPN / Запрет",
                    "Приложение свёрнуто в трей. Кликните по иконке, чтобы открыть.",
                    ToolTipIcon.Info);
            }
            catch { }
        }

        public void ShowPanel()
        {
            if (_exiting) return;

            if (_panel.Visible)
            {
                _panel.Hide();
                return;
            }

            if ((DateTime.Now - _panel.LastHideTime).TotalMilliseconds < 350) return;

            RefreshState();
            _panel.ShowNearCursor();
        }

        public void ShowWindow()
        {
            if (_exiting) return;

            _panel.Hide();
            RefreshState();
            _window.ShowFromTray();
        }

        public void ShowSettings()
        {
            if (_exiting) return;

            ShowWindow();
            _window.ShowSheet(SheetKind.Settings);
        }

        private void NotifyMouseUp(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left && e.Button != MouseButtons.Right) return;
            ShowPanel();
        }

        private void ShowEventLoop()
        {
            while (true)
            {
                try
                {
                    _showEvent.WaitOne();
                }
                catch
                {
                    return;
                }

                if (_exiting) return;

                try
                {
                    _panel.BeginInvoke(new Action(delegate() { ShowWindow(); }));
                }
                catch { }
            }
        }

        public void ExitApplication()
        {
            if (_exiting) return;
            _exiting = true;

            Log.Info("Выход (режимы не меняются).");

            try { _timer.Stop(); } catch { }
            try { if (_reloadTimer != null) { _reloadTimer.Stop(); _reloadTimer.Dispose(); } } catch { }
            try { _notify.Visible = false; } catch { }
            try { _showEvent.Close(); } catch { }

            try { _panel.Close(); } catch { }
            try { _window.CloseForExit(); } catch { }

            try { _notify.Dispose(); } catch { }
            try { _icons.Dispose(); } catch { }

            try { _mutex.ReleaseMutex(); } catch { }

            ExitThread();
        }

        private static string Shorten(string text, int max)
        {
            if (string.IsNullOrEmpty(text)) return "";
            text = text.Replace("\r", " ").Replace("\n", " ").Trim();
            if (text.Length <= max) return text;
            return text.Substring(0, max - 1).TrimEnd() + "…";
        }
    }
}
