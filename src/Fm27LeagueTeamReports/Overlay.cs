using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Fm27LeagueTeamReports;

internal static class Overlay
{
    private const string StatusName = "fm27-league-team-reports-status";

    public static void Sync(bool showButton, string status, bool running)
    {
        var roots = UiScan.FindRoots();
        foreach (var root in roots)
        {
            try
            {
                EnsureStatus(root, status, running || !string.IsNullOrWhiteSpace(status));
            }
            catch (Exception ex)
            {
                Plugin.Log.LogWarning($"Status line update failed: {ex.Message}");
            }
        }
    }

    public static void Hide()
    {
        Sync(false, "", false);
    }

    private static void EnsureStatus(VisualElement root, string status, bool visible)
    {
        var label = FindStatus(root);
        if (label == null)
        {
            label = new Label
            {
                name = StatusName
            };
            label.style.position = Position.Absolute;
            label.style.top = 120;
            label.style.left = 18;
            label.style.maxWidth = 360;
            label.style.paddingLeft = 10;
            label.style.paddingRight = 10;
            label.style.paddingTop = 6;
            label.style.paddingBottom = 6;
            label.style.backgroundColor = new Color(0.05f, 0.07f, 0.09f, 0.88f);
            label.style.color = Color.white;
            label.style.whiteSpace = WhiteSpace.Normal;
            root.Add(label);
        }

        label.text = status ?? "";
        label.style.display = visible && !string.IsNullOrWhiteSpace(status) ? DisplayStyle.Flex : DisplayStyle.None;
    }

    private static Label? FindStatus(VisualElement root)
    {
        foreach (var child in UiScan.ChildrenOf(root))
        {
            try
            {
                if (child.name == StatusName)
                {
                    return UiScan.TryCastElement<Label>(child);
                }
            }
            catch (Exception)
            {
                // Keep looking.
            }
        }

        return null;
    }
}
