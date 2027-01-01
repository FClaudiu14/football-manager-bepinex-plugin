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
        return Click(node, rightButton: false);
    }

    public static bool LeftClickCheckbox(UiNode node)
    {
        if (node?.Panel == null || !TryClientPoint(node.Panel, new Vector2(node.Bound.x - 18f, node.Bound.center.y), out var clientX, out var clientY))
        {
            return node != null && LeftClick(node);
        }

        if (!Win32.TryClientToScreen(clientX, clientY, Screen.width, Screen.height, out var x, out var y))
        {
            return LeftClick(node);
        }

        if (!Win32.IsGameVisible())
        {
            Plugin.Log.LogWarning("The Football Manager window is not available, so the click was skipped.");
            return false;
        }

        Plugin.Log.LogInfo($"Left click checkbox beside '{node.Text}' at {x},{y}.");
        Win32.LeftClick(x, y);
        return true;
    }

    public static bool LeftClickArrow(UiNode node)
    {
        if (node?.Panel == null || !TryClientPoint(node.Panel, new Vector2(node.Bound.xMax - 8f, node.Bound.center.y), out var clientX, out var clientY))
        {
            return node != null && LeftClick(node);
        }

        if (!Win32.TryClientToScreen(clientX, clientY, Screen.width, Screen.height, out var x, out var y))
        {
            return LeftClick(node);
        }

        Plugin.Log.LogInfo($"Left click '{node.Text}' arrow at {x},{y}.");
        Win32.LeftClick(x, y);
        return true;
    }

    public static bool ScrollWindowCenter(int notches)
    {
        return Win32.ScrollWindowCenter(notches);
    }

    public static bool RightClick(UiNode node)
    {
        return Click(node, rightButton: true);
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

    public static bool TryMapPanelRect(IPanel? panel, Rect bound, out int screenX, out int screenY, out int screenWidth, out int screenHeight)
    {
        screenX = 0;
        screenY = 0;
        screenWidth = 0;
        screenHeight = 0;
        if (panel == null)
        {
            return false;
        }

        try
        {
            if (!TryClientPoint(panel, new Vector2(bound.x, bound.y), out var left, out var top) ||
                !TryClientPoint(panel, new Vector2(bound.xMax, bound.yMax), out var right, out var bottom))
            {
                return false;
            }

            if (!Win32.TryClientToScreen(left, top, Screen.width, Screen.height, out screenX, out screenY) ||
                !Win32.TryClientToScreen(right, bottom, Screen.width, Screen.height, out var screenRight, out var screenBottom))
            {
                return false;
            }

            screenWidth = Math.Max(1, screenRight - screenX);
            screenHeight = Math.Max(1, screenBottom - screenY);
            return true;
        }
        catch (Exception)
        {
            return false;
        }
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
            if (!TryClientPoint(node.Panel, center, out var clientX, out var clientY))
            {
                return false;
            }

            var mapped = Win32.TryClientToScreen(clientX, clientY, Screen.width, Screen.height, out screenX, out screenY);
            if (mapped)
            {
                Plugin.Log.LogInfo($"Mapped '{node.Text}' panel {center.x:0},{center.y:0} to client {clientX},{clientY}, screen {screenX},{screenY}. Screen {Screen.width}x{Screen.height}.");
            }

            return mapped;
        }
        catch (Exception ex)
        {
            Plugin.Log.LogWarning($"Could not map '{node.Text}' to a screen point: {ex.Message}");
            return false;
        }
    }

    private static bool Click(UiNode node, bool rightButton)
    {
        if (!TryPoint(node, out var x, out var y))
        {
            return false;
        }

        if (!Win32.IsGameVisible())
        {
            Plugin.Log.LogWarning("The Football Manager window is not available, so the click was skipped.");
            return false;
        }

        Plugin.Log.LogInfo((rightButton ? "Right" : "Left") + $" click '{node.Text}' at {x},{y}.");
        if (rightButton)
        {
            Win32.RightClick(x, y);
        }
        else
        {
            Win32.LeftClick(x, y);
        }

        return true;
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

    private static bool TryClientPoint(IPanel panel, Vector2 panelPoint, out int clientX, out int clientY)
    {
        clientX = 0;
        clientY = 0;

        // Unity 6000 ScreenToPanel expects top-left screen pixels. (0,0) is the top-left of the game view.
        var panelTopLeft = RuntimePanelUtils.ScreenToPanel(panel, new Vector2(0f, 0f));
        var panelBottomRight = RuntimePanelUtils.ScreenToPanel(panel, new Vector2(Screen.width, Screen.height));
        var width = panelBottomRight.x - panelTopLeft.x;
        var height = panelBottomRight.y - panelTopLeft.y;
        if (Math.Abs(width) < 0.01f || Math.Abs(height) < 0.01f)
        {
            clientX = Mathf.RoundToInt(panelPoint.x);
            clientY = Mathf.RoundToInt(panelPoint.y);
            return true;
        }

        var tx = (panelPoint.x - panelTopLeft.x) / width;
        var ty = (panelPoint.y - panelTopLeft.y) / height;
        clientX = Mathf.RoundToInt(tx * Screen.width);
        clientY = Mathf.RoundToInt(ty * Screen.height);
        return true;
    }
}
