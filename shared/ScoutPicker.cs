using System;
using System.Collections.Generic;

namespace Fm27LeagueTeamReports;

internal static class ScoutPicker
{
    public static string? Pick(
        IReadOnlyList<string> scouts,
        int assignmentIndex,
        string? preferredScout,
        bool rotateScouts)
    {
        if (scouts == null || scouts.Count == 0)
        {
            return null;
        }

        if (!rotateScouts && !string.IsNullOrWhiteSpace(preferredScout))
        {
            foreach (var scout in scouts)
            {
                if (TextRules.SameName(scout, preferredScout))
                {
                    return scout;
                }
            }
        }

        var index = assignmentIndex % scouts.Count;
        if (index < 0)
        {
            index += scouts.Count;
        }

        return scouts[index];
    }
}
