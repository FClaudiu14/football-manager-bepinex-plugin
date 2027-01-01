using System;

namespace Fm27LeagueTeamReports;

internal static class SquadMenu
{
    public const float HeaderTabMaxY = 92f;

    public static bool IsHeaderSquadTab(string? text)
    {
        var folded = TextRules.Fold(text);
        return folded is "first team" or "reserves" or "reserve team" or "b team"
            or "under 23s" or "under 21s" or "under 21" or "under 20s" or "under 19s"
            or "under 18s" or "under 18" or "under 17s" or "under 16s"
            or "u23s" or "u21s" or "u21" or "u18s" or "u18";
    }

    public static bool IsSubmenuSquad(
        string? text,
        float itemX,
        float itemY,
        float itemWidth,
        float reportX,
        float reportY,
        float reportWidth,
        string? clubName,
        string? clubTitle = null)
    {
        if (itemY <= HeaderTabMaxY)
        {
            return false;
        }

        if (TextRules.IsIgnoredLabel(text))
        {
            return false;
        }

        if (!IsSquadChoice(text, clubName, clubTitle))
        {
            return false;
        }

        var reportRight = reportX + Math.Max(40f, reportWidth);
        if (itemX + 4f < reportRight - 8f)
        {
            return false;
        }

        // The squad submenu sits just beside Get Team Report. Club-page table
        // names such as Sunderland sit much farther right and lower.
        if (itemX > reportRight + 280f)
        {
            return false;
        }

        if (itemY < reportY - 24f || itemY > reportY + 280f)
        {
            return false;
        }

        return itemWidth >= 36f;
    }

    private static bool IsSquadChoice(string? text, string? clubName, string? clubTitle)
    {
        if (!string.IsNullOrWhiteSpace(clubName) && TextRules.IsLikelySquadName(text, clubName))
        {
            return true;
        }

        if (!string.IsNullOrWhiteSpace(clubTitle) && TextRules.IsLikelySquadName(text, clubTitle))
        {
            return true;
        }

        return TextRules.SameName(text, clubName) || TextRules.SameName(text, clubTitle);
    }
}
