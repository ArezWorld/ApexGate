using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace VpnZapretTray
{
    public class HelpSheet : SheetContent
    {
        private readonly RichTextBox _text;

        public HelpSheet()
        {
            _text = new RichTextBox();
            _text.Location = new Point(Ui.S(0), Ui.S(0));
            _text.Size = new Size(Ui.S(700), Ui.S(346));
            _text.BorderStyle = BorderStyle.None;
            _text.BackColor = Theme.Card;
            _text.ForeColor = Theme.Text;
            _text.Font = new Font("Segoe UI", 11f * Ui.TextScale);
            _text.ReadOnly = true;
            _text.DetectUrls = true;
            _text.WordWrap = true;
            _text.ScrollBars = RichTextBoxScrollBars.None;
            _text.HideSelection = false;
            _text.TabStop = false;
            _text.LinkClicked += delegate(object sender, LinkClickedEventArgs e)
            {
                try
                {
                    ProcessStartInfo info = new ProcessStartInfo(e.LinkText);
                    info.UseShellExecute = true;
                    Process.Start(info);
                }
                catch (Exception ex)
                {
                    Log.Warn("Не удалось открыть ссылку " + e.LinkText + ": " + ex.Message);
                }
            };
            Controls.Add(_text);

            TextScroll scroll = new TextScroll(_text);
            scroll.Location = new Point(Ui.S(704), 0);
            scroll.Size = new Size(Ui.S(6), Ui.S(346));
            Controls.Add(scroll);

            BuildText();
        }

        private void BuildText()
        {
            _text.Clear();

            Section("Что это");
            Body("Компактное приложение в трее для трёх способов доступа к сети.");
            Bullet("Запрет — zapret-discord-youtube, обход DPI.");
            Bullet("Happ — VPN-клиент Happ.");
            Bullet("v2rayN — VPN через v2rayN (Xray TUN).");
            Bullet("Режимы взаимоисключающие: включение одного выключает другой.\n");

            Section("Главная панель");
            Bullet("Название и четыре кнопки: «Запрет», «Happ», «v2rayN», «Выкл».");
            Bullet("Запрет — синий, Happ — фиолетовый, v2rayN — янтарный.");
            Bullet("Точка на кнопке: зелёная — сервис реально работает.");
            Bullet("Блик и свечение показывают, что режим активен.");
            Bullet("Внизу — версии zapret, v2rayN и Happ; у Happ — название активного сервера и пинг.");
            Bullet("Справа — «Свернуть» и «Скрыть в трей». Полный выход — в «Настройках».\n");

            Section("Разделы");
            Bullet("При наведении курсора на нижнюю часть панели из-под неё выезжает ряд иконок.");
            Bullet("Иконки — Компоненты, Настройки, Логи, Справка.");
            Bullet("Иконки остаются над разделом; активная подсвечена.");
            Bullet("«×» или Esc закрывают раздел; отвод курсора прячет панель иконок.\n");

            Section("Шрифт и прозрачность");
            Bullet("В «Настройках»: шрифт — мелкий, обычный, крупный (сразу).");
            Bullet("Прозрачность — 100%, 95% или 90%; применяется сразу.\n");

            Section("Меню в трее");
            Bullet("Запрет — включить обход DPI.");
            Bullet("Happ — включить VPN Happ.");
            Bullet("v2rayN — включить VPN v2rayN.");
            Bullet("Открыть приложение — открыть окно ApexGate.");
            Bullet("Справа у строк «Запрет», «Happ», «v2rayN» — кнопка открыть своё приложение.");
            Bullet("Выключить — снять режим.");
            Bullet("Выход — закрыть приложение; включённые режимы остаются.");
            Bullet("У «Запрет» есть стрелочка: выбор стратегии и «← Назад».\n");

            Section("Первый запуск");
            Bullet("Запустите ApexGate.exe и подтвердите UAC.");
            Bullet("Наведите курсор на окно → «Компоненты»: укажите пути zapret, Happ и v2rayN.");
            Bullet("В «Настройках» выберите стратегию запрета.");
            Bullet("Переключайте режимы кнопками.\n");

            Section("Важно");
            Bullet("Happ при подключении может показать подтверждение — это его защита.");
            Bullet("v2rayN запускается только из ApexGate (elevated), иначе он отключает TUN.");
            Bullet("v2rayN считается включённым при TUN xray_tun и SOCKS 127.0.0.1:10808.");
            Bullet("При смене стратегии включённый запрет перезапускается.");
            Bullet("Если Happ уже открыт, приложение не прячет его.");
            Bullet("Логи: %APPDATA%\\ApexGate\\app.log");
            Bullet("Приложение не содержит zapret, Happ и v2rayN — установите их отдельно.\n");

            Section("Ссылки");
            Body("zapret-discord-youtube:\nhttps://github.com/Flowseal/zapret-discord-youtube/releases\n");
            Body("Happ:\nhttps://github.com/Happ-proxy/happ-desktop/releases\n");
            Body("v2rayN:\nhttps://github.com/2dust/v2rayN/releases\n");

            Selection(8.5f, false, Theme.Dim);
            _text.AppendText("ApexGate · VPN / Запрет v1.9.8");

            _text.SelectionStart = 0;
            _text.SelectionLength = 0;
            _text.ScrollToCaret();
        }

        private void Section(string text)
        {
            Selection(10.5f, true, Theme.AccentZapret);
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
            _text.SelectionFont = new Font("Segoe UI", size * Ui.TextScale, bold ? FontStyle.Bold : FontStyle.Regular);
            _text.SelectionColor = color;
            _text.SelectionLength = 0;
        }
    }
}
