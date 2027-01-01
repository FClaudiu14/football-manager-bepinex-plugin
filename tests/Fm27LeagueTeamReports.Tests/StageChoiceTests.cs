using Fm27LeagueTeamReports;
using Xunit;

namespace Fm27LeagueTeamReports.Tests;

public class StageChoiceTests
{
    [Fact]
    public void PrefersLeagueStageThenOverallTable()
    {
        Assert.Equal("League Stage", StageChoice.Preferred(new[] { "Overall Table", "League Stage", "xG Table" }));
        Assert.Equal("Overall Table", StageChoice.Preferred(new[] { "Premier Div Opening Stage", "Overall Table", "xG Table" }));
        Assert.Null(StageChoice.Preferred(new[] { "xG Table", "Premier Div Closing Stage" }));
        Assert.True(StageChoice.IsWanted("League Stage"));
        Assert.True(StageChoice.IsWanted("Overall Table"));
        Assert.False(StageChoice.IsWanted("xG Table"));
    }
}
