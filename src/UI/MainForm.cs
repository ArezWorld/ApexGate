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
        private const int W = 668;
        private const int H = 98;
        private const int DockW = 190;
        private const int DockGap = 6;
        private const int DockH = 50;
        private const int DockBottom = 6;
        private const int SheetW = 420;
        private const int SheetH = 310;
        private const int SheetGap = 8;
        private const int HoverZoneH = 30;

        private const int BaseHeight = H;
        private const int MenuHeight = H + DockGap + DockH + DockBottom;
        private const int PanelHeight = MenuHeight + SheetH + SheetGap;

        private readonly TrayApp _app;

        private readonly StripView _strip;
        private readonly NavDock _dock;
        private readonly Sheet _sheet;
        private readonly SettingsSheet _settingsSheet;
        private readonly ComponentsSheet _componentsSheet;
        private readonly LogsSheet _logsSheet;
        private readonly HelpSheet _helpSheet;

        private readonly Timer _anim;
        private readonly Timer _resize;
        private readonly Timer _hoverWatch;

        private Mode _mode = Mode.Off;
        private bool _busy;
        private string _zapretStatus = "—";
        private string _happStatus = "—";
        private string _error = "";
        private string _strategy = "";
        private string _server = "";
        private string _zapretVersion = "";
        private string _happVersion = "";

        private DateTime _versionsAt = DateTime.MinValue;
        private DateTime _leaveSince = DateTime.MinValue;
        private int _targetHeight;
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

            _dock = new NavDock();
            _dock.Location = new Point(Ui.S((W - DockW) / 2), Ui.S(H - DockH));
            _dock.Visible = false;
            _dock.OpenSheet += delegate(SheetKind kind) { DockOpenSheet(kind); };
            Controls.Add(_dock);
            _dock.SendToBack();

            _sheet = new Sheet();
            _sheet.Location = new Point(Ui.S((W - SheetW) / 2), Ui.S(MenuHeight));
            _sheet.Size = new Size(Ui.S(SheetW), Ui.S(SheetH));
            _sheet.Visible = false;
            _sheet.CloseRequested += delegate { CloseSheet(); };
            Controls.Add(_sheet);

            // Поверх дока всегда находится главная панель
            _strip.BringToFront();

            _anim = new Timer();
            _anim.Interval = 40;
            _anim.Tick += delegate
            {
                _strip.Step();
                if (_dock.Visible) _dock.StepAnimations();
            };

            _resize = new Timer();
            _resize.Interval = 15;
            _resize.Tick += delegate { ResizeTick(); };

            _hoverWatch = new Timer();
            _hoverWatch.Interval = 55;
            _hoverWatch.Tick += delegate { HoverWatchTick(); };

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

        public void UpdateState(Mode mode, bool busy, string zapretStatus, string happStatus, string error)
        {
            _mode = mode;
            _busy = busy;
            _zapretStatus = zapretStatus ?? "—";
            _happStatus = happStatus ?? "—";
            _error = error ?? "";
            _strategy = Path.GetFileNameWithoutExtension(_app.Settings.Strategy ?? "");
            _server = HappManager.LastServerName();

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
            _strip.SetState(_mode, _busy, _zapretStatus, _happStatus, _error,
                _zapretVersion, _happVersion, _strategy, _server, _app.Ping.LastPing);
        }

        public void OpenMenu()
        {
            _dockOpen = true;
            _dock.Visible = true;
            _dock.SetActive(_sheet.IsOpen ? _sheet.Kind : SheetKind.None);
            _strip.BringToFront();

            ResizeTo(MenuHeight);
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
            _dock.Visible = true;
            _dock.SetActive(kind);

            _sheet.ShowContent(kind, title, content);
            content.RefreshData();
            _strip.BringToFront();

            ResizeTo(PanelHeight);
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
            if (!_sheet.IsOpen) return;

            _dock.SetActive(SheetKind.None);
            _targetHeight = Ui.S(MenuHeight);
            _resize.Start();
        }

        private void CloseAll()
        {
            _targetHeight = Ui.S(BaseHeight);
            _resize.Start();
        }

        private void ResizeTo(int logicalHeight)
        {
            int target = Ui.S(logicalHeight);
            Screen screen = Screen.FromControl(this);
            Rectangle area = screen.WorkingArea;

            if (Top + target > area.Bottom - Ui.S(8))
                Top = Math.Max(area.Top + Ui.S(8), area.Bottom - target - Ui.S(8));

            _targetHeight = target;
            _resize.Start();
        }

        private void UpdateSlidingPositions()
        {
            if (_dock == null) return;

            int baseH = Ui.S(BaseHeight);
            int menuH = Ui.S(MenuHeight);
            int dockH = Ui.S(DockH);
            int dockBottom = Ui.S(DockBottom);
            int dockX = Ui.S((W - DockW) / 2);

            float t = 0f;
            if (menuH > baseH)
            {
                t = (float)(ClientSize.Height - baseH) / (float)(menuH - baseH);
                if (t < 0f) t = 0f;
                if (t > 1f) t = 1f;
            }

            // Плавный выезд дока из-под главной панели
            int hiddenY = baseH - dockH;
            int shownY = menuH - dockH - dockBottom;
            int dockY = hiddenY + (int)Math.Round((shownY - hiddenY) * t);
            _dock.Location = new Point(dockX, dockY);

            if (_sheet != null && _sheet.Visible)
            {
                float st = 0f;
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

        private void ResizeTick()
        {
            int diff = _targetHeight - ClientSize.Height;

            if (Math.Abs(diff) <= 1)
            {
                ClientSize = new Size(ClientSize.Width, _targetHeight);
                UpdateSlidingPositions();
                _resize.Stop();

                if (_targetHeight == Ui.S(BaseHeight))
                {
                    _sheet.HideContent();
                    _dock.SetActive(SheetKind.None);
                    _dock.Visible = false;
                    _dockOpen = false;
                }
                else if (_targetHeight == Ui.S(MenuHeight))
                {
                    _sheet.HideContent();
                }

                ApplyRegion();
                return;
            }

            int step = (int)Math.Round(diff * 0.36);
            if (step == 0) step = diff > 0 ? 1 : -1;

            ClientSize = new Size(ClientSize.Width, ClientSize.Height + step);
            UpdateSlidingPositions();
        }

        public void ShowFromTray()
        {
            UpdateVersions();
            _settingsSheet.RefreshData();

            if (!Visible) Show();
            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;

            Activate();
            BringToFront();
            UpdateAnimationState();
        }

        public void CloseForExit()
        {
            _forceClose = true;
            Close();
        }

        public void SetOpacity(float value)
        {
            if (value < 0.75f) value = 0.75f;
            if (value > 1f) value = 1f;

            Opacity = value;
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

        private void ApplyRegion()
        {
            if (!IsHandleCreated) return;

            int radius = Ui.S(16);
            int panelHeight = Math.Min(ClientSize.Height, Ui.S(H));

            IntPtr region = Native.CreateRoundRectRgn(0, 0, ClientSize.Width + 1, panelHeight + 1, radius, radius);

            // Круглые кнопки дока: форма вырезается по их контуру, подложки под ними нет.
            if (_dock != null && _dock.Visible)
            {
                Rectangle[] circles = _dock.GetCircleBounds();

                for (int i = 0; i < circles.Length; i++)
                {
                    Rectangle c = circles[i];
                    if (c.Width <= 0 || c.Height <= 0) continue;

                    int left = _dock.Left + c.Left;
                    int top = _dock.Top + c.Top;

                    IntPtr circle = Native.CreateEllipticRgn(left, top, left + c.Width, top + c.Height);
                    Native.CombineRgn(region, region, circle, 2); // RGN_OR
                    Native.DeleteObject(circle);
                }
            }

            // Карточка раздела: сохраняем прежнюю полосу фона под ней, но зона кнопок
            // между панелью и карточкой остаётся вырезанной — там видны только кружки.
            if (_sheet != null && _sheet.Visible)
            {
                int bandTop = Ui.S(MenuHeight);

                IntPtr band = Native.CreateRoundRectRgn(
                    0, bandTop, ClientSize.Width + 1, ClientSize.Height + 1, radius, radius);

                Native.CombineRgn(region, region, band, 2); // RGN_OR
                Native.DeleteObject(band);

                // Пока карточка выезжает, её верхняя кромка ещё выше полосы.
                if (_sheet.Top < bandTop)
                {
                    Rectangle b = _sheet.Bounds;

                    IntPtr card = Native.CreateRoundRectRgn(
                        b.Left, b.Top, b.Right + 1, bandTop + 1, radius, radius);

                    Native.CombineRgn(region, region, card, 2); // RGN_OR
                    Native.DeleteObject(card);
                }
            }

            if (Native.SetWindowRgn(Handle, region, true) == 0)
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

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);

            if (e.Button != MouseButtons.Left || !_sheet.IsOpen) return;
            if (!_sheet.Bounds.Contains(e.Location)) CloseSheet();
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
                _resize.Dispose();
                _hoverWatch.Dispose();

                if (_settingsSheet != null) _settingsSheet.Dispose();
                if (_componentsSheet != null) _componentsSheet.Dispose();
                if (_logsSheet != null) _logsSheet.Dispose();
                if (_helpSheet != null) _helpSheet.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
