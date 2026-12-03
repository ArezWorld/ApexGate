using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace VpnZapretTray
{
    public class LogsSheet : SheetContent, IMessageFilter
    {
        private const int WM_MOUSEWHEEL = 0x020A;
        private const int EM_LINESCROLL = 0xB6;

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        private readonly RichTextBox _text;
        private readonly Label _path;
        private readonly ToolTip _tip = new ToolTip();
        private readonly TextScroll _scroll;

        public LogsSheet()
        {
            _path = AddLabel("", 0, 0, 720, 18, 11f, false, Theme.Muted);
            _path.Font = new Font("Consolas", 10.5f * Ui.TextScale);

            _text = new RichTextBox();
            _text.Location = new Point(Ui.S(0), Ui.S(26));
            _text.Size = new Size(Ui.S(700), Ui.S(250));
            _text.BorderStyle = BorderStyle.None;
            _text.BackColor = Theme.Card;
            _text.ForeColor = Theme.Text;
            _text.Font = new Font("Consolas", 10.5f * Ui.TextScale);
            _text.ReadOnly = true;
            _text.WordWrap = true;
            _text.ScrollBars = RichTextBoxScrollBars.None;
            _text.HideSelection = false;
            _text.TabStop = false;
            Controls.Add(_text);

            _scroll = new TextScroll(_text);
            _scroll.Location = new Point(Ui.S(704), Ui.S(26));
            _scroll.Size = new Size(Ui.S(6), Ui.S(250));
            Controls.Add(_scroll);

            FlatButton refresh = AddButton("Обновить", 0, 288, 140, 32, ButtonStyle.Normal);
            refresh.Icon = IconKind.Refresh;
            refresh.Click += delegate { LoadLog(); };

            FlatButton open = AddButton("Открыть файл", 148, 288, 160, 32, ButtonStyle.Normal);
            open.Click += delegate { OpenTarget(false); };

            FlatButton folder = AddButton("Папка", 316, 288, 100, 32, ButtonStyle.Normal);
            folder.Click += delegate { OpenTarget(true); };

            AddLabel("Логи хранятся в %APPDATA%\\ApexGate\\app.log", 0, 330, 720, 18, 12f, false, Theme.Muted);

            Application.AddMessageFilter(this);
        }

        /// <summary>
        /// Колёсико над логом должно работать даже без фокуса на RichTextBox.
        /// </summary>
        public bool PreFilterMessage(ref Message m)
        {
            if (m.Msg != WM_MOUSEWHEEL) return false;
            if (!_text.Visible || !_text.IsHandleCreated) return false;

            Point cursor = Cursor.Position;
            Rectangle area = _text.RectangleToScreen(_text.ClientRectangle);
            Rectangle bar = _scroll.RectangleToScreen(_scroll.ClientRectangle);

            if (!area.Contains(cursor) && !bar.Contains(cursor)) return false;

            int delta = (short)((long)m.WParam >> 16);
            if (delta == 0) return true;

            int lines = SystemInformation.MouseWheelScrollLines;
            if (lines <= 0)
                lines = Math.Max(1, _text.ClientSize.Height / Math.Max(1, _text.Font.Height));

            int scroll = delta > 0 ? -lines : lines;
            SendMessage(_text.Handle, EM_LINESCROLL, IntPtr.Zero, (IntPtr)scroll);
            _scroll.Invalidate();
            return true;
        }

        public override void RefreshData()
        {
            string path = Log.LogFile ?? "";
            _path.Text = path;
            _tip.SetToolTip(_path, path);
            LoadLog();
        }

        private void LoadLog()
        {
            try
            {
                string path = Log.LogFile;
                if (string.IsNullOrEmpty(path) || !File.Exists(path))
                {
                    _text.Text = "Лог пока пуст.";
                    return;
                }

                using (FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    long start = Math.Max(0, stream.Length - 64 * 1024);
                    stream.Seek(start, SeekOrigin.Begin);

                    using (StreamReader reader = new StreamReader(stream, Encoding.UTF8))
                        _text.Text = reader.ReadToEnd();
                }

                _text.SelectionStart = _text.TextLength;
                _text.ScrollToCaret();
                _text.Invalidate();
                _text.Update();
            }
            catch (Exception ex)
            {
                _text.Text = "Не удалось прочитать лог: " + ex.Message;
            }
        }

        private static void OpenTarget(bool folder)
        {
            try
            {
                string path = Log.LogFile;
                if (string.IsNullOrEmpty(path)) return;

                ProcessStartInfo info;

                if (folder)
                {
                    info = new ProcessStartInfo("explorer.exe");
                    info.Arguments = "\"" + Path.GetDirectoryName(path) + "\"";
                }
                else
                {
                    if (!File.Exists(path)) return;
                    info = new ProcessStartInfo(path);
                }

                info.UseShellExecute = true;
                Process.Start(info);
            }
            catch (Exception ex)
            {
                Log.Warn("Открытие лога: " + ex.Message);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                Application.RemoveMessageFilter(this);
                _tip.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}
