using System;
using System.Drawing;
using System.Windows.Forms;

namespace VpnZapretTray
{
    public class ModeSwitch : Control
    {
        private Mode _value = Mode.Off;
        private int _hover = -1;
        private bool _zapretOn;
        private bool _happOn;

        public event EventHandler ValueChanged;

        public ModeSwitch()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Height = 56;
            Cursor = Cursors.Hand;
        }

        public Mode Value
        {
            get { return _value; }
            set
            {
                if (_value == value) return;
                _value = value;
                Invalidate();
            }
        }

        public void SetIndicators(bool zapretOn, bool happOn)
        {
            if (_zapretOn == zapretOn && _happOn == happOn) return;
            _zapretOn = zapretOn;
            _happOn = happOn;
            Invalidate();
        }

        private void ComputeLayout(out RectangleF left, out RectangleF middle, out RectangleF right)
        {
            float w = ClientSize.Width;
            float h = ClientSize.Height;

            float gap = w * 0.02f;
            float middleWidth = w * 0.17f;
            float sideWidth = (w - middleWidth - gap * 2f) / 2f;

            left = new RectangleF(0, 0, sideWidth, h);
            middle = new RectangleF(sideWidth + gap, 0, middleWidth, h);
            right = new RectangleF(w - sideWidth, 0, sideWidth, h);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.Prepare(g);

            RectangleF left, middle, right;
            ComputeLayout(out left, out middle, out right);

            DrawButton(g, left, "Запрет", Mode.Zapret, 1, 15f, true, _zapretOn);
            DrawButton(g, middle, "Выкл", Mode.Off, 2, 11.5f, false, false);
            DrawButton(g, right, "Happ", Mode.Vpn, 3, 15f, true, _happOn);
        }

        private void DrawButton(Graphics g, RectangleF r, string text, Mode mode, int hoverIndex,
            float fontSize, bool hasIndicator, bool working)
        {
            bool active = _value == mode;
            bool hover = _hover == hoverIndex;
            Color accent = ModeInfo.Accent(mode);

            Color fill = active ? accent : (hover ? Theme.CardHover : Theme.BgSoft);

            using (SolidBrush b = new SolidBrush(fill))
                Theme.FillRound(g, b, r, 4f);

            using (Pen p = new Pen(active ? accent : Theme.Border, active ? 1.4f : 1f))
                Theme.DrawRound(g, p, r, 4f);

            RectangleF textRect = r;
            if (hasIndicator)
                textRect = new RectangleF(r.X, r.Y - 5f, r.Width, r.Height - 4f);

            using (Font f = Theme.FontPx(fontSize, true))
            {
                Theme.DrawText(g, text, f, active ? Theme.Bg : Theme.Text, textRect,
                    StringAlignment.Center, StringAlignment.Center);
            }

            if (!hasIndicator) return;

            float cx = r.X + r.Width / 2f;
            float cy = r.Y + r.Height - 11f;

            if (working)
            {
                using (SolidBrush glow = new SolidBrush(Color.FromArgb(55, Theme.Good)))
                    g.FillEllipse(glow, cx - 6f, cy - 6f, 12f, 12f);

                using (SolidBrush dot = new SolidBrush(Theme.Good))
                    g.FillEllipse(dot, cx - 3f, cy - 3f, 6f, 6f);
            }
            else
            {
                Color dim = active
                    ? Color.FromArgb(90, Theme.Bg)
                    : Color.FromArgb(90, Theme.Muted);

                using (SolidBrush dot = new SolidBrush(dim))
                    g.FillEllipse(dot, cx - 2.5f, cy - 2.5f, 5f, 5f);
            }
        }

        private Mode ZoneFromPoint(Point p)
        {
            RectangleF left, middle, right;
            ComputeLayout(out left, out middle, out right);

            if (p.X <= left.Right) return Mode.Zapret;
            if (p.X >= right.Left) return Mode.Vpn;
            return Mode.Off;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);

            Mode mode = ZoneFromPoint(e.Location);
            int hover = mode == Mode.Zapret ? 1 : (mode == Mode.Vpn ? 3 : 2);

            if (hover != _hover)
            {
                _hover = hover;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hover != -1)
            {
                _hover = -1;
                Invalidate();
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;

            _value = ZoneFromPoint(e.Location);
            Invalidate();

            if (ValueChanged != null) ValueChanged(this, EventArgs.Empty);
        }
    }
}
