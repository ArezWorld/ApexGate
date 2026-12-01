using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;
using Microsoft.Win32;

namespace VpnZapretTray
{
    public class TrayPanel : Form
    {
        private const int W = 280;
        private const int H = 208;
        private const int RowH = 38;

        private readonly TrayApp _app;
        private Mode _mode = Mode.Off;
        private bool _busy;
        private string _hint = "";
        private string _serverName = "";
        private ContextMenuStrip _strategyMenu;
        private Point _returnLocation;
        private int _hover = -1;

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
            int r = Ui.S(10);
            IntPtr region = Native.CreateRoundRectRgn(0, 0, Width + 1, Height + 1, r, r);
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

        public void SetState(Mode mode, bool busy, string hint)
        {
            _mode = mode;
            _busy = busy;
            _hint = hint ?? "";
            _serverName = ReadLastServerName();
            Invalidate();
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

        private static string ReadLastServerName()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(
                    @"Software\Happ\OrganizationDefaults\Preferences"))
                {
                    if (k == null) return "";
                    return (k.GetValue("lastServerName") as string) ?? "";
                }
            }
            catch { return ""; }
        }

        private string HeaderText()
        {
            if (_busy) return "Переключаю…";
            if (_hint.Length > 0) return _hint;

            if (_mode == Mode.Zapret)
            {
                string strategy = Path.GetFileNameWithoutExtension(_app.Settings.Strategy ?? "");
                return strategy.Length > 0 ? "Запрет: " + strategy : "Запрет включён";
            }

            if (_mode == Mode.Vpn)
                return _serverName.Length > 0 ? "VPN: " + _serverName : "VPN включён";

            return "Выключено";
        }

        private static int RowTop(int index)
        {
            return index < 3 ? 44 + index * RowH : 162;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.Prepare(g);
            g.ScaleTransform(Ui.Scale, Ui.Scale);

            using (SolidBrush bg = new SolidBrush(Theme.Bg))
                g.FillRectangle(bg, 0, 0, W, H);

            using (Pen border = new Pen(Theme.Border))
                g.DrawRectangle(border, 0.5f, 0.5f, W - 1f, H - 1f);

            using (Font headerFont = Theme.FontPx(11.5f, false))
            {
                Color headerColor = _busy
                    ? Theme.Muted
                    : (_hint.Length > 0 ? Theme.Danger : Theme.Text);

                using (SolidBrush dot = new SolidBrush(ModeInfo.Accent(_mode)))
                    g.FillEllipse(dot, 14f, 14f, 8f, 8f);

                Theme.DrawText(g, HeaderText(), headerFont, headerColor,
                    new RectangleF(28, 8, W - 42, 22), StringAlignment.Near, StringAlignment.Center);
            }

            using (Pen sep = new Pen(Theme.Border))
            {
                g.DrawLine(sep, 14, 38, W - 14, 38);
                g.DrawLine(sep, 14, 158, W - 14, 158);
            }

            DrawItem(g, 0, "Запрет", Mode.Zapret);
            DrawItem(g, 1, "Happ", Mode.Vpn);
            DrawItem(g, 2, "Настройки", Mode.Off);
            DrawItem(g, 3, "Выключить", Mode.Off);
        }

        private void DrawItem(Graphics g, int index, string text, Mode accentMode)
        {
            int top = RowTop(index);
            bool active = (accentMode == Mode.Zapret || accentMode == Mode.Vpn) && _mode == accentMode;
            bool hover = _hover == index;

            RectangleF row = new RectangleF(6, top + 3, W - 12, RowH - 6);

            if (hover)
            {
                using (SolidBrush b = new SolidBrush(Theme.CardHover))
                    Theme.FillRound(g, b, row, 6f);
            }

            if (active)
            {
                using (SolidBrush dot = new SolidBrush(ModeInfo.Accent(accentMode)))
                    g.FillEllipse(dot, 12f, top + (RowH - 6) / 2f, 6f, 6f);
            }

            Color color = active ? ModeInfo.Accent(accentMode) : Theme.Text;

            using (Font font = Theme.FontPx(12.5f, active))
            {
                Theme.DrawText(g, text, font, color,
                    new RectangleF(24, top, W - 34, RowH), StringAlignment.Near, StringAlignment.Center);
            }

            if (index == 0)
                DrawChevron(g, W - 24f, top + RowH / 2f, hover ? Theme.Text : Theme.Muted);

            if (index == 1 && _app.Ping.LastPing > 0)
            {
                using (Font pingFont = Theme.FontPx(9.5f, false))
                {
                    Theme.DrawText(g, _app.Ping.LastPing + " мс", pingFont, Theme.Good,
                        new RectangleF(W - 88, top, 72, RowH), StringAlignment.Far, StringAlignment.Center);
                }
            }
        }

        private void ShowStrategyMenu(int top)
        {
            if (_strategyMenu != null)
            {
                _strategyMenu.Dispose();
                _strategyMenu = null;
            }

            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Renderer = new ToolStripProfessionalRenderer(new DarkMenuColors());
            menu.ShowImageMargin = false;
            menu.BackColor = Theme.BgSoft;
            menu.ForeColor = Theme.Text;
            menu.Font = new Font("Segoe UI", 9.5f);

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
                    ToolStripMenuItem item = new ToolStripMenuItem((name == current ? "✓  " : "    ") + name);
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
        }

        private static void DrawChevron(Graphics g, float cx, float cy, Color color)
        {
            using (Pen p = new Pen(color, 1.6f))
            {
                p.StartCap = LineCap.Round;
                p.EndCap = LineCap.Round;
                g.DrawLines(p, new PointF[]
                {
                    new PointF(cx - 3.5f, cy - 5f),
                    new PointF(cx + 2.5f, cy),
                    new PointF(cx - 3.5f, cy + 5f)
                });
            }
        }

        private static int HitTest(float x, float y)
        {
            if (x < 6 || x > W - 6) return -1;

            for (int i = 0; i < 4; i++)
            {
                int top = RowTop(i);
                if (y >= top && y < top + RowH) return i;
            }

            return -1;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);

            float x = e.X / Ui.Scale;
            float y = e.Y / Ui.Scale;
            int hover = HitTest(x, y);

            if (hover != _hover)
            {
                _hover = hover;
                Cursor = hover >= 0 ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hover != -1)
            {
                _hover = -1;
                Cursor = Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left) return;
            if (_busy) return;

            float logicalX = e.X / Ui.Scale;
            int index = HitTest(logicalX, e.Y / Ui.Scale);
            if (index < 0) return;

            if (index == 0 && logicalX >= W - 50)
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
                _app.ShowSettings();
            }
            else
            {
                if (_mode != Mode.Off) _app.SetMode(Mode.Off);
            }
        }
    }

    internal class DarkMenuColors : ProfessionalColorTable
    {
        public override Color ToolStripDropDownBackground { get { return Theme.BgSoft; } }
        public override Color ImageMarginGradientBegin { get { return Theme.BgSoft; } }
        public override Color ImageMarginGradientMiddle { get { return Theme.BgSoft; } }
        public override Color ImageMarginGradientEnd { get { return Theme.BgSoft; } }
        public override Color MenuBorder { get { return Theme.Border; } }
        public override Color MenuItemBorder { get { return Theme.CardHover; } }
        public override Color MenuItemSelected { get { return Theme.CardHover; } }
        public override Color MenuItemSelectedGradientBegin { get { return Theme.CardHover; } }
        public override Color MenuItemSelectedGradientEnd { get { return Theme.CardHover; } }
        public override Color MenuItemPressedGradientBegin { get { return Theme.CardHover; } }
        public override Color MenuItemPressedGradientEnd { get { return Theme.CardHover; } }
        public override Color SeparatorDark { get { return Theme.Border; } }
        public override Color SeparatorLight { get { return Theme.Border; } }
    }
}
