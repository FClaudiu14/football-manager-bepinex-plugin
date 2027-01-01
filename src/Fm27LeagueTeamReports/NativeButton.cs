using System;
using System.Runtime.InteropServices;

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
    private const uint BsPushButton = 0x00000000;
    private const uint WsExTopmost = 0x00000008;
    private const uint WsExToolwindow = 0x00000080;
    private const uint WsExNoActivate = 0x08000000;

    private static readonly EnumWindowsProc EnumCallback = OnEnumWindow;
    private static IntPtr _button;
    private static IntPtr _gameWindow;
    private static IntPtr _bestWindow;
    private static int _bestArea;
    private static bool _wasDown;
    private static bool _logged;
    private static bool _loggedFailure;
    private static string _label = "";
    private static IntPtr _status;
    private static string _statusText = "";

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
            if (game == IntPtr.Zero || !IsWindowVisible(game) || IsIconic(game) || !Win32.IsGameForeground())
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

            var label = running ? "Stop Team Reports" : "Get Team Reports";
            if (_label != label)
            {
                SetWindowText(_button, label);
                _label = label;
            }

            var width = client.Right - client.Left;
            var buttonWidth = 168;
            var buttonHeight = 30;
            var x = origin.X + Math.Max(18, width - 960);
            var y = origin.Y + 14;
            SetWindowPos(_button, new IntPtr(-1), x, y, buttonWidth, buttonHeight, SwpNoActivate | SwpShowWindow);
            ShowWindow(_button, SwShowNoActivate);
            HandleClick(x, y, buttonWidth, buttonHeight);
            SyncStatus(game, origin, x, y + buttonHeight + 4, status, running || !string.IsNullOrWhiteSpace(status));

            if (!_logged)
            {
                _logged = true;
                Plugin.Log.LogInfo("Get Team Reports button is in the top bar of the league page.");
            }
        }
        catch (Exception ex)
        {
            if (!_loggedFailure)
            {
                _loggedFailure = true;
                Plugin.Log.LogWarning("Could not show the Get Team Reports button: " + ex.Message);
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

    private static string _lastHidden = "";

    private static void LogHidden(string reason)
    {
        if (reason == _lastHidden)
        {
            return;
        }

        _lastHidden = reason;
        Plugin.Log.LogInfo("Get Team Reports button hidden: " + reason);
    }

    private static void SyncStatus(IntPtr game, Point origin, int x, int y, string status, bool visible)
    {
        if (!visible || string.IsNullOrWhiteSpace(status))
        {
            if (_status != IntPtr.Zero)
            {
                ShowWindow(_status, SwHide);
            }

            return;
        }

        if (_status == IntPtr.Zero || !IsWindow(_status))
        {
            _status = CreateWindowEx(
                WsExTopmost | WsExToolwindow | WsExNoActivate,
                "STATIC",
                status,
                WsPopup | WsVisible,
                x,
                y,
                280,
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

        SetWindowPos(_status, new IntPtr(-1), x, y, 280, 22, SwpNoActivate | SwpShowWindow);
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

        _gameWindow = game;
        _button = CreateWindowEx(
            WsExTopmost | WsExToolwindow | WsExNoActivate,
            "BUTTON",
            "Get Team Reports",
            WsPopup | WsVisible | BsPushButton,
            0,
            0,
            190,
            36,
            game,
            IntPtr.Zero,
            IntPtr.Zero,
            IntPtr.Zero);

        if (_button == IntPtr.Zero)
        {
            Plugin.Log.LogWarning("Windows could not create the Get Team Reports button.");
        }
    }

    private static void HandleClick(int x, int y, int width, int height)
    {
        var down = Win32.IsKeyDown(VkLButton);
        if (down && !_wasDown && GetCursorPos(out var cursor) &&
            cursor.X >= x && cursor.X <= x + width &&
            cursor.Y >= y && cursor.Y <= y + height)
        {
            Plugin.ToggleRun();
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

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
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
}
