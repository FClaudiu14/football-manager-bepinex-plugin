using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace Fm27LeagueTeamReports;

internal static class ProgressPanel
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
    private const uint WsExTransparent = 0x00000020;
    private const uint WmPaint = 0x000F;
    private const uint WmEraseBkgnd = 0x0014;
    private const uint WmMouseWheel = 0x020A;
    private const int VkPrior = 0x21;
    private const int VkNext = 0x22;
    private const int GwlExStyle = -20;
    private const string ClassName = "Fm27TeamReportsPanel";

    private static readonly WndProc WindowCallback = OnWindowMessage;
    private static IntPtr _panel;
    private static IntPtr _gameWindow;
    private static bool _classRegistered;
    private static bool _wasDown;
    private static bool _visible;
    private static bool _clickThrough;
    private static int _scroll;
    private static int _maxScroll;
    private static int _contentHeight;
    private static int _viewTop = 150;
    private static int _viewBottom;
    private static bool _draggingThumb;
    private static int _dragGrab;
    private static Rect _scrollTrack;
    private static Rect _scrollThumb;
    private static string _paintKey = "";
    private static Rect _panelRect;

    public static bool IsOpen => _visible;

    public static void Show()
    {
        _visible = true;
        _scroll = 0;
    }

    public static void Hide()
    {
        _visible = false;
        if (_panel != IntPtr.Zero)
        {
            ShowWindow(_panel, SwHide);
        }
    }

    public static void Sync(bool gameVisible)
    {
        if (!_visible || !gameVisible)
        {
            if (_panel != IntPtr.Zero)
            {
                ShowWindow(_panel, SwHide);
            }

            return;
        }

        var game = FindGameWindow();
        if (game == IntPtr.Zero || !GetClientRect(game, out var client))
        {
            return;
        }

        var origin = new Point();
        if (!ClientToScreen(game, ref origin))
        {
            return;
        }

        EnsurePanel(game);
        if (_panel == IntPtr.Zero)
        {
            return;
        }

        var clientWidth = client.Right - client.Left;
        var clientHeight = client.Bottom - client.Top;
        var width = Math.Max(980, clientWidth * 2002 / 2560);
        var height = Math.Max(680, clientHeight * 1082 / 1440);
        width = Math.Min(width, clientWidth - 48);
        height = Math.Min(height, clientHeight - 48);
        var x = origin.X + Math.Max(16, (clientWidth - width) / 2);
        var y = origin.Y + Math.Max(48, clientHeight * 179 / 1440);
        if (y + height > origin.Y + clientHeight - 16)
        {
            y = origin.Y + Math.Max(16, clientHeight - height - 16);
        }

        _panelRect = new Rect { Left = x, Top = y, Right = x + width, Bottom = y + height };

        if (Plugin.Runner.IsReadingScouts || Plugin.Runner.IsRunning)
        {
            ShowWindow(_panel, SwHide);
            return;
        }

        SetClickThrough(false);
        SetWindowPos(_panel, new IntPtr(-1), x, y, width, height, SwpNoActivate | SwpShowWindow);
        SetWindowRgn(_panel, CreateRoundRectRgn(0, 0, width + 1, height + 1, 18, 18), true);
        ShowWindow(_panel, SwShowNoActivate);

        var key = BuildPaintKey();
        if (key != _paintKey || Plugin.Runner.IsRunning || Plugin.Runner.IsReadingScouts)
        {
            _paintKey = key;
            InvalidateRect(_panel, IntPtr.Zero, true);
        }

        PollScrollKeys();
        HandleClose();
        if (!_clickThrough)
        {
            HandleClick();
        }
        else
        {
            _wasDown = Win32.IsKeyDown(VkLButton);
        }
    }

    private static void SetClickThrough(bool clickThrough)
    {
        if (_panel == IntPtr.Zero || _clickThrough == clickThrough)
        {
            return;
        }

        var style = GetWindowLong(_panel, GwlExStyle);
        if (clickThrough)
        {
            style |= unchecked((int)WsExTransparent);
        }
        else
        {
            style &= ~unchecked((int)WsExTransparent);
        }

        SetWindowLong(_panel, GwlExStyle, style);
        _clickThrough = clickThrough;
    }

    private static string BuildPaintKey()
    {
        var builder = new StringBuilder();
        builder.Append(Plugin.Runner.Status).Append('|').Append(Plugin.Runner.ChosenScout).Append('|').Append(_scroll);
        foreach (var scout in Plugin.Runner.Scouts)
        {
            builder.Append(scout.Name).Append(':').Append(scout.Jca).Append('/').Append(scout.Jpa).Append(',');
        }

        foreach (var club in Plugin.Runner.Clubs)
        {
            builder.Append(club.Name).Append(':').Append(club.Done).Append('/').Append(club.Squads.Count).Append(';');
        }

        return builder.ToString();
    }

    private static void HandleClose()
    {
        var down = Win32.IsKeyDown(VkLButton);
        if (!down || _wasDown || !GetCursorPos(out var cursor))
        {
            return;
        }

        if (cursor.X < _panelRect.Left || cursor.X > _panelRect.Right || cursor.Y < _panelRect.Top || cursor.Y > _panelRect.Bottom)
        {
            return;
        }

        var localX = cursor.X - _panelRect.Left;
        var localY = cursor.Y - _panelRect.Top;
        var width = _panelRect.Right - _panelRect.Left;
        var height = _panelRect.Bottom - _panelRect.Top;
        if ((localX >= width - 46 && localX <= width - 14 && localY >= 12 && localY <= 44) ||
            (localY >= height - 58 && localY <= height - 22 && localX >= width - 250 && localX <= width - 160))
        {
            Plugin.ClosePanel();
            _wasDown = true;
        }
    }

    private static void HandleClick()
    {
        var down = Win32.IsKeyDown(VkLButton);
        if (down && !_wasDown && GetCursorPos(out var cursor) &&
            cursor.X >= _panelRect.Left && cursor.X <= _panelRect.Right &&
            cursor.Y >= _panelRect.Top && cursor.Y <= _panelRect.Bottom)
        {
            var localX = cursor.X - _panelRect.Left;
            var localY = cursor.Y - _panelRect.Top;
            var width = _panelRect.Right - _panelRect.Left;
            var height = _panelRect.Bottom - _panelRect.Top;

            if (localY >= height - 58 && localY <= height - 22 && localX >= width - 150 && localX <= width - 28)
            {
                Plugin.StartFromPanel();
            }
            else if (localY >= height - 58 && localY <= height - 22 && localX >= width - 420 && localX <= width - 260)
            {
                Plugin.ResetProgressFromPanel();
            }
            else if (localX >= width - 430 && localX <= width - 250 && localY >= 84 && localY <= 112)
            {
                Plugin.RefreshScoutsFromPanel();
            }
            else if (HitScrollBar(localX, localY))
            {
                BeginScrollDrag(localY);
            }
            else
            {
                TryPickScout(localX, localY, width);
            }
        }

        if (_draggingThumb)
        {
            if (down && GetCursorPos(out var dragCursor))
            {
                DragScroll(dragCursor.Y - _panelRect.Top);
            }
            else
            {
                _draggingThumb = false;
            }
        }

        _wasDown = down;
    }

    private static void TryPickScout(int localX, int localY, int width)
    {
        if (Plugin.Runner.IsRunning || Plugin.Runner.Scouts.Count == 0)
        {
            return;
        }

        var scoutLeft = width - 430;
        if (localX < scoutLeft || localY < 146)
        {
            return;
        }

        var index = (localY - 146) / PanelLayout.ScoutRowHeight;
        if (index >= 0 && index < Plugin.Runner.Scouts.Count)
        {
            Plugin.Runner.ChooseScout(Plugin.Runner.Scouts[index].Name);
            _paintKey = "";
        }
    }

    private static void EnsurePanel(IntPtr game)
    {
        if (_panel != IntPtr.Zero && IsWindow(_panel) && _gameWindow == game)
        {
            return;
        }

        if (_panel != IntPtr.Zero)
        {
            DestroyWindow(_panel);
            _panel = IntPtr.Zero;
        }

        RegisterPanelClass();
        _gameWindow = game;
        _panel = CreateWindowEx(
            WsExTopmost | WsExToolwindow | WsExNoActivate,
            ClassName,
            "Team Reports",
            WsPopup | WsVisible,
            0,
            0,
            1000,
            680,
            game,
            IntPtr.Zero,
            GetModuleHandle(null),
            IntPtr.Zero);
    }

    private static void RegisterPanelClass()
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
        RegisterClassEx(ref wndClass);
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
            Paint(hwnd);
            return IntPtr.Zero;
        }

        if (message == WmMouseWheel)
        {
            var delta = (short)((wParam.ToInt64() >> 16) & 0xFFFF);
            NudgeScroll(delta > 0 ? -96 : 96);
            return IntPtr.Zero;
        }

        return DefWindowProc(hwnd, message, wParam, lParam);
    }

    private static void PollScrollKeys()
    {
        if (Win32.IsKeyDown(VkPrior))
        {
            NudgeScroll(-96);
        }
        else if (Win32.IsKeyDown(VkNext))
        {
            NudgeScroll(96);
        }
    }

    private static void NudgeScroll(int delta)
    {
        var next = Math.Max(0, _scroll + delta);
        if (next == _scroll)
        {
            return;
        }

        _scroll = next;
        _paintKey = "";
        if (_panel != IntPtr.Zero)
        {
            InvalidateRect(_panel, IntPtr.Zero, true);
        }
    }

    private static int ClubRowHeight(ClubPlan club, int baseHeight)
    {
        if (club.Squads.Count == 0)
        {
            return baseHeight;
        }

        return baseHeight + club.Squads.Count * 18;
    }

    private static void Paint(IntPtr hwnd)
    {
        var hdc = BeginPaint(hwnd, out var paint);
        if (hdc == IntPtr.Zero)
        {
            return;
        }

        try
        {
            GetClientRect(hwnd, out var rect);
            Fill(hdc, rect, 0x00181514);
            Frame(hdc, rect, 0x002F2B2A);

            var font = HeffemFonts.Text;
            var listFont = HeffemFonts.List;
            var titleFont = HeffemFonts.Title;
            var numberFont = HeffemFonts.Numbers;
            var oldFont = font != IntPtr.Zero ? SelectObject(hdc, titleFont != IntPtr.Zero ? titleFont : font) : IntPtr.Zero;
            SetBkMode(hdc, 1);
            SetTextColor(hdc, 0x00D8C71B);
            Draw(hdc, "TEAM REPORTS", 28, 12);
            if (HeffemFonts.Heading != IntPtr.Zero)
            {
                SelectObject(hdc, HeffemFonts.Heading);
            }

            SetTextColor(hdc, 0x00F4F4F4);
            Draw(hdc, "Pick a scout, then press Start", 28, 46);
            if (font != IntPtr.Zero)
            {
                SelectObject(hdc, font);
            }

            SetTextColor(hdc, 0x00C8C8C8);
            Draw(hdc, "The helper clicks the game screens, so the page changes stay visible.", 28, 74);
            SetTextColor(hdc, 0x00B0B0B0);
            Draw(hdc, Plugin.Runner.Status, 28, 96);

            var clubs = CopyClubs();
            var scouts = CopyScouts();
            var scoutLeft = rect.Right - 430;
            var viewTop = 150;
            var viewBottom = rect.Bottom - 78;
            _viewTop = viewTop;
            _viewBottom = viewBottom;
            var layout = PanelLayout.MeasureClubs(clubs.Count, Math.Max(1, viewBottom - viewTop));
            var columnWidth = Math.Max(240, (scoutLeft - 56) / Math.Max(1, layout.Columns));
            var contentHeight = 0;
            var rows = layout.Rows;
            for (var row = 0; row < rows; row++)
            {
                var rowHeight = layout.RowHeight;
                for (var column = 0; column < layout.Columns; column++)
                {
                    var index = row * layout.Columns + column;
                    if (index < clubs.Count)
                    {
                        rowHeight = Math.Max(rowHeight, ClubRowHeight(clubs[index], layout.RowHeight));
                    }
                }

                contentHeight += rowHeight;
            }

            SetTextColor(hdc, 0x00D8C71B);
            Draw(hdc, "CLUBS", 28, 122);
            if (clubs.Count == 0)
            {
                SetTextColor(hdc, 0x00B0B0B0);
                Draw(hdc, Plugin.Runner.IsReadingClubs ? "Reading the Stages table..." : "Club list is read after Start.", 28, 150);
            }

            var maxScroll = Math.Max(0, contentHeight - (viewBottom - viewTop));
            _contentHeight = contentHeight;
            _maxScroll = maxScroll;
            if (_scroll > maxScroll)
            {
                _scroll = maxScroll;
            }

            if (listFont != IntPtr.Zero)
            {
                SelectObject(hdc, listFont);
            }

            var clip = SaveDC(hdc);
            IntersectClipRect(hdc, 16, viewTop, scoutLeft - 36, viewBottom);
            var yCursor = viewTop - _scroll;
            for (var row = 0; row < rows; row++)
            {
                var rowHeight = layout.RowHeight;
                for (var column = 0; column < layout.Columns; column++)
                {
                    var index = row * layout.Columns + column;
                    if (index < clubs.Count)
                    {
                        rowHeight = Math.Max(rowHeight, ClubRowHeight(clubs[index], layout.RowHeight));
                    }
                }

                for (var column = 0; column < layout.Columns; column++)
                {
                    var index = row * layout.Columns + column;
                    if (index >= clubs.Count)
                    {
                        continue;
                    }

                    PaintClub(hdc, clubs[index], 28 + column * columnWidth, yCursor, viewTop, viewBottom, layout.RowHeight);
                }

                yCursor += rowHeight;
            }

            if (clip != 0)
            {
                RestoreDC(hdc, clip);
            }

            if (maxScroll > 0)
            {
                _scrollTrack = new Rect { Left = scoutLeft - 32, Top = viewTop, Right = scoutLeft - 16, Bottom = viewBottom };
                Fill(hdc, _scrollTrack, 0x00241C18);
                var thumbHeight = Math.Max(28, (viewBottom - viewTop) * (viewBottom - viewTop) / Math.Max(1, contentHeight));
                var thumbTop = viewTop + (maxScroll == 0 ? 0 : _scroll * (viewBottom - viewTop - thumbHeight) / maxScroll);
                _scrollThumb = new Rect { Left = _scrollTrack.Left, Top = thumbTop, Right = _scrollTrack.Right, Bottom = thumbTop + thumbHeight };
                Fill(hdc, _scrollThumb, 0x00D8C71B);
            }
            else
            {
                _scrollTrack = default;
                _scrollThumb = default;
            }

            if (font != IntPtr.Zero)
            {
                SelectObject(hdc, font);
            }

            var canRefresh = !Plugin.Runner.IsRunning && !Plugin.Runner.IsReadingScouts;
            DrawButton(hdc, scoutLeft, 84, scoutLeft + 170, 112, "Refresh scouts", canRefresh);

            SetTextColor(hdc, 0x00D8C71B);
            Draw(hdc, "SCOUT", scoutLeft, 118);
            Draw(hdc, "JCA", scoutLeft + PanelLayout.ScoutJcaOffset, 118);
            Draw(hdc, "JPA", scoutLeft + PanelLayout.ScoutJpaOffset, 118);
            var scoutY = 146;
            if (scouts.Count == 0)
            {
                SetTextColor(hdc, 0x00B0B0B0);
                Draw(hdc, Plugin.Runner.IsReadingScouts ? "Reading scouts..." : "Press Refresh scouts", scoutLeft, scoutY);
            }
            else
            {
                foreach (var scout in scouts)
                {
                    if (scoutY > viewBottom)
                    {
                        break;
                    }

                    var selected = TextRules.SameName(scout.Name, Plugin.Runner.ChosenScout);
                    var row = new Rect { Left = scoutLeft - 8, Top = scoutY - 4, Right = rect.Right - 24, Bottom = scoutY + PanelLayout.ScoutRowHeight - 6 };
                    Fill(hdc, row, selected ? 0x00D8C71B : 0x00292524);
                    SetTextColor(hdc, selected ? 0x00140F0C : 0x00E8E8E8);
                    if (listFont != IntPtr.Zero)
                    {
                        SelectObject(hdc, listFont);
                    }

                    Draw(hdc, PanelLayout.FitScoutName(scout.Name), scoutLeft, scoutY);
                    if (numberFont != IntPtr.Zero)
                    {
                        SelectObject(hdc, numberFont);
                    }

                    Draw(hdc, scout.Jca, scoutLeft + PanelLayout.ScoutJcaOffset, scoutY);
                    Draw(hdc, scout.Jpa, scoutLeft + PanelLayout.ScoutJpaOffset, scoutY);
                    scoutY += PanelLayout.ScoutRowHeight;
                }
            }

            var canStart = !Plugin.Runner.IsRunning && scouts.Count > 0 && !string.IsNullOrWhiteSpace(Plugin.Runner.ChosenScout);
            var canReset = !Plugin.Runner.IsRunning && !Plugin.Runner.IsReadingScouts;
            DrawButton(hdc, rect.Right - 150, rect.Bottom - 58, rect.Right - 28, rect.Bottom - 22, "Start", canStart);
            DrawButton(hdc, rect.Right - 250, rect.Bottom - 58, rect.Right - 160, rect.Bottom - 22, "Close", true);
            DrawButton(hdc, rect.Right - 420, rect.Bottom - 58, rect.Right - 260, rect.Bottom - 22, "Reset Progress", canReset);
            DrawButton(hdc, rect.Right - 46, 12, rect.Right - 14, 44, "X", true);
            if (oldFont != IntPtr.Zero)
            {
                SelectObject(hdc, oldFont);
            }
        }
        finally
        {
            EndPaint(hwnd, ref paint);
        }
    }

    private static void PaintClub(IntPtr hdc, ClubPlan club, int x, int y, int viewTop, int viewBottom, int rowHeight)
    {
        if (y + ClubRowHeight(club, rowHeight) < viewTop || y > viewBottom)
        {
            return;
        }

        var total = club.Squads.Count;
        SetTextColor(hdc, club.Skipped ? 0x00888888 : 0x00E8E8E8);
        var label = club.Skipped
            ? club.Name + "    skipped, your club"
            : club.Name + "    " + club.Done + "/" + total;
        Draw(hdc, label, x, y);
        if (club.Squads.Count == 0)
        {
            return;
        }

        for (var i = 0; i < club.Squads.Count; i++)
        {
            SetTextColor(hdc, i < club.Done ? 0x00D8C71B : 0x00C8C8C8);
            Draw(hdc, club.Squads[i], x + 16, y + 18 + i * 18);
        }
    }

    private static List<ClubPlan> CopyClubs()
    {
        return new List<ClubPlan>(Plugin.Runner.Clubs);
    }

    private static List<ScoutRow> CopyScouts()
    {
        return new List<ScoutRow>(Plugin.Runner.Scouts);
    }

    private static void DrawButton(IntPtr hdc, int left, int top, int right, int bottom, string text, bool enabled)
    {
        var rect = new Rect { Left = left, Top = top, Right = right, Bottom = bottom };
        Fill(hdc, rect, enabled ? 0x00D8C71B : 0x00292524);
        SetTextColor(hdc, enabled ? 0x00140F0C : 0x00888888);
        if (HeffemFonts.Button != IntPtr.Zero)
        {
            SelectObject(hdc, HeffemFonts.Button);
        }

        Draw(hdc, text, left + 16, top + 7);
    }

    private static bool HitScrollBar(int localX, int localY)
    {
        return _maxScroll > 0 &&
               localX >= _scrollTrack.Left - 4 && localX <= _scrollTrack.Right + 4 &&
               localY >= _scrollTrack.Top && localY <= _scrollTrack.Bottom;
    }

    private static void BeginScrollDrag(int localY)
    {
        if (localY >= _scrollThumb.Top && localY <= _scrollThumb.Bottom)
        {
            _draggingThumb = true;
            _dragGrab = localY - _scrollThumb.Top;
            return;
        }

        NudgeScroll(localY < _scrollThumb.Top ? -180 : 180);
    }

    private static void DragScroll(int localY)
    {
        var trackHeight = Math.Max(1, _scrollTrack.Bottom - _scrollTrack.Top);
        var thumbHeight = Math.Max(1, _scrollThumb.Bottom - _scrollThumb.Top);
        var travel = Math.Max(1, trackHeight - thumbHeight);
        var thumbTop = Math.Max(_scrollTrack.Top, Math.Min(_scrollTrack.Bottom - thumbHeight, localY - _dragGrab));
        var next = _maxScroll == 0 ? 0 : (thumbTop - _scrollTrack.Top) * _maxScroll / travel;
        if (next == _scroll)
        {
            return;
        }

        _scroll = next;
        _paintKey = "";
        if (_panel != IntPtr.Zero)
        {
            InvalidateRect(_panel, IntPtr.Zero, true);
        }
    }

    private static void Fill(IntPtr hdc, Rect rect, int color)
    {
        var brush = CreateSolidBrush(color);
        FillRect(hdc, ref rect, brush);
        DeleteObject(brush);
    }

    private static void Frame(IntPtr hdc, Rect rect, int color)
    {
        var pen = CreatePen(0, 2, color);
        var old = SelectObject(hdc, pen);
        var oldBrush = SelectObject(hdc, GetStockObject(5));
        Rectangle(hdc, rect.Left, rect.Top, rect.Right, rect.Bottom);
        SelectObject(hdc, old);
        SelectObject(hdc, oldBrush);
        DeleteObject(pen);
    }

    private static void Draw(IntPtr hdc, string text, int x, int y)
    {
        TextOut(hdc, x, y, text, text.Length);
    }

    private static IntPtr FindGameWindow()
    {
        return NativeButton.GameWindow;
    }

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
    private static extern bool IsWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool GetClientRect(IntPtr hWnd, out Rect lpRect);

    [DllImport("user32.dll")]
    private static extern bool ClientToScreen(IntPtr hWnd, ref Point lpPoint);

    [DllImport("user32.dll")]
    private static extern bool GetCursorPos(out Point lpPoint);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr CreateWindowEx(uint dwExStyle, string lpClassName, string lpWindowName, uint dwStyle, int x, int y, int nWidth, int nHeight, IntPtr hWndParent, IntPtr hMenu, IntPtr hInstance, IntPtr lpParam);

    [DllImport("user32.dll")]
    private static extern bool DestroyWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int x, int y, int cx, int cy, uint uFlags);

    [DllImport("user32.dll")]
    private static extern int SetWindowRgn(IntPtr hWnd, IntPtr hRgn, bool bRedraw);

    [DllImport("gdi32.dll")]
    private static extern IntPtr CreateRoundRectRgn(int left, int top, int right, int bottom, int widthEllipse, int heightEllipse);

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

    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
    private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongW")]
    private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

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
    private static extern int SaveDC(IntPtr hdc);

    [DllImport("gdi32.dll")]
    private static extern bool RestoreDC(IntPtr hdc, int saved);

    [DllImport("gdi32.dll")]
    private static extern int IntersectClipRect(IntPtr hdc, int left, int top, int right, int bottom);

    [DllImport("gdi32.dll")]
    private static extern int SetBkMode(IntPtr hdc, int mode);

    [DllImport("gdi32.dll")]
    private static extern int SetTextColor(IntPtr hdc, int color);

    [DllImport("gdi32.dll", CharSet = CharSet.Unicode)]
    private static extern bool TextOut(IntPtr hdc, int x, int y, string lpString, int c);

    [DllImport("gdi32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr CreateFont(int height, int width, int escapement, int orientation, int weight, uint italic, uint underline, uint strikeOut, uint charSet, uint outputPrecision, uint clipPrecision, uint quality, uint pitchAndFamily, string face);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr GetModuleHandle(string? lpModuleName);
}
