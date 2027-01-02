using System;

namespace Fm27LeagueTeamReports;

internal static class MenuFont
{
    public static int SizeForCapitalHeight(int capitalHeight, Func<int, int> measureCapitalHeight)
    {
        if (capitalHeight < 8)
        {
            capitalHeight = 8;
        }

        var bestSize = capitalHeight;
        var bestDiff = int.MaxValue;
        var start = Math.Max(8, capitalHeight - 6);
        var end = capitalHeight + 12;
        for (var size = start; size <= end; size++)
        {
            var measured = measureCapitalHeight(size);
            if (measured <= 0)
            {
                continue;
            }

            var diff = Math.Abs(measured - capitalHeight);
            if (diff < bestDiff || (diff == bestDiff && measured <= capitalHeight && size < bestSize))
            {
                bestDiff = diff;
                bestSize = size;
            }

            if (measured == capitalHeight)
            {
                return size;
            }
        }

        return bestSize;
    }
}
