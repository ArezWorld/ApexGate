using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace VpnZapretTray
{
    /// <summary>
    /// Ряд иконок разделов, плавно выезжающий из-под основной панели при наведении на окно.
    /// </summary>
    public class NavDock : Control
    {
        private const int W = 190;
        private const int H = 50;
        private const int Btn = 34;
        private const int Gap = 10;
        private const int Pad = 12;

        private readonly IconTab[] _tabs = new IconTab[4];
        private readonly ToolTip _tip = new ToolTip();

        public event Action<SheetKind> OpenSheet;

        public NavDock()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Bg;
            TabStop = false;

            Width = Ui.S(W);
            Height = Ui.S(H);

            AddTab(0, IconKind.Cube, Theme.BrandTeal, "Компоненты", SheetKind.Components);
            AddTab(1, IconKind.Gear, Theme.AccentZapret, "Настройки", SheetKind.Settings);
            AddTab(2, IconKind.Pulse, Theme.Good, "Логи", SheetKind.Logs);
            AddTab(3, IconKind.Help, Theme.AccentVpn, "Справка", SheetKind.Help);
        }

        private void AddTab(int index, IconKind kind, Color accent, string tip, SheetKind sheet)
        {
            IconTab tab = new IconTab(kind);
            tab.Accent = accent;
            tab.BackColor = Theme.Card;
            tab.Size = new Size(Ui.S(Btn), Ui.S(Btn));
            tab.Location = new Point(Ui.S(Pad + index * (Btn + Gap)), Ui.S(8));

            tab.Click += delegate
            {
                if (OpenSheet != null) OpenSheet(sheet);
            };

            _tabs[index] = tab;
            Controls.Add(tab);
            _tip.SetToolTip(tab, tip);
        }

        public void SetActive(SheetKind kind)
        {
            SetTab(_tabs[0], kind == SheetKind.Components);
            SetTab(_tabs[1], kind == SheetKind.Settings);
            SetTab(_tabs[2], kind == SheetKind.Logs);
            SetTab(_tabs[3], kind == SheetKind.Help);
        }

        public void StepAnimations()
        {
            for (int i = 0; i < _tabs.Length; i++)
            {
                if (_tabs[i] != null) _tabs[i].StepAnimation();
            }
        }

        private static void SetTab(IconTab tab, bool active)
        {
            tab.SetActive(active);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.Prepare(g);
            g.ScaleTransform(Ui.Scale, Ui.Scale);

            float width = ClientSize.Width / Ui.Scale;
            float height = ClientSize.Height / Ui.Scale;

            using (SolidBrush outside = new SolidBrush(Theme.Bg))
                g.FillRectangle(outside, 0f, 0f, width, height);

            RectangleF card = new RectangleF(0.5f, 0.5f, width - 1f, height - 1f);

            using (SolidBrush fill = new SolidBrush(Theme.Card))
                Theme.FillRound(g, fill, card, 14f);

            using (Pen border = new Pen(Theme.Border, 1f))
                Theme.DrawRound(g, border, card, 14f);

            using (Pen shine = new Pen(Color.FromArgb(28, 255, 255, 255), 1f))
                g.DrawLine(shine, 16f, 1.5f, width - 16f, 1.5f);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);

            for (int i = 0; i < _tabs.Length; i++)
            {
                if (_tabs[i] == null) continue;
                _tabs[i].Location = new Point(Ui.S(Pad + i * (Btn + Gap)), Ui.S(8));
                _tabs[i].Size = new Size(Ui.S(Btn), Ui.S(Btn));
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _tip.Dispose();
            base.Dispose(disposing);
        }
    }
}
