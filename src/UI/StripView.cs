using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Reflection;
using System.Windows.Forms;

namespace VpnZapretTray
{
    /// <summary>
    /// Вся главная панель: название, три режима, меню, окно, показатели.
    /// Один контрол рисует и анимирует весь экран.
    /// </summary>
    public class StripView : Control
    {
        private const int W = 700;
        private const int H = 104;

        private const int ModeX = 220;
        private const int ModeY = 16;
        private const int ModeW = 112;
        private const int ModeH = 58;
        private const int ModeGap = 8;

        private readonly Font _titleFont = Theme.FontPx(18.5f, true);
        private readonly Font _subFont = Theme.FontPx(11f, false);
        private readonly Font _modeFont = Theme.FontPx(14f, true);
        private readonly Font _captionFont = Theme.FontPx(10f, false);
        private readonly Font _footerFont = Theme.FontPx(11f, false);
        private readonly PointF[] _wave = new PointF[121];

        private readonly string _version;

        private Mode _value = Mode.Off;
        private bool _busy;
        private bool _zapretOn;
        private bool _happOn;
        private string _zapretStatus = "—";
        private string _happStatus = "—";
        private string _zapretVersion = "";
        private string _happVersion = "";
        private string _strategy = "";
        private string _server = "";
        private string _error = "";
        private int _ping;
        private float _phase;
        private int _hover = -1;
        private bool _menuActive;

        public event EventHandler ValueChanged;
        public event EventHandler MenuClicked;
        public event EventHandler MinimizeClicked;
        public event EventHandler CloseClicked;
        public event EventHandler DragRequested;

        public StripView()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Bg;
            TabStop = false;
            Size = new Size(Ui.S(W), Ui.S(H));

            Version version = Assembly.GetExecutingAssembly().GetName().Version;
            _version = version.Major + "." + version.Minor + "." + version.Build;
        }

        public Mode Value
        {
            get { return _value; }
        }

        public void SetState(Mode mode, bool busy, string zapretStatus, string happStatus, string error,
            string zapretVersion, string happVersion, string strategy, string server, int ping)
        {
            _value = mode;
            _busy = busy;
            _zapretStatus = zapretStatus ?? "—";
            _happStatus = happStatus ?? "—";
            _zapretOn = _zapretStatus == "работает";
            _happOn = _happStatus == "подключён";
            _error = error ?? "";
            _zapretVersion = zapretVersion ?? "";
            _happVersion = happVersion ?? "";
            _strategy = strategy ?? "";
            _server = server ?? "";
            _ping = ping;

            Invalidate();
        }

        public void Step()
        {
            _phase += 0.055f;
            if (_phase > 1000f) _phase = 0f;
            Invalidate();
        }

        public void SetMenuActive(bool active)
        {
            if (_menuActive == active) return;

            _menuActive = active;
            Invalidate();
        }

        private static RectangleF ModeRect(int index)
        {
            return new RectangleF(ModeX + index * (ModeW + ModeGap), ModeY, ModeW, ModeH);
        }

        private static RectangleF ButtonRect(int index)
        {
            return new RectangleF(586f + (index - 3) * 34f, 28f, 28f, 28f);
        }

        private static string ModeLabel(Mode mode)
        {
            if (mode == Mode.Zapret) return "Запрет";
            if (mode == Mode.Vpn) return "Happ";
            return "Выкл";
        }

        private static string ModeCaption(Mode mode)
        {
            if (mode == Mode.Zapret) return "обход DPI";
            if (mode == Mode.Vpn) return "VPN Happ";
            return "всё выкл";
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.Prepare(g);
            g.ScaleTransform(Ui.Scale, Ui.Scale);

            float width = ClientSize.Width / Ui.Scale;
            float height = ClientSize.Height / Ui.Scale;

            using (SolidBrush bg = new SolidBrush(Theme.Bg))
                g.FillRectangle(bg, 0f, 0f, width, height);

            DrawBackground(g, width, height);
            DrawBrand(g);
            DrawModes(g);
            DrawButtons(g);
            DrawFooter(g, width, height);

            using (Pen bottom = new Pen(Theme.BorderSoft, 1f))
                g.DrawLine(bottom, 0f, height - 0.5f, width, height - 0.5f);
        }

