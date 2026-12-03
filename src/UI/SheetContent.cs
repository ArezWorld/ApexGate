using System;
using System.Drawing;
using System.Windows.Forms;

namespace VpnZapretTray
{
    /// <summary>
    /// База для блоков меню. Даёт единые отступы, шрифты и фабрики контролов.
    /// </summary>
    public class SheetContent : UserControl
    {
        protected SheetContent()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            DoubleBuffered = true;
            BackColor = Theme.Card;
            ForeColor = Theme.Text;
            Font = new Font("Segoe UI", 9f);
        }

        public virtual void RefreshData()
        {
        }

        protected Label AddLabel(string text, int x, int y, int w, int h, float size, bool bold, Color color)
        {
            Label label = new Label();
            label.Text = text;
            label.Location = new Point(Ui.S(x), Ui.S(y));
            label.Size = new Size(Ui.S(w), Ui.S(h));
            label.Font = new Font("Segoe UI", size * Ui.TextScale, bold ? FontStyle.Bold : FontStyle.Regular);
            label.ForeColor = color;
            label.BackColor = Theme.Card;
            label.AutoEllipsis = true;
            label.UseMnemonic = false;
            Controls.Add(label);
            return label;
        }

        protected FlatButton AddButton(string text, int x, int y, int w, int h, ButtonStyle style)
        {
            FlatButton button = new FlatButton();
            button.Text = text;
            button.Style = style;
            button.Location = new Point(Ui.S(x), Ui.S(y));
            button.Size = new Size(Ui.S(w), Ui.S(h));
            Controls.Add(button);
            return button;
        }

        protected Toggle AddToggle(string text, int x, int y, int width = 388)
        {
            Toggle toggle = new Toggle();
            toggle.Text = text;
            toggle.Location = new Point(Ui.S(x), Ui.S(y));
            toggle.Size = new Size(Ui.S(width), Ui.S(30));
            Controls.Add(toggle);
            return toggle;
        }

        protected void AddSeparator(int y)
        {
            Panel line = new Panel();
            line.Location = new Point(Ui.S(0), Ui.S(y));
            line.Size = new Size(Ui.S(388), 1);
            line.BackColor = Theme.BorderSoft;
            Controls.Add(line);
        }
    }
}
