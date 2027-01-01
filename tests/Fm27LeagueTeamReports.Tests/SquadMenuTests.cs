using Fm27LeagueTeamReports;
using Xunit;

namespace Fm27LeagueTeamReports.Tests;

public class SquadMenuTests
{
    [Fact]
    public void HeaderTabs_AreNotTeamReportSquads()
    {
        Assert.True(SquadMenu.IsHeaderSquadTab("Under 21s"));
        Assert.True(SquadMenu.IsHeaderSquadTab("Under 21"));
        Assert.True(SquadMenu.IsHeaderSquadTab("First Team"));
        Assert.False(SquadMenu.IsSubmenuSquad("Under 21s", 340, 66, 70, 280, 150, 120, "Spurs"));
        Assert.False(SquadMenu.IsSubmenuSquad("Under 21", 340, 66, 70, 280, 150, 120, "Spurs"));
    }

    [Fact]
    public void GetTeamReportSubmenu_KeepsClubSquads()
    {
        Assert.True(SquadMenu.IsSubmenuSquad("Spurs", 430, 150, 80, 280, 150, 120, "Spurs"));
        Assert.True(SquadMenu.IsSubmenuSquad("Spurs U21s", 430, 174, 90, 280, 150, 120, "Spurs"));
        Assert.True(SquadMenu.IsSubmenuSquad("Spurs U18s", 430, 198, 90, 280, 150, 120, "Spurs"));
        Assert.False(SquadMenu.IsSubmenuSquad("Get Team Report", 280, 150, 120, 280, 150, 120, "Spurs"));
    }
}
