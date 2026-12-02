using System;
using System.Drawing;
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

        /// <summary>
        /// Границы круглых кнопок в координатах дока — по ним форма вырезает область окна,
        /// чтобы под кнопками не было прямоугольной подложки.
        /// </summary>
        public Rectangle[] GetCircleBounds()
        {
            Rectangle[] result = new Rectangle[_tabs.Length];

            for (int i = 0; i < _tabs.Length; i++)
                result[i] = _tabs[i] != null ? _tabs[i].Bounds : Rectangle.Empty;

            return result;
        }

        private static void SetTab(IconTab tab, bool active)
        {
            tab.SetActive(active);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            // Подложки нет: фон окна в этой зоне вырезан, видны только круглые кнопки.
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
