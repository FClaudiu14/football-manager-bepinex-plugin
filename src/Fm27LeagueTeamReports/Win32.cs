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

    public static bool TryMeasureCapitalHeight(int screenX, int screenY, int width, int height, out int capitalHeight)
    {
        capitalHeight = 0;
        if (width < 4 || height < 4 || width > 200 || height > 80)
        {
            return false;
        }

        var hdc = GetDC(IntPtr.Zero);
        if (hdc == IntPtr.Zero)
        {
            return false;
        }

        var memory = IntPtr.Zero;
        var bitmap = IntPtr.Zero;
        var oldBitmap = IntPtr.Zero;
        try
        {
            memory = CreateCompatibleDC(hdc);
            if (memory == IntPtr.Zero)
            {
                return false;
            }

            bitmap = CreateCompatibleBitmap(hdc, width, height);
            if (bitmap == IntPtr.Zero)
            {
                return false;
            }

            oldBitmap = SelectObject(memory, bitmap);
            if (!BitBlt(memory, 0, 0, width, height, hdc, screenX, screenY, 0x00CC0020))
            {
                return false;
            }

            var background = GetPixel(memory, 0, 0);
            if (background < 0)
            {
                background = GetPixel(memory, width - 1, height - 1);
            }

            var strongest = 0;
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var pixel = GetPixel(memory, x, y);
                    if (pixel < 0)
                    {
                        continue;
                    }

                    var contrast = MenuInk.Contrast(pixel, background);
                    if (contrast > strongest)
                    {
                        strongest = contrast;
                    }
                }
            }

            var first = -1;
            var last = -1;
            for (var y = 0; y < height; y++)
            {
                var ink = false;
                for (var x = 0; x < width; x++)
                {
                    var pixel = GetPixel(memory, x, y);
                    if (pixel < 0)
                    {
                        continue;
                    }

                    if (MenuInk.IsSolid(MenuInk.Contrast(pixel, background), strongest))
                    {
                        ink = true;
                        break;
                    }
                }

                if (!ink)
                {
                    continue;
                }

                if (first < 0)
                {
                    first = y;
                }

                last = y;
            }

            if (first < 0)
            {
                return false;
            }

            capitalHeight = last - first + 1;
            return capitalHeight >= 8;
        }
        catch (Exception)
        {
            return false;
        }
        finally
        {
            if (oldBitmap != IntPtr.Zero)
            {
                SelectObject(memory, oldBitmap);
            }

            if (bitmap != IntPtr.Zero)
            {
                DeleteObject(bitmap);
            }

            if (memory != IntPtr.Zero)
            {
                DeleteDC(memory);
            }

            ReleaseDC(IntPtr.Zero, hdc);
        }
    }

    public static bool TryReadPixel(int screenX, int screenY, out int color)
    {
        color = 0;
        var hdc = GetDC(IntPtr.Zero);
        if (hdc == IntPtr.Zero)
        {
            return false;
        }

        try
        {
            var pixel = GetPixel(hdc, screenX, screenY);
            if (pixel < 0)
            {
                return false;
            }

            color = pixel;
            return true;
        }
        finally
        {
            ReleaseDC(IntPtr.Zero, hdc);
        }
    }

    [DllImport("user32.dll")]
    private static extern IntPtr GetDC(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

    [DllImport("gdi32.dll")]
    private static extern IntPtr CreateCompatibleDC(IntPtr hdc);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteDC(IntPtr hdc);

    [DllImport("gdi32.dll")]
    private static extern IntPtr CreateCompatibleBitmap(IntPtr hdc, int width, int height);

    [DllImport("gdi32.dll")]
    private static extern IntPtr SelectObject(IntPtr hdc, IntPtr hgdiobj);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteObject(IntPtr ho);

    [DllImport("gdi32.dll")]
    private static extern bool BitBlt(IntPtr hdcDest, int xDest, int yDest, int width, int height, IntPtr hdcSrc, int xSrc, int ySrc, int rop);

    [DllImport("gdi32.dll")]
    private static extern int GetPixel(IntPtr hdc, int x, int y);
}
