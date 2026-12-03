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

            float lift = Math.Max(Hover * 2.0f, Select * 1.0f);
            RectangleF rect = new RectangleF(
                baseRect.X, baseRect.Y - lift, baseRect.Width, baseRect.Height);

            if (active && !isOff)
            {
                float pulse = (float)((Math.Sin(phase * 3.0) + 1.0) / 2.0);

                using (LinearGradientBrush fill = new LinearGradientBrush(
                    new PointF(0, rect.Top), new PointF(0, rect.Bottom),
                    Theme.Alpha(accent, 72 + (int)(Hover * 12f)), Theme.Alpha(accent, 22)))
                {
                    Theme.FillRound(g, fill, rect, Theme.RadiusCard);
                }

                using (Pen border = new Pen(Theme.Alpha(accent, 180 + (int)(pulse * 45f)), 1.6f))
                    Theme.DrawRound(g, border, rect, Theme.RadiusCard);

                Theme.Glow(g, rect.X + rect.Width / 2f, rect.Y + rect.Height / 2f,
                    rect.Width * 0.46f, accent, 34 + (int)(pulse * 20f));

                DrawSheen(g, rect, accent, phase);
            }
            else
            {
                Color top = Theme.Blend(Theme.Card, Theme.CardHover, 0.18f + Hover * 0.55f);
                Color bottom = Theme.Blend(Theme.Card, Theme.Bg, 0.30f);

                using (LinearGradientBrush fill = new LinearGradientBrush(
                    new PointF(0, rect.Top), new PointF(0, rect.Bottom), top, bottom))
                {
                    Theme.FillRound(g, fill, rect, Theme.RadiusCard);
                }

                if (Hover > 0.01f)
                {
                    using (SolidBrush tint = new SolidBrush(Theme.Alpha(accent, (int)(18f * Hover))))
                        Theme.FillRound(g, tint, rect, Theme.RadiusCard);
                }

                Color cardBorder = Theme.Blend(Theme.BorderSoft, Theme.Alpha(accent, 110), Hover);
                using (Pen border = new Pen(cardBorder, 1f))
                    Theme.DrawRound(g, border, rect, Theme.RadiusCard);
            }

            // Верхний стеклянный блик.
            using (Pen shine = new Pen(Theme.Alpha(Color.White, active ? 34 : 18), 1f))
                g.DrawLine(shine, rect.X + 10f, rect.Y + 1.5f, rect.Right - 10f, rect.Y + 1.5f);

            // Плитка иконки — визуальный якорь режима.
            RectangleF tile = new RectangleF(rect.X + 12f, rect.Y + 20f, 30f, 30f);
            using (SolidBrush tileFill = new SolidBrush(Theme.Alpha(accent,
                active ? 58 : (int)(10f + 14f * Hover))))
                Theme.FillRound(g, tileFill, tile, Theme.RadiusSmall);

            using (Pen tileBorder = new Pen(Theme.Alpha(accent,
                active ? 130 : (int)(28f + 55f * Hover)), 1f))
                Theme.DrawRound(g, tileBorder, tile, Theme.RadiusSmall);

            Color iconColor;
            if (busy) iconColor = Theme.Dim;
            else if (active) iconColor = accent;
            else iconColor = Theme.Blend(Theme.Muted, accent, Hover);

            Icons.Draw(g, Icons.ForMode(_mode),
                new RectangleF(tile.X + 5f, tile.Y + 5f, 20f, 20f), iconColor, 1.5f);

            Color titleColor = busy ? Theme.Dim : (active ? Theme.Text : Theme.Blend(Theme.Soft, Theme.Text, Hover));
            Color captionColor = active ? Theme.Alpha(accent, 235) : Theme.Muted;

            Theme.DrawText(g, Label(_mode), titleFont, titleColor,
                new RectangleF(rect.X + 50f, rect.Y + 9f, rect.Width - 58f, 20f),
                StringAlignment.Near, StringAlignment.Center);

            Theme.DrawText(g, Caption(_mode), captionFont, captionColor,
                new RectangleF(rect.X + 50f, rect.Y + 29f, rect.Width - 58f, 16f),
                StringAlignment.Near, StringAlignment.Center);

            // Акцентная полоса внизу активной карточки.
            if (active)
            {
                RectangleF bar = new RectangleF(rect.X + 12f, rect.Bottom - 9f,
                    rect.Width - 24f, 2f);
                using (SolidBrush barBrush = new SolidBrush(Theme.Alpha(accent, 210)))
                    Theme.FillRound(g, barBrush, bar, 1f);
            }

            float dotX = rect.X + rect.Width - 11f;
            float dotY = rect.Y + 11f;

            if (working)
            {
                Theme.Glow(g, dotX, dotY, 7f, Theme.Good, 75);
                using (SolidBrush dot = new SolidBrush(Theme.Good))
                    g.FillEllipse(dot, dotX - 2.5f, dotY - 2.5f, 5f, 5f);
            }
            else
            {
                using (SolidBrush dot = new SolidBrush(active ? Theme.Alpha(accent, 160) : Theme.Border))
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
