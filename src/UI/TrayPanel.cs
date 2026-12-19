using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace VpnZapretTray
{
    public class TrayPanel : Form
    {
        private const int W = 300;
        private const int H = 300;
        private const int RowH = 40;

        private readonly TrayApp _app;
        private readonly Font _headerFont = Theme.FontPx(13f, false);
        private readonly Font _rowFont = Theme.FontPx(14f, false);
        private readonly Font _rowBold = Theme.FontPx(14f, true);
        private readonly Font _pingFont = Theme.FontPx(11f, false);

        private Mode _mode = Mode.Off;
        private bool _busy;
        private string _error = "";
        private string _serverName = "";
        private ContextMenuStrip _strategyMenu;
        private Point _returnLocation;
        private int _hover = -1;
        private int _openHover = -1;

        public DateTime LastHideTime = DateTime.MinValue;

        public TrayPanel(TrayApp app)
        {
            _app = app;

            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.None;
            BackColor = Theme.Bg;
            KeyPreview = true;
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);

            ClientSize = new Size(Ui.S(W), Ui.S(H));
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
            ApplyRegion();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            ApplyRegion();
        }

        private void ApplyRegion()
        {
            if (!IsHandleCreated) return;
            int radius = Ui.S((int)Theme.RadiusWindow);
            IntPtr region = Native.CreateRoundRectRgn(0, 0, Width + 1, Height + 1, radius, radius);
            Native.SetWindowRgn(Handle, region, true);
        }

        public void ShowNearCursor()
        {
            Point p = Cursor.Position;
            Screen screen = Screen.FromPoint(p);
            Rectangle wa = screen.WorkingArea;

            int x = p.X - Width / 2;
            int y = p.Y - Height - 12;

            if (y < wa.Top + 8) y = p.Y + 20;

            if (x < wa.Left + 8) x = wa.Left + 8;
            if (x > wa.Right - Width - 8) x = wa.Right - Width - 8;
            if (y < wa.Top + 8) y = wa.Top + 8;
            if (y > wa.Bottom - Height - 8) y = wa.Bottom - Height - 8;

            Location = new Point(x, y);
            Show();
            BringToFront();
            Activate();
        }

        public void SetState(Mode mode, bool busy, string error)
        {
            _mode = mode;
            _busy = busy;
            _error = error ?? "";
            _serverName = _app.Happ.ActiveVpnName();
            Invalidate();
        }

        public void RefreshRegion()
        {
            ApplyRegion();
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (!Visible) LastHideTime = DateTime.Now;
        }

        protected override void OnDeactivate(EventArgs e)
        {
            base.OnDeactivate(e);
            if (Visible) Hide();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape) Hide();
        }

        private string HeaderText()
        {
            if (_busy) return "Переключаю…";
            if (_error.Length > 0) return _error;

            if (_mode == Mode.Zapret)
            {
                string strategy = Path.GetFileNameWithoutExtension(_app.Settings.Strategy ?? "");
                return strategy.Length > 0 ? strategy : "Запрет включён";
            }

            if (_mode == Mode.Vpn)
                return _serverName.Length > 0 ? _serverName : "VPN включён";

            if (_mode == Mode.V2rayN)
            {
                string ip = _app.V2rayN.LastExitIp;
                return ip.Length > 0 ? "v2rayN · " + ip : "v2rayN включён";
            }

            return "Выключено";
        }

        private static int RowTop(int index)
        {
            if (index < 3) return 44 + index * RowH;
            if (index == 3) return 168;
            if (index == 4) return 208;
            return 252;
        }

        private static RectangleF OpenAppRect(int rowIndex)
        {
            int top = RowTop(rowIndex);
            return new RectangleF(W - 58f, top + 8f, 24f, 24f);
        }

        private static int OpenAppRowAt(float x, float y)
        {
            for (int i = 0; i < 3; i++)
            {
                if (OpenAppRect(i).Contains(x, y)) return i;
            }
            return -1;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.Prepare(g);
            g.ScaleTransform(Ui.Scale, Ui.Scale);

            using (SolidBrush bg = new SolidBrush(Theme.Bg))
                g.FillRectangle(bg, 0, 0, W, H);

            bool hasError = _error.Length > 0;

            using (Pen border = new Pen(hasError ? Theme.Alpha(Theme.Danger, 150) : Theme.Border))
                g.DrawRectangle(border, 0.5f, 0.5f, W - 1f, H - 1f);

            Brand.Tray(g, _mode, new RectangleF(12f, 12f, 18f, 18f), hasError);

            Color headerColor = hasError
                ? Theme.Danger
                : (_busy ? Theme.Muted : Theme.Text);

            if (hasError)
            {
                Theme.Glow(g, W - 15f, 19f, 7f, Theme.Danger, 60);
                using (SolidBrush dot = new SolidBrush(Theme.Danger))
                    g.FillEllipse(dot, W - 17.5f, 16.5f, 5f, 5f);
            }

            Theme.DrawText(g, HeaderText(), _headerFont, headerColor,
                new RectangleF(36, 8, W - 50, 22), StringAlignment.Near, StringAlignment.Center);

            using (Pen sep = new Pen(Theme.BorderSoft))
            {
                g.DrawLine(sep, 14, 38, W - 14, 38);
                g.DrawLine(sep, 14, 164, W - 14, 164);
                g.DrawLine(sep, 14, 248, W - 14, 248);
            }

            DrawItem(g, 0, "Запрет", Mode.Zapret, IconKind.Shield);
            DrawItem(g, 1, "Happ", Mode.Vpn, IconKind.Globe);
            DrawItem(g, 2, "v2rayN", Mode.V2rayN, IconKind.V2rayN);
            DrawItem(g, 3, "Открыть приложение", Mode.Off, IconKind.Cube);
            DrawItem(g, 4, "Выключить", Mode.Off, IconKind.Power);
            DrawItem(g, 5, "Выход", Mode.Off, IconKind.Close);
        }

        private void DrawOpenAppButton(Graphics g, int rowIndex, bool hover)
        {
            RectangleF rect = OpenAppRect(rowIndex);

            using (SolidBrush fill = new SolidBrush(hover ? Theme.CardHover : Theme.Card))
                Theme.FillRound(g, fill, rect, Theme.RadiusCard);

            using (Pen border = new Pen(hover ? Theme.Border : Theme.BorderSoft, 1f))
                Theme.DrawRound(g, border, rect, Theme.RadiusCard);

            Icons.Draw(g, IconKind.External,
                new RectangleF(rect.X + 5f, rect.Y + 5f, 14f, 14f),
                hover ? Theme.Text : Theme.Muted, 1.4f);
        }

        private void DrawItem(Graphics g, int index, string text, Mode accentMode, IconKind icon)
        {
            int top = RowTop(index);
            bool active = (accentMode == Mode.Zapret || accentMode == Mode.Vpn ||
                           accentMode == Mode.V2rayN) && _mode == accentMode;
            bool hover = _hover == index;

            RectangleF row = new RectangleF(6, top + 3, W - 12, RowH - 6);

            if (active)
            {
                using (SolidBrush b = new SolidBrush(Theme.Alpha(ModeInfo.Accent(accentMode), hover ? 34 : 22)))
                    Theme.FillRound(g, b, row, Theme.RadiusCard);
            }
            else if (hover)
            {
                using (SolidBrush b = new SolidBrush(Theme.CardHover))
                    Theme.FillRound(g, b, row, Theme.RadiusCard);
            }

            Color color = active ? ModeInfo.Accent(accentMode) : Theme.Text;
            Color iconColor = active ? color : Theme.Muted;

            if (index == 5)
            {
                color = hover ? Theme.Danger : Theme.Text;
                iconColor = hover ? Theme.Danger : Theme.Muted;
            }

            Icons.Draw(g, icon, new RectangleF(14f, top + (RowH - 16f) / 2f, 16f, 16f),
                iconColor, 1.4f);

            Font font = active ? _rowBold : _rowFont;
            Theme.DrawText(g, text, font, color,
                new RectangleF(38, top, W - 48, RowH), StringAlignment.Near, StringAlignment.Center);

            if (index == 0)
                Theme.Chevron(g, W - 24f, top + RowH / 2f, hover ? Theme.Text : Theme.Muted, false, 4.5f);

            if (index < 3)
                DrawOpenAppButton(g, index, _openHover == index);

            if (index == 1 && _mode == Mode.Vpn && _app.Ping.LastPing > 0)
            {
                Theme.DrawText(g, _app.Ping.LastPing + " мс", _pingFont, Theme.Muted,
                    new RectangleF(W - 124, top, 60, RowH), StringAlignment.Far, StringAlignment.Center);
            }

            if (index == 2 && _mode == Mode.V2rayN && _app.V2rayN.LastExitIp.Length > 0)
            {
                Theme.DrawText(g, _app.V2rayN.LastExitIp, _pingFont, Theme.Muted,
                    new RectangleF(W - 154, top, 90, RowH), StringAlignment.Far, StringAlignment.Center);
            }

            if (active)
            {
                Color dotColor = _error.Length > 0 ? Theme.Danger : Theme.Good;
                Theme.Glow(g, W - 15f, top + RowH / 2f, 6f, dotColor, 60);
                using (SolidBrush dot = new SolidBrush(dotColor))
                    g.FillEllipse(dot, W - 17.5f, top + RowH / 2f - 2.5f, 5f, 5f);
            }
        }

        private void ShowStrategyMenu(int top)
        {
            if (_strategyMenu != null)
            {
                _strategyMenu.Dispose();
                _strategyMenu = null;
            }

            ContextMenuStrip menu = MenuTheme.Create();

            ToolStripMenuItem back = new ToolStripMenuItem("←  Назад");
            back.ForeColor = Theme.Text;
            back.Click += delegate
            {
                menu.Close();
                ShowPanelAgain();
            };
            menu.Items.Add(back);
            menu.Items.Add(new ToolStripSeparator());

            string current = Path.GetFileNameWithoutExtension(_app.Settings.Strategy ?? "");
            List<string> strategies = _app.Zapret.ListStrategies();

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

            _strategyMenu = menu;
            Point screen = PointToScreen(new Point(Ui.S(W - 30), Ui.S(top)));
            _returnLocation = Location;
            Hide();
            menu.Show(screen);
        }

        private void ShowPanelAgain()
        {
            Location = _returnLocation;
            Show();
            BringToFront();
            Activate();
        }

        private void ApplyStrategy(string name)
        {
            _app.Settings.Strategy = name + ".bat";
            _app.SaveSettings();

            if (_app.CurrentMode == Mode.Zapret)
                _app.SetMode(Mode.Zapret);
            else
                _app.RefreshNow();
        }

        private static int HitTest(float x, float y)
        {
            if (x < 6 || x > W - 6) return -1;

            for (int i = 0; i < 6; i++)
            {
                int top = RowTop(i);
                if (y >= top && y < top + RowH) return i;
            }

            return -1;
        }

        private void OpenExternalApp(int row)
        {
            string title = row == 0 ? "Запрет" : (row == 1 ? "Happ" : "v2rayN");

            Thread thread = new Thread(delegate()
            {
                try
                {
                    if (row == 0) OpenZapretServiceBat();
                    else if (row == 1) _app.Happ.OpenOnly();
                    else _app.V2rayN.OpenOnly();
                }
                catch (Exception ex)
                {
                    Log.Warn(title + ": не удалось открыть приложение из трея: " + ex.Message);
                    try
                    {
                        BeginInvoke(new Action(delegate()
                        {
                            MessageBox.Show(FindForm(), ex.Message, title,
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
                        }));
                    }
                    catch { }
                }
            });

            thread.IsBackground = true;
            thread.Start();
        }

        private void OpenZapretServiceBat()
        {
            string bat = _app.Zapret.ServiceBatPath;
            if (string.IsNullOrEmpty(bat) || !File.Exists(bat))
                throw new Exception("Файл service.bat не найден. Проверьте путь к папке запрета.");

            ProcessStartInfo info = new ProcessStartInfo(bat);
            info.WorkingDirectory = Path.GetDirectoryName(bat);
            info.UseShellExecute = true;
            Process.Start(info);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);

            float x = e.X / Ui.Scale;
            float y = e.Y / Ui.Scale;
            int hover = HitTest(x, y);
            int openHover = OpenAppRowAt(x, y);

            if (hover != _hover || openHover != _openHover)
            {
                _hover = hover;
                _openHover = openHover;
                Cursor = hover >= 0 ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hover != -1 || _openHover != -1)
            {
                _hover = -1;
                _openHover = -1;
                Cursor = Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left) return;

            float logicalX = e.X / Ui.Scale;
            float logicalY = e.Y / Ui.Scale;
            int openRow = OpenAppRowAt(logicalX, logicalY);
            if (openRow >= 0)
            {
                Hide();
                OpenExternalApp(openRow);
                return;
            }

            int index = HitTest(logicalX, logicalY);
            if (index < 0) return;

            if (_busy) return;

            if (index == 0 && logicalX >= W - 34)
            {
                ShowStrategyMenu(RowTop(0));
                return;
            }

            Hide();

            if (index == 0)
            {
                if (_mode != Mode.Zapret) _app.SetMode(Mode.Zapret);
            }
            else if (index == 1)
            {
                if (_mode != Mode.Vpn) _app.SetMode(Mode.Vpn);
            }
            else if (index == 2)
            {
                if (_mode != Mode.V2rayN) _app.SetMode(Mode.V2rayN);
            }
            else if (index == 3)
            {
                _app.ShowWindow();
            }
            else if (index == 4)
            {
                if (_mode != Mode.Off) _app.SetMode(Mode.Off);
            }
            else
            {
                // Выход без изменения режимов: служба zapret и VPN остаются как есть.
                _app.ExitApplication();
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _headerFont.Dispose();
                _rowFont.Dispose();
                _rowBold.Dispose();
                _pingFont.Dispose();
                if (_strategyMenu != null) _strategyMenu.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
