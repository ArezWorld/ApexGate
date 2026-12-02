using System;
using VpnZapretTray;

internal static class IconMain
{
    private static void Main(string[] args)
    {
        string path = args.Length > 0 ? args[0] : "app.ico";
        Brand.SaveIcon(path);
        Console.WriteLine("Icon written: " + path);
    }
}
