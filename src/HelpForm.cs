using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace VpnZapretTray
{
    public class HelpForm : Form
    {
        private readonly RichTextBox _text;

        public HelpForm()
        {
            Text = "Справка — VPN / Запрет";
            ClientSize = new Size(620, 660);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Theme.Bg;
            ForeColor = Theme.Text;
            Font = new Font("Segoe UI", 10f);
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96f, 96f);
            KeyPreview = true;

            try
            {
                Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            }
            catch { }

            Controls.Add(SettingsForm.MakeLabel("Справка", 24, 16, 420, 32, 16f, true, Theme.Text));
            Controls.Add(SettingsForm.MakeLabel("Как пользоваться VPN / Запрет", 24, 50, 520, 20, 9.5f, false, Theme.Muted));

            _text = new RichTextBox();
            _text.Location = new Point(24, 84);
            _text.Size = new Size(572, 494);
            _text.BorderStyle = BorderStyle.None;
            _text.BackColor = Theme.Bg;
            _text.ForeColor = Theme.Text;
            _text.Font = new Font("Segoe UI", 9.5f);
            _text.ReadOnly = true;
            _text.DetectUrls = true;
            _text.WordWrap = true;
            _text.ScrollBars = RichTextBoxScrollBars.Vertical;
            _text.HideSelection = false;
            _text.TabStop = false;
            _text.LinkClicked += delegate(object s, LinkClickedEventArgs e)
            {
                try
                {
                    ProcessStartInfo psi = new ProcessStartInfo(e.LinkText);
                    psi.UseShellExecute = true;
                    Process.Start(psi);
                }
                catch (Exception ex)
                {
                    Log.Warn("Не удалось открыть ссылку " + e.LinkText + ": " + ex.Message);
                }
            };
            Controls.Add(_text);

            BuildHelpText();

            Panel line = new Panel();
            line.Location = new Point(24, 590);
            line.Size = new Size(572, 1);
            line.BackColor = Theme.Border;
            Controls.Add(line);

            Button close = SettingsForm.MakeButton("Закрыть", 250, 608, 120, 34);
            close.Click += delegate { Close(); };
            Controls.Add(close);

            Label version = SettingsForm.MakeLabel("v1.7.2", 500, 616, 96, 18, 8f, false, Color.FromArgb(96, 102, 116));
            version.TextAlign = ContentAlignment.MiddleRight;
            Controls.Add(version);
        }

        private void BuildHelpText()
        {
            _text.Clear();

            Section("Что это");
            Body("Приложение живёт в трее и переключает два способа доступа к сети:");
            Bullet("Запрет — zapret-discord-youtube, обход DPI (YouTube, Discord).");
            Bullet("Happ — VPN-клиент Happ.");
            Bullet("Выключить — снимает оба режима.");
            Body("Режимы взаимоисключающие: при включении одного второй выключается.\n");

            Section("Что нужно");
            Bullet("Windows 10/11 x64 и .NET Framework 4.8.");
            Bullet("Установленный zapret-discord-youtube.");
            Bullet("Установленный Happ.");
            Body("Приложению нужны права администратора: оно создаёт и удаляет службу zapret.\n");

            Section("Первый запуск");
            Bullet("Запустите VpnZapretTray.exe и подтвердите запрос UAC.");
            Bullet("Кликните по иконке в трее → «Настройки».");
            Bullet("Шестерёнка → «Настройки путей»: укажите папку zapret и Happ.exe.");
            Bullet("В главном окне выберите стратегию запрета.");
            Bullet("Переключайте режимы кнопками.\n");

            Section("Меню в трее");
            Bullet("Запрет — включить обход DPI.");
            Bullet("Happ — включить VPN.");
            Bullet("Настройки — открыть главное окно.");
            Bullet("Выключить — снять режим.");
            Bullet("У «Запрет» — стрелочка выбора стратегии; «← Назад» возвращает к меню.\n");

            Section("Главное окно");
            Bullet("Кнопки «Запрет», «Выкл», «Happ».");
            Bullet("Точка под кнопкой: зелёная — сервис реально работает.");
            Bullet("Над кнопками — версии zapret и Happ; у Happ — пинг текущего сервера.");
            Bullet("«Стратегия» — какая схема zapret используется.");
            Bullet("Галочки: автоподключение Happ, скрывать окно Happ, автозапуск, старт в трее.");
            Bullet("«Выход» — закрыть приложение.\n");

            Section("Настройки путей");
            Bullet("Пути к папке zapret и Happ.exe.");
            Bullet("«Проверить» — сравнение установленной версии с последней на GitHub.");
            Bullet("Кнопки-логотипы Z и H — ссылки на страницы релизов.");
            Bullet("«Менеджер service.bat» — оригинальный менеджер zapret.");
            Bullet("«Открыть Happ» — показать окно Happ.\n");

            Section("Автозапуск");
            Body("Галочка «Запускать при входе в Windows» создаёт задачу планировщика с повышенными правами, поэтому UAC при входе не появляется.");
            Body("«При запуске открывать только в трее» — приложение не показывает окно.\n");

            Section("Важно");
            Bullet("Happ при подключении может показать подтверждение — это его защита.");
            Bullet("При смене стратегии включённый запрет перезапускается.");
            Bullet("Если Happ уже открыт, приложение не прячет его. Чтобы Happ стартовал скрыто, закройте его.");
            Bullet("Логи: %APPDATA%\\VpnZapretTray\\app.log");
            Bullet("Приложение не содержит zapret и Happ — установите их отдельно.\n");

            Section("Ссылки");
            Body("zapret-discord-youtube:\nhttps://github.com/Flowseal/zapret-discord-youtube/releases\n");
            Body("Happ:\nhttps://github.com/Happ-proxy/happ-desktop/releases\n");

            Selection(8f, false, Color.FromArgb(96, 102, 116));
            _text.AppendText("VPN / Запрет v1.7.2");

            _text.SelectionStart = 0;
            _text.SelectionLength = 0;
            _text.ScrollToCaret();
        }

        private void Section(string text)
        {
            Selection(10.5f, true, Theme.AccentVpn);
            _text.AppendText(text + "\n");
        }

        private void Body(string text)
        {
            Selection(9.5f, false, Theme.Text);
            _text.AppendText(text + "\n");
        }

        private void Bullet(string text)
        {
            Selection(9.5f, false, Theme.Text);
            _text.AppendText("•  " + text + "\n");
        }

        private void Selection(float size, bool bold, Color color)
        {
            _text.SelectionFont = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular);
            _text.SelectionColor = color;
            _text.SelectionLength = 0;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);

            try
            {
                int dark = 1;
                if (Native.DwmSetWindowAttribute(Handle, 20, ref dark, sizeof(int)) != 0)
                {
                    Native.DwmSetWindowAttribute(Handle, 19, ref dark, sizeof(int));
                }
            }
            catch { }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape) Close();
        }
    }
}
