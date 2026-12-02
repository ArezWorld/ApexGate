using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Reflection;
using System.Windows.Forms;

namespace VpnZapretTray
{
    /// <summary>
    /// Вся главная панель: название, три режима, управление окном, показатели.
    /// Убрана лишняя кнопка меню — панель навигации выезжает автоматически при наведении на окно.
    /// </summary>
    public class StripView : Control
    {
        private const int W = 800;
        private const int H = 128;

        private const int ModeX = 196;
        private const int ModeY = 16;
        private const int ModeW = 115;
        private const int ModeH = 64;
        private const int ModeGap = 8;

        private readonly Font _titleFont = Theme.FontPx(20f, true);
        private readonly Font _subFont = Theme.FontPx(12f, false);
        private readonly Font _modeFont = Theme.FontPx(14f, true);
        private readonly Font _captionFont = Theme.FontPx(11.5f, false);
        private readonly Font _footerFont = Theme.FontPx(12f, false);

        private static readonly Mode[] Modes = new Mode[]
        {
            Mode.Zapret,
            Mode.Vpn,
            Mode.V2rayN,
            Mode.Off
        };

        private readonly string _version;

        private Mode _value = Mode.Off;
        private bool _busy;
        private bool _zapretOn;
        private bool _happOn;
        private bool _v2rayOn;
        private string _zapretStatus = "—";
        private string _happStatus = "—";
        private string _zapretVersion = "";
        private string _happVersion = "";
        private string _v2rayVersion = "";
        private string _v2rayIp = "";
        private string _strategy = "";
        private string _error = "";
        private int _ping;
        private float _phase;
        private Color _auroraAccent = Theme.AccentOff;
        private int _hover = -1;
        private readonly float[] _hoverAnim = new float[6];
        private readonly float[] _selectAnim = new float[4];

        public event EventHandler ValueChanged;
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
            _selectAnim[3] = 1f;
        }

        public Mode Value
        {
            get { return _value; }
        }

        public void SetState(Mode mode, bool busy, string zapretStatus, string happStatus,
            string v2rayStatus, string error, string zapretVersion, string happVersion,
            string v2rayVersion, string v2rayIp, string strategy, int ping)
        {
            _value = mode;
            _busy = busy;
            _zapretStatus = zapretStatus ?? "—";
            _happStatus = happStatus ?? "—";
            _zapretOn = _zapretStatus == "работает";
            _happOn = _happStatus == "подключён";
            _v2rayOn = (v2rayStatus ?? "") == "подключён";
            _error = error ?? "";
            _zapretVersion = zapretVersion ?? "";
            _happVersion = happVersion ?? "";
            _v2rayVersion = v2rayVersion ?? "";
            _v2rayIp = v2rayIp ?? "";
            _strategy = strategy ?? "";
            _ping = ping;

            Invalidate();
        }

        public void Step()
        {
            _phase += 0.055f;
            if (_phase > 1000f) _phase = 0f;

            _auroraAccent = Theme.Blend(_auroraAccent, ModeInfo.Accent(_value), 0.045f);

            for (int i = 0; i < _hoverAnim.Length; i++)
            {
                float target = _hover == i ? 1f : 0f;
                _hoverAnim[i] += (target - _hoverAnim[i]) * 0.30f;
                if (Math.Abs(target - _hoverAnim[i]) < 0.01f) _hoverAnim[i] = target;
            }

            int activeIdx = 0;
            for (int i = 0; i < Modes.Length; i++)
            {
                if (Modes[i] == _value)
                {
                    activeIdx = i;
                    break;
                }
            }

            for (int i = 0; i < _selectAnim.Length; i++)
            {
                float target = activeIdx == i ? 1f : 0f;
                _selectAnim[i] += (target - _selectAnim[i]) * 0.25f;
                if (Math.Abs(target - _selectAnim[i]) < 0.01f) _selectAnim[i] = target;
            }

            Invalidate();
        }

        private static RectangleF ModeRect(int index)
        {
            return new RectangleF(ModeX + index * (ModeW + ModeGap), ModeY, ModeW, ModeH);
        }

        private static RectangleF ButtonRect(int index)
        {
            // index 4 = Свернуть, index 5 = Скрыть в трей
            return new RectangleF(712f + (index - 4) * 40f, 32f, 32f, 32f);
        }

        private static string ModeLabel(Mode mode)
        {
            if (mode == Mode.Zapret) return "Запрет";
            if (mode == Mode.Vpn) return "Happ";
            if (mode == Mode.V2rayN) return "v2rayN";
            return "Выкл";
        }

        private static string ModeCaption(Mode mode)
        {
            if (mode == Mode.Zapret) return "обход";
            if (mode == Mode.Vpn) return "Happ";
            if (mode == Mode.V2rayN) return "xray";
            return "выкл";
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

            RectangleF frame = new RectangleF(0.5f, 0.5f, width - 1f, height - 1f);

            using (Pen glass = new Pen(Theme.GlassBorder, 1f))
                Theme.DrawRound(g, glass, frame, Theme.RadiusWindow);

            using (Pen shine = new Pen(Theme.GlassHighlight, 1f))
                g.DrawLine(shine, 20f, 1.5f, width - 20f, 1.5f);

            using (Pen bottom = new Pen(Theme.Divider, 1f))
                g.DrawLine(bottom, 0f, height - 0.5f, width, height - 0.5f);
        }

