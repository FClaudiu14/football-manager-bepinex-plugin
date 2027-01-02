using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Fm27LeagueTeamReports;

internal static class FmMenuFont
{
    private const uint AntialiasedQuality = 4;
    private static bool _loaded;
    private static IntPtr _fontMem;
    private static string _face = "";
    private static IntPtr _menu;
    private static int _menuCapitalHeight;
    private static GCHandle _pin;
    private static byte[]? _fontBytes;

    public static bool Loaded => _fontMem != IntPtr.Zero;

    public static void Load()
    {
        if (_loaded)
        {
            return;
        }

        _loaded = true;
        try
        {
            var bytes = FindUniverseFont();
            if (bytes == null || bytes.Length < 12)
            {
                Plugin.Log.LogWarning("FM Universe was not found in the Football Manager font files. GTR cannot match the top menu font.");
                return;
            }

            _face = MenuFontBundle.ReadFaceName(bytes);
            if (string.IsNullOrWhiteSpace(_face))
            {
                _face = "FM Universe";
            }

            _fontBytes = bytes;
            _pin = GCHandle.Alloc(_fontBytes, GCHandleType.Pinned);
            _fontMem = AddFontMemResourceEx(_pin.AddrOfPinnedObject(), (uint)_fontBytes.Length, IntPtr.Zero, out _);
            if (_fontMem == IntPtr.Zero)
            {
                Plugin.Log.LogWarning("Windows could not load FM Universe for GTR.");
                return;
            }

            Plugin.Log.LogInfo("GTR top menu font: " + _face + ".");
        }
        catch (Exception ex)
        {
            Plugin.Log.LogWarning("Could not load FM Universe for GTR: " + ex.Message);
        }
    }

    public static IntPtr ForCapitalHeight(int capitalHeight)
    {
        Load();
        var size = MenuFont.SizeForCapitalHeight(Math.Max(8, capitalHeight), MeasureCapitalHeight);
        return ForHeight(size);
    }

    public static IntPtr ForHeight(int height)
    {
        Load();
        var size = Math.Max(8, height);
        if (_menu != IntPtr.Zero && _menuCapitalHeight == size)
        {
            return _menu;
        }

        if (_menu != IntPtr.Zero)
        {
            DeleteObject(_menu);
            _menu = IntPtr.Zero;
        }

        _menuCapitalHeight = size;
        var face = string.IsNullOrWhiteSpace(_face) ? "FM Universe" : _face;
        // FM Universe is already a bold condensed face. Weight 400 keeps the letters from being faux-bolded.
        // Quality 4 is grayscale smoothing, so the edges match CLUB without a colored fringe.
        _menu = CreateFont(-size, 0, 0, 0, 400, 0, 0, 0, 1, 0, 0, AntialiasedQuality, 0, face);
        return _menu;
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
            var face = string.IsNullOrWhiteSpace(_face) ? "FM Universe" : _face;
            font = CreateFont(-size, 0, 0, 0, 400, 0, 0, 0, 1, 0, 0, AntialiasedQuality, 0, face);
            oldFont = SelectObject(memory, font);
            const int background = 0x001A1716;
            var brush = CreateSolidBrush(background);
            var rect = new Rect { Left = 0, Top = 0, Right = width, Bottom = height };
            FillRect(memory, ref rect, brush);
            DeleteObject(brush);
            SetBkMode(memory, 1);
            SetTextColor(memory, 0x00CCC8C6);
            DrawText(memory, "GTR", -1, ref rect, 0x00000004 | 0x00000020);
            return MeasureSolidInkHeight(memory, width, height, background);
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

    internal static int MeasureSolidInkHeight(IntPtr hdc, int width, int height, int background)
    {
        var strongest = 0;
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                var pixel = GetPixel(hdc, x, y);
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
                var pixel = GetPixel(hdc, x, y);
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

        return first < 0 ? 0 : last - first + 1;
    }

    private static byte[]? FindUniverseFont()
    {
        foreach (var path in CandidateBundles())
        {
            if (!File.Exists(path))
            {
                continue;
            }

            var extracted = MenuFontBundle.ExtractUniverseFont(File.ReadAllBytes(path));
            if (extracted != null)
            {
                Plugin.Log.LogInfo("Read FM Universe from " + Path.GetFileName(path) + ".");
                return extracted;
            }
        }

        return null;
    }

    private static IEnumerable<string> CandidateBundles()
    {
        var roots = new List<string>();
        try
        {
            if (!string.IsNullOrWhiteSpace(Application.dataPath))
            {
                roots.Add(Application.dataPath);
            }
        }
        catch (Exception)
        {
        }

        var process = Environment.ProcessPath;
        if (!string.IsNullOrWhiteSpace(process))
        {
            var folder = Path.GetDirectoryName(process);
            if (!string.IsNullOrWhiteSpace(folder))
            {
                roots.Add(Path.Combine(folder, "fm_Data"));
            }
        }

        foreach (var root in roots)
        {
            var windows = Path.Combine(root, "StreamingAssets", "aa", "StandaloneWindows64");
            yield return Path.Combine(windows, "ui-fonts_assets_fmuniverse.bundle");
            yield return Path.Combine(windows, "ui-fonts_assets_production.bundle");
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Rect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [DllImport("gdi32.dll")]
    private static extern IntPtr AddFontMemResourceEx(IntPtr pbFont, uint cbFont, IntPtr pdv, out uint pcFonts);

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
}
