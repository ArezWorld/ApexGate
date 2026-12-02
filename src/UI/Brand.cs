using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

namespace VpnZapretTray
{
    /// <summary>
    /// Фирменный знак: градиентный шестиугольник и «Z» с волной на нижней перекладине.
    /// Один источник графики для окна, иконки приложения и трея.
    /// </summary>
    public static class Brand
    {
        public static readonly Color Teal = Theme.BrandTeal;
        public static readonly Color Blue = Theme.AccentZapret;
        public static readonly Color Violet = Theme.BrandViolet;

        public static void Mark(Graphics g, RectangleF r)
        {
            using (GraphicsPath shape = Hexagon(r, 0f))
            using (LinearGradientBrush brush = Gradient(r, Teal, Blue, Violet))
            {
                g.FillPath(brush, shape);
            }

            using (GraphicsPath inner = Hexagon(r, 0.075f))
            using (Pen line = new Pen(Color.FromArgb(55, 255, 255, 255), Math.Max(0.8f, r.Width * 0.012f)))
            {
                g.DrawPath(line, inner);
            }

            DrawWaveZ(g, r, Color.White, r.Width * 0.085f);
        }

        public static void Tray(Graphics g, Mode mode, RectangleF r)
        {
            Color start;
            Color end;

            if (mode == Mode.Off)
            {
                start = Color.FromArgb(112, 120, 138);
                end = Color.FromArgb(72, 79, 96);
            }
            else if (mode == Mode.Vpn)
            {
                start = Violet;
                end = Blue;
            }
            else
            {
                start = Teal;
                end = Blue;
            }

            using (GraphicsPath shape = Hexagon(r, 0f))
            using (LinearGradientBrush fill = new LinearGradientBrush(
                new PointF(r.Left, r.Top), new PointF(r.Right, r.Bottom), start, end))
            {
                g.FillPath(fill, shape);

                using (Pen outline = new Pen(Color.FromArgb(120, 255, 255, 255),
                    Math.Max(0.6f, r.Width * 0.025f)))
                {
                    g.DrawPath(outline, shape);
                }
            }

            if (mode == Mode.Off)
            {
                using (Pen slash = new Pen(Color.FromArgb(230, 245, 248, 255), r.Width * 0.075f))
                {
                    slash.StartCap = LineCap.Round;
                    slash.EndCap = LineCap.Round;
                    g.DrawLine(slash, r.X + r.Width * 0.34f, r.Y + r.Height * 0.66f,
                        r.X + r.Width * 0.66f, r.Y + r.Height * 0.34f);
                }
                return;
            }

            DrawWaveZ(g, new RectangleF(r.X + r.Width * 0.06f, r.Y + r.Height * 0.08f,
                r.Width * 0.88f, r.Height * 0.84f), Color.White, r.Width * 0.070f);
        }

        public static Bitmap RenderMark(int size)
        {
            Bitmap bmp = new Bitmap(size, size, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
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

        private static LinearGradientBrush Gradient(RectangleF r, Color a, Color b, Color c)
        {
            LinearGradientBrush brush = new LinearGradientBrush(
                new PointF(r.Left, r.Top), new PointF(r.Right, r.Bottom), a, c);

            ColorBlend blend = new ColorBlend(3);
            blend.Colors = new Color[] { a, b, c };
            blend.Positions = new float[] { 0f, 0.55f, 1f };
            brush.InterpolationColors = blend;
            return brush;
        }

        private static GraphicsPath Hexagon(RectangleF r, float inset)
        {
            float cx = r.X + r.Width / 2f;
            float cy = r.Y + r.Height / 2f;
            float sx = r.Width * (0.46f - inset);
            float sy = r.Height * (0.48f - inset);

            GraphicsPath path = new GraphicsPath();
            path.AddPolygon(new PointF[]
            {
                new PointF(cx, cy - sy),
                new PointF(cx + sx, cy - sy * 0.52f),
                new PointF(cx + sx, cy + sy * 0.52f),
                new PointF(cx, cy + sy),
                new PointF(cx - sx, cy + sy * 0.52f),
                new PointF(cx - sx, cy - sy * 0.52f)
            });
            path.CloseFigure();
            return path;
        }

        private static void DrawWaveZ(Graphics g, RectangleF r, Color color, float width)
        {
            float x = r.X;
            float y = r.Y;
            float w = r.Width;
            float h = r.Height;

            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddLine(x + w * 0.30f, y + h * 0.32f, x + w * 0.70f, y + h * 0.32f);
                path.AddLine(x + w * 0.70f, y + h * 0.32f, x + w * 0.34f, y + h * 0.66f);
                path.AddBezier(x + w * 0.34f, y + h * 0.66f,
                    x + w * 0.46f, y + h * 0.58f,
                    x + w * 0.60f, y + h * 0.74f,
                    x + w * 0.72f, y + h * 0.66f);

                using (Pen pen = new Pen(color, Math.Max(1.3f, width)))
                {
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    pen.LineJoin = LineJoin.Round;
                    g.DrawPath(pen, path);
                }
            }
        }
    }
}
