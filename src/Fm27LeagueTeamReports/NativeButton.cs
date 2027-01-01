using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Fm27LeagueTeamReports;

internal static class NativeButton
{
    private const int SwHide = 0;
    private const int SwShowNoActivate = 4;
    private const uint SwpNoActivate = 0x0010;
    private const uint SwpShowWindow = 0x0040;
    private const int VkLButton = 0x01;
    private const uint WsPopup = 0x80000000;
    private const uint WsVisible = 0x10000000;
    private const uint WsExTopmost = 0x00000008;
    private const uint WsExToolwindow = 0x00000080;
    private const uint WsExNoActivate = 0x08000000;
    private const uint WmPaint = 0x000F;
    private const uint WmEraseBkgnd = 0x0014;
    private const int ButtonSize = 28;
    private const string ClassName = "Fm27TeamReportsIcon";

    private static readonly EnumWindowsProc EnumCallback = OnEnumWindow;
    private static readonly WndProc WindowCallback = OnWindowMessage;
    private static IntPtr _button;
    private static IntPtr _gameWindow;
    internal static IntPtr GameWindow => _gameWindow != IntPtr.Zero ? _gameWindow : _bestWindow;
    private static IntPtr _bestWindow;
    private static int _bestArea;
    private static bool _wasDown;
    private static bool _logged;
    private static bool _loggedFailure;
    private static bool _running;
    private static bool _classRegistered;
    private static IntPtr _status;
    private static string _statusText = "";
    private static string _lastHidden = "";

    public static void Sync(bool visible, bool running, string status)
    {
        try
        {
            if (!visible && !running)
            {
                Hide();
                LogHidden("league page is not open");
                return;
            }

            var game = FindGameWindow();
            if (game == IntPtr.Zero || !IsWindowVisible(game) || IsIconic(game))
            {
                Hide();
                LogHidden("Football Manager is not the active window");
                return;
            }

            if (!GetClientRect(game, out var client) || client.Right - client.Left < 200 || client.Bottom - client.Top < 120)
            {
                Hide();
                return;
            }

            var origin = new Point();
            if (!ClientToScreen(game, ref origin))
            {
                Hide();
                return;
            }

            EnsureButton(game);
            if (_button == IntPtr.Zero)
            {
                return;
            }

            if (_running != running)
            {
                _running = running;
                InvalidateRect(_button, IntPtr.Zero, true);
            }

            var width = client.Right - client.Left;
            var x = origin.X + Math.Max(18, (int)Math.Round(width * 0.716));
            var y = origin.Y + 12;
            var searchLeft = FindSearchLeft(width);
            if (searchLeft > x - origin.X + ButtonSize)
            {
                // The search icon sits just right of the gear. Keep this icon on the gear's right.
                x = origin.X + Math.Max(18, searchLeft - ButtonSize - 6);
            }
            SetWindowPos(_button, new IntPtr(-1), x, y, ButtonSize, ButtonSize, SwpNoActivate | SwpShowWindow);
            ShowWindow(_button, SwShowNoActivate);
            HandleClick(x, y, ButtonSize, ButtonSize);
            SyncStatus(game, x, y, status, false);

            if (!_logged)
            {
                _logged = true;
                Plugin.Log.LogInfo("Get Team Reports icon is in the top bar of the league page.");
            }
        }
        catch (Exception ex)
        {
            if (!_loggedFailure)
            {
                _loggedFailure = true;
                Plugin.Log.LogWarning("Could not show the Get Team Reports icon: " + ex.Message);
            }
        }
    }

    public static void Hide()
    {
        if (_button != IntPtr.Zero)
        {
            ShowWindow(_button, SwHide);
        }

        if (_status != IntPtr.Zero)
        {
            ShowWindow(_status, SwHide);
        }
    }

    private static void LogHidden(string reason)
    {
        if (reason == _lastHidden)
        {
            return;
        }

        _lastHidden = reason;
        Plugin.Log.LogInfo("Get Team Reports icon hidden: " + reason);
    }

    private static void SyncStatus(IntPtr game, int iconX, int iconY, string status, bool visible)
    {
        if (!visible || string.IsNullOrWhiteSpace(status))
        {
            if (_status != IntPtr.Zero)
            {
                ShowWindow(_status, SwHide);
            }

            return;
        }

        var statusWidth = 280;
        var statusX = Math.Max(8, iconX - statusWidth - 8);
        var statusY = iconY + 3;
        if (_status == IntPtr.Zero || !IsWindow(_status))
        {
            _status = CreateWindowEx(
                WsExTopmost | WsExToolwindow | WsExNoActivate,
                "STATIC",
                status,
                WsPopup | WsVisible,
                statusX,
                statusY,
                statusWidth,
                22,
                game,
                IntPtr.Zero,
                IntPtr.Zero,
                IntPtr.Zero);
        }

        if (_status == IntPtr.Zero)
        {
            return;
        }

        if (_statusText != status)
        {
            SetWindowText(_status, status);
            _statusText = status;
        }

        SetWindowPos(_status, new IntPtr(-1), statusX, statusY, statusWidth, 22, SwpNoActivate | SwpShowWindow);
        ShowWindow(_status, SwShowNoActivate);
    }