        private void DrawBackground(Graphics g, float width, float height)
        {
            float drift = _phase * 0.55f;

            Theme.Glow(g,
                80f + (float)Math.Sin(drift) * 26f,
                30f + (float)Math.Cos(drift * 0.7f) * 12f,
                150f, Theme.BrandTeal, 24);

            Theme.Glow(g,
                width - 90f + (float)Math.Cos(drift * 0.8f) * 30f,
                52f + (float)Math.Sin(drift * 0.9f) * 15f,
                170f, Theme.BrandViolet, 20);

            Color accent = ModeInfo.Accent(_value);

            for (int layer = 0; layer < 3; layer++)
            {
                float amp = 7f - layer * 1.4f;
                float baseY = height * 0.56f + layer * 5f;
                float phase = _phase * (1f + layer * 0.10f) + layer * 1.8f;

                for (int i = 0; i < _wave.Length; i++)
                {
                    float x = width * i / (_wave.Length - 1);
                    float y = baseY + (float)Math.Sin(x / 42f + phase) * amp;
                    _wave[i] = new PointF(x, y);
                }

                using (Pen pen = new Pen(Theme.Alpha(accent, 26 - layer * 6), 1f))
                    g.DrawLines(pen, _wave);
            }

            float cometX = (_phase * 39f) % (width + 70f) - 35f;
            if (cometX > 0f && cometX < width)
            {
                float cometY = height * 0.56f + (float)Math.Sin(cometX / 42f + _phase) * 6.5f;
                Theme.Glow(g, cometX, cometY, 9f, accent, 80);

                using (SolidBrush dot = new SolidBrush(Color.White))
                    g.FillEllipse(dot, cometX - 1.8f, cometY - 1.8f, 3.6f, 3.6f);
            }
        }

        private void DrawBrand(Graphics g)
        {
            float pulse = (float)((Math.Sin(_phase * 1.7) + 1.0) / 2.0);

            Theme.Glow(g, 35f, 39f, 27f + pulse * 5f, Theme.BrandTeal, 26 + (int)(pulse * 14f));

            Brand.Mark(g, new RectangleF(18f, 22f, 34f, 34f));

            Theme.DrawText(g, "VPN / Запрет", _titleFont, Theme.Text,
                new RectangleF(62f, 8f, 150f, 28f), StringAlignment.Near, StringAlignment.Center);

            string status;
            if (_busy) status = "переключаю…";
            else if (_error.Length > 0) status = "ошибка";
            else if (_value == Mode.Zapret) status = "запрет";
            else if (_value == Mode.Vpn) status = "Happ";
            else status = "выключено";

            Theme.DrawText(g, "v" + _version + " · " + status, _subFont,
                _error.Length > 0 ? Theme.Danger : Theme.Muted,
                new RectangleF(62f, 38f, 150f, 16f), StringAlignment.Near, StringAlignment.Center);
        }

        private void DrawModes(Graphics g)
        {
            DrawMode(g, 0, Mode.Zapret);
            DrawMode(g, 1, Mode.Off);
            DrawMode(g, 2, Mode.Vpn);
        }

