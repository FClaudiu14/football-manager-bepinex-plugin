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
}
