using System;
using System.Collections.Generic;
using System.IO;
using Fm27LeagueTeamReports;
using Xunit;

namespace Fm27LeagueTeamReports.Tests;

public class BannerClubTests
{
    [Fact]
    public void DumpReplay_ReadsAfcTelfordFromEveryRow()
    {
        var path = FindDump("fm27-team-reports-dump-26.txt");
        var lines = File.ReadAllLines(path);
        var rows = DumpRows.ParseAll(lines);

        Assert.True(rows.Count > 100, "The dump should load every visible text row.");
        Assert.Contains(rows, row => row.Text == "Ipswich" && row.X == 1812f && row.Y == 144f);
        Assert.Contains(rows, row => row.Text == "20th in Premier League" && row.X == 1812f && row.Y == 163f);
        Assert.Contains(rows, row => row.Name == "ClubName" && row.Text == "AFC Telford");
        Assert.Contains(rows, row => row.Text == "Florentin Claudiu");
        Assert.False(TextRules.IsLikelyBannerManagerName("20th in Premier League"));
        Assert.True(TextRules.IsLikelyBannerManagerName("Florentin Claudiu"));
        Assert.Equal("AFC Telford", BannerClub.Read(rows));
    }

    [Fact]
    public void Dump27Replay_ReadsAfcTelfordFromEveryRow()
    {
        var path = FindDump("fm27-team-reports-dump-27.txt");
        var lines = File.ReadAllLines(path);
        var rows = DumpRows.ParseAll(lines);

        Assert.True(rows.Count > 100, "The dump should load every visible text row.");
        Assert.Contains(rows, row => row.Text == "Ipswich" && row.X == 1812f && row.Y == 144f);
        Assert.Contains(rows, row => row.Text == "20th in Premier League" && row.X == 1812f && row.Y == 163f);
        Assert.Contains(rows, row => row.Name == "ClubName" && row.Text == "AFC Telford");
        Assert.Contains(rows, row => row.Text == "Florentin Claudiu");
        Assert.Contains(rows, row => row.Text == "Godoy Cruz");
        Assert.Equal("AFC Telford", BannerClub.Read(rows));
    }

    [Fact]
    public void MenuFont_SizesFromCapitalHeightNotBoxHeight()
    {
        var size = MenuFont.SizeForCapitalHeight(15, fontSize => fontSize + 2);
        Assert.Equal(13, size);
        Assert.NotEqual(20, size);
    }

    private static string FindDump(string fileName)
    {
        var candidates = new List<string>
        {
            "/cursor/stores/bc-95026ba0-25b6-4aeb-ae23-20fc46be3564/internal/" + fileName,
            Path.Combine(Directory.GetCurrentDirectory(), "fixtures", fileName),
            Path.Combine(AppContext.BaseDirectory, "fixtures", fileName),
            Path.Combine(AppContext.BaseDirectory, fileName)
        };

        foreach (var candidate in candidates)
        {
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        throw new FileNotFoundException("The team reports dump was not found.");
    }
}
