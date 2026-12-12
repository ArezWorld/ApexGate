using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace VpnZapretTray
{
    /// <summary>
    /// Ряд круглых кнопок разделов. Это отдельное слоистое окно с попиксельной
    /// прозрачностью: под кнопками нет подложки, а края кружков остаются гладкими.
    /// </summary>
    public class DockMenu : Form
    {
        private const int W = 206;
        private const int H = 54;
        private const int Btn = 38;
        private const int Gap = 10;
        private const int Pad = 12;
        private const int TopPad = 8;

        private sealed class Tab
        {
            public IconKind Kind;
            public Color Accent;
            public string Tip;
            public SheetKind Sheet;
            public float Hover;
            public float Active;
            public float ActiveTarget;
            public bool Hot;
        }

        private readonly Tab[] _tabs = new Tab[4];
        private readonly ToolTip _tip = new ToolTip();

        private float _slide;
        private float _slideTarget;
        private float _appOpacity = 1f;
        private Point _shownLocation;
        private Point _hiddenLocation;
        private bool _slideFromBelow = true;
        private int _clipScreenY;
        private bool _clickThrough;
        private int _hoverIndex = -1;
        private int _pressedIndex = -1;
        private bool _dirty = true;
        private bool _blitFailed;
        private bool _loggedShow;
        private bool _loggedBlit;
        private bool _loggedVisible;

        public event Action<SheetKind> OpenSheet;

        public DockMenu()
        {
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            MinimizeBox = false;
            MaximizeBox = false;
            BackColor = Theme.Bg;
            Font = new Font("Segoe UI", 9f);
            DoubleBuffered = true;

            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint, true);

            ClientSize = new Size(Ui.S(W), Ui.S(H));

            AddTab(0, IconKind.Cube, Theme.BrandTeal, "Компоненты", SheetKind.Components);
            AddTab(1, IconKind.Gear, Theme.AccentZapret, "Настройки", SheetKind.Settings);
            AddTab(2, IconKind.Pulse, Theme.Good, "Логи", SheetKind.Logs);
            AddTab(3, IconKind.Help, Theme.AccentVpn, "Справка", SheetKind.Help);

            _tip.InitialDelay = 420;
            _tip.ReshowDelay = 100;
            _tip.AutoPopDelay = 3000;
        }

        public bool IsDockVisible
        {
            get { return Visible && _slide > 0.01f; }
        }

        /// <summary>
        /// Точка, где док полностью виден, и край панели, из-под которого он выезжает.
        /// </summary>
        public void SetAnchor(Point shownLocation, int panelEdgeScreenY, bool fromBelow)
        {
            _shownLocation = shownLocation;
            _clipScreenY = panelEdgeScreenY;
            _slideFromBelow = fromBelow;

            _hiddenLocation = fromBelow
                ? new Point(shownLocation.X, panelEdgeScreenY - Height)
                : new Point(shownLocation.X, panelEdgeScreenY);

            ApplySlideLocation();
        }

        public void ShowDock()
        {
            _slideTarget = 1f;

            if (!Visible)
            {
                _slide = 0f;
                ApplySlideLocation();

                // Заранее заливаем слой прозрачностью, чтобы при Show не мелькнул чёрный прямоугольник.
                IntPtr handle = Handle;
                SetClickThrough(true);
                RenderEmpty();

                Show();

                // Поднимаем док над обычными окнами, но не делаем его TopMost.
                Native.SetWindowPos(Handle, IntPtr.Zero, 0, 0, 0, 0,
                    0x0001 | 0x0002 | 0x0010); // SWP_NOSIZE | SWP_NOMOVE | SWP_NOACTIVATE
            }

            if (!_loggedShow)
            {
                _loggedShow = true;
                Log.Info("Док: показ " + Left + "," + Top + " " + Width + "x" + Height);
            }

            _dirty = true;
            Render();
        }

        /// <summary>
        /// Показывает док без анимации выезда — нужен, когда карточка раздела
        /// уже открыта и док обязан быть доступен для закрытия.
        /// </summary>
        public void ShowNow()
        {
            _slideTarget = 1f;
            _slide = 1f;
            ApplySlideLocation();

            if (!Visible)
            {
                SetClickThrough(false);
                Show();
            }

            SetClickThrough(false);

            Native.SetWindowPos(Handle, IntPtr.Zero, 0, 0, 0, 0,
                0x0001 | 0x0002 | 0x0010); // SWP_NOSIZE | SWP_NOMOVE | SWP_NOACTIVATE

            _dirty = true;
            Render();
        }

        public void HideDock()
        {
            _slideTarget = 0f;
            _dirty = true;
        }

        public void HideNow()
        {
            _slideTarget = 0f;
            _slide = 0f;
            _pressedIndex = -1;
            SetHover(-1);
            ApplySlideLocation();

            try { _tip.Hide(this); } catch { }
            if (Visible) Hide();
        }

        private void ApplySlideLocation()
        {
            if (_shownLocation == Point.Empty && _hiddenLocation == Point.Empty) return;

            float t = _slide;

            int x = _hiddenLocation.X +
                    (int)Math.Round((_shownLocation.X - _hiddenLocation.X) * t);
            int y = _hiddenLocation.Y +
                    (int)Math.Round((_shownLocation.Y - _hiddenLocation.Y) * t);

            Point next = new Point(x, y);
            if (Location != next) Location = next;
        }

        /// <summary>
        /// Пока док выезжает из-под панели, он не должен перехватывать мышь.
        /// </summary>
        private void SetClickThrough(bool value)
        {
            if (_clickThrough == value) return;
            _clickThrough = value;

            try
            {
                int style = Native.GetWindowLong(Handle, -20); // GWL_EXSTYLE

                if (value) style |= 0x20; // WS_EX_TRANSPARENT
                else style &= ~0x20;

                Native.SetWindowLong(Handle, -20, style);
            }
            catch { }
        }

        public void SetActive(SheetKind kind)
        {
            for (int i = 0; i < _tabs.Length; i++)
            {
                _tabs[i].ActiveTarget =
                    kind != SheetKind.None && _tabs[i].Sheet == kind ? 1f : 0f;
            }

            _dirty = true;
        }

        /// <summary>
        /// Прозрачность окна приложения, чтобы док выглядел так же, как панель.
        /// </summary>
        public void SetAppOpacity(float value)
        {
            if (value < 0.75f) value = 0.75f;
            if (value > 1f) value = 1f;

            _appOpacity = value;
            _dirty = true;
        }

        /// <summary>
        /// Один шаг анимации. Вызывается таймером главного окна.
        /// </summary>
        public void Step()
        {
            bool changed = false;

            for (int i = 0; i < _tabs.Length; i++)
            {
                Tab t = _tabs[i];

                float hoverTarget = t.Hot ? 1f : 0f;
                if (Math.Abs(t.Hover - hoverTarget) > 0.01f)
                {
                    t.Hover += (hoverTarget - t.Hover) * 0.30f;
                    changed = true;
                }
                else if (t.Hover != hoverTarget)
                {
                    t.Hover = hoverTarget;
                    changed = true;
                }

                if (Math.Abs(t.Active - t.ActiveTarget) > 0.01f)
                {
                    t.Active += (t.ActiveTarget - t.Active) * 0.28f;
                    changed = true;
                }
                else if (t.Active != t.ActiveTarget)
                {
                    t.Active = t.ActiveTarget;
                    changed = true;
                }
            }

            float diff = _slideTarget - _slide;
            if (Math.Abs(diff) > 0.005f)
            {
                _slide += diff * 0.40f;
                ApplySlideLocation();
                changed = true;
            }
            else if (_slide != _slideTarget)
            {
                _slide = _slideTarget;
                ApplySlideLocation();
                changed = true;
            }

            if (_slideTarget == 0f && _slide <= 0.01f)
            {
                _slide = 0f;

                if (Visible)
                {
                    Hide();
                    try { _tip.Hide(this); } catch { }
                }
            }

            if (IsHandleCreated)
                SetClickThrough(!(_slideTarget > 0f && _slide >= 0.99f));

            if (!_loggedVisible && _slide >= 0.9f)
            {
                _loggedVisible = true;
                Log.Info("Док: выехал, alpha=" + (int)Math.Round(_appOpacity * 255f));
            }

            if (changed || _dirty) Render();
        }

        private void AddTab(int index, IconKind kind, Color accent, string tip, SheetKind sheet)
        {
            Tab t = new Tab();
            t.Kind = kind;
            t.Accent = accent;
            t.Tip = tip;
            t.Sheet = sheet;
            _tabs[index] = t;
        }

        private void SetHover(int index)
        {
            if (_hoverIndex == index) return;

            _hoverIndex = index;
            Cursor = index >= 0 ? Cursors.Hand : Cursors.Default;

            for (int i = 0; i < _tabs.Length; i++)
                _tabs[i].Hot = i == index;

            if (index >= 0)
            {
                _tip.SetToolTip(this, _tabs[index].Tip);
            }
            else
            {
                try { _tip.Hide(this); } catch { }
            }
        }

        private static RectangleF ButtonRect(int index)
        {
            return new RectangleF(Pad + index * (Btn + Gap), TopPad, Btn, Btn);
        }

        private int HitTest(int x, int y)
        {
            float lx = x / Ui.Scale;
            float ly = y / Ui.Scale;

            for (int i = 0; i < _tabs.Length; i++)
            {
                if (ButtonRect(i).Contains(lx, ly)) return i;
            }

            return -1;
        }

        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x00000080; // WS_EX_TOOLWINDOW
                cp.ExStyle |= 0x08000000; // WS_EX_NOACTIVATE
                cp.ExStyle |= 0x00080000; // WS_EX_LAYERED
                return cp;
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            SetHover(HitTest(e.X, e.Y));
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            SetHover(-1);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            _pressedIndex = HitTest(e.X, e.Y);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left) return;

            int index = HitTest(e.X, e.Y);
            int pressed = _pressedIndex;
            _pressedIndex = -1;

            if (pressed < 0 || pressed != index) return;
            if (OpenSheet != null) OpenSheet(_tabs[index].Sheet);
        }

        private void Render()
        {
            if (!IsHandleCreated || !Visible) return;

            int w = Width;
            int h = Height;
            if (w <= 0 || h <= 0) return;

            // Выезд из-под панели: рисуем только ту часть, которая уже вышла.
            int clip = _clipScreenY - Top;

            if (_slideFromBelow)
            {
                if (clip >= h) { RenderEmpty(); return; }
            }
            else
            {
                if (clip <= 0) { RenderEmpty(); return; }
            }

            using (Bitmap bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    Theme.Prepare(g);
                    g.Clear(Color.Transparent);
                    g.ScaleTransform(Ui.Scale, Ui.Scale);

                    float lw = w / Ui.Scale;
                    float lh = h / Ui.Scale;

                    if (_slideFromBelow)
                    {
                        if (clip > 0)
                        {
                            float top = clip / Ui.Scale;
                            g.SetClip(new RectangleF(0f, top, lw, lh - top));
                        }
                    }
                    else
                    {
                        if (clip < h)
                        {
                            float height = clip / Ui.Scale;
                            g.SetClip(new RectangleF(0f, 0f, lw, height));
                        }
                    }

                    for (int i = 0; i < _tabs.Length; i++)
                        DrawButton(g, i);
                }

                Premultiply(bmp);
                Blit(bmp);
            }
        }

        private void RenderEmpty()
        {
            int w = Width;
            int h = Height;
            if (w <= 0 || h <= 0) return;

            using (Bitmap bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb))
                Blit(bmp, false);
        }

        private void DrawButton(Graphics g, int index)
        {
            Tab t = _tabs[index];
            RectangleF r = ButtonRect(index);
            r.Y -= t.Hover * 1f + t.Active * 0.5f;

            Color baseFill = Theme.Blend(Theme.Card, Theme.CardHover, t.Hover);
            Color baseBorder = Theme.Blend(Theme.BorderSoft, Theme.Border, t.Hover);
            Color baseIcon = Theme.Blend(Theme.Muted, Theme.Text, t.Hover);

            if (t.Active > 0.05f)
            {
                Theme.Glow(g, r.X + r.Width / 2f, r.Y + r.Height / 2f,
                    r.Width * 0.55f, t.Accent, (int)(24f * t.Active));
            }

            using (SolidBrush fill = new SolidBrush(baseFill))
                Theme.FillRound(g, fill, r, Theme.RadiusCard);

            if (t.Active > 0.01f)
            {
                using (SolidBrush tint = new SolidBrush(Theme.Alpha(t.Accent, (int)(34f * t.Active))))
                    Theme.FillRound(g, tint, r, Theme.RadiusCard);
            }

            using (Pen border = new Pen(baseBorder, 1f))
                Theme.DrawRound(g, border, r, Theme.RadiusCard);

            if (t.Active > 0.01f)
            {
                using (Pen accent = new Pen(Theme.Alpha(t.Accent, (int)(170f * t.Active)),
                    1.2f + 0.3f * t.Active))
                {
                    Theme.DrawRound(g, accent, r, Theme.RadiusCard);
                }
            }

            float size = r.Width * 0.52f;
            Color icon = Theme.Blend(baseIcon, t.Accent, t.Active);

            Icons.Draw(g, t.Kind,
                new RectangleF(r.X + (r.Width - size) / 2f, r.Y + (r.Height - size) / 2f, size, size),
                icon, 1.5f);
        }

        /// <summary>
        /// GDI+ хранит обычную альфу, а UpdateLayeredWindow ждёт премультиплицированную.
        /// </summary>
        private static void Premultiply(Bitmap bmp)
        {
            Rectangle rect = new Rectangle(0, 0, bmp.Width, bmp.Height);

            BitmapData data = bmp.LockBits(rect, ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
            int length = Math.Abs(data.Stride) * bmp.Height;
            byte[] bytes = new byte[length];

            try
            {
                Marshal.Copy(data.Scan0, bytes, 0, length);

                for (int i = 0; i < length; i += 4)
                {
                    byte a = bytes[i + 3];

                    if (a == 0)
                    {
                        bytes[i] = 0;
                        bytes[i + 1] = 0;
                        bytes[i + 2] = 0;
                    }
                    else if (a != 255)
                    {
                        bytes[i] = (byte)((bytes[i] * a + 127) / 255);
                        bytes[i + 1] = (byte)((bytes[i + 1] * a + 127) / 255);
                        bytes[i + 2] = (byte)((bytes[i + 2] * a + 127) / 255);
                    }
                }

                Marshal.Copy(bytes, 0, data.Scan0, length);
            }
            finally
            {
                bmp.UnlockBits(data);
            }
        }

        private void Blit(Bitmap bmp)
        {
            Blit(bmp, true);
        }

        private void Blit(Bitmap bmp, bool diagnose)
        {
            if (diagnose && !_loggedBlit)
            {
                _loggedBlit = true;

                int cx = Ui.S(Pad + Btn / 2);
                int cy = Ui.S(TopPad + Btn / 2);
                int alpha = 0;

                try { alpha = bmp.GetPixel(cx, cy).A; } catch { }

                Log.Info("Док: слой " + bmp.Width + "x" + bmp.Height +
                         ", alpha кнопки=" + alpha + ", окно " + Left + "," + Top);
            }

            IntPtr hBitmap = bmp.GetHbitmap(Color.FromArgb(0));
            IntPtr screen = Native.GetDC(IntPtr.Zero);
            IntPtr mem = Native.CreateCompatibleDC(screen);
            IntPtr old = Native.SelectObject(mem, hBitmap);

            Native.POINT src = new Native.POINT();
            Native.POINT dst = new Native.POINT();
            dst.X = Left;
            dst.Y = Top;

            Native.SIZE size = new Native.SIZE();
            size.CX = bmp.Width;
            size.CY = bmp.Height;

            Native.BLENDFUNCTION blend = new Native.BLENDFUNCTION();
            blend.BlendOp = 0;
            blend.BlendFlags = 0;
            blend.SourceConstantAlpha = (byte)Math.Max(0,
                Math.Min(255, (int)Math.Round(_appOpacity * 255f)));
            blend.AlphaFormat = 1;

            bool ok = Native.UpdateLayeredWindow(Handle, IntPtr.Zero, ref dst, ref size,
                mem, ref src, 0, ref blend, 2);

            if (!ok && !_blitFailed)
            {
                _blitFailed = true;
                Log.Warn("Не удалось обновить слоистое окно дока: " + Marshal.GetLastWin32Error());
            }

            Native.SelectObject(mem, old);
            Native.DeleteDC(mem);
            Native.DeleteObject(hBitmap);
            Native.ReleaseDC(IntPtr.Zero, screen);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _tip.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}
