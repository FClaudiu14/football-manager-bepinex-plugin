using System.Collections.Generic;
using Fm27LeagueTeamReports;
using Xunit;

namespace Fm27LeagueTeamReports.Tests;

public class StageMenuTests
{
    [Fact]
    public void SecondDropdown_PicksLeagueTableOnPremierLeague()
    {
        var cells = new List<TableCell>
        {
            new("MESSAGES", "", 44, 113, 47, 25),
            new("Premier League", "label", 70, 122, 81, 16),
            new("League Table", "label", 237, 122, 69, 16),
            new("Overall", "label", 362, 122, 38, 16),
            new("Current Season", "label", 1491, 122, 130, 16)
        };

        var menu = StageMenu.SecondDropdown(cells);

        Assert.NotNull(menu);
        Assert.Equal("League Table", menu.Value.Text);
        Assert.Equal(237, menu.Value.X);
    }

    [Fact]
    public void SecondDropdown_PicksTheStageNameOnTheArgentinePage()
    {
        var cells = new List<TableCell>
        {
            new("MESSAGES", "", 44, 113, 47, 25),
            new("Premier Division", "label", 70, 122, 85, 16),
            new("Argentine Premier Division Closing Stage Semi Final", "label", 241, 122, 268, 16),
            new("Round", "label", 565, 122, 33, 16),
            new("Current Season", "label", 1491, 122, 130, 16)
        };

        var menu = StageMenu.SecondDropdown(cells);

        Assert.NotNull(menu);
        Assert.Equal("Argentine Premier Division Closing Stage Semi Final", menu.Value.Text);
        Assert.Equal(241, menu.Value.X);
    }

    [Fact]
    public void IsOpenMenuItem_IgnoresTheLeftoverOverviewLeagueTable()
    {
        var menu = new TableCell("Argentine Premier Division Closing Stage Semi Final", "label", 241, 122, 268, 16);
        var leftover = new TableCell("League Table", "text", 547, 254, 194, 16);
        var overall = new TableCell("Overall Table", "text", 249, 214, 90, 16);

        Assert.False(StageMenu.IsOpenMenuItem(menu, leftover));
        Assert.True(StageMenu.IsOpenMenuItem(menu, overall));
    }

    [Fact]
    public void IsSubmenuItem_KeepsLeagueStageBesideLeagueTable()
    {
        var leagueTable = new TableCell("League Table", "text", 249, 154, 90, 16);
        var leagueStage = new TableCell("League Stage", "text", 430, 250, 90, 16);
        var leftover = new TableCell("League Table", "text", 547, 254, 194, 16);

        Assert.True(StageMenu.IsSubmenuItem(leagueTable, leagueStage));
        Assert.False(StageMenu.IsSubmenuItem(leagueTable, leftover));
    }
}
