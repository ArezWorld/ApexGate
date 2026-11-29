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
        Vpn = 2
    }

    public static class Ui
    {
        public static float Scale = 1f;

        public static int S(int value)
        {
            return (int)Math.Round(value * Scale);
        }
    }

    public static class ModeInfo
    {
        public static string Name(Mode mode)
        {
            if (mode == Mode.Zapret) return "Запрет";
            if (mode == Mode.Vpn) return "VPN";
            return "Выключено";
        }

        public static string Short(Mode mode)
        {
            if (mode == Mode.Zapret) return "запрет";
            if (mode == Mode.Vpn) return "VPN";
            return "выкл";
        }

        public static Color Accent(Mode mode)
        {
            if (mode == Mode.Zapret) return Theme.AccentZapret;
            if (mode == Mode.Vpn) return Theme.AccentVpn;
            return Theme.AccentOff;
        }
    }

    public static class Theme
    {
        public static Color Bg = Color.FromArgb(18, 20, 26);
        public static Color BgSoft = Color.FromArgb(27, 30, 38);
        public static Color CardHover = Color.FromArgb(35, 39, 49);
        public static Color Border = Color.FromArgb(45, 50, 62);
        public static Color Text = Color.FromArgb(233, 236, 243);
        public static Color Muted = Color.FromArgb(138, 144, 158);
        public static Color AccentZapret = Color.FromArgb(77, 141, 255);
        public static Color AccentVpn = Color.FromArgb(77, 141, 255);
        public static Color AccentOff = Color.FromArgb(122, 130, 145);
        public static Color Danger = Color.FromArgb(236, 94, 94);
        public static Color Good = Color.FromArgb(78, 201, 140);

        public static Font FontPx(float px, bool bold)
        {
            return new Font("Segoe UI", px, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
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
    }
}
