using System;
using System.Drawing;
using System.Windows.Forms;

namespace VpnZapretTray
{
    public enum ButtonStyle
    {
        Normal,
        Accent,
        Danger,
        DangerHover,
        Ghost
    }

    /// <summary>
    /// Компактная скруглённая кнопка. Без системной рамки и без мерцания.
    /// </summary>
    public class FlatButton : Control
    {
        private readonly Font _font = Theme.FontPx(13f, false);
        private bool _hover;
        private bool _down;

        public ButtonStyle Style = ButtonStyle.Normal;
        public IconKind? Icon;
        public bool ShowChevron;
        public bool CenterText;

        public FlatButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Card;
            ForeColor = Theme.Text;
            Cursor = Cursors.Hand;
            TabStop = true;
            Size = new Size(Ui.S(80), Ui.S(26));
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

            RectangleF r = new RectangleF(0.5f, 0.5f, W - 1f, H - 1f);

            Color fill = Theme.CardHover;
            Color border = Theme.Border;
            Color text = Theme.Text;

            if (Style == ButtonStyle.Accent)
            {
                fill = Theme.Alpha(Theme.AccentZapret, _hover ? 56 : 34);
                border = Theme.Alpha(Theme.AccentZapret, _hover ? 170 : 120);
                text = Theme.AccentZapret;
            }
            else if (Style == ButtonStyle.Danger)
            {
                fill = Theme.Alpha(Theme.Danger, _hover ? 52 : 26);
                border = Theme.Alpha(Theme.Danger, _hover ? 160 : 100);
                text = Theme.Danger;
            }
            else if (Style == ButtonStyle.DangerHover)
            {
                fill = _hover ? Theme.Alpha(Theme.Danger, 32) : Theme.Card;
                border = _hover ? Theme.Alpha(Theme.Danger, 150) : Theme.BorderSoft;
                text = _hover ? Theme.Danger : Theme.Text;
            }
            else if (Style == ButtonStyle.Ghost)
            {
                fill = _hover ? Theme.CardHover : Color.Transparent;
                border = Color.Transparent;
                text = _hover ? Theme.Text : ForeColor;
            }
            else
            {
                fill = _hover ? Theme.CardHover : Theme.Card;
                border = _hover ? Theme.Border : Theme.BorderSoft;
            }

            if (_down) fill = Theme.Blend(fill, Color.Black, 0.15f);

            if (fill.A > 0)
            {
                using (SolidBrush b = new SolidBrush(fill))
                    Theme.FillRound(g, b, r, Theme.RadiusCard);
            }

            if (border.A > 0)
            {
                using (Pen p = new Pen(border, 1f))
                    Theme.DrawRound(g, p, r, Theme.RadiusCard);
            }

            float textX = r.X + 9f;
            if (Icon.HasValue)
            {
                float size = H * 0.46f;
                float y = r.Y + (H - size) / 2f;
                Icons.Draw(g, Icon.Value, new RectangleF(textX, y, size, size), text, 1.3f);
                textX += size + 6f;
            }

            if (CenterText)
            {
                Theme.DrawText(g, Text, _font, Enabled ? text : Theme.Dim,
                    new RectangleF(r.X, 0, W, H), StringAlignment.Center, StringAlignment.Center);
            }
            else
            {
                float right = ShowChevron ? 26f : 8f;
                RectangleF textRect = new RectangleF(textX, 0, W - textX - right, H);
                Theme.DrawText(g, Text, _font, Enabled ? text : Theme.Dim, textRect,
                    StringAlignment.Near, StringAlignment.Center);
            }

            if (ShowChevron)
            {
                Theme.Chevron(g, W - 14f, H / 2f,
                    Enabled ? Theme.Muted : Theme.Dim, true, 4.5f);
            }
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
            _down = false;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            _down = true;
            Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            _down = false;
            Invalidate();
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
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

        protected override void Dispose(bool disposing)
        {
            if (disposing) _font.Dispose();
            base.Dispose(disposing);
        }
    }
}
