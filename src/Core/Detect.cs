using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace VpnZapretTray
{
    public static class Detect
    {
        public static string ZapretDir()
        {
            List<string> candidates = new List<string>();

            string[] roots = new string[]
            {
                Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile) + "\\Downloads",
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                Path.GetDirectoryName(System.Windows.Forms.Application.ExecutablePath)
            };

            foreach (string root in roots)
            {
                try
                {
                    if (!Directory.Exists(root)) continue;

                    if (File.Exists(Path.Combine(root, "service.bat")))
                        candidates.Add(root);

                    foreach (string dir in Directory.GetDirectories(root))
                    {
                        string name = Path.GetFileName(dir);
                        if (name.IndexOf("zapret", StringComparison.OrdinalIgnoreCase) >= 0 &&
                            File.Exists(Path.Combine(dir, "service.bat")))
                        {
                            candidates.Add(dir);
                        }
                    }
                }
                catch { }
            }

            string best = null;
            foreach (string c in candidates)
            {
                if (best == null || CompareVersions(c, best) > 0) best = c;
            }

            return best == null ? "" : best;
        }

        public static string HappExe()
        {
            string fromRegistry = HappFromRegistry();
            if (!string.IsNullOrEmpty(fromRegistry) && File.Exists(fromRegistry)) return fromRegistry;

            string pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            string pf86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);

            string[] guesses = new string[]
            {
                Path.Combine(pf, @"FlyFrogLLC\Happ\Happ.exe"),
                Path.Combine(pf, @"Happ\Happ.exe"),
                Path.Combine(pf86, @"FlyFrogLLC\Happ\Happ.exe"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Programs\Happ\Happ.exe")
            };

            foreach (string g in guesses)
            {
                if (File.Exists(g)) return g;
            }

            try
            {
                foreach (Process p in Process.GetProcessesByName("Happ"))
                {
                    try
                    {
                        string path = p.MainModule.FileName;
                        if (!string.IsNullOrEmpty(path) && File.Exists(path)) return path;
                    }
                    catch { }
                    finally { p.Dispose(); }
                }
            }
            catch { }

            return "";
        }

        public static string V2rayNExe()
        {
            string[] guesses = new string[]
            {
                @"C:\v2rayN-windows-64\v2rayN.exe",
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                    @"Downloads\v2rayN-windows-64\v2rayN.exe"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                    @"v2rayN-windows-64\v2rayN.exe")
            };

            foreach (string g in guesses)
            {
                if (File.Exists(g)) return g;
            }

            try
            {
                foreach (Process p in Process.GetProcessesByName("v2rayN"))
                {
                    try
                    {
                        string path = p.MainModule.FileName;
                        if (!string.IsNullOrEmpty(path) && File.Exists(path)) return path;
                    }
                    catch { }
                    finally { p.Dispose(); }
                }
            }
            catch { }

            return @"C:\v2rayN-windows-64\v2rayN.exe";
        }

        private static string HappFromRegistry()
        {
            string[] keys = new string[]
            {
                @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall",
                @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall"
            };

            foreach (string keyPath in keys)
            {
                try
                {
                    using (RegistryKey root = Registry.LocalMachine.OpenSubKey(keyPath))
                    {
                        if (root == null) continue;

                        foreach (string sub in root.GetSubKeyNames())
                        {
                            using (RegistryKey k = root.OpenSubKey(sub))
                            {
                                if (k == null) continue;
                                string name = k.GetValue("DisplayName") as string;
                                if (name == null || !name.StartsWith("Happ", StringComparison.OrdinalIgnoreCase)) continue;

                                string loc = k.GetValue("InstallLocation") as string;
                                if (!string.IsNullOrEmpty(loc))
                                {
                                    string exe = Path.Combine(loc.Trim('"'), "Happ.exe");
                                    if (File.Exists(exe)) return exe;
                                }

                                string icon = k.GetValue("DisplayIcon") as string;
                                if (!string.IsNullOrEmpty(icon))
                                {
                                    icon = icon.Trim('"');
                                    int comma = icon.LastIndexOf(',');
                                    if (comma > 0) icon = icon.Substring(0, comma);
                                    if (File.Exists(icon)) return icon;
                                }
                            }
                        }
                    }
                }
                catch { }
            }

            return null;
        }

        public static int CompareVersions(string a, string b)
        {
            int[] va = Numbers(a);
            int[] vb = Numbers(b);
            int n = Math.Max(va.Length, vb.Length);

            for (int i = 0; i < n; i++)
            {
                int x = i < va.Length ? va[i] : 0;
                int y = i < vb.Length ? vb[i] : 0;
                if (x != y) return x > y ? 1 : -1;
            }

            return 0;
        }

        private static int[] Numbers(string s)
        {
            MatchCollection m = Regex.Matches(s, "[0-9]+");
            int[] result = new int[m.Count];
            for (int i = 0; i < m.Count; i++)
            {
                int v;
                if (!int.TryParse(m[i].Value, out v)) v = 0;
                result[i] = v;
            }
            return result;
        }
    }
}
