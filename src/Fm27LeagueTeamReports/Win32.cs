using System;
using System.Runtime.InteropServices;

namespace Fm27LeagueTeamReports;

internal static class Win32
{
    private const uint MouseeventfLeftdown = 0x0002;
    private const uint MouseeventfLeftup = 0x0004;
    private const uint MouseeventfRightdown = 0x0008;
    private const uint MouseeventfRightup = 0x0010;
    private const uint MouseeventfWheel = 0x0800;
    private const uint KeyeventfKeyup = 0x0002;
    private const byte VkEscape = 0x1B;

    [StructLayout(LayoutKind.Sequential)]
    private struct Rect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
        public int Width => Right - Left;
        public int Height => Bottom - Top;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Point
    {
        public int X;
        public int Y;
    }

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern bool GetClientRect(IntPtr hWnd, out Rect lpRect);

    [DllImport("user32.dll")]
    private static extern bool ClientToScreen(IntPtr hWnd, ref Point lpPoint);

    [DllImport("user32.dll")]
    private static extern bool SetCursorPos(int x, int y);

    [DllImport("user32.dll")]
    private static extern void mouse_event(uint dwFlags, uint dx, uint dy, uint dwData, UIntPtr dwExtraInfo);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

    [DllImport("user32.dll")]
    private static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);

    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int vKey);

    public static bool IsGameForeground()
    {
        return IsGameVisible();
    }

    public static bool IsGameVisible()
    {
        var hwnd = NativeButton.GameWindow;
        if (hwnd == IntPtr.Zero)
        {
            hwnd = GetForegroundWindow();
        }

        if (hwnd == IntPtr.Zero)
        {
            return false;
        }

        GetWindowThreadProcessId(hwnd, out var pid);
        return pid == (uint)Environment.ProcessId;
    }

    public static bool TryClientToScreen(int clientX, int clientY, int screenWidth, int screenHeight, out int screenX, out int screenY)
    {
        screenX = 0;
        screenY = 0;
        var hwnd = NativeButton.GameWindow;
        if (hwnd == IntPtr.Zero)
        {
            hwnd = GetForegroundWindow();
        }

        if (hwnd == IntPtr.Zero || !GetClientRect(hwnd, out var rect) || rect.Width <= 0 || rect.Height <= 0)
        {
            return false;
        }

        var origin = new Point();
        if (!ClientToScreen(hwnd, ref origin))
        {
            return false;
        }

        var scaledX = screenWidth > 0 ? clientX * rect.Width / screenWidth : clientX;
        var scaledY = screenHeight > 0 ? clientY * rect.Height / screenHeight : clientY;
        screenX = origin.X + scaledX;
        screenY = origin.Y + scaledY;
        if (scaledX < 0 || scaledY < 0 || scaledX > rect.Width || scaledY > rect.Height)
        {
            Plugin.Log.LogWarning($"Click point {screenX},{screenY} is outside the Football Manager window.");
            return false;
        }

        return true;
    }

    public static void MoveTo(int screenX, int screenY)
    {
        SetCursorPos(screenX, screenY);
    }

    public static void LeftClick(int screenX, int screenY)
    {
        Click(screenX, screenY, MouseeventfLeftdown, MouseeventfLeftup);
    }

    public static void RightClick(int screenX, int screenY)
    {
        Click(screenX, screenY, MouseeventfRightdown, MouseeventfRightup);
    }

    private static void Click(int screenX, int screenY, uint down, uint up)
    {
        SetCursorPos(screenX, screenY);
        System.Threading.Thread.Sleep(40);
        mouse_event(down, 0, 0, 0, UIntPtr.Zero);
        System.Threading.Thread.Sleep(40);
        mouse_event(up, 0, 0, 0, UIntPtr.Zero);
    }

    public static bool TryWindowCenter(out int screenX, out int screenY)
    {
        screenX = 0;
        screenY = 0;
        var hwnd = NativeButton.GameWindow;
        if (hwnd == IntPtr.Zero)
        {
            hwnd = GetForegroundWindow();
        }

        if (hwnd == IntPtr.Zero || !GetClientRect(hwnd, out var rect) || rect.Width <= 0 || rect.Height <= 0)
        {
            return false;
        }

        var center = new Point { X = rect.Width / 2, Y = rect.Height / 2 };
        if (!ClientToScreen(hwnd, ref center))
        {
            return false;
        }

        screenX = center.X;
        screenY = center.Y;
        return true;
    }

    public static void Scroll(int screenX, int screenY, int wheelDelta)
    {
        SetCursorPos(screenX, screenY);
        System.Threading.Thread.Sleep(80);
        SendWheel(wheelDelta);
    }

    public static bool ScrollWindowCenter(int notches)
    {
        if (!TryWindowCenter(out var x, out var y) || !IsGameForeground())
        {
            return false;
        }

        if (notches == 0)
        {
            notches = -4;
        }

        var direction = notches < 0 ? -1 : 1;
        var count = Math.Abs(notches);
        Plugin.Log.LogInfo($"Clicking the screen center {x},{y}, then scrolling {count} wheel notch(es).");
        LeftClick(x, y);
        System.Threading.Thread.Sleep(160);
        SetCursorPos(x, y);
        System.Threading.Thread.Sleep(80);
        for (var i = 0; i < count; i++)
        {
            SendWheel(direction * 120);
            System.Threading.Thread.Sleep(40);
        }

        return true;
    }

    private static void SendWheel(int wheelDelta)
    {
        // The same mouse path already used for clicks on this game.
        mouse_event(MouseeventfWheel, 0, 0, unchecked((uint)wheelDelta), UIntPtr.Zero);
    }

    public static void PressEscape()
    {
        keybd_event(VkEscape, 0, 0, UIntPtr.Zero);
        keybd_event(VkEscape, 0, KeyeventfKeyup, UIntPtr.Zero);
    }

    public static bool IsKeyDown(int virtualKey)
    {
        return (GetAsyncKeyState(virtualKey) & 0x8000) != 0;
    }
}
