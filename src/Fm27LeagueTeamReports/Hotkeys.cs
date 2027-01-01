using System.Collections.Generic;
using UnityEngine;

namespace Fm27LeagueTeamReports;

internal static class Hotkeys
{
    private static readonly Dictionary<int, bool> WasDown = new();

    public static bool Pressed(KeyCode key)
    {
        var virtualKey = ToVirtualKey(key);
        if (virtualKey == 0)
        {
            return false;
        }

        var down = Win32.IsKeyDown(virtualKey);
        WasDown.TryGetValue(virtualKey, out var wasDown);
        WasDown[virtualKey] = down;
        return down && !wasDown;
    }

    private static int ToVirtualKey(KeyCode key)
    {
        if (key >= KeyCode.F1 && key <= KeyCode.F12)
        {
            return 0x70 + (key - KeyCode.F1);
        }

        if (key >= KeyCode.A && key <= KeyCode.Z)
        {
            return 0x41 + (key - KeyCode.A);
        }

        return key switch
        {
            KeyCode.Escape => 0x1B,
            KeyCode.Space => 0x20,
            _ => 0
        };
    }
}
