using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace VpnZapretTray
{
    public class LogsSheet : SheetContent
    {
        private readonly RichTextBox _text;
        private readonly Label _path;
        private readonly ToolTip _tip = new ToolTip();

        public LogsSheet()
        {
            _path = AddLabel("", 0, 0, 388, 18, 8.5f, false, Theme.Muted);
            _path.Font = new Font("Consolas", 9f * Ui.TextScale);

            _text = new RichTextBox();
            _text.Location = new Point(Ui.S(0), Ui.S(20));
            _text.Size = new Size(Ui.S(380), Ui.S(186));
            _text.BorderStyle = BorderStyle.None;
            _text.BackColor = Theme.Bg;
            _text.ForeColor = Theme.Text;
            _text.Font = new Font("Consolas", 9f * Ui.TextScale);
            _text.ReadOnly = true;
            _text.WordWrap = true;
            _text.ScrollBars = RichTextBoxScrollBars.None;
            _text.HideSelection = false;
            _text.TabStop = false;
            Controls.Add(_text);

            TextScroll scroll = new TextScroll(_text);
            scroll.Location = new Point(Ui.S(382), Ui.S(20));
            scroll.Size = new Size(Ui.S(6), Ui.S(186));
            Controls.Add(scroll);

            FlatButton refresh = AddButton("Обновить", 0, 212, 112, 28, ButtonStyle.Normal);
            refresh.Icon = IconKind.Refresh;
            refresh.Click += delegate { LoadLog(); };

            FlatButton open = AddButton("Открыть файл", 120, 212, 120, 28, ButtonStyle.Normal);
            open.Click += delegate { OpenTarget(false); };

            FlatButton folder = AddButton("Папка", 248, 212, 90, 28, ButtonStyle.Normal);
            folder.Click += delegate { OpenTarget(true); };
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
            if (disposing) _tip.Dispose();
            base.Dispose(disposing);
        }
    }
}
