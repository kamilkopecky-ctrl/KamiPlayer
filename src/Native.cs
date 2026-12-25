using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace KamiPlayer
{
    static class Win32
    {
        [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X, Y; }
        [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
        [StructLayout(LayoutKind.Sequential)]
        public struct MONITORINFO { public int cbSize; public RECT rcMonitor, rcWork; public int dwFlags; }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        public struct WNDCLASSEX
        {
            public int cbSize, style;
            public IntPtr lpfnWndProc;
            public int cbClsExtra, cbWndExtra;
            public IntPtr hInstance, hIcon, hCursor, hbrBackground;
            public string lpszMenuName, lpszClassName;
            public IntPtr hIconSm;
        }

        [DllImport("user32.dll")] public static extern bool GetCursorPos(out POINT p);
        [DllImport("user32.dll")] public static extern IntPtr MonitorFromWindow(IntPtr hwnd, int flags);
        [DllImport("user32.dll")] public static extern bool GetMonitorInfo(IntPtr mon, ref MONITORINFO mi);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern ushort RegisterClassEx(ref WNDCLASSEX wc);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr CreateWindowEx(int exStyle, string cls, string name, int style, int x, int y, int w, int h,
            IntPtr parent, IntPtr menu, IntPtr inst, IntPtr param);
        [DllImport("user32.dll")] public static extern bool DestroyWindow(IntPtr hwnd);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr GetModuleHandle(string name);
        [DllImport("kernel32.dll", CharSet = CharSet.Ansi)] public static extern IntPtr GetProcAddress(IntPtr mod, string name);
        [DllImport("gdi32.dll")] public static extern IntPtr GetStockObject(int obj);
        [DllImport("user32.dll")] public static extern IntPtr SetCursor(IntPtr cursor);
        [DllImport("user32.dll")] public static extern IntPtr LoadCursor(IntPtr inst, int id);

        /// <summary>Plocha monitoru, na kterém je okno, v pixelech obrazovky.</summary>
        public static RECT MonitorOf(IntPtr hwnd)
        {
            var mi = new MONITORINFO { cbSize = Marshal.SizeOf(typeof(MONITORINFO)) };
            GetMonitorInfo(MonitorFromWindow(hwnd, 2), ref mi);
            return mi.rcMonitor;
        }
    }

    /// <summary>Černé nativní okno uvnitř WPF, do kterého kreslí mpv.</summary>
    class VideoHost : HwndHost
    {
        const int WS_CHILD = 0x40000000, WS_VISIBLE = 0x10000000, WS_CLIPCHILDREN = 0x02000000, WS_CLIPSIBLINGS = 0x04000000;
        static bool registered;
        public IntPtr Child { get; private set; }

        protected override HandleRef BuildWindowCore(HandleRef parent)
        {
            if (!registered)
            {
                var wc = new Win32.WNDCLASSEX
                {
                    cbSize = Marshal.SizeOf(typeof(Win32.WNDCLASSEX)),
                    lpfnWndProc = Win32.GetProcAddress(Win32.GetModuleHandle("user32.dll"), "DefWindowProcW"),
                    style = 0x8, // CS_DBLCLKS: dvojklik
                    hInstance = Win32.GetModuleHandle(null),
                    hCursor = Win32.LoadCursor(IntPtr.Zero, 32512),
                    hbrBackground = Win32.GetStockObject(4),
                    lpszClassName = "KamiPlayerVideo"
                };
                Win32.RegisterClassEx(ref wc);
                registered = true;
            }
            Child = Win32.CreateWindowEx(0, "KamiPlayerVideo", "", WS_CHILD | WS_VISIBLE | WS_CLIPCHILDREN | WS_CLIPSIBLINGS,
                0, 0, 16, 16, parent.Handle, IntPtr.Zero, Win32.GetModuleHandle(null), IntPtr.Zero);
            return new HandleRef(this, Child);
        }

        protected override void DestroyWindowCore(HandleRef hwnd) { Win32.DestroyWindow(hwnd.Handle); }

        /// <summary>Myš nad videem (okno mpv vstup z myši nepřijímá, dostává ho toto okno).</summary>
        public event Action MouseMoved, DoubleClicked, RightClicked, MiddleClicked;
        public event Action<int> Wheel;
        public bool HideCursor;
        int lastX = -1, lastY = -1;

        protected override IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            switch (msg)
            {
                case 0x0020: // WM_SETCURSOR
                    if (HideCursor) { Win32.SetCursor(IntPtr.Zero); handled = true; return new IntPtr(1); }
                    break;
                case 0x0200: // WM_MOUSEMOVE
                    int x = (short)(lParam.ToInt64() & 0xFFFF), y = (short)((lParam.ToInt64() >> 16) & 0xFFFF);
                    if (x != lastX || y != lastY) { lastX = x; lastY = y; Raise(MouseMoved); }
                    break;
                case 0x0203: Raise(DoubleClicked); handled = true; break;   // WM_LBUTTONDBLCLK
                case 0x0205: Raise(RightClicked); handled = true; break;    // WM_RBUTTONUP
                case 0x0208: Raise(MiddleClicked); handled = true; break;   // WM_MBUTTONUP
                case 0x020A: // WM_MOUSEWHEEL
                    var w = Wheel;
                    if (w != null) w((short)((wParam.ToInt64() >> 16) & 0xFFFF));
                    handled = true;
                    break;
            }
            return IntPtr.Zero;
        }

        static void Raise(Action a) { if (a != null) a(); }
    }
}
