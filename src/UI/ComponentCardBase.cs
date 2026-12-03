using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace VpnZapretTray
{
    /// <summary>
    /// Прямоугольная стеклянная карточка с тонкой рамкой и верхним бликом.
    /// </summary>
    public class CardPanel : Panel
    {
        public CardPanel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            base.OnPaintBackground(e);

            Graphics g = e.Graphics;
            Theme.Prepare(g);
            g.ScaleTransform(Ui.Scale, Ui.Scale);

            float w = ClientSize.Width / Ui.Scale;
            float h = ClientSize.Height / Ui.Scale;

            if (w <= 0f || h <= 0f) return;

            RectangleF r = new RectangleF(0.5f, 0.5f, w - 1f, h - 1f);

            using (LinearGradientBrush fill = new LinearGradientBrush(
                r, Color.FromArgb(31, 36, 47), Color.FromArgb(23, 27, 36),
                LinearGradientMode.Vertical))
            {
                Theme.FillRound(g, fill, r, Theme.RadiusCard);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.Prepare(g);
            g.ScaleTransform(Ui.Scale, Ui.Scale);

            float w = ClientSize.Width / Ui.Scale;
            float h = ClientSize.Height / Ui.Scale;

            if (w <= 0f || h <= 0f) return;

            RectangleF r = new RectangleF(0.5f, 0.5f, w - 1f, h - 1f);

            using (Pen border = new Pen(Theme.GlassBorder, 1f))
                Theme.DrawRound(g, border, r, Theme.RadiusCard);

            using (Pen shine = new Pen(Theme.GlassHighlight, 1f))
                g.DrawLine(shine, 12f, 1.5f, w - 12f, 1.5f);
        }
    }
}
