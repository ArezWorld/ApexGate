using System;
using System.Drawing;

namespace VpnZapretTray
{
    /// <summary>
    /// Нижняя строка показателей: запрет, v2rayN и Happ с точками состояния.
    /// </summary>
    public static class StatusRow
    {
        public static void Draw(Graphics g, float width, float height, Font font,
            string left, Color leftColor, string mid, Color midColor, string right,
            bool zapretOn, bool v2rayOn, bool happOn, float phase)
        {
            float lineY = height - 33.5f;
            float textY = height - 28f;
            float dotY = height - 22f;

            using (Pen line = new Pen(Theme.Divider, 1f))
                g.DrawLine(line, 20f, lineY, width - 20f, lineY);

            float pulse = (float)((Math.Sin(phase * 2.2) + 1.0) / 2.0);

            SizeF midSize = g.MeasureString(mid, font);
            SizeF rightSize = g.MeasureString(right, font);

            float rightEdge = width - 20f;
            float rightDot = rightEdge - rightSize.Width - 9f;
            float midDot = rightDot - midSize.Width - 33f;

            float leftWidth = Math.Max(72f, midDot - 42f);
            float midWidth = Math.Max(52f, rightDot - midDot - 16f);
            float rightWidth = Math.Max(52f, rightEdge - rightDot - 7f);

            DrawDot(g, 22f, dotY, zapretOn, pulse);
            Theme.DrawText(g, left, font, leftColor,
                new RectangleF(32f, textY, leftWidth, 16f), StringAlignment.Near, StringAlignment.Center);

            DrawDot(g, midDot, dotY, v2rayOn, pulse);
            Theme.DrawText(g, mid, font, midColor,
                new RectangleF(midDot + 7f, textY, midWidth, 16f), StringAlignment.Near, StringAlignment.Center);

            DrawDot(g, rightDot, dotY, happOn, pulse);
            Theme.DrawText(g, right, font, Theme.Soft,
                new RectangleF(rightDot + 7f, textY, rightWidth, 16f),
                StringAlignment.Near, StringAlignment.Center);
        }

        private static void DrawDot(Graphics g, float x, float y, bool working, float pulse)
        {
            if (working) Theme.Glow(g, x, y, 6f, Theme.Good, 45 + (int)(pulse * 30f));

            using (SolidBrush dot = new SolidBrush(working ? Theme.Good : Theme.Border))
                g.FillEllipse(dot, x - 2.2f, y - 2.2f, 4.4f, 4.4f);
        }
    }
}
