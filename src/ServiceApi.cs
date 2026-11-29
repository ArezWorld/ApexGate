using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Threading;

namespace VpnZapretTray
{
    internal static class ServiceApi
    {
        private const uint SC_MANAGER_ALL_ACCESS = 0xF003F;
        private const uint SC_MANAGER_CONNECT = 0x0001;
        private const uint SERVICE_ALL_ACCESS = 0xF01FF;
        private const uint SERVICE_QUERY_STATUS = 0x0004;
        private const uint SERVICE_START = 0x0010;
        private const uint SERVICE_STOP = 0x0020;
        private const uint DELETE = 0x00010000;

        private const uint SERVICE_WIN32_OWN_PROCESS = 0x00000010;
        private const uint SERVICE_AUTO_START = 0x00000002;
        private const uint SERVICE_ERROR_NORMAL = 0x00000001;
        private const uint SERVICE_CONTROL_STOP = 0x00000001;
        private const uint SERVICE_CONFIG_DESCRIPTION = 1;

        private const uint SERVICE_STOPPED = 1;
        private const uint SERVICE_RUNNING = 4;

        [StructLayout(LayoutKind.Sequential)]
        private struct SERVICE_STATUS
        {
            public uint dwServiceType;
            public uint dwCurrentState;
            public uint dwControlsAccepted;
            public uint dwWin32ExitCode;
            public uint dwServiceSpecificExitCode;
            public uint dwCheckPoint;
            public uint dwWaitHint;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct SERVICE_DESCRIPTION
        {
            public IntPtr lpDescription;
        }

