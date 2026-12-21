using System.Runtime.InteropServices;

namespace MouseBorder;

internal static class Native
{
    internal delegate nint MouseHook(int code, nint message, nint data);
    internal delegate void WinEvent(nint hook, uint type, nint window, int objectId, int childId, uint thread, uint time);

    [StructLayout(LayoutKind.Sequential)]
    internal struct MouseInfo
    {
        internal Point Position;
        internal uint MouseData, Flags, Time;
        internal nuint ExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct Rect
    {
        internal int Left, Top, Right, Bottom;
        internal readonly int Width => Right - Left;
        internal readonly int Height => Bottom - Top;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal unsafe struct Paint
    {
        internal nint Dc;
        internal int Erase;
        internal Rect Bounds;
        internal int Restore, Update;
        internal fixed byte Reserved[32];
    }

    [DllImport("kernel32.dll")]
    internal static extern nint GetModuleHandleW(nint name);

    [DllImport("user32.dll", SetLastError = true)]
    internal static extern nint SetWindowsHookExW(int id, MouseHook callback, nint module, uint thread);

    [DllImport("user32.dll")]
    internal static extern nint CallNextHookEx(nint hook, int code, nint message, nint data);

    [DllImport("user32.dll")]
    internal static extern bool UnhookWindowsHookEx(nint hook);

    [DllImport("user32.dll")]
    internal static extern nint SetWinEventHook(uint min, uint max, nint module, WinEvent callback, uint process, uint thread, uint flags);

    [DllImport("user32.dll")]
    internal static extern bool UnhookWinEvent(nint hook);

    [DllImport("user32.dll")]
    internal static extern bool GetWindowRect(nint window, out Rect rect);

    [DllImport("user32.dll")]
    internal static extern uint GetWindowThreadProcessId(nint window, out uint process);

    [DllImport("user32.dll", SetLastError = true)]
    internal static extern bool SetWindowPos(nint window, nint after, int x, int y, int width, int height, uint flags);

    [DllImport("user32.dll", SetLastError = true)]
    internal static extern bool SetLayeredWindowAttributes(nint window, uint key, byte alpha, uint flags);

    [DllImport("user32.dll")]
    internal static extern bool ShowWindow(nint window, int command);

    [DllImport("user32.dll")]
    internal static extern bool InvalidateRect(nint window, nint rect, bool erase);

    [DllImport("user32.dll")]
    internal static extern nint BeginPaint(nint window, out Paint paint);

    [DllImport("user32.dll")]
    internal static extern bool EndPaint(nint window, in Paint paint);

    [DllImport("user32.dll")]
    internal static extern int FillRect(nint dc, in Rect rect, nint brush);

    [DllImport("gdi32.dll")]
    internal static extern nint CreateSolidBrush(int color);

    [DllImport("gdi32.dll")]
    internal static extern bool DeleteObject(nint handle);
}
