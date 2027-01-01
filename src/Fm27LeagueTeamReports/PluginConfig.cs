using BepInEx.Configuration;
using UnityEngine;

namespace Fm27LeagueTeamReports;

internal sealed class PluginConfig
{
    public ConfigEntry<bool> Enabled { get; }
    public ConfigEntry<KeyCode> StartHotkey { get; }
    public ConfigEntry<KeyCode> DumpHotkey { get; }
    public ConfigEntry<int> ClickDelayMs { get; }
    public ConfigEntry<int> StepTimeoutMs { get; }
    public ConfigEntry<string> PreferredScout { get; }
    public ConfigEntry<bool> RotateScouts { get; }
    public ConfigEntry<bool> SkipOwnClub { get; }
    public ConfigEntry<string> GetTeamReportLabel { get; }
    public ConfigEntry<int> MaxClubs { get; }

    private PluginConfig(ConfigFile config)
    {
        Enabled = config.Bind("General", "Enabled", true, "Turn the league team-report helper on or off.");
        StartHotkey = config.Bind("General", "StartHotkey", KeyCode.F8, "Starts Get Team Reports when the league screen is open. Press again to stop.");
        DumpHotkey = config.Bind("General", "DumpHotkey", KeyCode.F9, "Writes the current screen's UI text to BepInEx/fm27-team-reports-dump.txt.");
        ClickDelayMs = config.Bind("Timing", "ClickDelayMs", 180, "Pause after each click so the game UI can catch up.");
        StepTimeoutMs = config.Bind("Timing", "StepTimeoutMs", 8000, "How long to wait for a menu or screen before giving up on that step.");
        PreferredScout = config.Bind("Scouts", "PreferredScout", "", "Used only when RotateScouts is false. Leave empty to use whoever is first in the list.");
        RotateScouts = config.Bind("Scouts", "RotateScouts", true, "Spread team reports across the scouts in the list instead of always using the same person.");
        SkipOwnClub = config.Bind("General", "SkipOwnClub", true, "Skip the club you manage. Other clubs are retried if Get Team Report is late.");
        GetTeamReportLabel = config.Bind("Labels", "GetTeamReport", "Get Team Report", "Menu text used by the game. Change this if you play in another language.");
        MaxClubs = config.Bind("General", "MaxClubs", 64, "Safety cap so a bad club list cannot loop forever. The helper uses the clubs actually shown in the league table.");
    }

    public static PluginConfig Bind(ConfigFile config) => new(config);
}