        private void DrawMode(Graphics g, int index, Mode mode)
        {
            RectangleF rect = ModeRect(index);
            bool active = _value == mode;
            bool hover = _hover == index;
            Color accent = ModeInfo.Accent(mode);
            bool working = mode == Mode.Zapret ? _zapretOn : (mode == Mode.Vpn ? _happOn : false);

            if (active && mode != Mode.Off)
            {
                float pulse = (float)((Math.Sin(_phase * 3.0) + 1.0) / 2.0);

                using (LinearGradientBrush fill = new LinearGradientBrush(
                    new PointF(0, rect.Top), new PointF(0, rect.Bottom),
                    Theme.Alpha(accent, 48), Theme.Alpha(accent, 12)))
                {
                    Theme.FillRound(g, fill, rect, 13f);
                }

                using (Pen border = new Pen(Theme.Alpha(accent, 120 + (int)(pulse * 55f)), 1.2f))
                    Theme.DrawRound(g, border, rect, 13f);

                Theme.Glow(g, rect.X + rect.Width / 2f, rect.Y + rect.Height / 2f,
                    rect.Width * 0.38f, accent, 24 + (int)(pulse * 16f));

                DrawSheen(g, rect, accent);
            }
            else if (active)
            {
                using (LinearGradientBrush fill = new LinearGradientBrush(
                    new PointF(0, rect.Top), new PointF(0, rect.Bottom),
                    Theme.Alpha(accent, 36), Theme.Alpha(accent, 12)))
                {
                    Theme.FillRound(g, fill, rect, 13f);
                }

                using (Pen border = new Pen(Theme.Alpha(accent, 110), 1.2f))
                    Theme.DrawRound(g, border, rect, 13f);
            }
            else
            {
                using (SolidBrush fill = new SolidBrush(hover ? Theme.CardHover : Theme.Card))
                    Theme.FillRound(g, fill, rect, 13f);

                using (Pen border = new Pen(hover ? Theme.Alpha(accent, 85) : Theme.BorderSoft, 1f))
                    Theme.DrawRound(g, border, rect, 13f);
            }

            Color iconColor;
            if (_busy) iconColor = Theme.Dim;
            else if (active) iconColor = accent;
            else if (mode == Mode.Off) iconColor = hover ? Theme.Text : Theme.Muted;
            else iconColor = hover ? Theme.Text : Theme.Alpha(accent, 215);

            Icons.Draw(g, Icons.ForMode(mode),
                new RectangleF(rect.X + 11f, rect.Y + 19f, 20f, 20f), iconColor, 1.5f);

            Theme.DrawText(g, ModeLabel(mode), _modeFont, _busy ? Theme.Dim : Theme.Text,
                new RectangleF(rect.X + 37f, rect.Y + 6f, 70f, 20f),
                StringAlignment.Near, StringAlignment.Center);

            Theme.DrawText(g, ModeCaption(mode), _captionFont,
                active ? Theme.Alpha(accent, 220) : Theme.Muted,
                new RectangleF(rect.X + 37f, rect.Y + 27f, 70f, 14f),
                StringAlignment.Near, StringAlignment.Center);

            float dotX = rect.X + rect.Width - 12f;
            float dotY = rect.Y + 10f;

            if (working)
            {
                Theme.Glow(g, dotX, dotY, 6f, Theme.Good, 60);
                using (SolidBrush dot = new SolidBrush(Theme.Good))
                    g.FillEllipse(dot, dotX - 2.5f, dotY - 2.5f, 5f, 5f);
            }
            else
            {
                using (SolidBrush dot = new SolidBrush(active ? Theme.Alpha(accent, 150) : Theme.Border))
                    g.FillEllipse(dot, dotX - 2.1f, dotY - 2.1f, 4.2f, 4.2f);
            }
        }

        private void DrawSheen(Graphics g, RectangleF rect, Color accent)
        {
            using (GraphicsPath clip = Theme.Round(rect, 13f))
                g.SetClip(clip);

            float sweep = (float)((_phase * 38f) % (rect.Width + 90f)) - 40f;
            RectangleF band = new RectangleF(rect.X + sweep, rect.Y - 20f, 32f, rect.Height + 40f);

            using (LinearGradientBrush brush = new LinearGradientBrush(
                new PointF(band.Left, band.Top), new PointF(band.Right, band.Bottom),
                Theme.Alpha(Color.White, 0), Theme.Alpha(Color.White, 28)))
            {
                ColorBlend blend = new ColorBlend(3);
                blend.Colors = new Color[] { Theme.Alpha(Color.White, 0), Theme.Alpha(accent, 34), Theme.Alpha(Color.White, 0) };
                blend.Positions = new float[] { 0f, 0.5f, 1f };
                brush.InterpolationColors = blend;
                g.FillRectangle(brush, band);
            }

            g.ResetClip();
        }

        private void DrawButtons(Graphics g)
        {
            DrawButton(g, 3, IconKind.Menu);
            DrawButton(g, 4, IconKind.Minimize);
            DrawButton(g, 5, IconKind.Close);
        }

