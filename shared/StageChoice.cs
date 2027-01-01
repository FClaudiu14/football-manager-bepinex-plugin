using System;
using System.Collections.Generic;

namespace Fm27LeagueTeamReports;

internal static class StageChoice
{
    public static string? Preferred(IEnumerable<string> labels)
    {
        return Preferred(labels, true);
    }

    public static string? Preferred(IEnumerable<string> labels, bool allowLeagueStage)
    {
        var hasLeagueTable = false;
        var hasLeagueStage = false;
        var hasLeagueOverview = false;
        var hasOverallTable = false;
        foreach (var label in labels)
        {
            if (TextRules.SameName(label, "League Table"))
            {
                hasLeagueTable = true;
            }

            if (TextRules.SameName(label, "League Stage"))
            {
                hasLeagueStage = true;
            }

            if (TextRules.SameName(label, "League Overview"))
            {
                hasLeagueOverview = true;
            }

            if (TextRules.SameName(label, "Overall Table"))
            {
                hasOverallTable = true;
            }
        }

        if (allowLeagueStage && hasLeagueStage)
        {
            return "League Stage";
        }

        if (hasLeagueTable)
        {
            return "League Table";
        }

        if (hasLeagueOverview)
        {
            return "League Overview";
        }

        return hasOverallTable ? "Overall Table" : null;
    }

    public static bool IsWanted(string? text)
    {
        return TextRules.SameName(text, "League Table") ||
               TextRules.SameName(text, "League Stage") ||
               TextRules.SameName(text, "League Overview") ||
               TextRules.SameName(text, "Overall Table");
    }

    public static bool IsTableMenu(string? text)
    {
        return IsWanted(text) || TextRules.SameName(text, "xG Table");
    }

    public static bool IsGroupTable(string? text)
    {
        var folded = TextRules.Fold(text);
        return folded.Contains("group a", StringComparison.Ordinal) ||
               folded.Contains("group b", StringComparison.Ordinal) ||
               folded.Contains("semi final group", StringComparison.Ordinal);
    }
}
