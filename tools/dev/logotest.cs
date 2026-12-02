using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using VpnZapretTray;

internal static class LogoTest
{
    private static void Main()
    {
        using (Bitmap bitmap = Brand.RenderMark(256))
            bitmap.Save(Path.Combine(Path.GetTempPath(), "vpnz_logo256.png"), ImageFormat.Png);

        using (Bitmap bitmap = new Bitmap(64, 64))
        {
            using (Graphics g = Graphics.FromImage(bitmap))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                Brand.Mark(g, new RectangleF(2, 2, 60, 60));
            }
            bitmap.Save(Path.Combine(Path.GetTempPath(), "vpnz_logo64.png"), ImageFormat.Png);
        }

        Mode[] modes = new Mode[] { Mode.Zapret, Mode.Vpn, Mode.Off };
        int[] sizes = new int[] { 16, 32, 64 };

        using (Bitmap sheet = new Bitmap(460, 300))
        {
            using (Graphics canvas = Graphics.FromImage(sheet))
            {
                canvas.Clear(Color.FromArgb(12, 15, 23));
                canvas.InterpolationMode = InterpolationMode.NearestNeighbor;
                canvas.PixelOffsetMode = PixelOffsetMode.Half;

                int x = 20;
                for (int m = 0; m < modes.Length; m++)
                {
                    int y = 20;
                    foreach (int size in sizes)
                    {
                        using (Bitmap icon = new Bitmap(size, size, PixelFormat.Format32bppArgb))
                        {
                            using (Graphics g = Graphics.FromImage(icon))
                            {
                                g.SmoothingMode = SmoothingMode.AntiAlias;
                                g.Clear(Color.Transparent);
                                Brand.Tray(g, modes[m], new RectangleF(0.5f, 0.5f, size - 1f, size - 1f));
                            }

                            int zoom = 3;
                            canvas.DrawImage(icon, new Rectangle(x, y, size * zoom, size * zoom));
                            y += size * zoom + 14;
                        }
                    }
                    x += 140;
                }
            }

            sheet.Save(Path.Combine(Path.GetTempPath(), "vpnz_tray.png"), ImageFormat.Png);
        }
    }
}
