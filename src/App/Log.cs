using System;
using System.IO;
using System.Text;

namespace VpnZapretTray
{
    public static class Log
    {
        private static readonly object Sync = new object();
        private static string _file;

        public static string LogFile
        {
            get { return _file; }
        }

        public static void Init()
        {
            _file = Path.Combine(Settings.DataDir, "app.log");
            try
            {
                FileInfo fi = new FileInfo(_file);
                if (fi.Exists && fi.Length > 1024 * 1024)
                {
                    string old = _file + ".old";
                    try
                    {
                        if (File.Exists(old)) File.Delete(old);
                        File.Move(_file, old);
                    }
                    catch { }
                }
            }
            catch { }
        }

        public static void Info(string message)
        {
            Write("INFO", message);
        }

        public static void Warn(string message)
        {
            Write("WARN", message);
        }

        public static void Error(string message)
        {
            Write("ERROR", message);
        }

        public static void Error(string message, Exception ex)
        {
            Write("ERROR", message + Environment.NewLine + ex);
        }

        private static void Write(string level, string message)
        {
            if (_file == null) Init();
            string line = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " [" + level + "] " + message;
            lock (Sync)
            {
                try
                {
                    File.AppendAllText(_file, line + Environment.NewLine, Encoding.UTF8);
                }
                catch { }
            }
        }
    }
}
