using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace VpnZapretTray
{
    public class IconFactory : IDisposable
    {
        private readonly Dictionary<Mode, Icon> _icons = new Dictionary<Mode, Icon>();
        private readonly List<IntPtr> _handles = new List<IntPtr>();

        public Icon Get(Mode mode)
        {
            Icon icon;
            if (_icons.TryGetValue(mode, out icon)) return icon;

            Bitmap bmp = new Bitmap(32, 32);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                DrawShield(g, mode);
            }

            IntPtr handle = bmp.GetHicon();
            icon = Icon.FromHandle(handle);

            _icons[mode] = icon;
            _handles.Add(handle);
            bmp.Dispose();

            return icon;
        }

        private static void DrawShield(Graphics g, Mode mode)
        {
            Color accent = ModeInfo.Accent(mode);

            using (GraphicsPath shield = new GraphicsPath())
            {
                shield.AddLine(16f, 2.5f, 28f, 7.5f);
                shield.AddLine(28f, 7.5f, 28f, 15f);
                shield.AddBezier(28f, 15f, 28f, 22.5f, 22.5f, 27f, 16f, 29.5f);
                shield.AddBezier(16f, 29.5f, 9.5f, 27f, 4f, 22.5f, 4f, 15f);
                shield.AddLine(4f, 15f, 4f, 7.5f);
                shield.CloseFigure();

                using (LinearGradientBrush fill = new LinearGradientBrush(
                    new PointF(0, 0), new PointF(0, 32), accent, Theme.Blend(accent, Color.Black, 0.35f)))
                {
                    g.FillPath(fill, shield);
                }

                using (Pen outline = new Pen(Theme.Blend(accent, Color.White, 0.25f), 1.2f))
                {
                    g.DrawPath(outline, shield);
                }
            }

            if (mode == Mode.Off)
            {
                using (Pen slash = new Pen(Color.FromArgb(220, 255, 255, 255), 2.4f))
                {
                    slash.StartCap = LineCap.Round;
                    slash.EndCap = LineCap.Round;
                    g.DrawLine(slash, 10f, 22f, 22f, 10f);
                }
                return;
            }

            using (GraphicsPath bolt = new GraphicsPath())
            {
                bolt.AddPolygon(new PointF[]
                {
                    new PointF(17.5f, 8.5f),
                    new PointF(10.5f, 17.5f),
                    new PointF(14.6f, 17.5f),
                    new PointF(13.0f, 24.0f),
                    new PointF(21.5f, 14.5f),
                    new PointF(16.9f, 14.5f)
                });

                using (SolidBrush b = new SolidBrush(Color.White))
                {
                    g.FillPath(b, bolt);
                }
            }
        }

        public void Dispose()
        {
            foreach (Icon icon in _icons.Values)
            {
                try { icon.Dispose(); } catch { }
            }
            foreach (IntPtr h in _handles)
            {
                try { Native.DestroyIcon(h); } catch { }
            }
            _icons.Clear();
            _handles.Clear();
        }
    }
}
