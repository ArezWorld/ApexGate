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
    /// Карточка раздела под главной панелью. Крестика нет: раздел закрывается
    /// повторным кликом по иконке или Esc. Высоту окна двигает MainForm.
    /// </summary>
    public class Sheet : Panel
    {
        private readonly Font _titleFont = Theme.FontPx(16f, true);

        private Control _content;
        private string _title = "";
        private Color _accent = Theme.AccentOff;

        public SheetKind Kind { get; private set; }
        public bool IsOpen { get; private set; }

        public Sheet()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Bg;
            Visible = false;
        }

        public void SetAccent(Mode mode)
        {
            _accent = ModeInfo.Accent(mode);
            Invalidate();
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
            _content.Invalidate(true);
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
                Ui.S(20),
                Ui.S(64),
                Math.Max(1, Width - Ui.S(40)),
                Math.Max(1, Height - Ui.S(84)));
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutContent();
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.Prepare(g);
            g.ScaleTransform(Ui.Scale, Ui.Scale);

            float W = ClientSize.Width / Ui.Scale;
            float H = ClientSize.Height / Ui.Scale;

            RectangleF card = new RectangleF(0.5f, 0.5f, W - 1f, H - 1f);

            using (LinearGradientBrush fill = new LinearGradientBrush(
                card, Color.FromArgb(29, 34, 45), Color.FromArgb(20, 24, 32),
                LinearGradientMode.Vertical))
            {
                Theme.FillRound(g, fill, card, Theme.RadiusWindow);
            }

            using (GraphicsPath clip = Theme.Round(card, Theme.RadiusWindow))
            {
                g.SetClip(clip);
                AuroraBackground.Draw(g, card, _accent, 1.1f, 0.75f);
                g.ResetClip();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.Prepare(g);
            g.ScaleTransform(Ui.Scale, Ui.Scale);

            float W = ClientSize.Width / Ui.Scale;
            float H = ClientSize.Height / Ui.Scale;

            RectangleF card = new RectangleF(0.5f, 0.5f, W - 1f, H - 1f);

            using (Pen border = new Pen(Theme.GlassBorder, 1f))
                Theme.DrawRound(g, border, card, Theme.RadiusWindow);

            using (Pen shine = new Pen(Theme.GlassHighlight, 1f))
                g.DrawLine(shine, 18f, 1.5f, W - 18f, 1.5f);

            Theme.DrawText(g, _title, _titleFont, Theme.Text,
                new RectangleF(20f, 8f, W - 40f, 30f), StringAlignment.Near, StringAlignment.Center);

            using (Pen separation = new Pen(Theme.Divider, 1f))
                g.DrawLine(separation, 20f, 44.5f, W - 20f, 44.5f);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _titleFont.Dispose();
            base.Dispose(disposing);
        }
    }
}
