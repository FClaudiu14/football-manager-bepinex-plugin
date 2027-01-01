using System;
using System.Collections.Generic;

namespace Fm27LeagueTeamReports;

internal static class StageChoice
{
    public static string? Preferred(IEnumerable<string> labels)
    {
        var hasLeagueStage = false;
        var hasOverallTable = false;
        foreach (var label in labels)
        {
            if (TextRules.SameName(label, "League Stage"))
            {
                hasLeagueStage = true;
            }

            if (TextRules.SameName(label, "Overall Table"))
            {
                hasOverallTable = true;
            }
        }

        if (hasLeagueStage)
        {
            return "League Stage";
        }

        return hasOverallTable ? "Overall Table" : null;
    }

    public static bool IsWanted(string? text)
    {
        return TextRules.SameName(text, "League Stage") || TextRules.SameName(text, "Overall Table");
    }
}
