using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace VpnZapretTray
{
    public enum SheetKind
    {
        None,
        Components,
        Settings,
        Logs,
        Help
    }

    /// <summary>
    /// Карточка раздела, которая выезжает под основной панелью.
    /// Высоту окна анимирует MainForm; сама карточка только показывает содержимое.
    /// </summary>
    public class Sheet : Panel
    {
        private readonly Font _titleFont = Theme.FontPx(14f, true);

        private Control _content;
        private string _title = "";
        private bool _hoverClose;

        public event EventHandler CloseRequested;

        public SheetKind Kind { get; private set; }
        public bool IsOpen { get; private set; }

        public Sheet()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Bg;
            Visible = false;
        }

        public void ShowContent(SheetKind kind, string title, Control content)
        {
            Kind = kind;
            _title = title;
            IsOpen = true;

            if (_content != content)
            {
                if (_content != null) Controls.Remove(_content);

                _content = content;
                if (_content != null)
                {
                    _content.BackColor = Theme.Card;
                    Controls.Add(_content);
                }
            }

            LayoutContent();
            Visible = true;
            Invalidate();
        }

        public void HideContent()
        {
            Visible = false;
            IsOpen = false;
            Kind = SheetKind.None;
        }

        private void LayoutContent()
        {
            if (_content == null) return;

            _content.Bounds = new Rectangle(
                Ui.S(16),
                Ui.S(48),
                Math.Max(1, Width - Ui.S(32)),
                Math.Max(1, Height - Ui.S(60)));
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutContent();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.Prepare(g);
            g.ScaleTransform(Ui.Scale, Ui.Scale);

            float W = ClientSize.Width / Ui.Scale;
            float H = ClientSize.Height / Ui.Scale;

            RectangleF card = new RectangleF(0.5f, 0.5f, W - 1f, H - 1f);

            using (SolidBrush fill = new SolidBrush(Theme.Card))
                Theme.FillRound(g, fill, card, 16f);

            using (Pen border = new Pen(Theme.Border, 1f))
                Theme.DrawRound(g, border, card, 16f);

            using (Pen separation = new Pen(Theme.BorderSoft, 1f))
                g.DrawLine(separation, 16f, 40.5f, W - 16f, 40.5f);

            Theme.DrawText(g, _title, _titleFont, Theme.Text,
                new RectangleF(18, 6, W - 64, 28), StringAlignment.Near, StringAlignment.Center);

            RectangleF close = new RectangleF(W - 38f, 8f, 26f, 26f);

            if (_hoverClose)
            {
                using (SolidBrush hover = new SolidBrush(Theme.CardHover))
                    g.FillEllipse(hover, close);
            }

            Icons.Draw(g, IconKind.Close,
                new RectangleF(close.X + 7f, close.Y + 7f, 12f, 12f),
                _hoverClose ? Theme.Text : Theme.Muted, 1.5f);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);

            bool hover = InClose(e.Location);
            if (hover == _hoverClose) return;

            _hoverClose = hover;
            Cursor = hover ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (!_hoverClose) return;

            _hoverClose = false;
            Cursor = Cursors.Default;
            Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Left && InClose(e.Location) && CloseRequested != null)
                CloseRequested(this, EventArgs.Empty);
        }

        private bool InClose(Point p)
        {
            Rectangle close = new Rectangle(
                (int)Ui.S(Width / Ui.Scale - 38f), Ui.S(8), Ui.S(26), Ui.S(26));
            return close.Contains(p);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _titleFont.Dispose();
            base.Dispose(disposing);
        }
    }
}
