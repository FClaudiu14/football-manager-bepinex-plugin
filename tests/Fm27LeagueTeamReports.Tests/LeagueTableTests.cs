using System.Collections.Generic;
using Fm27LeagueTeamReports;
using Xunit;

namespace Fm27LeagueTeamReports.Tests;

public class LeagueTableTests
{
    [Fact]
    public void ClubsForCompetition_ReadsOnlyTheOpenLeagueTable()
    {
        var cells = new List<TableCell>
        {
            new("Sky Bet League One", "CompName", 29, 60, 87, 16),
            new("Sky Bet League One", "primary-text", 42, 295, 107, 20),
            new("Pos", "text", 54, 358, 52, 15),
            new("Team", "text", 110, 358, 148, 15),
            new("Pld", "text", 267, 360, 14, 15),
            new("Pts", "text", 427, 360, 14, 15),
            new("1", "Position", 50, 376, 29, 20),
            new("Notts Co", "primary-text", 126, 377, 45, 16),
            new("2", "Position", 50, 395, 29, 20),
            new("Blackpool", "primary-text", 126, 398, 51, 16),
            new("Premier League", "label", 1158, 482, 81, 16),
            new("Pos", "text", 1128, 516, 51, 15),
            new("Team", "text", 1183, 516, 266, 15),
            new("Pld", "text", 1460, 518, 14, 15),
            new("1", "Position", 1124, 534, 28, 20),
            new("Spurs", "primary-text", 1199, 536, 30, 16),
            new("Doncaster", "primary-text", 93, 218, 53, 16),
            new("Agenda", "", 83, 193, 332, 16)
        };

        var clubs = LeagueTable.ClubsForCompetition(cells, "Sky Bet League One");

        Assert.Equal(new[] { "Notts Co", "Blackpool" }, clubs.ConvertAll(club => club.Text));
    }

    [Fact]
    public void ClubsForCompetition_ReadsTheVisibleStagesTable()
    {
        var cells = new List<TableCell>
        {
            new("Premier League", "CompName", 44, 60, 71, 16),
            new("All", "text", 53, 148, 14, 16),
            new("Premier League", "ClubText", 1082, 125, 110, 20),
            new("League Table", "label", 237, 122, 69, 16),
            new("League Table", "text", 547, 254, 194, 16),
            new("League Table", "primary-text", 1116, 443, 72, 20),
            new("Pos", "text", 40, 163, 51, 15),
            new("Team", "text", 140, 163, 1241, 15),
            new("Pld", "text", 1390, 163, 14, 15),
            new("Pts", "text", 1614, 163, 14, 15),
            new("1", "Position", 36, 184, 29, 24),
            new("Spurs", "primary-text", 156, 187, 30, 16),
            new("2", "Position", 36, 207, 29, 24),
            new("Sunderland", "primary-text", 156, 211, 60, 16),
            new("3", "Position", 36, 231, 29, 24),
            new("AFC Telford", "primary-text", 156, 235, 70, 16),
            new("20", "Position", 36, 639, 29, 24),
            new("Ipswich", "primary-text", 156, 643, 42, 16),
            new("Pos", "text", 1128, 516, 51, 15),
            new("Team", "text", 1183, 516, 266, 15),
            new("Pld", "text", 1460, 518, 14, 15),
            new("1", "Position", 1124, 534, 28, 20),
            new("Spurs", "primary-text", 1199, 536, 30, 16)
        };

        var clubs = LeagueTable.ClubsForCompetition(cells, "Premier League");

        Assert.Equal(new[] { "Spurs", "Sunderland", "AFC Telford", "Ipswich" }, clubs.ConvertAll(club => club.Text));
        Assert.Equal(156, clubs[0].X);
        Assert.Equal(187, clubs[0].Y);
        Assert.True(LeagueTable.HasMainTable(cells, "Premier League"));
    }

    [Fact]
    public void HasMainTable_IgnoresTheSidebarTableOnAFixturesPage()
    {
        var cells = new List<TableCell>
        {
            new("Premier Division", "CompName", 40, 60, 75, 16),
            new("Argentine Premier Division Closing Stage Semi Final", "label", 241, 122, 268, 16),
            new("League Table", "primary-text", 1116, 443, 72, 20),
            new("Premier League", "label", 1158, 482, 81, 16),
            new("Pos", "text", 1128, 516, 51, 15),
            new("Team", "text", 1183, 516, 266, 15),
            new("Pld", "text", 1460, 518, 14, 15),
            new("1", "Position", 1124, 534, 28, 20),
            new("Spurs", "primary-text", 1199, 536, 30, 16)
        };

        Assert.False(LeagueTable.HasMainTable(cells, "Premier Division"));
    }

    [Fact]
    public void HasMainTable_IgnoresThePredictedLeagueTable()
    {
        var cells = new List<TableCell>
        {
            new("Premier League", "CompName", 44, 60, 71, 16),
            new("Predicted League Table", "text", 40, 137, 142, 16),
            new("Pos.", "text", 74, 178, 87, 15),
            new("Team", "text", 166, 178, 299, 15),
            new("1", "", 74, 203, 7, 16),
            new("Man City", "", 181, 203, 45, 16),
            new("2", "", 74, 232, 7, 16),
            new("Spurs", "", 181, 232, 30, 16)
        };

        Assert.False(LeagueTable.HasMainTable(cells, "Premier League"));
    }

    [Fact]
    public void ClubsForCompetition_ReadsBrazilianShortClubCodes()
    {
        var cells = new List<TableCell>
        {
            new("First Division", "CompName", 56, 60, 60, 16),
            new("First Division", "label", 70, 122, 68, 16),
            new("League Table", "label", 224, 122, 69, 16),
            new("Overall", "label", 349, 122, 38, 16),
            new("Pos", "text", 40, 163, 51, 15),
            new("Team", "text", 140, 163, 1241, 15),
            new("Pld", "text", 1390, 163, 14, 15),
            new("Pts", "text", 1614, 163, 14, 15),
            new("1", "Position", 36, 184, 29, 24),
            new("CEC", "primary-text", 156, 187, 21, 16),
            new("2", "Position", 36, 207, 29, 24),
            new("GRE", "primary-text", 156, 211, 22, 16),
            new("3", "Position", 36, 231, 29, 24),
            new("FLA", "primary-text", 156, 235, 20, 16)
        };

        var clubs = LeagueTable.ClubsForCompetition(cells, "First Division");

        Assert.Equal(new[] { "CEC", "GRE", "FLA" }, clubs.ConvertAll(club => club.Text));
        Assert.True(LeagueTable.HasMainTable(cells, "First Division"));
    }
}
