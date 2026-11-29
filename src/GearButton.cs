using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace VpnZapretTray
{
    public class GearButton : Control
    {
        private bool _hover;

        public GearButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Bg;
            Cursor = Cursors.Hand;
            TabStop = true;
            Size = new Size(30, 30);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.Prepare(g);

            Color back = Parent != null ? Parent.BackColor : Theme.Bg;
            using (SolidBrush b = new SolidBrush(back))
                g.FillRectangle(b, ClientRectangle);

            Color color;
            if (!Enabled) color = Color.FromArgb(90, Theme.Muted);
            else color = _hover ? Theme.Text : Theme.Muted;

            float size = Math.Min(ClientSize.Width, ClientSize.Height);
            float cx = ClientSize.Width / 2f;
            float cy = ClientSize.Height / 2f;

            DrawGear(g, cx, cy, size, color);
        }

        private static void DrawGear(Graphics g, float cx, float cy, float size, Color color)
        {
            float ring = size * 0.30f;
            float tooth = size * 0.10f;

            using (Pen p = new Pen(color, size * 0.105f))
            {
                p.StartCap = LineCap.Round;
                p.EndCap = LineCap.Round;

                for (int i = 0; i < 8; i++)
                {
                    double a = i * Math.PI / 4.0;
                    float c = (float)Math.Cos(a);
                    float s = (float)Math.Sin(a);

                    g.DrawLine(p,
                        cx + c * ring, cy + s * ring,
                        cx + c * (ring + tooth), cy + s * (ring + tooth));
                }

                g.DrawEllipse(p, cx - ring, cy - ring, ring * 2f, ring * 2f);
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
    }
}
