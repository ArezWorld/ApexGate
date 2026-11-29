using System;
using System.IO;
using System.Runtime.InteropServices;

namespace VpnZapretTray
{
    /// <summary>
    /// Запуск процесса от имени вошедшего пользователя без повышения прав.
    /// Нужно, чтобы Happ не наследовал права администратора от нашего приложения.
    /// </summary>
    internal static class ProcessLauncher
    {
        public static bool TryStartAsUser(string path, string arguments)
        {
            IntPtr shell = Native.GetShellWindow();
            if (shell == IntPtr.Zero) return false;

            uint shellPid;
            Native.GetWindowThreadProcessId(shell, out shellPid);
            if (shellPid == 0) return false;

            IntPtr process = Native.OpenProcess(Native.PROCESS_QUERY_LIMITED_INFORMATION, false, shellPid);
            if (process == IntPtr.Zero)
            {
                Log.Warn("OpenProcess(explorer): " + Marshal.GetLastWin32Error());
                return false;
            }

            IntPtr token = IntPtr.Zero;
            IntPtr primary = IntPtr.Zero;

            try
            {
                if (!Native.OpenProcessToken(process, Native.TOKEN_DUPLICATE | Native.TOKEN_QUERY, out token))
                {
                    Log.Warn("OpenProcessToken: " + Marshal.GetLastWin32Error());
                    return false;
                }

                if (!Native.DuplicateTokenEx(token, Native.TOKEN_ALL_ACCESS, IntPtr.Zero,
                        Native.SecurityImpersonation, Native.TokenPrimary, out primary))
                {
                    Log.Warn("DuplicateTokenEx: " + Marshal.GetLastWin32Error());
                    return false;
                }

                Native.STARTUPINFO si = new Native.STARTUPINFO();
                si.cb = Marshal.SizeOf(typeof(Native.STARTUPINFO));
                Native.PROCESS_INFORMATION pi;

                string commandLine = "\"" + path + "\"";
                if (!string.IsNullOrEmpty(arguments)) commandLine += " " + arguments;
                string workingDir = Path.GetDirectoryName(path);

                bool ok = Native.CreateProcessWithTokenW(primary, 0, path, commandLine,
                    Native.CREATE_UNICODE_ENVIRONMENT, IntPtr.Zero, workingDir, ref si, out pi);

                if (!ok)
                {
                    Log.Warn("CreateProcessWithTokenW: " + Marshal.GetLastWin32Error());
                    return false;
                }

                Native.CloseHandle(pi.hThread);
                Native.CloseHandle(pi.hProcess);
                return true;
            }
            finally
            {
                if (primary != IntPtr.Zero) Native.CloseHandle(primary);
                if (token != IntPtr.Zero) Native.CloseHandle(token);
                Native.CloseHandle(process);
            }
        }
    }
}
