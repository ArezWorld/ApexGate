using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace VpnZapretTray
{
    /// <summary>
    /// Иконки трея из фирменного знака. Кэшируются и освобождаются вместе с приложением.
    /// </summary>
    public class IconFactory : IDisposable
    {
        private readonly Dictionary<Mode, Icon> _icons = new Dictionary<Mode, Icon>();
        private readonly List<IntPtr> _handles = new List<IntPtr>();

        public Icon Get(Mode mode)
        {
            Icon icon;
            if (_icons.TryGetValue(mode, out icon)) return icon;

            Bitmap bmp = new Bitmap(32, 32, System.Drawing.Imaging.PixelFormat.Format32bppArgb);

            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                Brand.Tray(g, mode, new RectangleF(1f, 1f, 30f, 30f));
            }

            IntPtr handle = bmp.GetHicon();
            icon = Icon.FromHandle(handle);

            _icons[mode] = icon;
            _handles.Add(handle);
            bmp.Dispose();

            return icon;
        }

        public void Dispose()
        {
            foreach (Icon icon in _icons.Values)
            {
                try { icon.Dispose(); } catch { }
            }

            foreach (IntPtr handle in _handles)
            {
                try { Native.DestroyIcon(handle); } catch { }
            }

            _icons.Clear();
            _handles.Clear();
        }
    }
}
