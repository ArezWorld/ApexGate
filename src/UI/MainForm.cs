using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace VpnZapretTray
{
    /// <summary>
    /// Горизонтальная панель. При наведении курсора снизу плавно выезжает ряд иконок разделов.
    /// </summary>
    public class MainForm : Form
    {
        private const int W = 800;
        private const int H = 128;
        private const int DockGap = 8;
        private const int DockH = 54;
        private const int DockBottom = 8;
        private const int SheetW = 760;
        private const int SheetH = 450;
        private const int SheetGap = 8;
        private const int HoverZoneH = 40;

        private const int BaseHeight = H;
        private const int MenuHeight = H + DockGap + DockH + DockBottom;
        private const int PanelHeight = MenuHeight + SheetH + SheetGap;

        private readonly TrayApp _app;

        private readonly StripView _strip;
        private readonly DockMenu _dock;
        private readonly Sheet _sheet;
        private readonly SettingsSheet _settingsSheet;
        private readonly ComponentsSheet _componentsSheet;
        private readonly LogsSheet _logsSheet;
        private readonly HelpSheet _helpSheet;

        private readonly Timer _anim;
        private readonly Timer _hoverWatch;
        private readonly Timer _sheetAnim;

        private DateTime _sheetAnimStart;
        private int _sheetFromTop;
        private int _sheetToTop;
        private bool _sheetAnimating;
        private bool _sheetClosing;

        private Mode _mode = Mode.Off;
        private bool _busy;
        private string _zapretStatus = "—";
        private string _happStatus = "—";
        private string _v2rayStatus = "—";
        private string _error = "";
        private string _strategy = "";
        private string _happName = "";
        private string _zapretVersion = "";
        private string _happVersion = "";
        private string _v2rayVersion = "";
        private string _v2rayIp = "";

        private DateTime _versionsAt = DateTime.MinValue;
        private DateTime _leaveSince = DateTime.MinValue;
        private bool _dockOpen;
        private bool _forceClose;

        public MainForm(TrayApp app)
        {
            _app = app;

            Text = "ApexGate · VPN / Запрет";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            ShowInTaskbar = true;
            MinimizeBox = false;
            MaximizeBox = false;
            BackColor = Theme.Bg;
            ForeColor = Theme.Text;
            Font = new Font("Segoe UI", 9f);
            AutoScaleMode = AutoScaleMode.None;
            KeyPreview = true;
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);

            ClientSize = new Size(Ui.S(W), Ui.S(BaseHeight));

            try
            {
                Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            }
            catch { }

            _strip = new StripView();
            _strip.Location = new Point(0, 0);
            _strip.Size = new Size(Ui.S(W), Ui.S(H));
            _strip.ValueChanged += delegate { _app.SetMode(_strip.Value); };
            _strip.MinimizeClicked += delegate { WindowState = FormWindowState.Minimized; };
            _strip.CloseClicked += delegate
            {
                Hide();
                _app.NotifyHiddenToTray();
            };
            _strip.DragRequested += delegate
            {
                Native.ReleaseCapture();
                Native.SendMessage(Handle, 0xA1, (IntPtr)2, IntPtr.Zero);
            };
            Controls.Add(_strip);

            _settingsSheet = new SettingsSheet(app);
            _componentsSheet = new ComponentsSheet(app, this);
            _logsSheet = new LogsSheet();
            _helpSheet = new HelpSheet();

            _dock = new DockMenu();
            _dock.OpenSheet += delegate(SheetKind kind) { DockOpenSheet(kind); };

            _sheet = new Sheet();
            _sheet.Location = new Point(Ui.S((W - SheetW) / 2), Ui.S(MenuHeight));
            _sheet.Size = new Size(Ui.S(SheetW), Ui.S(SheetH));
            _sheet.Visible = false;
            Controls.Add(_sheet);

            // Поверх дока всегда находится главная панель
            _strip.BringToFront();

            _anim = new Timer();
            _anim.Interval = 40;
            _anim.Tick += delegate
            {
                _strip.Step();
                if (_dock != null)
                {
                    _dock.Step();
                    if (_dockOpen && _sheet.IsOpen && !_dock.IsDockVisible)
                        ShowDockWindow(true);
                }
            };

            _hoverWatch = new Timer();
            _hoverWatch.Interval = 55;
            _hoverWatch.Tick += delegate { HoverWatchTick(); };

            _sheetAnim = new Timer();
            _sheetAnim.Interval = 16;
            _sheetAnim.Tick += delegate { SheetAnimTick(); };

            UpdateAnimationState();
        }

        public SheetKind CurrentSheet
        {
            get { return _sheet.IsOpen ? _sheet.Kind : SheetKind.None; }
        }

        public bool IsMenuOpen
        {
            get { return _dockOpen; }
        }

        private bool IsCursorOverApp()
        {
            if (!Visible || WindowState == FormWindowState.Minimized) return false;

            Point pt = Cursor.Position;
            Rectangle winBounds = new Rectangle(Location, Size);
            winBounds.Inflate(Ui.S(4), Ui.S(4));
            if (winBounds.Contains(pt)) return true;

            if (_dock != null && _dock.IsDockVisible && _dock.Bounds.Contains(pt)) return true;

            // Если открыто выпадающее меню стратегий — считаем курсор внутри приложения
            if (_settingsSheet != null && _settingsSheet.IsStrategyMenuOpen) return true;

            return false;
        }

        private bool IsCursorOverTriggerZone()
        {
            if (!Visible || WindowState == FormWindowState.Minimized) return false;

            // Док открывается только при наведении на нижнюю полосу панели,
            // а не при попадании курсора в любое место окна.
            Rectangle bounds = Bounds;
            int zone = Math.Max(Ui.S(HoverZoneH), 1);

            Rectangle strip = new Rectangle(bounds.Left, bounds.Bottom - zone, bounds.Width, zone);
            strip.Inflate(Ui.S(2), Ui.S(2));

            Point pt = Cursor.Position;
            if (!strip.Contains(pt)) return false;

            // Курсор действительно над окном, а не над другим приложением, которое его перекрывает.
            Native.POINT nativePoint = new Native.POINT();
            nativePoint.X = pt.X;
            nativePoint.Y = pt.Y;

            IntPtr under = Native.WindowFromPoint(nativePoint);
            IntPtr root = Native.GetAncestor(under, 2); // GA_ROOT
            return root == Handle;
        }

        private void HoverWatchTick()
        {
            if (!Visible || WindowState == FormWindowState.Minimized) return;

            // Если открыта карточка раздела — док остаётся закреплённым до её закрытия
            if (_sheet.IsOpen)
            {
                _leaveSince = DateTime.MinValue;
                if (_dockOpen && _dock != null && !_dock.IsDockVisible)
                    ShowDockWindow(true);
                return;
            }

            bool over = _dockOpen ? IsCursorOverApp() : IsCursorOverTriggerZone();

            if (over)
            {
                _leaveSince = DateTime.MinValue;
                if (!_dockOpen)
                {
                    OpenMenu();
                }
            }
            else if (_dockOpen)
            {
                if (_leaveSince == DateTime.MinValue)
                {
                    _leaveSince = DateTime.UtcNow;
                }
                else if ((DateTime.UtcNow - _leaveSince).TotalMilliseconds >= 260)
                {
                    _leaveSince = DateTime.MinValue;
                    CloseAll();
                }
            }
        }

        public void UpdateState(Mode mode, bool busy, string zapretStatus, string happStatus,
            string v2rayStatus, string error)
        {
            _mode = mode;
            _busy = busy;
            _zapretStatus = zapretStatus ?? "—";
            _happStatus = happStatus ?? "—";
            _v2rayStatus = v2rayStatus ?? "—";
            _error = error ?? "";
            _strategy = Path.GetFileNameWithoutExtension(_app.Settings.Strategy ?? "");
            _v2rayIp = _app.V2rayN.LastExitIp;
            _happName = _app.Happ.ActiveVpnName();
            if (_sheet != null) _sheet.SetAccent(mode);

            if ((DateTime.UtcNow - _versionsAt).TotalSeconds > 30)
                UpdateVersions();
            else
                RefreshStrip();

            if (_sheet.IsOpen && _sheet.Kind == SheetKind.Settings)
                _settingsSheet.ReloadStrategies();

            UpdateAnimationState();
            Invalidate();
        }

        public void UpdateVersions()
        {
            _zapretVersion = UpdateChecker.GetZapretInstalled(_app.Zapret.Dir);
            _happVersion = UpdateChecker.GetHappInstalled(_app.Happ.ResolvePath());
            _v2rayVersion = UpdateChecker.GetV2rayNInstalled(_app.V2rayN.ResolvePath());
            _versionsAt = DateTime.UtcNow;

            _componentsSheet.UpdateVersions();
            RefreshStrip();
            Invalidate();
        }

        public void ReloadStrategies()
        {
            _settingsSheet.ReloadStrategies();
            _strategy = Path.GetFileNameWithoutExtension(_app.Settings.Strategy ?? "");
            RefreshStrip();
            Invalidate();
        }

        private void RefreshStrip()
        {
            _strip.SetState(_mode, _busy, _zapretStatus, _happStatus, _v2rayStatus, _error,
                _zapretVersion, _happVersion, _v2rayVersion, _v2rayIp, _strategy, _happName, _app.Ping.LastPing);
        }

        private void ShowDockWindow(bool instant = false)
        {
            if (_dock == null) return;

            if (_dock.Owner == null) _dock.Owner = this;

            UpdateDockPosition();
            if (instant) _dock.ShowNow();
            else _dock.ShowDock();
        }

        private void UpdateDockPosition()
        {
            if (_dock == null) return;

            int x = Left + (ClientSize.Width - _dock.Width) / 2;
            int panelTop = Top;
            int panelBottom = Top + Ui.S(H);
            int shownY = panelBottom + Ui.S(DockGap);
            int edge = panelBottom;
            bool fromBelow = true;

            // Если снизу нет места, док выезжает сверху из-за верхней кромки панели.
            Screen screen = Screen.FromControl(this);
            Rectangle area = screen.WorkingArea;
            int margin = Ui.S(4);

            if (shownY + _dock.Height > area.Bottom - margin)
            {
                int above = panelTop - Ui.S(DockGap) - _dock.Height;

                if (above >= area.Top + margin)
                {
                    shownY = above;
                    edge = panelTop;
                    fromBelow = false;
                }
                else
                {
                    shownY = Math.Max(area.Top + margin,
                        area.Bottom - _dock.Height - margin);
                }
            }

            _dock.SetAnchor(new Point(x, shownY), edge, fromBelow);
        }

        public void OpenMenu()
        {
            _dockOpen = true;
            _dock.SetActive(_sheet.IsOpen ? _sheet.Kind : SheetKind.None);
            ShowDockWindow();
        }

        public void ShowSheet(SheetKind kind)
        {
            SheetContent content;
            string title;

            switch (kind)
            {
                case SheetKind.Components:
                    content = _componentsSheet;
                    title = "Компоненты";
                    break;
                case SheetKind.Settings:
                    content = _settingsSheet;
                    title = "Настройки";
                    break;
                case SheetKind.Logs:
                    content = _logsSheet;
                    title = "Логи";
                    break;
                case SheetKind.Help:
                    content = _helpSheet;
                    title = "Справка";
                    break;
                default:
                    return;
            }

            _dockOpen = true;
            _dock.SetActive(kind);

            if (_dock == null || !_dock.IsDockVisible)
                ShowDockWindow();

            bool wasOpen = _sheet.IsOpen;

            if (!wasOpen)
            {
                _sheetAnimating = true;
                _sheet.Top = Ui.S(PanelHeight);
            }

            _sheet.ShowContent(kind, title, content);
            content.RefreshData();

            SetWindowHeight(PanelHeight);
            ShowDockWindow(true);

            if (!wasOpen)
                AnimateSheet(Ui.S(MenuHeight), false);
        }

        private void DockOpenSheet(SheetKind kind)
        {
            if (_sheet.IsOpen && _sheet.Kind == kind)
            {
                CloseSheet();
                return;
            }

            ShowSheet(kind);
        }

        private void CloseSheet()
        {
            if (!_sheet.IsOpen || _sheetClosing) return;

            _dock.SetActive(SheetKind.None);
            _sheetAnimating = true;
            AnimateSheet(Ui.S(PanelHeight), true);
        }

        private void AnimateSheet(int targetTop, bool closing)
        {
            _sheetFromTop = _sheet.Top;
            _sheetToTop = targetTop;
            _sheetClosing = closing;
            _sheetAnimStart = DateTime.UtcNow;
            _sheetAnim.Start();
        }

        private void SheetAnimTick()
        {
            float elapsed = (float)(DateTime.UtcNow - _sheetAnimStart).TotalMilliseconds;
            float t = elapsed / 280f;
            if (t > 1f) t = 1f;

            float eased = 1f - (1f - t) * (1f - t) * (1f - t);
            int top = _sheetFromTop + (int)Math.Round((_sheetToTop - _sheetFromTop) * eased);
            _sheet.Top = top;
            ApplyRegion();

            if (t < 1f) return;

            _sheetAnim.Stop();
            _sheetAnimating = false;
            _sheet.Invalidate(true);
            _sheet.Update();

            if (_sheetClosing)
            {
                _sheetClosing = false;
                _sheet.HideContent();
                SetWindowHeight(BaseHeight);
            }
        }

        private void CloseAll()
        {
            _sheetAnim.Stop();
            _sheetAnimating = false;
            _sheetClosing = false;
            if (_sheet.IsOpen) _sheet.HideContent();

            _dockOpen = false;
            if (_dock != null) _dock.HideDock();

            SetWindowHeight(BaseHeight);
        }

        /// <summary>
        /// Мгновенно меняет высоту окна без покадровой анимации — она давала мерцание.
        /// </summary>
        private void SetWindowHeight(int logicalHeight)
        {
            int target = Ui.S(logicalHeight);
            Screen screen = Screen.FromControl(this);
            Rectangle area = screen.WorkingArea;

            if (Top + target > area.Bottom - Ui.S(8))
                Top = Math.Max(area.Top + Ui.S(8), area.Bottom - target - Ui.S(8));

            if (ClientSize.Height != target)
                ClientSize = new Size(ClientSize.Width, target);

            UpdateSlidingPositions();
            ApplyRegion(true);

            // При открытии раздела окно меняет высоту без анимации; без этого
            // карточка остаётся непрорисованной до первого наведения мыши.
            Refresh();

            if (_sheet != null && _sheet.Visible)
                _sheet.Refresh();
        }

        private void UpdateSlidingPositions()
        {
            if (_sheet != null && _sheet.Visible && !_sheetAnimating)
            {
                float st = 0f;
                int menuH = Ui.S(MenuHeight);
                int panelH = Ui.S(PanelHeight);
                if (panelH > menuH)
                {
                    st = (float)(ClientSize.Height - menuH) / (float)(panelH - menuH);
                    if (st < 0f) st = 0f;
                    if (st > 1f) st = 1f;
                }
                int sheetStart = Ui.S(MenuHeight - 10);
                int sheetEnd = Ui.S(MenuHeight);
                _sheet.Location = new Point(Ui.S((W - SheetW) / 2),
                    sheetStart + (int)Math.Round((sheetEnd - sheetStart) * st));
            }

            ApplyRegion();
        }

        public void ShowFromTray()
        {
            UpdateVersions();
            _settingsSheet.RefreshData();

            // «Открыть приложение» показывает только панель, без ранее открытого раздела.
            ResetToPanel();

            if (!Visible) Show();
            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;

            Activate();
            BringToFront();
            UpdateAnimationState();
        }

        private void ResetToPanel()
        {
            _sheetAnim.Stop();
            _sheetAnimating = false;
            _sheetClosing = false;

            if (_sheet != null) _sheet.HideContent();
            if (_dock != null)
            {
                _dock.SetActive(SheetKind.None);
                _dock.HideNow();
            }

            _dockOpen = false;
            SetWindowHeight(BaseHeight);
        }

        public void CloseForExit()
        {
            _forceClose = true;
            if (_dock != null) _dock.HideNow();
            Close();
        }

        public void SetOpacity(float value)
        {
            if (value < 0.75f) value = 0.75f;
            if (value > 1f) value = 1f;

            Opacity = value;
            if (_dock != null) _dock.SetAppOpacity(value);
            ApplyRegion();
        }

        private void UpdateAnimationState()
        {
            if (_anim == null) return;

            bool run = Visible && WindowState != FormWindowState.Minimized;
            if (run && !_anim.Enabled) _anim.Start();
            else if (!run && _anim.Enabled) _anim.Stop();

            if (_hoverWatch != null)
            {
                if (run && !_hoverWatch.Enabled) _hoverWatch.Start();
                else if (!run && _hoverWatch.Enabled) _hoverWatch.Stop();
            }

            if (_dock != null)
            {
                if (!run) _dock.HideNow();
                else if (_sheet != null && _sheet.IsOpen && _dockOpen && !_dock.IsDockVisible)
                    ShowDockWindow(true);
            }
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            UpdateAnimationState();
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ClassStyle |= 0x20000; // CS_DROPSHADOW
                return cp;
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);

            try
            {
                int dark = 1;
                if (Native.DwmSetWindowAttribute(Handle, 20, ref dark, sizeof(int)) != 0)
                    Native.DwmSetWindowAttribute(Handle, 19, ref dark, sizeof(int));
            }
            catch { }

            ApplyRegion();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);

            if (_strip != null) _strip.Width = ClientSize.Width;

            ApplyRegion();
            UpdateAnimationState();
        }

        protected override void OnMove(EventArgs e)
        {
            base.OnMove(e);

            if (_dock != null && _dock.Visible)
                UpdateDockPosition();
        }

        private void ApplyRegion()
        {
            ApplyRegion(false);
        }

        private void ApplyRegion(bool redraw)
        {
            if (!IsHandleCreated) return;

            int radius = Ui.S((int)Theme.RadiusWindow);
            int panelHeight = Math.Min(ClientSize.Height, Ui.S(H));

            IntPtr region = Native.CreateRoundRectRgn(
                0, 0, ClientSize.Width + 1, panelHeight + 1, radius, radius);

            // Карточка раздела — отдельная скруглённая область, без широкой подложки.
            if (_sheet != null && _sheet.Visible)
            {
                Rectangle b = _sheet.Bounds;

                IntPtr card = Native.CreateRoundRectRgn(
                    b.Left, b.Top, b.Right + 1, b.Bottom + 1, radius, radius);

                Native.CombineRgn(region, region, card, 2); // RGN_OR
                Native.DeleteObject(card);
            }

            if (Native.SetWindowRgn(Handle, region, redraw) == 0)
                Native.DeleteObject(region);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.Prepare(g);
            g.ScaleTransform(Ui.Scale, Ui.Scale);

            float width = ClientSize.Width / Ui.Scale;
            float height = ClientSize.Height / Ui.Scale;

            using (SolidBrush bg = new SolidBrush(Theme.Bg))
                g.FillRectangle(bg, 0f, 0f, width, height);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode != Keys.Escape) return;

            if (_sheet.IsOpen)
            {
                CloseSheet();
                return;
            }

            if (_dockOpen)
            {
                CloseAll();
                return;
            }

            Hide();
            _app.NotifyHiddenToTray();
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

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _anim.Dispose();
                _hoverWatch.Dispose();
                _sheetAnim.Dispose();

                if (_settingsSheet != null) _settingsSheet.Dispose();
                if (_componentsSheet != null) _componentsSheet.Dispose();
                if (_logsSheet != null) _logsSheet.Dispose();
                if (_helpSheet != null) _helpSheet.Dispose();
                if (_dock != null) _dock.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
