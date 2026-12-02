using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace VpnZapretTray
{
    /// <summary>
    /// Тонкий тёмный скроллбар для текстовых блоков.
    /// Штатный светлый скроллбар RichTextBox выключается, чтобы не ломать тёмный стиль.
    /// </summary>
    public class TextScroll : Control
    {
        private const int EM_GETFIRSTVISIBLELINE = 0xCE;
        private const int EM_LINESCROLL = 0xB6;

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        private readonly RichTextBox _target;
        private bool _dragging;
        private int _dragOffset;

        public TextScroll(RichTextBox target)
        {
            _target = target;

            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = target.BackColor;
            Cursor = Cursors.Hand;
            Width = Ui.S(6);
            TabStop = false;

            _target.VScroll += delegate { Invalidate(); };
            _target.TextChanged += delegate { Invalidate(); };
            _target.Resize += delegate { Invalidate(); };
        }

        private int FirstLine()
        {
            if (!_target.IsHandleCreated) return 0;
            return (int)SendMessage(_target.Handle, EM_GETFIRSTVISIBLELINE, IntPtr.Zero, IntPtr.Zero);
        }

        private int TotalLines()
        {
            if (_target.TextLength == 0) return 1;
            return _target.GetLineFromCharIndex(_target.TextLength) + 1;
        }

        private int VisibleLines()
        {
            int height = Math.Max(1, _target.Font.Height);
            return Math.Max(1, _target.ClientSize.Height / height);
        }

        private void ScrollTo(int firstLine)
        {
            int max = Math.Max(0, TotalLines() - VisibleLines());
            if (firstLine < 0) firstLine = 0;
            if (firstLine > max) firstLine = max;

            int delta = firstLine - FirstLine();
            if (delta == 0) return;

            SendMessage(_target.Handle, EM_LINESCROLL, IntPtr.Zero, (IntPtr)delta);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.Prepare(g);
            g.ScaleTransform(Ui.Scale, Ui.Scale);

            float W = ClientSize.Width / Ui.Scale;
            float H = ClientSize.Height / Ui.Scale;

            int total = TotalLines();
            int visible = VisibleLines();

            if (total <= visible)
            {
                using (SolidBrush empty = new SolidBrush(_target.BackColor))
                    g.FillRectangle(empty, 0, 0, W, H);
                return;
            }

            using (SolidBrush track = new SolidBrush(_target.BackColor))
                g.FillRectangle(track, 0, 0, W, H);

            float thumbH = Math.Max(20f, H * visible / total);
            float maxFirst = Math.Max(1, total - visible);
            float thumbY = (H - thumbH) * Math.Min(1f, FirstLine() / maxFirst);

            RectangleF thumb = new RectangleF(W - 3f, thumbY, 3f, thumbH);

            using (SolidBrush b = new SolidBrush(Theme.Border))
                Theme.FillRound(g, b, thumb, 1.5f);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);

            int total = TotalLines();
            int visible = VisibleLines();
            if (total <= visible) return;

            float H = ClientSize.Height / Ui.Scale;
            float thumbH = Math.Max(20f, H * visible / total);
            float y = e.Y / Ui.Scale;
            float maxFirst = Math.Max(1, total - visible);
            float thumbY = (H - thumbH) * Math.Min(1f, FirstLine() / maxFirst);

            if (y < thumbY || y > thumbY + thumbH)
            {
                ScrollTo(FirstLine() + (y < thumbY ? -visible : visible));
                return;
            }

            _dragging = true;
            _dragOffset = (int)(y - thumbY);
            Capture = true;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!_dragging) return;

            int total = TotalLines();
            int visible = VisibleLines();
            float H = ClientSize.Height / Ui.Scale;
            float thumbH = Math.Max(20f, H * visible / total);
            float maxFirst = Math.Max(1, total - visible);

            float thumbY = e.Y / Ui.Scale - _dragOffset;
            float ratio = thumbY / Math.Max(1f, H - thumbH);
            if (ratio < 0f) ratio = 0f;
            if (ratio > 1f) ratio = 1f;

            ScrollTo((int)Math.Round(ratio * maxFirst));
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            _dragging = false;
            Capture = false;
        }
    }
}
