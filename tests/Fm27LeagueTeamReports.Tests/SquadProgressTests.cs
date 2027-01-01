using Fm27LeagueTeamReports;
using Xunit;

namespace Fm27LeagueTeamReports.Tests;

public class SquadProgressTests
{
    [Fact]
    public void NextUnfinished_ContinuesAfterTheSquadsAlreadyRequested()
    {
        Assert.Equal(0, SquadProgress.NextUnfinished(0, 3));
        Assert.Equal(1, SquadProgress.NextUnfinished(1, 3));
        Assert.Equal(3, SquadProgress.NextUnfinished(3, 3));
        Assert.False(SquadProgress.ClubFinished(1, 3));
        Assert.True(SquadProgress.ClubFinished(3, 3));
    }
}
