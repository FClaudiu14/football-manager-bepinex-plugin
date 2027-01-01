using Fm27LeagueTeamReports;
using Xunit;

namespace Fm27LeagueTeamReports.Tests;

public class StageChoiceTests
{
    [Fact]
    public void PrefersLeagueTableThenLeagueStageThenOverallTable()
    {
        Assert.Equal("League Stage", StageChoice.Preferred(new[] { "League Table", "League Stage", "xG Table" }));
        Assert.Equal("League Stage", StageChoice.Preferred(new[] { "Overall Table", "League Stage", "xG Table" }));
        Assert.Equal("Overall Table", StageChoice.Preferred(new[] { "Premier Div Opening Stage", "Overall Table", "xG Table" }));
        Assert.Equal("Overall Table", StageChoice.Preferred(new[] { "Premier Div Opening Stage Group Stage", "Premier Div Closing Stage", "Overall Table", "xG Table" }));
        Assert.Equal("League Overview", StageChoice.Preferred(new[] { "League Overview", "xG Table" }));
        Assert.Equal("League Table", StageChoice.Preferred(new[] { "League Table", "League Overview", "xG Table" }));
        Assert.Equal("League Table", StageChoice.Preferred(new[] { "League Table", "League Stage", "xG Table" }, false));
        Assert.Null(StageChoice.Preferred(new[] { "xG Table", "Premier Div Closing Stage" }));
        Assert.True(StageChoice.IsWanted("League Table"));
        Assert.True(StageChoice.IsWanted("League Stage"));
        Assert.True(StageChoice.IsWanted("League Overview"));
        Assert.True(StageChoice.IsWanted("Overall Table"));
        Assert.False(StageChoice.IsWanted("xG Table"));
        Assert.False(StageChoice.IsWanted("Overall"));
        Assert.True(StageChoice.IsGroupTable("Colombian First Division Second Phase Semi Final Group A"));
        Assert.False(StageChoice.IsGroupTable("League Stage"));
        Assert.False(StageChoice.IsGroupTable("Colombian First Division Second Phase Semi Final"));
    }
}