        private void DrawBackground(Graphics g, float width, float height)
        {
            AuroraBackground.Draw(g, new RectangleF(0f, 0f, width, height),
                _auroraAccent, _phase, 0.95f);
        }

        private void DrawBrand(Graphics g)
        {
            float pulse = (float)((Math.Sin(_phase * 1.7) + 1.0) / 2.0);

            Theme.Glow(g, 37f, 43f, 29f + pulse * 5f, Theme.BrandTeal, 26 + (int)(pulse * 14f));

            Brand.Mark(g, new RectangleF(20f, 26f, 34f, 34f));

            Theme.DrawText(g, "ApexGate", _titleFont, Theme.Text,
                new RectangleF(64f, 14f, 128f, 26f), StringAlignment.Near, StringAlignment.Center);

            string status;
            if (_busy) status = "переключаю…";
            else if (_error.Length > 0) status = "ошибка";
            else if (_value == Mode.Zapret) status = "запрет";
            else if (_value == Mode.Vpn) status = "Happ";
            else if (_value == Mode.V2rayN) status = "v2rayN";
            else status = "выключено";

            Theme.DrawText(g, "v" + _version + " · " + status, _subFont,
                _error.Length > 0 ? Theme.Danger : Theme.Muted,
                new RectangleF(64f, 42f, 128f, 16f), StringAlignment.Near, StringAlignment.Center);
        }

        private void DrawModes(Graphics g)
        {
            for (int i = 0; i < Modes.Length; i++)
                DrawMode(g, i, Modes[i]);
        }

        private void DrawMode(Graphics g, int index, Mode mode)
        {
            RectangleF baseRect = ModeRect(index);
            bool active = _value == mode;
            bool hover = _hover == index;
            float ht = _hoverAnim[index];
            float st = _selectAnim[index];
            Color accent = ModeInfo.Accent(mode);
            bool working = mode == Mode.Zapret ? _zapretOn :
                (mode == Mode.Vpn ? _happOn :
                (mode == Mode.V2rayN ? _v2rayOn : false));

            // Лёгкий микро-подъём карточки на 1.2 px при наведении или активации
            float lift = Math.Max(ht * 1.0f, st * 0.6f);
            RectangleF rect = new RectangleF(baseRect.X, baseRect.Y - lift, baseRect.Width, baseRect.Height);

            if (active && mode != Mode.Off)
            {
                float pulse = (float)((Math.Sin(_phase * 3.0) + 1.0) / 2.0);

                using (LinearGradientBrush fill = new LinearGradientBrush(
                    new PointF(0, rect.Top), new PointF(0, rect.Bottom),
                    Theme.Alpha(accent, 30 + (int)(ht * 8f)), Theme.Alpha(accent, 10)))
                {
                    Theme.FillRound(g, fill, rect, Theme.RadiusCard);
                }

                using (Pen border = new Pen(Theme.Alpha(accent, 140 + (int)(pulse * 50f)), 1.5f))
                    Theme.DrawRound(g, border, rect, Theme.RadiusCard);

                Theme.Glow(g, rect.X + rect.Width / 2f, rect.Y + rect.Height / 2f,
                    rect.Width * 0.38f, accent, 24 + (int)(pulse * 16f));

                DrawSheen(g, rect, accent);
            }
            else if (active)
            {
                using (LinearGradientBrush fill = new LinearGradientBrush(
                    new PointF(0, rect.Top), new PointF(0, rect.Bottom),
                    Theme.Alpha(accent, 36 + (int)(ht * 10f)), Theme.Alpha(accent, 12)))
                {
                    Theme.FillRound(g, fill, rect, Theme.RadiusCard);
                }

                using (Pen border = new Pen(Theme.Alpha(accent, 110), 1.2f))
                    Theme.DrawRound(g, border, rect, Theme.RadiusCard);
            }
            else
            {
                Color cardFill = Theme.Blend(Theme.Card, Theme.CardHover, ht);
                using (SolidBrush fill = new SolidBrush(cardFill))
                    Theme.FillRound(g, fill, rect, Theme.RadiusCard);

                Color cardBorder = Theme.Blend(Theme.BorderSoft, Theme.Alpha(accent, 95), ht);
                using (Pen border = new Pen(cardBorder, 1f))
                    Theme.DrawRound(g, border, rect, Theme.RadiusCard);
            }

            Color iconColor;
            if (_busy) iconColor = Theme.Dim;
            else if (active) iconColor = accent;
            else if (mode == Mode.Off) iconColor = Theme.Blend(Theme.Muted, Theme.Text, ht);
            else iconColor = Theme.Blend(Theme.Alpha(accent, 215), Theme.Text, ht);

            Icons.Draw(g, Icons.ForMode(mode),
                new RectangleF(rect.X + 14f, rect.Y + 21f, 22f, 22f), iconColor, 1.45f);

            Theme.DrawText(g, ModeLabel(mode), _modeFont, _busy ? Theme.Dim : Theme.Text,
                new RectangleF(rect.X + 44f, rect.Y + 8f, 64f, 20f),
                StringAlignment.Near, StringAlignment.Center);

            Theme.DrawText(g, ModeCaption(mode), _captionFont,
                active ? Theme.Alpha(accent, 220) : Theme.Muted,
                new RectangleF(rect.X + 44f, rect.Y + 29f, 64f, 16f),
                StringAlignment.Near, StringAlignment.Center);

            float dotX = rect.X + rect.Width - 10f;
            float dotY = rect.Y + rect.Height - 10f;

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
            using (GraphicsPath clip = Theme.Round(rect, Theme.RadiusCard))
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
            using (Pen sep = new Pen(Theme.Divider, 1f))
                g.DrawLine(sep, 696f, 24f, 696f, 72f);

            DrawButton(g, 4, IconKind.Minimize);
            DrawButton(g, 5, IconKind.Close);
        }

