using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace CodexStartup {
    internal static class Native {
        [DllImport("user32.dll", CharSet=CharSet.Unicode)] internal static extern IntPtr FindWindow(string cls, string title);
        [DllImport("user32.dll")] internal static extern bool IsWindow(IntPtr hwnd);
        [DllImport("user32.dll")] internal static extern bool IsWindowVisible(IntPtr hwnd);
        [DllImport("user32.dll")] internal static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] internal static extern short GetAsyncKeyState(int key);
        [DllImport("user32.dll")] internal static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int w, int h, uint flags);
        [DllImport("user32.dll")] internal static extern bool PostMessage(IntPtr hwnd, uint msg, IntPtr wp, IntPtr lp);

        internal static void Engine(string executable, string arguments) {
            if (!File.Exists(executable)) throw new FileNotFoundException("找不到 Wallpaper Engine，请在动画设置中定位程序。", executable);
            string name = Path.GetFileName(executable);
            if (!name.Equals("wallpaper64.exe",StringComparison.OrdinalIgnoreCase) && !name.Equals("wallpaper32.exe",StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("请选择 wallpaper64.exe 或 wallpaper32.exe。");
            using (Process process = Process.Start(new ProcessStartInfo(executable,arguments) {
                WorkingDirectory=Path.GetDirectoryName(executable), UseShellExecute=false, CreateNoWindow=true, WindowStyle=ProcessWindowStyle.Hidden
            })) { }
        }

        internal static void ActivateCodex() {
            object manager = new ApplicationActivationManager();
            try {
                uint pid;
                int result = ((IApplicationActivationManager)manager).ActivateApplication("OpenAI.Codex_2p2nqsd0c76g0!App", null, 0, out pid);
                Marshal.ThrowExceptionForHR(result);
            } finally { Marshal.ReleaseComObject(manager); }
        }

        [ComImport, Guid("45BA127D-10A8-46EA-8AB7-56EA9078943C")]
        private class ApplicationActivationManager { }
        [ComImport, Guid("2E941141-7F97-4756-BA1D-9DECDE894A3D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IApplicationActivationManager {
            [PreserveSig] int ActivateApplication([MarshalAs(UnmanagedType.LPWStr)] string appId, [MarshalAs(UnmanagedType.LPWStr)] string args, uint options, out uint pid);
            [PreserveSig] int ActivateForFile([MarshalAs(UnmanagedType.LPWStr)] string appId, IntPtr item, [MarshalAs(UnmanagedType.LPWStr)] string verb, out uint pid);
            [PreserveSig] int ActivateForProtocol([MarshalAs(UnmanagedType.LPWStr)] string appId, IntPtr item, out uint pid);
        }
    }
}
