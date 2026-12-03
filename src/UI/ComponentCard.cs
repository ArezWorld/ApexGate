using System;
using System.Drawing;
using System.Windows.Forms;

namespace VpnZapretTray
{
    /// <summary>
    /// Карточка одного сервиса в «Компонентах»: заголовок, версия, GitHub,
    /// действия, путь и статус проверки.
    /// </summary>
    public class ComponentCard : CardPanel
    {
        private readonly Label _title;
        private readonly Label _version;
        private readonly Label _path;
        private readonly Label _status;
        private readonly FlatButton _repo;
        private readonly FlatButton _browse;
        private readonly FlatButton _check;
        private readonly ToolTip _tip = new ToolTip();

        public event EventHandler BrowseClicked;
        public event EventHandler CheckClicked;
        public event EventHandler RepoClicked;

        public ComponentCard(string title, string browseText, string repoUrl)
        {
            Height = Ui.S(88);

            _title = MakeLabel(title, 12, 7, 100, 22, 14f, true, Theme.Text);
            _version = MakeLabel("—", 116, 8, 100, 20, 12f, false, Theme.Muted);
            _path = MakeLabel("Путь не задан", 12, 36, 696, 18, 12f, false, Theme.Muted);
            _status = MakeLabel("", 12, 59, 420, 16, 12f, false, Theme.Muted);

            _repo = new FlatButton();
            _repo.Text = "GitHub ↗";
            _repo.CenterText = true;
            _repo.Size = new Size(Ui.S(98), Ui.S(30));
            _repo.Click += delegate { if (RepoClicked != null) RepoClicked(this, EventArgs.Empty); };
            _tip.SetToolTip(_repo, "Открыть репозиторий на GitHub");
            Controls.Add(_repo);

            _browse = new FlatButton();
            _browse.Text = browseText;
            _browse.CenterText = true;
            _browse.Size = new Size(Ui.S(126), Ui.S(30));
            _browse.Click += delegate { if (BrowseClicked != null) BrowseClicked(this, EventArgs.Empty); };
            Controls.Add(_browse);

            _check = new FlatButton();
            _check.Text = "Проверить";
            _check.CenterText = true;
            _check.Size = new Size(Ui.S(104), Ui.S(30));
            _check.Click += delegate { if (CheckClicked != null) CheckClicked(this, EventArgs.Empty); };
            Controls.Add(_check);

            _tip.SetToolTip(_path, _path.Text);
            _tip.SetToolTip(_repo, repoUrl);
        }

        public FlatButton BrowseButton { get { return _browse; } }
        public FlatButton CheckButton { get { return _check; } }
        public Label PathLabel { get { return _path; } }
        public Label StatusLabel { get { return _status; } }
        public Label VersionLabel { get { return _version; } }

        public void SetPath(string path)
        {
            _path.Text = string.IsNullOrEmpty(path) ? "Путь не задан" : path;
            _tip.SetToolTip(_path, _path.Text);
        }

        public void SetVersion(string version)
        {
            _version.Text = string.IsNullOrEmpty(version) ? "не найден" : "v" + version;
            _version.ForeColor = string.IsNullOrEmpty(version) ? Theme.Danger : Theme.Muted;
        }

        public void SetStatus(string text, bool good)
        {
            _status.Text = text;
            _status.ForeColor = good ? Theme.Good : Theme.Danger;
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);

            if (_repo == null || _browse == null || _check == null || _path == null) return;

            int w = (int)(ClientSize.Width / Math.Max(0.01f, Ui.Scale));
            _path.Width = Ui.S(Math.Max(200, (int)w - 24));
            _repo.Left = Ui.S(Math.Max(224, (int)w - 426));
            _browse.Left = Ui.S(Math.Max(360, (int)w - 252));
            _check.Left = Ui.S(Math.Max(494, (int)w - 118));
            _repo.Top = _browse.Top = _check.Top = Ui.S(7);
        }

        private Label MakeLabel(string text, int x, int y, int w, int h, float size, bool bold, Color color)
        {
            Label label = new Label();
            label.Text = text;
            label.Location = new Point(Ui.S(x), Ui.S(y));
            label.Size = new Size(Ui.S(w), h);
            label.Font = Theme.FontPx(size, bold);
            label.Size = new Size(Ui.S(w), Math.Max(Ui.S(h), label.Font.Height + 2));
            label.ForeColor = color;
            label.BackColor = Color.Transparent;
            label.AutoEllipsis = true;
            label.UseMnemonic = false;
            Controls.Add(label);
            return label;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _tip.Dispose();
            base.Dispose(disposing);
        }
    }
}
