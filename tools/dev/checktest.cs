using System;
using System.Drawing;
using System.Windows.Forms;

namespace VpnZapretTray
{
    internal static class CheckTest
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            Form f = new Form();
            f.Text = "Check test";
            f.BackColor = Theme.Bg;
            f.ClientSize = new Size(420, 170);
            f.StartPosition = FormStartPosition.CenterScreen;
            f.TopMost = true;
            f.FormBorderStyle = FormBorderStyle.FixedSingle;

            DarkCheckBox a = new DarkCheckBox();
            a.Text = "Автоматически подключать Happ (deep link)";
            a.Location = new Point(20, 24);
            a.Size = new Size(380, 26);
            a.Checked = true;
            f.Controls.Add(a);

            DarkCheckBox b = new DarkCheckBox();
            b.Text = "Не показывать окно Happ (запускать в трее)";
            b.Location = new Point(20, 58);
            b.Size = new Size(380, 26);
            b.Checked = true;
            f.Controls.Add(b);

            DarkCheckBox c = new DarkCheckBox();
            c.Text = "Выключенная галочка";
            c.Location = new Point(20, 92);
            c.Size = new Size(380, 26);
            c.Checked = false;
            f.Controls.Add(c);

            Application.Run(f);
        }
    }
}