        private void DrawButton(Graphics g, int index, IconKind icon)
        {
            RectangleF rect = ButtonRect(index);
            bool hover = _hover == index;
            bool active = index == 3 && _menuActive;

            Color fill = active
                ? Theme.Alpha(Theme.AccentZapret, 34)
                : (hover ? Theme.CardHover : Theme.Card);

            Color border = active
                ? Theme.Alpha(Theme.AccentZapret, 130)
                : (hover ? Theme.Border : Theme.BorderSoft);

            Color iconColor = active
                ? Theme.AccentZapret
                : (hover ? Theme.Text : Theme.Muted);

            using (SolidBrush fillBrush = new SolidBrush(fill))
                g.FillEllipse(fillBrush, rect);

            using (Pen borderPen = new Pen(border, 1f))
                g.DrawEllipse(borderPen, rect);

            Icons.Draw(g, icon,
                new RectangleF(rect.X + 8f, rect.Y + 8f, 12f, 12f),
                iconColor, 1.4f);
        }

        private void DrawFooter(Graphics g, float width, float height)
        {
            using (Pen line = new Pen(Theme.BorderSoft, 1f))
                g.DrawLine(line, 18f, 78.5f, width - 18f, 78.5f);

            string left = "Запрет " + (_zapretVersion.Length > 0 ? "v" + _zapretVersion : "—");
            if (_value == Mode.Zapret && _strategy.Length > 0) left += " · " + _strategy;

            string right = "Happ " + (_happVersion.Length > 0 ? "v" + _happVersion : "—");
            if (_value == Mode.Vpn && _ping > 0) right += " · " + _ping + " мс";

            Color leftColor = _error.Length > 0 ? Theme.Danger : Theme.Soft;
            if (_error.Length > 0) left = _error;

            float pulse = (float)((Math.Sin(_phase * 2.2) + 1.0) / 2.0);

            DrawFooterDot(g, 21f, 90f, _zapretOn, pulse);
            Theme.DrawText(g, left, _footerFont, leftColor,
                new RectangleF(31f, 82f, 360f, 16f), StringAlignment.Near, StringAlignment.Center);

            SizeF size = g.MeasureString(right, _footerFont);
            float rightEdge = width - 18f;
            float dotX = rightEdge - size.Width - 9f;

            DrawFooterDot(g, dotX, 90f, _happOn, pulse);
            Theme.DrawText(g, right, _footerFont, Theme.Soft,
                new RectangleF(dotX + 7f, 82f, rightEdge - dotX - 7f, 16f),
                StringAlignment.Far, StringAlignment.Center);
        }

        private static void DrawFooterDot(Graphics g, float x, float y, bool working, float pulse)
        {
            if (working) Theme.Glow(g, x, y, 6f, Theme.Good, 45 + (int)(pulse * 30f));

            using (SolidBrush dot = new SolidBrush(working ? Theme.Good : Theme.Border))
                g.FillEllipse(dot, x - 2.2f, y - 2.2f, 4.4f, 4.4f);
        }

        private int IndexAt(Point point)
        {
            float x = point.X / Ui.Scale;
            float y = point.Y / Ui.Scale;

            for (int i = 0; i < 3; i++)
            {
                RectangleF mode = ModeRect(i);
                if (mode.Contains(x, y)) return i;
            }

            for (int i = 3; i <= 5; i++)
            {
                RectangleF button = ButtonRect(i);
                if (button.Contains(x, y)) return i;
            }

            return -1;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);

            int hover = IndexAt(e.Location);
            if (hover == _hover) return;

            _hover = hover;
            Cursor = hover >= 0 ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hover == -1) return;

            _hover = -1;
            Cursor = Cursors.Default;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);

            if (e.Button == MouseButtons.Left && IndexAt(e.Location) < 0 && DragRequested != null)
                DragRequested(this, EventArgs.Empty);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left) return;

            int index = IndexAt(e.Location);
            if (index < 0) return;

            if (index < 3)
            {
                Mode mode = index == 0 ? Mode.Zapret : (index == 1 ? Mode.Off : Mode.Vpn);
                if (_busy || mode == _value) return;

                _value = mode;
                Invalidate();

                if (ValueChanged != null) ValueChanged(this, EventArgs.Empty);
                return;
            }

            if (index == 3 && MenuClicked != null) MenuClicked(this, EventArgs.Empty);
            else if (index == 4 && MinimizeClicked != null) MinimizeClicked(this, EventArgs.Empty);
            else if (index == 5 && CloseClicked != null) CloseClicked(this, EventArgs.Empty);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _titleFont.Dispose();
                _subFont.Dispose();
                _modeFont.Dispose();
                _captionFont.Dispose();
                _footerFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
