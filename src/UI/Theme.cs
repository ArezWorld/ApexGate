using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace VpnZapretTray
{
    public enum Mode
    {
        Off = 0,
        Zapret = 1,
        Vpn = 2,
        V2rayN = 3
    }

    public static class Ui
    {
        public static float Scale = 1f;
        public static float TextScale = 1f;

        public static int S(int value)
        {
            return (int)Math.Round(value * Scale);
        }

        public static float S(float value)
        {
            return value * Scale;
        }
    }

    public static class ModeInfo
    {
        public static string Name(Mode mode)
        {
            if (mode == Mode.Zapret) return "Запрет";
            if (mode == Mode.Vpn) return "Happ";
            if (mode == Mode.V2rayN) return "v2rayN";
            return "Выключено";
        }

        public static string Short(Mode mode)
        {
            if (mode == Mode.Zapret) return "запрет";
            if (mode == Mode.Vpn) return "Happ";
            if (mode == Mode.V2rayN) return "v2rayN";
            return "выкл";
        }

        public static Color Accent(Mode mode)
        {
            if (mode == Mode.Zapret) return Theme.AccentZapret;
            if (mode == Mode.Vpn) return Theme.AccentVpn;
            if (mode == Mode.V2rayN) return Theme.AccentV2ray;
            return Theme.AccentOff;
        }
    }

    /// <summary>
    /// Единая палитра и мелкие графические примитивы.
    /// Блок оформления: все контролы берут цвета и шрифты только отсюда.
    /// </summary>
    public static class Theme
    {
        public static Color Bg = Color.FromArgb(18, 21, 28);
        public static Color Card = Color.FromArgb(26, 30, 39);
        public static Color BgSoft = Color.FromArgb(26, 30, 39);
        public static Color CardHover = Color.FromArgb(36, 41, 54);
        public static Color Border = Color.FromArgb(48, 55, 70);
        public static Color BorderSoft = Color.FromArgb(35, 41, 54);
        public static Color GlassBorder = Color.FromArgb(36, 255, 255, 255);
        public static Color GlassHighlight = Color.FromArgb(40, 255, 255, 255);
        public static Color Divider = Color.FromArgb(22, 255, 255, 255);
        public static Color Text = Color.FromArgb(232, 238, 248);
        public static Color Muted = Color.FromArgb(139, 148, 169);
        public static Color Soft = Color.FromArgb(178, 187, 206);
        public static Color Dim = Color.FromArgb(104, 113, 134);
        public static Color AccentZapret = Color.FromArgb(77, 163, 255);
        public static Color AccentVpn = Color.FromArgb(155, 124, 255);
        public static Color AccentV2ray = Color.FromArgb(255, 178, 92);
        public static Color AccentOff = Color.FromArgb(160, 168, 184);
        public static Color BrandTeal = Color.FromArgb(47, 211, 192);
        public static Color BrandViolet = Color.FromArgb(155, 124, 255);
        public static Color Danger = Color.FromArgb(239, 68, 68);
        public static Color Warn = Color.FromArgb(255, 190, 92);
        public static Color Good = Color.FromArgb(34, 197, 94);

        public const float RadiusWindow = 8f;
        public const float RadiusCard = 6f;
        public const float RadiusSmall = 4f;

        public static Font FontPx(float px, bool bold)
        {
            return new Font("Segoe UI", px * Ui.TextScale,
                bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
        }

        public static Font MonoPx(float px)
        {
            return new Font("Consolas", px * Ui.TextScale, FontStyle.Regular, GraphicsUnit.Pixel);
        }

        public static GraphicsPath Round(RectangleF r, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            float d = radius * 2f;
            if (d > r.Width) d = r.Width;
            if (d > r.Height) d = r.Height;

            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static void FillRound(Graphics g, Brush brush, RectangleF r, float radius)
        {
            using (GraphicsPath path = Round(r, radius))
            {
                g.FillPath(brush, path);
            }
        }

        public static void DrawRound(Graphics g, Pen pen, RectangleF r, float radius)
        {
            using (GraphicsPath path = Round(r, radius))
            {
                g.DrawPath(pen, path);
            }
        }

        public static Color Blend(Color a, Color b, float t)
        {
            if (t < 0f) t = 0f;
            if (t > 1f) t = 1f;
            return Color.FromArgb(
                (int)(a.A + (b.A - a.A) * t),
                (int)(a.R + (b.R - a.R) * t),
                (int)(a.G + (b.G - a.G) * t),
                (int)(a.B + (b.B - a.B) * t));
        }

        public static Color Alpha(Color color, int alpha)
        {
            if (alpha < 0) alpha = 0;
            if (alpha > 255) alpha = 255;
            return Color.FromArgb(alpha, color.R, color.G, color.B);
        }

        public static void DrawText(Graphics g, string text, Font font, Color color, RectangleF rect,
            StringAlignment align, StringAlignment lineAlign)
        {
            using (SolidBrush brush = new SolidBrush(color))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = align;
                sf.LineAlignment = lineAlign;
                sf.Trimming = StringTrimming.EllipsisCharacter;
                sf.FormatFlags = StringFormatFlags.NoWrap;
                sf.HotkeyPrefix = HotkeyPrefix.None;
                g.DrawString(text, font, brush, rect, sf);
            }
        }

        public static void Prepare(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        }

        public static void Glow(Graphics g, float cx, float cy, float radius, Color color, int alpha)
        {
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddEllipse(cx - radius, cy - radius, radius * 2f, radius * 2f);

                using (PathGradientBrush brush = new PathGradientBrush(path))
                {
                    brush.CenterColor = Alpha(color, alpha);
                    brush.SurroundColors = new Color[] { Alpha(color, 0) };
                    g.FillPath(brush, path);
                }
            }
        }

        public static void Chevron(Graphics g, float cx, float cy, Color color, bool down, float size)
        {
            float h = size * 0.55f;
            using (Pen p = new Pen(color, 1.6f))
            {
                p.StartCap = LineCap.Round;
                p.EndCap = LineCap.Round;

                if (down)
                {
                    g.DrawLines(p, new PointF[]
                    {
                        new PointF(cx - size, cy - h * 0.4f),
                        new PointF(cx, cy + h * 0.6f),
                        new PointF(cx + size, cy - h * 0.4f)
                    });
                }
                else
                {
                    g.DrawLines(p, new PointF[]
                    {
                        new PointF(cx - h * 0.4f, cy + size),
                        new PointF(cx + h * 0.6f, cy),
                        new PointF(cx - h * 0.4f, cy - size)
                    });
                }
            }
        }
    }
}
