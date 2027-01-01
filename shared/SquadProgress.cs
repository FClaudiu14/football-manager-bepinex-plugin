namespace Fm27LeagueTeamReports;

internal static class SquadProgress
{
    public static int NextUnfinished(int done, int squadCount)
    {
        if (squadCount <= 0)
        {
            return 0;
        }

        if (done < 0)
        {
            return 0;
        }

        return done > squadCount ? squadCount : done;
    }

    public static bool ClubFinished(int done, int squadCount)
    {
        return squadCount > 0 && NextUnfinished(done, squadCount) >= squadCount;
    }
}