    private static void EnsureButton(IntPtr game)
    {
        if (_button != IntPtr.Zero && IsWindow(_button) && _gameWindow == game)
        {
            return;
        }

        if (_button != IntPtr.Zero)
        {
            DestroyWindow(_button);
            _button = IntPtr.Zero;
        }

        RegisterIconClass();
        _gameWindow = game;
        _button = CreateWindowEx(
            WsExTopmost | WsExToolwindow | WsExNoActivate,
            ClassName,
            "Get Team Reports",
            WsPopup | WsVisible,
            0,
            0,
            ButtonSize,
            ButtonSize,
            game,
            IntPtr.Zero,
            GetModuleHandle(null),
            IntPtr.Zero);

        if (_button == IntPtr.Zero)
        {
            Plugin.Log.LogWarning("Windows could not create the Get Team Reports icon.");
        }
    }

    private static void RegisterIconClass()
    {
        if (_classRegistered)
        {
            return;
        }

        var wndClass = new WndClassEx
        {
            cbSize = (uint)Marshal.SizeOf<WndClassEx>(),
            lpfnWndProc = Marshal.GetFunctionPointerForDelegate(WindowCallback),
            hInstance = GetModuleHandle(null),
            hbrBackground = IntPtr.Zero,
            lpszClassName = ClassName
        };

        if (RegisterClassEx(ref wndClass) == 0 && Marshal.GetLastWin32Error() != 1410)
        {
            Plugin.Log.LogWarning("Windows could not register the Get Team Reports icon.");
            return;
        }

        _classRegistered = true;
    }

    private static IntPtr OnWindowMessage(IntPtr hwnd, uint message, IntPtr wParam, IntPtr lParam)
    {
        if (message == WmEraseBkgnd)
        {
            return new IntPtr(1);
        }

        if (message == WmPaint)
        {
            PaintIcon(hwnd);
            return IntPtr.Zero;
        }

        return DefWindowProc(hwnd, message, wParam, lParam);
    }

    private static void PaintIcon(IntPtr hwnd)
    {
        var hdc = BeginPaint(hwnd, out var paint);
        if (hdc == IntPtr.Zero)
        {
            return;
        }

        try
        {
            GetClientRect(hwnd, out var rect);
            var background = CreateSolidBrush(0x00181412);
            FillRect(hdc, ref rect, background);
            DeleteObject(background);

            var frame = CreatePen(0, 1, _running ? 0x0020C8E0 : 0x00D0C8C0);
            var oldPen = SelectObject(hdc, frame);
            var oldBrush = SelectObject(hdc, GetStockObject(5));
            Rectangle(hdc, 1, 1, 27, 27);
            SelectObject(hdc, oldPen);
            DeleteObject(frame);

            var ink = CreatePen(0, 2, 0x00F4F0EC);
            SelectObject(hdc, ink);
            if (_running)
            {
                Rectangle(hdc, 9, 9, 19, 19);
            }
            else
            {
                Rectangle(hdc, 8, 6, 20, 22);
                MoveToEx(hdc, 11, 11, IntPtr.Zero);
                LineTo(hdc, 17, 11);
                MoveToEx(hdc, 11, 15, IntPtr.Zero);
                LineTo(hdc, 17, 15);
                MoveToEx(hdc, 11, 19, IntPtr.Zero);
                LineTo(hdc, 15, 19);
            }

            SelectObject(hdc, oldPen);
            SelectObject(hdc, oldBrush);
            DeleteObject(ink);
        }
        finally
        {
            EndPaint(hwnd, ref paint);
        }
    }

    private static int FindSearchLeft(int clientWidth)
    {
        try
        {
            var search = UiScan.FindTopBarSearch();
            if (search == null || Screen.width <= 0)
            {
                return 0;
            }

            return (int)Math.Round(search.Bound.x * clientWidth / (double)Screen.width);
        }
        catch (Exception)
        {
            return 0;
        }
    }

