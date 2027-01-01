using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Fm27LeagueTeamReports;

internal static class UiClick
{
    public static bool Hover(UiNode node)
    {
        return TryPoint(node, out var x, out var y) && Move(x, y);
    }

    public static bool LeftClick(UiNode node)
    {
        if (!TryPoint(node, out var x, out var y))
        {
            return false;
        }

        if (!Win32.IsGameForeground())
        {
            Plugin.Log.LogWarning("Football Manager is not the active window, so the click was skipped.");
            return false;
        }

        Win32.LeftClick(x, y);
        return true;
    }

    public static bool RightClick(UiNode node)
    {
        if (!TryPoint(node, out var x, out var y))
        {
            return false;
        }

        if (!Win32.IsGameForeground())
        {
            Plugin.Log.LogWarning("Football Manager is not the active window, so the click was skipped.");
            return false;
        }

        Win32.RightClick(x, y);
        return true;
    }

    public static bool Scroll(UiNode node, int wheelDelta)
    {
        if (!TryPoint(node, out var x, out var y) || !Win32.IsGameForeground())
        {
            return false;
        }

        Win32.Scroll(x, y, wheelDelta);
        return true;
    }

    public static bool TryPoint(UiNode node, out int screenX, out int screenY)
    {
        screenX = 0;
        screenY = 0;
        if (node?.Panel == null)
        {
            return false;
        }

        try
        {
            var center = node.Bound.center;
            var screen = PanelToUnityScreen(node.Panel, center);
            var clientX = Mathf.RoundToInt(screen.x);
            var clientY = Mathf.RoundToInt(Screen.height - screen.y);
            return Win32.TryClientToScreen(clientX, clientY, Screen.width, Screen.height, out screenX, out screenY);
        }
        catch (Exception ex)
        {
            Plugin.Log.LogWarning($"Could not map '{node.Text}' to a screen point: {ex.Message}");
            return false;
        }
    }

    private static bool Move(int x, int y)
    {
        if (!Win32.IsGameForeground())
        {
            return false;
        }

        Win32.MoveTo(x, y);
        return true;
    }

    private static Vector2 PanelToUnityScreen(IPanel panel, Vector2 panelPoint)
    {
        var bottomLeft = RuntimePanelUtils.ScreenToPanel(panel, new Vector2(0f, 0f));
        var topRight = RuntimePanelUtils.ScreenToPanel(panel, new Vector2(Screen.width, Screen.height));
        var width = topRight.x - bottomLeft.x;
        var height = topRight.y - bottomLeft.y;
        if (Math.Abs(width) < 0.01f || Math.Abs(height) < 0.01f)
        {
            return new Vector2(panelPoint.x, Screen.height - panelPoint.y);
        }

        var tx = (panelPoint.x - bottomLeft.x) / width;
        var ty = (panelPoint.y - bottomLeft.y) / height;
        return new Vector2(tx * Screen.width, ty * Screen.height);
    }
}
