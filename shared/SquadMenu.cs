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
        string? clubName)
    {
        if (itemY <= HeaderTabMaxY)
        {
            return false;
        }

        if (IsHeaderSquadTab(text) || TextRules.IsIgnoredLabel(text))
        {
            return false;
        }

        if (!TextRules.IsLikelySquadName(text, clubName) && !TextRules.IsLikelyClubName(text))
        {
            return false;
        }

        if (itemX + 8f < reportX)
        {
            return false;
        }

        var reportRight = reportX + Math.Max(40f, reportWidth);
        if (itemX + 4f < reportRight - 12f && itemX < reportX + 24f)
        {
            return false;
        }

        if (itemY < reportY - 24f || itemY > reportY + 340f)
        {
            return false;
        }

        return itemWidth >= 36f;
    }
}