    private static void HandleClick(int x, int y, int width, int height)
    {
        var down = Win32.IsKeyDown(VkLButton);
        if (down && !_wasDown && GetCursorPos(out var cursor) &&
            cursor.X >= x && cursor.X <= x + width &&
            cursor.Y >= y && cursor.Y <= y + height)
        {
            Plugin.TogglePanel();
        }

        _wasDown = down;
    }

    private static IntPtr FindGameWindow()
    {
        _bestWindow = IntPtr.Zero;
        _bestArea = 0;
        EnumWindows(EnumCallback, IntPtr.Zero);
        return _bestWindow;
    }

    private static bool OnEnumWindow(IntPtr hwnd, IntPtr lParam)
    {
        GetWindowThreadProcessId(hwnd, out var pid);
        if (pid != (uint)Environment.ProcessId || !IsWindowVisible(hwnd) || IsIconic(hwnd))
        {
            return true;
        }

        if (!GetWindowRect(hwnd, out var rect))
        {
            return true;
        }

        var area = Math.Max(0, rect.Right - rect.Left) * Math.Max(0, rect.Bottom - rect.Top);
        if (area > _bestArea)
        {
            _bestArea = area;
            _bestWindow = hwnd;
        }

        return true;
    }

    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    private delegate IntPtr WndProc(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential)]
    private struct Rect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Point
    {
        public int X;
        public int Y;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct WndClassEx
    {
        public uint cbSize;
        public uint style;
        public IntPtr lpfnWndProc;
        public int cbClsExtra;
        public int cbWndExtra;
        public IntPtr hInstance;
        public IntPtr hIcon;
        public IntPtr hCursor;
        public IntPtr hbrBackground;
        public string? lpszMenuName;
        public string lpszClassName;
        public IntPtr hIconSm;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PaintStruct
    {
        public IntPtr hdc;
        public int fErase;
        public Rect rcPaint;
        public int fRestore;
        public int fIncUpdate;
        public int reserved1;
        public int reserved2;
        public int reserved3;
        public int reserved4;
        public int reserved5;
        public int reserved6;
        public int reserved7;
        public int reserved8;
    }

    [DllImport("user32.dll")]
    private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool IsIconic(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool IsWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr hWnd, out Rect lpRect);

    [DllImport("user32.dll")]
    private static extern bool GetClientRect(IntPtr hWnd, out Rect lpRect);

    [DllImport("user32.dll")]
    private static extern bool ClientToScreen(IntPtr hWnd, ref Point lpPoint);

    [DllImport("user32.dll")]
    private static extern bool GetCursorPos(out Point lpPoint);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr CreateWindowEx(
        uint dwExStyle,
        string lpClassName,
        string lpWindowName,
        uint dwStyle,
        int x,
        int y,
        int nWidth,
        int nHeight,
        IntPtr hWndParent,
        IntPtr hMenu,
        IntPtr hInstance,
        IntPtr lpParam);

    [DllImport("user32.dll")]
    private static extern bool DestroyWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int x, int y, int cx, int cy, uint uFlags);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool SetWindowText(IntPtr hWnd, string lpString);

    [DllImport("user32.dll", EntryPoint = "RegisterClassExW", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern ushort RegisterClassEx(ref WndClassEx lpwcx);

    [DllImport("user32.dll")]
    private static extern IntPtr DefWindowProc(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern IntPtr BeginPaint(IntPtr hWnd, out PaintStruct lpPaint);

    [DllImport("user32.dll")]
    private static extern bool EndPaint(IntPtr hWnd, ref PaintStruct lpPaint);

    [DllImport("user32.dll")]
    private static extern bool InvalidateRect(IntPtr hWnd, IntPtr lpRect, bool bErase);

    [DllImport("user32.dll")]
    private static extern int FillRect(IntPtr hDC, ref Rect lprc, IntPtr hbr);

    [DllImport("gdi32.dll")]
    private static extern IntPtr CreateSolidBrush(int color);

    [DllImport("gdi32.dll")]
    private static extern IntPtr CreatePen(int style, int width, int color);

    [DllImport("gdi32.dll")]
    private static extern IntPtr SelectObject(IntPtr hdc, IntPtr hgdiobj);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteObject(IntPtr ho);

    [DllImport("gdi32.dll")]
    private static extern IntPtr GetStockObject(int index);

    [DllImport("gdi32.dll")]
    private static extern bool Rectangle(IntPtr hdc, int left, int top, int right, int bottom);

    [DllImport("gdi32.dll")]
    private static extern bool MoveToEx(IntPtr hdc, int x, int y, IntPtr lpPoint);

    [DllImport("gdi32.dll")]
    private static extern bool LineTo(IntPtr hdc, int x, int y);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr GetModuleHandle(string? lpModuleName);
}
