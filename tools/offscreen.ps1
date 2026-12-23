# Runs the command line in $env:OFFSCREEN_COMMAND on its own Windows desktop and exits with its exit code.
# A window opened there is not on the screen and cannot take the keyboard focus.
# Exits 9009, as cmd.exe does, when the command is not found.
$ErrorActionPreference = 'Stop'
Add-Type -TypeDefinition @'
using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;

public static class Offscreen
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct StartupInfo
    {
        public int Size; public string Reserved, Desktop, Title;
        public int X, Y, Width, Height, Columns, Rows, Fill, Flags;
        public short Show, Reserved2Size; public IntPtr Reserved2, Input, Output, Error;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct ProcessInfo { public IntPtr Process, Thread; public int ProcessId, ThreadId; }

    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    static extern IntPtr CreateDesktopW(string name, IntPtr device, IntPtr mode, int flags, uint access, IntPtr security);
    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    static extern bool CreateProcessW(string app, StringBuilder command, IntPtr processSecurity, IntPtr threadSecurity,
        bool inherit, uint flags, IntPtr environment, string directory, ref StartupInfo startup, out ProcessInfo process);
    [DllImport("kernel32.dll")] static extern IntPtr GetStdHandle(int which);
    [DllImport("kernel32.dll")] static extern bool SetHandleInformation(IntPtr handle, int mask, int flags);
    [DllImport("kernel32.dll")] static extern int WaitForSingleObject(IntPtr handle, int milliseconds);
    [DllImport("kernel32.dll")] static extern bool GetExitCodeProcess(IntPtr process, out int code);

    const uint GenericAll = 0x10000000, CreateNoWindow = 0x08000000;
    const int UseStdHandles = 0x100, Inherit = 1, FileNotFound = 2;

    static IntPtr Shared(int which)
    {
        var handle = GetStdHandle(which);
        SetHandleInformation(handle, Inherit, Inherit);
        return handle;
    }

    public static int Run(string command, string desktop)
    {
        if (CreateDesktopW(desktop, IntPtr.Zero, IntPtr.Zero, 0, GenericAll, IntPtr.Zero) == IntPtr.Zero)
            throw new Win32Exception(Marshal.GetLastWin32Error());
        var startup = new StartupInfo { Desktop = desktop, Flags = UseStdHandles, Input = Shared(-10), Output = Shared(-11), Error = Shared(-12) };
        startup.Size = Marshal.SizeOf(startup);
        ProcessInfo process;
        if (!CreateProcessW(null, new StringBuilder(command), IntPtr.Zero, IntPtr.Zero, true, CreateNoWindow, IntPtr.Zero, null, ref startup, out process))
        {
            var error = Marshal.GetLastWin32Error();
            if (error == FileNotFound) return 9009;
            throw new Win32Exception(error);
        }
        WaitForSingleObject(process.Process, -1);
        int code;
        GetExitCodeProcess(process.Process, out code);
        return code;
    }
}
'@
exit [Offscreen]::Run($env:OFFSCREEN_COMMAND, "unity-web-$PID")
