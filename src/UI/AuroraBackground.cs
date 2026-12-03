using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace VpnZapretTray
{
    /// <summary>
    /// Мягкая «аврора» для панели и карточек. Слой рисуется градиентными
    /// лентами и радиальными свечениями без изменения filter/blur на кадре.
    /// </summary>
    public static class AuroraBackground
    {
        public static void Draw(Graphics g, RectangleF bounds, Color accent, float phase, float opacity)
        {
            if (opacity <= 0f) return;

            float w = bounds.Width;
            float h = bounds.Height;
            float t = phase;

            int glow = (int)(64f * opacity);

            Theme.Glow(g,
                bounds.X + 70f + (float)Math.Sin(t * 0.55f) * 30f,
                bounds.Y + h * 0.28f + (float)Math.Cos(t * 0.42f) * 12f,
                170f, Theme.BrandTeal, Math.Max(12, glow));

            Theme.Glow(g,
                bounds.X + w - 80f + (float)Math.Cos(t * 0.48f) * 38f,
                bounds.Y + h * 0.52f + (float)Math.Sin(t * 0.61f) * 16f,
                200f, Theme.BrandViolet, Math.Max(10, glow - 8));

            Theme.Glow(g,
                bounds.X + w * 0.52f + (float)Math.Sin(t * 0.33f) * 95f,
                bounds.Y + h * 0.12f + (float)Math.Cos(t * 0.37f) * 8f,
                210f, accent, Math.Max(8, glow - 16));

            using (LinearGradientBrush wash = new LinearGradientBrush(
                new RectangleF(bounds.X, bounds.Y, w, h * 0.62f),
                Theme.Alpha(accent, (int)(24f * opacity)),
                Theme.Alpha(accent, 0),
                LinearGradientMode.Vertical))
            {
                g.FillRectangle(wash, bounds.X, bounds.Y, w, h * 0.62f);
            }

            for (int layer = 0; layer < 3; layer++)
            {
                float baseY = bounds.Y + h * 0.36f + layer * 13f +
                              (float)Math.Sin(t * 0.45f + layer * 1.6f) * 4f;
                float amp = 7f - layer * 1.6f;
                float ribbonPhase = t * (0.55f + layer * 0.10f) + layer * 1.7f;
                float thickness = 7f - layer;

                using (GraphicsPath path = RibbonPath(bounds.X, w, baseY, amp, ribbonPhase, thickness))
                using (LinearGradientBrush brush = new LinearGradientBrush(
                    new PointF(0f, baseY - amp * 2f),
                    new PointF(0f, baseY + thickness + amp * 2f),
                    Theme.Alpha(accent, 0), Theme.Alpha(accent, 0)))
                {
                    int alpha = (int)((48 - layer * 10) * opacity);
                    ColorBlend blend = new ColorBlend(3);
                    blend.Colors = new Color[]
                    {
                        Theme.Alpha(accent, 0),
                        Theme.Alpha(accent, Math.Max(6, alpha)),
                        Theme.Alpha(accent, 0)
                    };
                    blend.Positions = new float[] { 0f, 0.5f, 1f };
                    brush.InterpolationColors = blend;
                    g.FillPath(brush, path);
                }
            }

            float shimmer = (t * 14f) % (w + 160f) - 80f;
            using (Pen p = new Pen(Theme.Alpha(Color.White, (int)(10f * opacity)), 1f))
                g.DrawLine(p, bounds.X + shimmer, bounds.Y, bounds.X + shimmer - 60f, bounds.Bottom);
        }

        private static GraphicsPath RibbonPath(float left, float width, float baseY,
            float amp, float phase, float thickness)
        {
            const int count = 12;

            PointF[] top = new PointF[count];
            PointF[] bottom = new PointF[count];

            for (int i = 0; i < count; i++)
            {
                float x = left - 20f + (width + 40f) * i / (count - 1);
                float y = baseY + (float)Math.Sin((x - left) / 68f + phase) * amp;

                top[i] = new PointF(x, y);
                bottom[i] = new PointF(x, y + thickness);
            }

            GraphicsPath path = new GraphicsPath();
            path.AddCurve(top);
            Array.Reverse(bottom);
            path.AddCurve(bottom);
            path.CloseFigure();

            return path;
        }
    }
}
