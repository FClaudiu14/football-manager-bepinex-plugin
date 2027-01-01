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
        Assert.False(SquadMenu.IsSubmenuSquad("Premier League", 1082, 211, 109, 277, 235, 136, "Spurs"));
        Assert.False(SquadMenu.IsSubmenuSquad("Bergvall", 400, 300, 80, 277, 235, 136, "Spurs"));
        Assert.False(SquadMenu.IsSubmenuSquad("Sunderland", 500, 250, 90, 277, 235, 136, "Spurs"));
        Assert.True(SquadMenu.IsSubmenuSquad("Tottenham Hotspur", 430, 235, 140, 277, 235, 136, "Spurs", "Tottenham Hotspur"));
        Assert.False(SquadMenu.IsSubmenuSquad("Premier League", 430, 174, 109, 277, 235, 136, "Spurs", "Tottenham Hotspur"));
        Assert.True(SquadMenu.IsSubmenuSquad("Under 21s", 430, 174, 90, 280, 150, 120, "Sunderland"));
        Assert.False(SquadMenu.IsSubmenuSquad("Sunderland", 1199, 556, 60, 345, 250, 136, "Sunderland"));
        Assert.True(SquadMenu.IsSubmenuSquad("Sunderland", 542, 250, 90, 345, 250, 136, "Sunderland"));
        Assert.True(SquadMenu.IsSubmenuSquad(
            "Club Profesional Deportivo Cali S.A. Under 18s",
            753,
            340,
            280,
            471,
            250,
            148,
            "Deportivo Cali",
            "Club Profesional Deportivo Cali S.A."));
    }
}
