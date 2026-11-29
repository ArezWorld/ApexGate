using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace VpnZapretTray
{
    public class DarkCheckBox : CheckBox
    {
        private bool _hover;

        public DarkCheckBox()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            ForeColor = Theme.Text;
            BackColor = Theme.Bg;
            Font = new Font("Segoe UI", 9f);
            Cursor = Cursors.Hand;
            AutoSize = false;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.Prepare(g);

            Color backColor = BackColor;
            if (backColor.A < 255)
            {
                backColor = Parent != null ? Parent.BackColor : Theme.Bg;
                if (backColor.A < 255) backColor = Theme.Bg;
            }

            using (SolidBrush bg = new SolidBrush(backColor))
                g.FillRectangle(bg, ClientRectangle);

            const int box = 16;
            float y = (Height - box) / 2f;
            RectangleF r = new RectangleF(0.5f, y + 0.5f, box, box);

            Color fill = Checked
                ? Theme.AccentVpn
                : (_hover ? Theme.CardHover : Theme.BgSoft);

            using (SolidBrush b = new SolidBrush(fill))
                Theme.FillRound(g, b, r, 3.5f);

            using (Pen p = new Pen(Checked ? Theme.AccentVpn : Theme.Border, 1.2f))
                Theme.DrawRound(g, p, r, 3.5f);

            if (Checked)
            {
                using (Pen check = new Pen(Color.White, 2f))
                {
                    check.StartCap = LineCap.Round;
                    check.EndCap = LineCap.Round;
                    g.DrawLines(check, new PointF[]
                    {
                        new PointF(r.X + 3.6f, r.Y + 8.0f),
                        new PointF(r.X + 6.6f, r.Y + 11.0f),
                        new PointF(r.X + 12.2f, r.Y + 4.8f)
                    });
                }
            }

            float textX = box + 8f;
            RectangleF textRect = new RectangleF(textX, 0, Width - textX - 2, Height);

            using (SolidBrush tb = new SolidBrush(Enabled ? ForeColor : Theme.Muted))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Near;
                sf.LineAlignment = StringAlignment.Center;
                sf.Trimming = StringTrimming.EllipsisCharacter;
                sf.FormatFlags = StringFormatFlags.NoWrap;
                g.DrawString(Text, Font, tb, textRect, sf);
            }
        }

        protected override void OnCheckedChanged(EventArgs e)
        {
            base.OnCheckedChanged(e);
            Invalidate();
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
    }
}