        private void DrawButton(Graphics g, int index, IconKind icon)
        {
            RectangleF rect = ButtonRect(index);
            float ht = _hoverAnim[index];

            Color fill = Theme.Blend(Theme.Card,
                index == 5 ? Theme.Alpha(Theme.Danger, 44) : Theme.CardHover, ht);

            Color border = Theme.Blend(Theme.BorderSoft,
                index == 5 ? Theme.Alpha(Theme.Danger, 150) : Theme.Border, ht);

            Color iconColor = Theme.Blend(Theme.Muted,
                index == 5 ? Theme.Danger : Theme.Text, ht);

            using (SolidBrush fillBrush = new SolidBrush(fill))
                Theme.FillRound(g, fillBrush, rect, Theme.RadiusCard);

            using (Pen borderPen = new Pen(border, 1f))
                Theme.DrawRound(g, borderPen, rect, Theme.RadiusCard);

            Icons.Draw(g, icon,
                new RectangleF(rect.X + 9f, rect.Y + 9f, 14f, 14f),
                iconColor, 1.4f);
        }

        private void DrawFooter(Graphics g, float width, float height)
        {
            using (Pen line = new Pen(Theme.Divider, 1f))
                g.DrawLine(line, 20f, 94.5f, width - 20f, 94.5f);

            string left = "Запрет " + (_zapretVersion.Length > 0 ? "v" + _zapretVersion : "—");
            if (_value == Mode.Zapret && _strategy.Length > 0) left += " · " + _strategy;

            string mid = "v2rayN " + (_v2rayVersion.Length > 0 ? "v" + _v2rayVersion : "—");
            if (_v2rayIp.Length > 0) mid += " · " + _v2rayIp;

            string right = "Happ " + (_happVersion.Length > 0 ? "v" + _happVersion : "—");
            if (_value == Mode.Vpn && _ping > 0) right += " · " + _ping + " мс";

            Color leftColor = _error.Length > 0 ? Theme.Danger : Theme.Soft;
            if (_error.Length > 0) left = _error;

            float pulse = (float)((Math.Sin(_phase * 2.2) + 1.0) / 2.0);

            SizeF midSize = g.MeasureString(mid, _footerFont);
            SizeF rightSize = g.MeasureString(right, _footerFont);

            float rightEdge = width - 20f;
            float rightDot = rightEdge - rightSize.Width - 9f;
            float midDot = rightDot - midSize.Width - 33f;

            float leftWidth = Math.Max(72f, midDot - 42f);
            float midWidth = Math.Max(52f, rightDot - midDot - 16f);
            float rightWidth = Math.Max(52f, rightEdge - rightDot - 7f);

            DrawFooterDot(g, 22f, 106f, _zapretOn, pulse);
            Theme.DrawText(g, left, _footerFont, leftColor,
                new RectangleF(32f, 100f, leftWidth, 16f), StringAlignment.Near, StringAlignment.Center);

            DrawFooterDot(g, midDot, 106f, _v2rayOn, pulse);
            Theme.DrawText(g, mid, _footerFont,
                _value == Mode.V2rayN ? Theme.Soft : Theme.Muted,
                new RectangleF(midDot + 7f, 100f, midWidth, 16f), StringAlignment.Near, StringAlignment.Center);

            DrawFooterDot(g, rightDot, 106f, _happOn, pulse);
            Theme.DrawText(g, right, _footerFont, Theme.Soft,
                new RectangleF(rightDot + 7f, 100f, rightWidth, 16f),
                StringAlignment.Near, StringAlignment.Center);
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

            for (int i = 0; i < Modes.Length; i++)
            {
                RectangleF mode = ModeRect(i);
                if (mode.Contains(x, y)) return i;
            }

            for (int i = 4; i <= 5; i++)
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

            if (index < Modes.Length)
            {
                Mode mode = Modes[index];
                if (_busy || mode == _value) return;

                _value = mode;
                Invalidate();

                if (ValueChanged != null) ValueChanged(this, EventArgs.Empty);
                return;
            }

            if (index == 4 && MinimizeClicked != null) MinimizeClicked(this, EventArgs.Empty);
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
