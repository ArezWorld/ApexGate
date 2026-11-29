using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace VpnZapretTray
{
    public class LogoButton : Control
    {
        private readonly string _url;
        private readonly string _letter;
        private readonly Color _background;
        private readonly Color _foreground;
        private Image _image;
        private bool _hover;

        public LogoButton(string url, string letter, Color background, Color foreground)
        {
            _url = url;
            _letter = letter;
            _background = background;
            _foreground = foreground;

            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Bg;
            Cursor = Cursors.Hand;
            Size = new Size(26, 26);
        }

        public void SetImage(Image image)
        {
            if (_image != null) _image.Dispose();
            _image = image;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.Prepare(g);

            Color parentBack = Parent != null ? Parent.BackColor : Theme.Bg;
            using (SolidBrush b = new SolidBrush(parentBack))
                g.FillRectangle(b, ClientRectangle);

            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 2f, Height - 2f);

            Color fill = _hover ? Theme.CardHover : _background;
            using (SolidBrush b = new SolidBrush(fill))
                Theme.FillRound(g, b, r, 5f);
            using (Pen p = new Pen(_hover ? Theme.Muted : Theme.Border))
                Theme.DrawRound(g, p, r, 5f);

            if (_image != null)
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                float size = Math.Min(r.Width - 6f, r.Height - 6f);
                float x = r.X + (r.Width - size) / 2f;
                float y = r.Y + (r.Height - size) / 2f;
                g.DrawImage(_image, x, y, size, size);
                return;
            }

            using (Font f = Theme.FontPx(11.5f, true))
            {
                Theme.DrawText(g, _letter, f, _foreground, r,
                    StringAlignment.Center, StringAlignment.Center);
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

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left) return;

            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(_url);
                psi.UseShellExecute = true;
                Process.Start(psi);
            }
            catch (Exception ex)
            {
                Log.Warn("Не удалось открыть ссылку " + _url + ": " + ex.Message);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _image != null)
            {
                _image.Dispose();
                _image = null;
            }
            base.Dispose(disposing);
        }
    }
}
