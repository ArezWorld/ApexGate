using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Reflection;
using System.Windows.Forms;

namespace VpnZapretTray
{
    /// <summary>
    /// Вся главная панель: название, четыре режима, управление окном, показатели.
    /// Убрана лишняя кнопка меню — панель навигации выезжает автоматически при наведении на окно.
    /// </summary>
    public class StripView : Control
    {
        private const int W = 800;
        private const int H = 128;

        private const int ModeX = 190;
        private const int ModeY = 12;
        private const int ModeW = 120;
        private const int ModeH = 72;
        private const int ModeGap = 8;

        private readonly Font _titleFont = Theme.FontPx(22f, true);
        private readonly Font _subFont = Theme.FontPx(12.5f, false);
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
        private string _happName = "";
        private string _error = "";
        private int _ping;
        private float _phase;
        private Color _auroraAccent = Theme.AccentOff;
        private int _hover = -1;
        private readonly float[] _hoverAnim = new float[6];
        private readonly ModeButton[] _buttons;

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

            _buttons = new ModeButton[]
            {
                new ModeButton(Mode.Zapret),
                new ModeButton(Mode.Vpn),
                new ModeButton(Mode.V2rayN),
                new ModeButton(Mode.Off)
            };
            _buttons[3].Select = 1f;
        }

        public Mode Value
        {
            get { return _value; }
        }

        public void SetState(Mode mode, bool busy, string zapretStatus, string happStatus,
            string v2rayStatus, string error, string zapretVersion, string happVersion,
            string v2rayVersion, string v2rayIp, string strategy, string happName, int ping)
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
            _happName = happName ?? "";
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
                if (i < _buttons.Length) continue;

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

            for (int i = 0; i < _buttons.Length; i++)
                _buttons[i].Step(_hover == i ? 1f : 0f, activeIdx == i ? 1f : 0f);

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

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.Prepare(g);
            g.ScaleTransform(Ui.Scale, Ui.Scale);

            float width = ClientSize.Width / Ui.Scale;
            float height = ClientSize.Height / Ui.Scale;

            using (SolidBrush bg = new SolidBrush(Theme.Bg))
                g.FillRectangle(bg, 0f, 0f, width, height);

            using (LinearGradientBrush depth = new LinearGradientBrush(
                new RectangleF(0f, 0f, width, height),
                Color.FromArgb(23, 28, 40), Color.FromArgb(13, 16, 23),
                LinearGradientMode.Vertical))
            {
                g.FillRectangle(depth, 0f, 0f, width, height);
            }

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

            using (LinearGradientBrush edge = new LinearGradientBrush(
                new RectangleF(12f, 0f, width - 24f, 2f),
                Theme.Alpha(Theme.BrandTeal, 150), Theme.Alpha(Theme.BrandViolet, 110),
                LinearGradientMode.Horizontal))
            {
                g.FillRectangle(edge, 12f, 0.5f, width - 24f, 1.2f);
            }

            using (Pen bottom = new Pen(Theme.Divider, 1f))
                g.DrawLine(bottom, 0f, height - 0.5f, width, height - 0.5f);
        }

        private void DrawBackground(Graphics g, float width, float height)
        {
            AuroraBackground.Draw(g, new RectangleF(0f, 0f, width, height),
                _auroraAccent, _phase, 1f);
        }

        private void DrawBrand(Graphics g)
        {
            float pulse = (float)((Math.Sin(_phase * 1.7) + 1.0) / 2.0);

            Theme.Glow(g, 38f, 43f, 33f + pulse * 5f, Theme.BrandTeal, 36 + (int)(pulse * 16f));

            Brand.Mark(g, new RectangleF(18f, 24f, 38f, 38f));

            Theme.DrawText(g, "ApexGate", _titleFont, Theme.Text,
                new RectangleF(64f, 12f, 140f, 28f), StringAlignment.Near, StringAlignment.Center);

            string status;
            if (_busy) status = "переключаю…";
            else if (_error.Length > 0) status = "ошибка";
            else if (_value == Mode.Zapret) status = "запрет";
            else if (_value == Mode.Vpn) status = "Happ";
            else if (_value == Mode.V2rayN) status = "v2rayN";
            else status = "выключено";

            Theme.DrawText(g, "v" + _version + " · " + status, _subFont,
                _error.Length > 0 ? Theme.Danger : Theme.Soft,
                new RectangleF(64f, 42f, 140f, 16f), StringAlignment.Near, StringAlignment.Center);
        }

        private void DrawModes(Graphics g)
        {
            for (int i = 0; i < _buttons.Length; i++)
            {
                ModeButton button = _buttons[i];
                button.Draw(g, ModeRect(i), _modeFont, _captionFont,
                    _value == button.Mode, IsWorking(button.Mode), _busy, _phase);
            }
        }

        private bool IsWorking(Mode mode)
        {
            if (mode == Mode.Zapret) return _zapretOn;
            if (mode == Mode.Vpn) return _happOn;
            if (mode == Mode.V2rayN) return _v2rayOn;
            return false;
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
            string left = "Запрет " + (_zapretVersion.Length > 0 ? "v" + _zapretVersion : "—");
            if (_value == Mode.Zapret && _strategy.Length > 0) left += " · " + _strategy;

            string mid = "v2rayN " + (_v2rayVersion.Length > 0 ? "v" + _v2rayVersion : "—");
            if (_v2rayIp.Length > 0) mid += " · " + _v2rayIp;

            string right = "Happ " + (_happVersion.Length > 0 ? "v" + _happVersion : "—");
            if (_value == Mode.Vpn && _happName.Length > 0)
                right += " · " + ClampName(_happName, 24);
            if (_value == Mode.Vpn && _ping > 0) right += " · " + _ping + " мс";

            Color leftColor = _error.Length > 0 ? Theme.Danger : Theme.Soft;
            if (_error.Length > 0) left = _error;

            StatusRow.Draw(g, width, height, _footerFont,
                left, leftColor,
                mid, _value == Mode.V2rayN ? Theme.Soft : Theme.Muted,
                right, _zapretOn, _v2rayOn, _happOn, _phase);
        }

        private static string ClampName(string text, int max)
        {
            if (string.IsNullOrEmpty(text)) return "";
            text = text.Trim();
            if (text.Length <= max) return text;
            return text.Substring(0, max - 1).TrimEnd() + "…";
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
