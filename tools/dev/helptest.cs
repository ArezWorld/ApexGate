using System;
using System.Windows.Forms;

namespace VpnZapretTray
{
    internal static class HelpTest
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Log.Init();
            Application.Run(new HelpForm());
        }
    }
}