        [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern IntPtr OpenSCManager(string machineName, string databaseName, uint desiredAccess);

        [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern IntPtr OpenService(IntPtr hSCManager, string serviceName, uint desiredAccess);

        [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern IntPtr CreateService(
            IntPtr hSCManager,
            string serviceName,
            string displayName,
            uint desiredAccess,
            uint serviceType,
            uint startType,
            uint errorControl,
            string binaryPathName,
            string loadOrderGroup,
            uint tagId,
            string dependencies,
            string serviceStartName,
            string password);

        [DllImport("advapi32.dll", SetLastError = true)]
        private static extern bool StartService(IntPtr hService, int numServiceArgs, string[] serviceArgVectors);

        [DllImport("advapi32.dll", SetLastError = true)]
        private static extern bool ControlService(IntPtr hService, uint control, ref SERVICE_STATUS status);

        [DllImport("advapi32.dll", SetLastError = true)]
        private static extern bool QueryServiceStatus(IntPtr hService, ref SERVICE_STATUS status);

        [DllImport("advapi32.dll", SetLastError = true)]
        private static extern bool DeleteService(IntPtr hService);

        [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool ChangeServiceConfig2(IntPtr hService, uint infoLevel, ref SERVICE_DESCRIPTION info);

        [DllImport("advapi32.dll", SetLastError = true)]
        private static extern bool CloseServiceHandle(IntPtr hSCObject);

        public static bool Exists(string name)
        {
            IntPtr scm = OpenSCManager(null, null, SC_MANAGER_CONNECT);
            if (scm == IntPtr.Zero) return false;

            try
            {
                IntPtr svc = OpenService(scm, name, SERVICE_QUERY_STATUS);
                if (svc == IntPtr.Zero) return false;
                CloseServiceHandle(svc);
                return true;
            }
            finally
            {
                CloseServiceHandle(scm);
            }
        }

        public static uint GetState(string name)
        {
            IntPtr scm = OpenSCManager(null, null, SC_MANAGER_CONNECT);
            if (scm == IntPtr.Zero) return 0;

            try
            {
                IntPtr svc = OpenService(scm, name, SERVICE_QUERY_STATUS);
                if (svc == IntPtr.Zero) return 0;

                try
                {
                    SERVICE_STATUS st = new SERVICE_STATUS();
                    if (!QueryServiceStatus(svc, ref st)) return 0;
                    return st.dwCurrentState;
                }
                finally
                {
                    CloseServiceHandle(svc);
                }
            }
            finally
            {
                CloseServiceHandle(scm);
            }
        }

        public static bool IsRunning(string name)
        {
            return GetState(name) == SERVICE_RUNNING;
        }

        public static void Create(string name, string displayName, string binaryPath, string description)
        {
            IntPtr scm = OpenSCManager(null, null, SC_MANAGER_ALL_ACCESS);
            if (scm == IntPtr.Zero) throw Win32("OpenSCManager");

            try
            {
                IntPtr svc = CreateService(
                    scm, name, displayName, SERVICE_ALL_ACCESS,
                    SERVICE_WIN32_OWN_PROCESS, SERVICE_AUTO_START, SERVICE_ERROR_NORMAL,
                    binaryPath, null, 0, null, null, null);

                if (svc == IntPtr.Zero) throw Win32("CreateService(" + name + ")");

                try
                {
                    if (!string.IsNullOrEmpty(description))
                    {
                        IntPtr str = Marshal.StringToHGlobalUni(description);
                        try
                        {
                            SERVICE_DESCRIPTION sd = new SERVICE_DESCRIPTION();
                            sd.lpDescription = str;
                            ChangeServiceConfig2(svc, SERVICE_CONFIG_DESCRIPTION, ref sd);
                        }
                        finally
                        {
                            Marshal.FreeHGlobal(str);
                        }
                    }
                }
                finally
                {
                    CloseServiceHandle(svc);
                }
            }
            finally
            {
                CloseServiceHandle(scm);
            }
        }

        public static void Start(string name, int timeoutMs)
        {
            IntPtr scm = OpenSCManager(null, null, SC_MANAGER_CONNECT);
            if (scm == IntPtr.Zero) throw Win32("OpenSCManager");

            try
            {
                IntPtr svc = OpenService(scm, name, SERVICE_START | SERVICE_QUERY_STATUS);
                if (svc == IntPtr.Zero) throw Win32("OpenService(" + name + ")");

                try
                {
                    if (!StartService(svc, 0, null))
                    {
                        int err = Marshal.GetLastWin32Error();
                        if (err != 1056) // ERROR_SERVICE_ALREADY_RUNNING
                            throw Win32("StartService(" + name + ")");
                    }
                }
                finally
                {
                    CloseServiceHandle(svc);
                }
            }
            finally
            {
                CloseServiceHandle(scm);
            }

            WaitForRunning(name, timeoutMs);
        }

        public static bool WaitForRunning(string name, int timeoutMs)
        {
            int waited = 0;
            while (waited < timeoutMs)
            {
                if (IsRunning(name)) return true;
                Thread.Sleep(200);
                waited += 200;
            }
            return IsRunning(name);
        }

        public static void Stop(string name, int timeoutMs)
        {
            IntPtr scm = OpenSCManager(null, null, SC_MANAGER_CONNECT);
            if (scm == IntPtr.Zero) return;

            try
            {
                IntPtr svc = OpenService(scm, name, SERVICE_STOP | SERVICE_QUERY_STATUS);
                if (svc == IntPtr.Zero)
                {
                    int err = Marshal.GetLastWin32Error();
                    if (err == 1060) return; // ERROR_SERVICE_DOES_NOT_EXIST
                    throw Win32("OpenService(" + name + ")");
                }

                try
                {
                    SERVICE_STATUS st = new SERVICE_STATUS();
                    if (!ControlService(svc, SERVICE_CONTROL_STOP, ref st))
                    {
                        int err = Marshal.GetLastWin32Error();
                        if (err != 1062 && err != 1060) // not active / does not exist
                            throw Win32("ControlService(STOP, " + name + ")");
                    }
                }
                finally
                {
                    CloseServiceHandle(svc);
                }
            }
            finally
            {
                CloseServiceHandle(scm);
            }

            int waited = 0;
            while (waited < timeoutMs)
            {
                if (GetState(name) == SERVICE_STOPPED || GetState(name) == 0) return;
                Thread.Sleep(200);
                waited += 200;
            }
        }

        public static void Delete(string name)
        {
            IntPtr scm = OpenSCManager(null, null, SC_MANAGER_CONNECT);
            if (scm == IntPtr.Zero) return;

            try
            {
                IntPtr svc = OpenService(scm, name, DELETE);
                if (svc == IntPtr.Zero)
                {
                    int err = Marshal.GetLastWin32Error();
                    if (err == 1060) return;
                    throw Win32("OpenService(DELETE, " + name + ")");
                }

                try
                {
                    if (!DeleteService(svc))
                    {
                        int err = Marshal.GetLastWin32Error();
                        if (err != 1072 && err != 1060) // marked for deletion / not exists
                            throw Win32("DeleteService(" + name + ")");
                    }
                }
                finally
                {
                    CloseServiceHandle(svc);
                }
            }
            finally
            {
                CloseServiceHandle(scm);
            }
        }

        public static void StopAndDelete(string name, int timeoutMs)
        {
            try { Stop(name, timeoutMs); } catch (Exception ex) { Log.Warn("Stop " + name + ": " + ex.Message); }
            try { Delete(name); } catch (Exception ex) { Log.Warn("Delete " + name + ": " + ex.Message); }
        }

        private static Exception Win32(string operation)
        {
            int err = Marshal.GetLastWin32Error();
            string text;
            try { text = new Win32Exception(err).Message; }
            catch { text = "код " + err; }

            return new Exception(operation + ": " + text + " (" + err + "). Запустите приложение от имени администратора.");
        }
    }
}
