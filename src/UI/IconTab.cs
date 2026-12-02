using System;
using System.Drawing;
using System.Windows.Forms;

namespace VpnZapretTray
{
    /// <summary>
    /// Круглая иконка-вкладка в доке навигации с плавной hover/active анимацией.
    /// </summary>
    public class IconTab : Control
    {
        private bool _hover;
        private bool _active;
        private float _hoverProgress;
        private float _activeProgress;

        public IconKind Kind;
        public Color Accent = Theme.AccentZapret;

        public IconTab(IconKind kind)
        {
            Kind = kind;

            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Card;
            Cursor = Cursors.Hand;
            TabStop = true;
            Size = new Size(Ui.S(34), Ui.S(34));
        }

        public void SetActive(bool active)
        {
            if (_active == active) return;
            _active = active;
            Invalidate();
        }

        public bool StepAnimation()
        {
            float targetH = _hover ? 1f : 0f;
            float targetA = _active ? 1f : 0f;
            bool changed = false;

            if (Math.Abs(targetH - _hoverProgress) > 0.01f)
            {
                _hoverProgress += (targetH - _hoverProgress) * 0.30f;
                changed = true;
            }
            else if (_hoverProgress != targetH)
            {
                _hoverProgress = targetH;
                changed = true;
            }

            if (Math.Abs(targetA - _activeProgress) > 0.01f)
            {
                _activeProgress += (targetA - _activeProgress) * 0.28f;
                changed = true;
            }
            else if (_activeProgress != targetA)
            {
                _activeProgress = targetA;
                changed = true;
            }

            if (changed) Invalidate();
            return changed;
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

            float inset = 1.2f - 0.4f * Math.Max(_hoverProgress, _activeProgress);
            RectangleF circle = new RectangleF(inset, inset, W - inset * 2f, H - inset * 2f);

            Color baseFill = Theme.Blend(Theme.Card, Theme.CardHover, _hoverProgress);
            Color baseBorder = Theme.Blend(Theme.BorderSoft, Theme.Border, _hoverProgress);
            Color baseIcon = Theme.Blend(Theme.Muted, Theme.Text, _hoverProgress);

            Color activeFill = Theme.Alpha(Accent, 44);
            Color activeBorder = Theme.Alpha(Accent, 145);

            Color fill = Theme.Blend(baseFill, activeFill, _activeProgress);
            Color border = Theme.Blend(baseBorder, activeBorder, _activeProgress);
            Color icon = Theme.Blend(baseIcon, Accent, _activeProgress);

            if (_activeProgress > 0.05f)
            {
                Theme.Glow(g, W / 2f, H / 2f, W * 0.44f, Accent, (int)(26f * _activeProgress));
            }

            using (SolidBrush b = new SolidBrush(fill))
                g.FillEllipse(b, circle);

            using (Pen p = new Pen(border, 1f + 0.2f * _activeProgress))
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
