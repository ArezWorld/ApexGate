using System;
using System.Drawing;
using System.Windows.Forms;

namespace VpnZapretTray
{
    /// <summary>
    /// Переключатель в стиле приложения: подпись слева, компактный тумблер справа.
    /// </summary>
    public class Toggle : Control
    {
        private readonly Font _font = Theme.FontPx(13f, false);
        private bool _checked;
        private bool _hover;

        public event EventHandler CheckedChanged;

        public Toggle()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Card;
            ForeColor = Theme.Text;
            Cursor = Cursors.Hand;
            TabStop = true;
            Size = new Size(Ui.S(388), Ui.S(30));
        }

        public bool Checked
        {
            get { return _checked; }
            set
            {
                if (_checked == value) return;
                _checked = value;
                Invalidate();
            }
        }

        public void SetCheckedSilent(bool value)
        {
            _checked = value;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.Prepare(g);
            g.ScaleTransform(Ui.Scale, Ui.Scale);

            float W = ClientSize.Width / Ui.Scale;
            float H = ClientSize.Height / Ui.Scale;

            using (SolidBrush bg = new SolidBrush(Theme.Card))
                g.FillRectangle(bg, 0, 0, W, H);

            if (_hover)
            {
                using (SolidBrush b = new SolidBrush(Theme.CardHover))
                    Theme.FillRound(g, b, new RectangleF(0, 1, W, H - 2), Theme.RadiusSmall);
            }

            RectangleF textRect = new RectangleF(8, 0, W - 56, H);
            Theme.DrawText(g, Text, _font, Enabled ? Theme.Text : Theme.Dim, textRect,
                StringAlignment.Near, StringAlignment.Center);

            float tw = 36f;
            float th = 20f;
            float tx = W - tw - 6f;
            float ty = (H - th) / 2f;
            RectangleF track = new RectangleF(tx, ty, tw, th);

            Color fill = _checked ? Theme.AccentZapret : Theme.Border;
            if (_hover) fill = Theme.Blend(fill, Theme.Text, 0.10f);

            using (SolidBrush b = new SolidBrush(fill))
                Theme.FillRound(g, b, track, Theme.RadiusSmall);

            float knob = th - 4f;
            float kx = _checked ? tx + tw - knob - 2f : tx + 2f;

            using (SolidBrush b = new SolidBrush(Color.White))
                Theme.FillRound(g, b, new RectangleF(kx, ty + 2f, knob, knob), 3f);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left || !Enabled) return;

            _checked = !_checked;
            Invalidate();

            if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty);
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
                _checked = !_checked;
                Invalidate();
                if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty);
                e.Handled = true;
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _font.Dispose();
            base.Dispose(disposing);
        }
    }
}
