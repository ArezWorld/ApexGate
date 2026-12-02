using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace VpnZapretTray
{
    public enum IconKind
    {
        Shield,
        Power,
        Globe,
        Gear,
        Cube,
        Pulse,
        Help,
        Close,
        Folder,
        Refresh,
        External,
        Check,
        Minimize,
        Menu,
        V2rayN
    }

    /// <summary>
    /// Векторные иконки без внешних файлов. Масштабируются вместе с интерфейсом.
    /// </summary>
    public static class Icons
    {
        public static IconKind ForMode(Mode mode)
        {
            if (mode == Mode.Zapret) return IconKind.Shield;
            if (mode == Mode.Vpn) return IconKind.Globe;
            if (mode == Mode.V2rayN) return IconKind.V2rayN;
            return IconKind.Power;
        }

        public static void Draw(Graphics g, IconKind kind, RectangleF r, Color color, float stroke)
        {
            using (Pen p = new Pen(color, stroke))
            {
                p.StartCap = LineCap.Round;
                p.EndCap = LineCap.Round;
                p.LineJoin = LineJoin.Round;

                switch (kind)
                {
                    case IconKind.Shield: Shield(g, p, r); break;
                    case IconKind.Power: Power(g, p, r, color, stroke); break;
                    case IconKind.Globe: Globe(g, p, r); break;
                    case IconKind.Gear: Gear(g, p, r); break;
                    case IconKind.Cube: Cube(g, p, r); break;
                    case IconKind.Pulse: Pulse(g, p, r); break;
                    case IconKind.Help: Help(g, p, r, color, stroke); break;
                    case IconKind.Close: Close(g, p, r); break;
                    case IconKind.Folder: Folder(g, p, r); break;
                    case IconKind.Refresh: Refresh(g, p, r); break;
                    case IconKind.External: External(g, p, r); break;
                    case IconKind.Check: Check(g, p, r); break;
                    case IconKind.Minimize: Minimize(g, p, r); break;
                    case IconKind.Menu: Menu(g, p, r); break;
                    case IconKind.V2rayN: V2rayN(g, p, r); break;
                }
            }
        }

        private static PointF P(RectangleF r, float x, float y)
        {
            return new PointF(r.X + r.Width * x, r.Y + r.Height * y);
        }

        private static void Shield(Graphics g, Pen p, RectangleF r)
        {
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddLine(P(r, 0.50f, 0.08f), P(r, 0.88f, 0.21f));
                path.AddLine(P(r, 0.88f, 0.21f), P(r, 0.88f, 0.45f));
                path.AddBezier(P(r, 0.88f, 0.45f), P(r, 0.88f, 0.68f), P(r, 0.72f, 0.83f), P(r, 0.50f, 0.94f));
                path.AddBezier(P(r, 0.50f, 0.94f), P(r, 0.28f, 0.83f), P(r, 0.12f, 0.68f), P(r, 0.12f, 0.45f));
                path.AddLine(P(r, 0.12f, 0.45f), P(r, 0.12f, 0.21f));
                path.AddLine(P(r, 0.12f, 0.21f), P(r, 0.50f, 0.08f));
                path.CloseFigure();
                g.DrawPath(p, path);
            }

            g.DrawLines(p, new PointF[]
            {
                P(r, 0.36f, 0.38f),
                P(r, 0.64f, 0.38f),
                P(r, 0.38f, 0.62f),
                P(r, 0.66f, 0.62f)
            });
        }

        private static void Power(Graphics g, Pen p, RectangleF r, Color color, float stroke)
        {
            RectangleF ring = new RectangleF(
                r.X + r.Width * 0.14f, r.Y + r.Height * 0.14f,
                r.Width * 0.72f, r.Height * 0.72f);

            g.DrawArc(p, ring, -55f, 290f);
            g.DrawLine(p, P(r, 0.50f, 0.08f), P(r, 0.50f, 0.48f));
        }

        private static void Globe(Graphics g, Pen p, RectangleF r)
        {
            RectangleF circle = new RectangleF(
                r.X + r.Width * 0.10f, r.Y + r.Height * 0.10f,
                r.Width * 0.80f, r.Height * 0.80f);

            g.DrawEllipse(p, circle);
            g.DrawEllipse(p, new RectangleF(
                r.X + r.Width * 0.31f, r.Y + r.Height * 0.10f,
                r.Width * 0.38f, r.Height * 0.80f));

            g.DrawLine(p, P(r, 0.10f, 0.50f), P(r, 0.90f, 0.50f));
            g.DrawLine(p, P(r, 0.16f, 0.31f), P(r, 0.84f, 0.31f));
            g.DrawLine(p, P(r, 0.16f, 0.69f), P(r, 0.84f, 0.69f));
        }

        private static void Gear(Graphics g, Pen p, RectangleF r)
        {
            float cx = r.X + r.Width / 2f;
            float cy = r.Y + r.Height / 2f;
            float ring = r.Width * 0.27f;
            float tooth = r.Width * 0.10f;

            for (int i = 0; i < 8; i++)
            {
                double a = i * Math.PI / 4.0;
                float c = (float)Math.Cos(a);
                float s = (float)Math.Sin(a);
                g.DrawLine(p,
                    cx + c * ring, cy + s * ring,
                    cx + c * (ring + tooth), cy + s * (ring + tooth));
            }

            g.DrawEllipse(p, cx - ring, cy - ring, ring * 2f, ring * 2f);
        }

        private static void Cube(Graphics g, Pen p, RectangleF r)
        {
            PointF top = P(r, 0.50f, 0.05f);
            PointF rightTop = P(r, 0.91f, 0.28f);
            PointF rightBottom = P(r, 0.91f, 0.72f);
            PointF bottom = P(r, 0.50f, 0.95f);
            PointF leftBottom = P(r, 0.09f, 0.72f);
            PointF leftTop = P(r, 0.09f, 0.28f);
            PointF middle = P(r, 0.50f, 0.50f);

            g.DrawPolygon(p, new PointF[] { top, rightTop, rightBottom, bottom, leftBottom, leftTop });
            g.DrawLine(p, leftTop, middle);
            g.DrawLine(p, rightTop, middle);
            g.DrawLine(p, middle, bottom);
        }

        private static void Pulse(Graphics g, Pen p, RectangleF r)
        {
            g.DrawLines(p, new PointF[]
            {
                P(r, 0.06f, 0.54f),
                P(r, 0.28f, 0.54f),
                P(r, 0.39f, 0.27f),
                P(r, 0.55f, 0.76f),
                P(r, 0.67f, 0.43f),
                P(r, 0.94f, 0.43f)
            });
        }

        private static void Help(Graphics g, Pen p, RectangleF r, Color color, float stroke)
        {
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddBezier(P(r, 0.32f, 0.30f), P(r, 0.32f, 0.10f), P(r, 0.68f, 0.10f), P(r, 0.68f, 0.31f));
                path.AddBezier(P(r, 0.68f, 0.31f), P(r, 0.68f, 0.46f), P(r, 0.50f, 0.45f), P(r, 0.50f, 0.62f));
                g.DrawPath(p, path);
            }

            g.DrawLine(p, P(r, 0.50f, 0.62f), P(r, 0.50f, 0.71f));

            float dot = Math.Max(1.6f, r.Width * 0.10f);
            using (SolidBrush brush = new SolidBrush(color))
                g.FillEllipse(brush, P(r, 0.50f, 0.85f).X - dot / 2f, P(r, 0.50f, 0.85f).Y - dot / 2f, dot, dot);
        }

        private static void Close(Graphics g, Pen p, RectangleF r)
        {
            g.DrawLine(p, P(r, 0.28f, 0.28f), P(r, 0.72f, 0.72f));
            g.DrawLine(p, P(r, 0.72f, 0.28f), P(r, 0.28f, 0.72f));
        }

        private static void Folder(Graphics g, Pen p, RectangleF r)
        {
            g.DrawLines(p, new PointF[]
            {
                P(r, 0.10f, 0.26f),
                P(r, 0.42f, 0.26f),
                P(r, 0.50f, 0.38f),
                P(r, 0.90f, 0.38f),
                P(r, 0.90f, 0.79f),
                P(r, 0.10f, 0.79f),
                P(r, 0.10f, 0.26f)
            });
        }

        private static void Refresh(Graphics g, Pen p, RectangleF r)
        {
            RectangleF ring = new RectangleF(
                r.X + r.Width * 0.16f, r.Y + r.Height * 0.16f,
                r.Width * 0.68f, r.Height * 0.68f);

            g.DrawArc(p, ring, -40f, 275f);

            PointF tip = P(r, 0.73f, 0.12f);
            g.DrawLine(p, tip, P(r, 0.84f, 0.30f));
            g.DrawLine(p, tip, P(r, 0.62f, 0.30f));
        }

        private static void External(Graphics g, Pen p, RectangleF r)
        {
            g.DrawLines(p, new PointF[]
            {
                P(r, 0.56f, 0.20f),
                P(r, 0.20f, 0.20f),
                P(r, 0.20f, 0.80f),
                P(r, 0.80f, 0.80f),
                P(r, 0.80f, 0.44f)
            });

            g.DrawLine(p, P(r, 0.48f, 0.52f), P(r, 0.82f, 0.18f));
            g.DrawLine(p, P(r, 0.58f, 0.18f), P(r, 0.82f, 0.18f));
            g.DrawLine(p, P(r, 0.82f, 0.18f), P(r, 0.82f, 0.42f));
        }

        private static void Check(Graphics g, Pen p, RectangleF r)
        {
            g.DrawLines(p, new PointF[]
            {
                P(r, 0.22f, 0.52f),
                P(r, 0.42f, 0.72f),
                P(r, 0.80f, 0.30f)
            });
        }

        private static void Minimize(Graphics g, Pen p, RectangleF r)
        {
            g.DrawLine(p, P(r, 0.24f, 0.62f), P(r, 0.76f, 0.62f));
        }

        private static void Menu(Graphics g, Pen p, RectangleF r)
        {
            g.DrawLine(p, P(r, 0.24f, 0.36f), P(r, 0.76f, 0.36f));
            g.DrawLine(p, P(r, 0.24f, 0.52f), P(r, 0.76f, 0.52f));
            g.DrawLine(p, P(r, 0.24f, 0.68f), P(r, 0.76f, 0.68f));
        }

        private static void V2rayN(Graphics g, Pen p, RectangleF r)
        {
            g.DrawLines(p, new PointF[]
            {
                P(r, 0.12f, 0.22f),
                P(r, 0.50f, 0.80f),
                P(r, 0.88f, 0.22f)
            });

            g.DrawEllipse(p,
                r.X + r.Width * 0.42f,
                r.Y + r.Height * 0.02f,
                r.Width * 0.16f,
                r.Height * 0.16f);
        }
    }
}
