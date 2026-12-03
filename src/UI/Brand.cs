using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

namespace VpnZapretTray
{
    /// <summary>
    /// Фирменный знак: стилизованная птичка-крыло с хохолком и восходящей стрелкой.
    /// Без посторонних полос и без буквы Z.
    /// </summary>
    public static class Brand
    {
        public static readonly Color Teal = Theme.BrandTeal;
        public static readonly Color Blue = Theme.AccentZapret;
        public static readonly Color Violet = Theme.BrandViolet;

        public static void Mark(Graphics g, RectangleF r)
        {
            using (GraphicsPath wingOuter = WingOuterPath(r))
            using (LinearGradientBrush b1 = new LinearGradientBrush(
                new PointF(r.Left, r.Bottom), new PointF(r.Right, r.Top), Teal, Violet))
            {
                g.FillPath(b1, wingOuter);
            }

            using (GraphicsPath wingInner = WingInnerPath(r))
            using (LinearGradientBrush b2 = new LinearGradientBrush(
                new PointF(r.Left, r.Bottom), new PointF(r.Right, r.Top), Violet, Teal))
            {
                g.FillPath(b2, wingInner);
            }

            using (GraphicsPath crestArrow = CrestArrowPath(r))
            using (LinearGradientBrush b3 = new LinearGradientBrush(
                new PointF(r.Left, r.Bottom), new PointF(r.Right, r.Top), Blue, Teal))
            {
                ColorBlend blend = new ColorBlend(3);
                blend.Colors = new Color[] { Blue, Teal, Color.FromArgb(222, 245, 255) };
                blend.Positions = new float[] { 0f, 0.58f, 1f };
                b3.InterpolationColors = blend;
                g.FillPath(b3, crestArrow);
            }
        }

        public static void Tray(Graphics g, Mode mode, RectangleF r, bool error = false)
        {
            Color wingCol;
            Color arrowCol;

            if (error)
            {
                wingCol = Theme.Danger;
                arrowCol = Color.White;
            }
            else if (mode == Mode.Off)
            {
                wingCol = Color.FromArgb(115, 124, 144);
                arrowCol = Color.FromArgb(74, 82, 98);
            }
            else if (mode == Mode.Vpn)
            {
                wingCol = Violet;
                arrowCol = Color.White;
            }
            else if (mode == Mode.V2rayN)
            {
                wingCol = Theme.AccentV2ray;
                arrowCol = Color.White;
            }
            else
            {
                wingCol = Teal;
                arrowCol = Color.White;
            }

            using (GraphicsPath wingOuter = WingOuterPath(r))
            using (SolidBrush wb = new SolidBrush(wingCol))
            {
                g.FillPath(wb, wingOuter);
            }

            using (GraphicsPath crestArrow = CrestArrowPath(r))
            using (SolidBrush ab = new SolidBrush(arrowCol))
            {
                g.FillPath(ab, crestArrow);
            }

            if (mode == Mode.Off && !error)
            {
                using (Pen slash = new Pen(Color.FromArgb(230, 245, 248, 255), Math.Max(1.3f, r.Width * 0.085f)))
                {
                    slash.StartCap = LineCap.Round;
                    slash.EndCap = LineCap.Round;
                    g.DrawLine(slash,
                        r.X + r.Width * 0.28f, r.Y + r.Height * 0.72f,
                        r.X + r.Width * 0.72f, r.Y + r.Height * 0.28f);
                }
            }
        }

        public static Bitmap RenderMark(int size)
        {
            Bitmap bmp = new Bitmap(size, size, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.Clear(Color.Transparent);
                Mark(g, new RectangleF(0.5f, 0.5f, size - 1f, size - 1f));
            }
            return bmp;
        }

