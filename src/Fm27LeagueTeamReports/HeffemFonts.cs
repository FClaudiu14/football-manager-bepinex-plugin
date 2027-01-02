using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;

namespace Fm27LeagueTeamReports;

internal static class HeffemFonts
{
    private const uint FrPrivate = 0x10;
    private static bool _loaded;
    private static IntPtr _text;
    private static IntPtr _title;
    private static IntPtr _numbers;

    public static IntPtr Text => Ensure(ref _text, 18, 500, "Heffem Text");
    public static IntPtr Title => Ensure(ref _title, 28, 700, "Heffem Title");
    public static IntPtr Numbers => Ensure(ref _numbers, 20, 600, "Heffem Numbers");
    public static IntPtr List => Ensure(ref _list, 20, 500, "Heffem Text");
    public static IntPtr Button => Ensure(ref _button, 18, 700, "Heffem Text");
    public static IntPtr TopMenu => TopMenuForCapitalHeight(15);

    public static IntPtr TopMenuForCapitalHeight(int capitalHeight)
    {
        var size = MenuFont.SizeForCapitalHeight(Math.Max(8, capitalHeight), MeasureCapitalHeight);
        return TopMenuFor(size);
    }

    public static IntPtr TopMenuFor(int height)
    {
        var size = Math.Max(8, height);
        if (_topMenu != IntPtr.Zero && _topMenuHeight == size)
        {
            return _topMenu;
        }

        Load();
        if (_topMenu != IntPtr.Zero)
        {
            DeleteObject(_topMenu);
        }

        _topMenuHeight = size;
        _topMenu = CreateFont(-size, 0, 0, 0, 700, 0, 0, 0, 1, 0, 0, 3, 0, Face("Heffem Title"));
        return _topMenu;
    }

    public static int MeasureCapitalHeight(int fontSize)
    {
        var size = Math.Max(8, fontSize);
        Load();
        var hdc = GetDC(IntPtr.Zero);
        if (hdc == IntPtr.Zero)
        {
            return 0;
        }

        var memory = IntPtr.Zero;
        var bitmap = IntPtr.Zero;
        var font = IntPtr.Zero;
        var oldBitmap = IntPtr.Zero;
        var oldFont = IntPtr.Zero;
        try
        {
            memory = CreateCompatibleDC(hdc);
            if (memory == IntPtr.Zero)
            {
                return 0;
            }

            const int width = 64;
            const int height = 48;
            bitmap = CreateCompatibleBitmap(hdc, width, height);
            if (bitmap == IntPtr.Zero)
            {
                return 0;
            }

            oldBitmap = SelectObject(memory, bitmap);
            font = CreateFont(-size, 0, 0, 0, 700, 0, 0, 0, 1, 0, 0, 3, 0, Face("Heffem Title"));
            oldFont = SelectObject(memory, font);
            var background = CreateSolidBrush(0x00201810);
            var rect = new Rect { Left = 0, Top = 0, Right = width, Bottom = height };
            FillRect(memory, ref rect, background);
            DeleteObject(background);
            SetBkMode(memory, 1);
            SetTextColor(memory, 0x00CCC8C6);
            DrawText(memory, "GTR", -1, ref rect, 0x00000004 | 0x00000020);
            return MeasureInkHeight(memory, width, height, 0x00201810);
        }
        catch (Exception)
        {
            return 0;
        }
        finally
        {
            if (oldFont != IntPtr.Zero)
            {
                SelectObject(memory, oldFont);
            }

            if (font != IntPtr.Zero)
            {
                DeleteObject(font);
            }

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

    private static int MeasureInkHeight(IntPtr hdc, int width, int height, int background)
    {
        var first = -1;
        var last = -1;
        var bgR = background & 0xFF;
        var bgG = (background >> 8) & 0xFF;
        var bgB = (background >> 16) & 0xFF;
        for (var y = 0; y < height; y++)
        {
            var ink = false;
            for (var x = 0; x < width; x++)
            {
                var pixel = GetPixel(hdc, x, y);
                if (pixel < 0)
                {
                    continue;
                }

                var r = pixel & 0xFF;
                var g = (pixel >> 8) & 0xFF;
                var b = (pixel >> 16) & 0xFF;
                if (Math.Abs(r - bgR) + Math.Abs(g - bgG) + Math.Abs(b - bgB) > 40)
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

        return first < 0 ? 0 : last - first + 1;
    }

    public static IntPtr Heading => EnsureHeading();

    private static IntPtr _heading;
    private static IntPtr _list;
    private static IntPtr _button;
    private static IntPtr _topMenu;
    private static int _topMenuHeight;

    public static void Load()
    {
        if (_loaded)
        {
            return;
        }

        _loaded = true;
        var folder = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? "";
        LoadFile(FindFont(folder, "heffem-text.ttf"));
        LoadFile(FindFont(folder, "heffem-title.ttf"));
        LoadFile(FindFont(folder, "heffem-num.ttf"));
    }

    private static IntPtr EnsureHeading()
    {
        if (_heading == IntPtr.Zero)
        {
            Load();
            _heading = CreateFont(24, 0, 0, 0, 500, 0, 0, 0, 1, 0, 0, 5, 0, Face("Heffem Text"));
        }

        return _heading;
    }

    private static IntPtr Ensure(ref IntPtr font, int height, int weight, string face)
    {
        if (font == IntPtr.Zero)
        {
            Load();
            font = CreateFont(height, 0, 0, 0, weight, 0, 0, 0, 1, 0, 0, 5, 0, Face(face));
        }

        return font;
    }

    private static string Face(string face)
    {
        return _loaded ? face : "Segoe UI";
    }

    private static string FindFont(string folder, string fileName)
    {
        var beside = Path.Combine(folder, fileName);
        if (File.Exists(beside))
        {
            return beside;
        }

        return Path.Combine(folder, "fonts", fileName);
    }

    private static void LoadFile(string path)
    {
        if (!File.Exists(path))
        {
            Plugin.Log.LogWarning("Heffem font file is missing: " + Path.GetFileName(path));
            return;
        }

        if (AddFontResourceEx(path, FrPrivate, IntPtr.Zero) == 0)
        {
            Plugin.Log.LogWarning("Could not load font " + Path.GetFileName(path));
        }
    }

    [DllImport("gdi32.dll", CharSet = CharSet.Unicode)]
    private static extern int AddFontResourceEx(string lpszFilename, uint fl, IntPtr pdv);

    [DllImport("gdi32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr CreateFont(int height, int width, int escapement, int orientation, int weight, uint italic, uint underline, uint strikeOut, uint charSet, uint outputPrecision, uint clipPrecision, uint quality, uint pitchAndFamily, string face);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteObject(IntPtr ho);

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
    private static extern IntPtr CreateSolidBrush(int color);

    [DllImport("gdi32.dll")]
    private static extern int SetBkMode(IntPtr hdc, int mode);

    [DllImport("gdi32.dll")]
    private static extern uint SetTextColor(IntPtr hdc, int color);

    [DllImport("gdi32.dll")]
    private static extern int GetPixel(IntPtr hdc, int x, int y);

    [DllImport("user32.dll")]
    private static extern int FillRect(IntPtr hDC, ref Rect lprc, IntPtr hbr);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int DrawText(IntPtr hdc, string text, int count, ref Rect rect, uint format);

    [StructLayout(LayoutKind.Sequential)]
    private struct Rect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }
}
