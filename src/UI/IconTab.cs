using System;
using System.Drawing;
using System.Windows.Forms;

namespace VpnZapretTray
{
    /// <summary>
    /// Круглая иконка-вкладка в шапке окна.
    /// </summary>
    public class IconTab : Control
    {
        private bool _hover;
        private bool _active;

        public IconKind Kind;
        public Color Accent = Theme.AccentZapret;

        public IconTab(IconKind kind)
        {
            Kind = kind;

            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Bg;
            Cursor = Cursors.Hand;
            TabStop = true;
            Size = new Size(Ui.S(30), Ui.S(30));
        }

        public void SetActive(bool active)
        {
            if (_active == active) return;
            _active = active;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.Prepare(g);
            g.ScaleTransform(Ui.Scale, Ui.Scale);

            float W = ClientSize.Width / Ui.Scale;
            float H = ClientSize.Height / Ui.Scale;

            using (SolidBrush bg = new SolidBrush(BackColor))
                g.FillRectangle(bg, 0, 0, W, H);

            RectangleF circle = new RectangleF(1f, 1f, W - 2f, H - 2f);

            Color fill;
            Color border;
            Color icon;

            if (_active)
            {
                fill = Theme.Alpha(Accent, 42);
                border = Theme.Alpha(Accent, 130);
                icon = Accent;
            }
            else if (_hover)
            {
                fill = Theme.CardHover;
                border = Theme.Border;
                icon = Theme.Text;
            }
            else
            {
                fill = Theme.Card;
                border = Theme.BorderSoft;
                icon = Theme.Muted;
            }

            using (SolidBrush b = new SolidBrush(fill))
                g.FillEllipse(b, circle);

            using (Pen p = new Pen(border, 1f))
                g.DrawEllipse(p, circle);

            float size = W * 0.48f;
            Icons.Draw(g, Kind,
                new RectangleF((W - size) / 2f, (H - size) / 2f, size, size),
                icon, 1.5f);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            _hover = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hover = false;
            Invalidate();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter)
            {
                OnClick(EventArgs.Empty);
                e.Handled = true;
            }
        }
    }
}
