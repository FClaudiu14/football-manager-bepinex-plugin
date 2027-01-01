using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Fm27LeagueTeamReports;

internal static class Overlay
{
    private const string ButtonName = "fm27-league-team-reports-button";
    private const string StatusName = "fm27-league-team-reports-status";

    public static void Sync(bool showButton, string status, bool running)
    {
        foreach (var root in UiScan.FindRoots())
        {
            try
            {
                EnsureButton(root, showButton || running);
                EnsureStatus(root, status, running || !string.IsNullOrWhiteSpace(status));
            }
            catch (Exception ex)
            {
                Plugin.Log.LogDebug($"Overlay update skipped: {ex.Message}");
            }
        }
    }

    public static void Hide()
    {
        Sync(false, "", false);
    }

    private static void EnsureButton(VisualElement root, bool visible)
    {
        var button = root.Q<Button>(ButtonName);
        if (button == null)
        {
            button = new Button
            {
                name = ButtonName,
                text = "Get Team Reports"
            };
            button.style.position = Position.Absolute;
            button.style.top = 54;
            button.style.left = 250;
            button.pickingMode = PickingMode.Position;
            button.style.height = 28;
            button.style.paddingLeft = 12;
            button.style.paddingRight = 12;
            button.style.backgroundColor = new Color(0.08f, 0.55f, 0.72f, 0.95f);
            button.style.color = Color.white;
            button.style.unityFontStyleAndWeight = FontStyle.Bold;
            button.style.borderTopLeftRadius = 4;
            button.style.borderTopRightRadius = 4;
            button.style.borderBottomLeftRadius = 4;
            button.style.borderBottomRightRadius = 4;
            button.RegisterCallback<ClickEvent>(_ => Plugin.ToggleRun());
            root.Add(button);
        }

        button.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        button.text = Plugin.IsRunning ? "Stop Team Reports" : "Get Team Reports";
    }

    private static void EnsureStatus(VisualElement root, string status, bool visible)
    {
        var label = root.Q<Label>(StatusName);
        if (label == null)
        {
            label = new Label
            {
                name = StatusName
            };
            label.style.position = Position.Absolute;
            label.style.top = 86;
            label.style.left = 250;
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
}
