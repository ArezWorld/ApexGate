using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace VpnZapretTray
{
    /// <summary>
    /// Одна кнопка режима на главной панели. Хранит анимацию наведения/выбора
    /// и рисует карточку, иконку, подпись и индикатор работы.
    /// </summary>
    public sealed class ModeButton
    {
        private readonly Mode _mode;

        public float Hover;
        public float Select;

        public ModeButton(Mode mode)
        {
            _mode = mode;
        }

        public Mode Mode
        {
            get { return _mode; }
        }

        public void Step(float hoverTarget, float selectTarget)
        {
            Hover += (hoverTarget - Hover) * 0.30f;
            if (Math.Abs(hoverTarget - Hover) < 0.01f) Hover = hoverTarget;

            Select += (selectTarget - Select) * 0.25f;
            if (Math.Abs(selectTarget - Select) < 0.01f) Select = selectTarget;
        }

        public void Draw(Graphics g, RectangleF baseRect, Font titleFont, Font captionFont,
            bool active, bool working, bool busy, float phase)
        {
            bool isOff = _mode == Mode.Off;
            Color accent = ModeInfo.Accent(_mode);

            float lift = Math.Max(Hover * 1.0f, Select * 0.6f);
            RectangleF rect = new RectangleF(
                baseRect.X, baseRect.Y - lift, baseRect.Width, baseRect.Height);

            if (active && !isOff)
            {
                float pulse = (float)((Math.Sin(phase * 3.0) + 1.0) / 2.0);

                using (LinearGradientBrush fill = new LinearGradientBrush(
                    new PointF(0, rect.Top), new PointF(0, rect.Bottom),
                    Theme.Alpha(accent, 30 + (int)(Hover * 8f)), Theme.Alpha(accent, 10)))
                {
                    Theme.FillRound(g, fill, rect, Theme.RadiusCard);
                }

                using (Pen border = new Pen(Theme.Alpha(accent, 140 + (int)(pulse * 50f)), 1.5f))
                    Theme.DrawRound(g, border, rect, Theme.RadiusCard);

                Theme.Glow(g, rect.X + rect.Width / 2f, rect.Y + rect.Height / 2f,
                    rect.Width * 0.38f, accent, 24 + (int)(pulse * 16f));

                DrawSheen(g, rect, accent, phase);
            }
            else if (active)
            {
                using (LinearGradientBrush fill = new LinearGradientBrush(
                    new PointF(0, rect.Top), new PointF(0, rect.Bottom),
                    Theme.Alpha(accent, 36 + (int)(Hover * 10f)), Theme.Alpha(accent, 12)))
                {
                    Theme.FillRound(g, fill, rect, Theme.RadiusCard);
                }

                using (Pen border = new Pen(Theme.Alpha(accent, 110), 1.2f))
                    Theme.DrawRound(g, border, rect, Theme.RadiusCard);
            }
            else
            {
                Color cardFill = Theme.Blend(Theme.Card, Theme.CardHover, Hover);
                using (SolidBrush fill = new SolidBrush(cardFill))
                    Theme.FillRound(g, fill, rect, Theme.RadiusCard);

                Color cardBorder = Theme.Blend(Theme.BorderSoft, Theme.Alpha(accent, 95), Hover);
                using (Pen border = new Pen(cardBorder, 1f))
                    Theme.DrawRound(g, border, rect, Theme.RadiusCard);
            }

            Color iconColor;
            if (busy) iconColor = Theme.Dim;
            else if (active) iconColor = accent;
            else if (isOff) iconColor = Theme.Blend(Theme.Muted, Theme.Text, Hover);
            else iconColor = Theme.Blend(Theme.Alpha(accent, 215), Theme.Text, Hover);

            Icons.Draw(g, Icons.ForMode(_mode),
                new RectangleF(rect.X + 14f, rect.Y + 21f, 22f, 22f), iconColor, 1.45f);

            Theme.DrawText(g, Label(_mode), titleFont, busy ? Theme.Dim : Theme.Text,
                new RectangleF(rect.X + 44f, rect.Y + 8f, 64f, 20f),
                StringAlignment.Near, StringAlignment.Center);

            Theme.DrawText(g, Caption(_mode), captionFont,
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

        private static void DrawSheen(Graphics g, RectangleF rect, Color accent, float phase)
        {
            using (GraphicsPath clip = Theme.Round(rect, Theme.RadiusCard))
                g.SetClip(clip);

            float sweep = (float)((phase * 38f) % (rect.Width + 90f)) - 40f;
            RectangleF band = new RectangleF(rect.X + sweep, rect.Y - 20f, 32f, rect.Height + 40f);

            using (LinearGradientBrush brush = new LinearGradientBrush(
                new PointF(band.Left, band.Top), new PointF(band.Right, band.Bottom),
                Theme.Alpha(Color.White, 0), Theme.Alpha(Color.White, 28)))
            {
                ColorBlend blend = new ColorBlend(3);
                blend.Colors = new Color[]
                {
                    Theme.Alpha(Color.White, 0),
                    Theme.Alpha(accent, 34),
                    Theme.Alpha(Color.White, 0)
                };
                blend.Positions = new float[] { 0f, 0.5f, 1f };
                brush.InterpolationColors = blend;
                g.FillRectangle(brush, band);
            }

            g.ResetClip();
        }

        private static string Label(Mode mode)
        {
            if (mode == Mode.Zapret) return "Запрет";
            if (mode == Mode.Vpn) return "Happ";
            if (mode == Mode.V2rayN) return "v2rayN";
            return "Выкл";
        }

        private static string Caption(Mode mode)
        {
            if (mode == Mode.Zapret) return "обход";
            if (mode == Mode.Vpn) return "Happ";
            if (mode == Mode.V2rayN) return "xray";
            return "выкл";
        }
    }
}