        /// <summary>
        /// Собирает app.ico из фирменного знака (PNG-кадры 16…256).
        /// </summary>
        public static void SaveIcon(string path)
        {
            int[] sizes = new int[] { 16, 20, 24, 32, 40, 48, 64, 128, 256 };
            List<byte[]> frames = new List<byte[]>();

            foreach (int size in sizes)
            {
                using (Bitmap bitmap = RenderMark(size))
                using (MemoryStream stream = new MemoryStream())
                {
                    bitmap.Save(stream, ImageFormat.Png);
                    frames.Add(stream.ToArray());
                }
            }

            using (FileStream file = File.Create(path))
            using (BinaryWriter writer = new BinaryWriter(file))
            {
                writer.Write((ushort)0);
                writer.Write((ushort)1);
                writer.Write((ushort)frames.Count);

                int offset = 6 + 16 * frames.Count;

                for (int i = 0; i < frames.Count; i++)
                {
                    int size = sizes[i];
                    byte dimension = size >= 256 ? (byte)0 : (byte)size;

                    writer.Write(dimension);
                    writer.Write(dimension);
                    writer.Write((byte)0);
                    writer.Write((byte)0);
                    writer.Write((ushort)1);
                    writer.Write((ushort)32);
                    writer.Write((uint)frames[i].Length);
                    writer.Write((uint)offset);

                    offset += frames[i].Length;
                }

                foreach (byte[] frame in frames)
                    writer.Write(frame);
            }
        }

        private static PointF P(RectangleF r, float nx, float ny)
        {
            return new PointF(r.X + r.Width * nx, r.Y + r.Height * ny);
        }

        private static GraphicsPath WingOuterPath(RectangleF r)
        {
            GraphicsPath path = new GraphicsPath();
            path.AddBezier(P(r, 0.08f, 0.76f), P(r, 0.09f, 0.42f), P(r, 0.28f, 0.16f), P(r, 0.54f, 0.10f));
            path.AddBezier(P(r, 0.54f, 0.10f), P(r, 0.41f, 0.24f), P(r, 0.32f, 0.40f), P(r, 0.29f, 0.53f));
            path.AddBezier(P(r, 0.29f, 0.53f), P(r, 0.20f, 0.59f), P(r, 0.13f, 0.67f), P(r, 0.08f, 0.76f));
            path.CloseFigure();
            return path;
        }

        private static GraphicsPath WingInnerPath(RectangleF r)
        {
            GraphicsPath path = new GraphicsPath();
            path.AddBezier(P(r, 0.13f, 0.84f), P(r, 0.19f, 0.63f), P(r, 0.32f, 0.46f), P(r, 0.47f, 0.36f));
            path.AddBezier(P(r, 0.47f, 0.36f), P(r, 0.39f, 0.48f), P(r, 0.34f, 0.60f), P(r, 0.33f, 0.69f));
            path.AddBezier(P(r, 0.33f, 0.69f), P(r, 0.25f, 0.74f), P(r, 0.19f, 0.79f), P(r, 0.13f, 0.84f));
            path.CloseFigure();
            return path;
        }

        private static GraphicsPath CrestArrowPath(RectangleF r)
        {
            GraphicsPath path = new GraphicsPath();
            path.AddBezier(P(r, 0.22f, 0.90f), P(r, 0.42f, 0.75f), P(r, 0.58f, 0.56f), P(r, 0.71f, 0.36f));
            path.AddLine(P(r, 0.71f, 0.36f), P(r, 0.56f, 0.31f));
            path.AddLine(P(r, 0.56f, 0.31f), P(r, 0.68f, 0.24f));
            path.AddLine(P(r, 0.68f, 0.24f), P(r, 0.63f, 0.17f));
            path.AddLine(P(r, 0.63f, 0.17f), P(r, 0.91f, 0.12f));
            path.AddLine(P(r, 0.91f, 0.12f), P(r, 0.87f, 0.43f));
            path.AddLine(P(r, 0.87f, 0.43f), P(r, 0.81f, 0.38f));
            path.AddBezier(P(r, 0.81f, 0.38f), P(r, 0.67f, 0.58f), P(r, 0.49f, 0.78f), P(r, 0.32f, 0.89f));
            path.AddBezier(P(r, 0.32f, 0.89f), P(r, 0.27f, 0.90f), P(r, 0.24f, 0.90f), P(r, 0.22f, 0.90f));
            path.CloseFigure();
            return path;
        }
    }
}
