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
    public static IntPtr TopMenu => TopMenuFor(20);

    public static IntPtr TopMenuFor(int height)
    {
        var size = Math.Max(12, height);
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
        _topMenu = CreateFont(-size, 0, 0, 0, 400, 0, 0, 0, 1, 0, 0, 5, 0, Face("Heffem Title"));
        return _topMenu;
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
}
