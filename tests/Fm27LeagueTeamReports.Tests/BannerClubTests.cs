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
        AssertDumpReadsTelford("fm27-team-reports-dump-26.txt", swapSides: false);
    }

    [Fact]
    public void Dump27Replay_ReadsAfcTelfordFromEveryRow()
    {
        AssertDumpReadsTelford("fm27-team-reports-dump-27.txt", swapSides: false);
    }

    [Fact]
    public void DumpReplay_ReadsAfcTelfordWhenBannerSidesAreSwapped()
    {
        AssertDumpReadsTelford("fm27-team-reports-dump-26.txt", swapSides: true);
    }

    [Fact]
    public void Dump27Replay_ReadsAfcTelfordWhenBannerSidesAreSwapped()
    {
        AssertDumpReadsTelford("fm27-team-reports-dump-27.txt", swapSides: true);
    }

    [Fact]
    public void Dump28Replay_ReadsAfcTelfordFromTheOffScreenBanner()
    {
        var path = FindDump("fm27-team-reports-dump-28.txt");
        var rows = DumpRows.ParseAll(File.ReadAllLines(path));

        Assert.True(rows.Count > 100, "The dump should load every text row.");
        Assert.Contains(rows, row => row.Name == "ClubName" && row.Text == "AFC Telford" && row.X < 0f && !row.OnScreen);
        Assert.Contains(rows, row => row.Text == "Florentin Claudiu" && row.X < 0f && row.Y == 187f && !row.OnScreen);
        Assert.Contains(rows, row => row.Name == "ClubName" && row.Text == "Ipswich" && row.X < 0f && !row.OnScreen);
        Assert.Equal("AFC Telford", BannerClub.Read(rows));
        Assert.Equal("AFC Telford", BannerClub.Read(rows, "Florentin Claudiu"));
    }

    [Fact]
    public void MenuFont_SizesFromCapitalHeightNotBoxHeight()
    {
        var size = MenuFont.SizeForCapitalHeight(15, fontSize => fontSize + 2);
        Assert.Equal(13, size);
        Assert.NotEqual(20, size);
    }

    [Fact]
    public void MenuInk_IgnoresFaintAntiAliasedRows()
    {
        Assert.False(MenuInk.IsSolid(40, 520));
        Assert.False(MenuInk.IsSolid(80, 520));
        Assert.True(MenuInk.IsSolid(400, 520));
    }

    private static void AssertDumpReadsTelford(string fileName, bool swapSides)
    {
        var path = FindDump(fileName);
        var lines = File.ReadAllLines(path);
        var rows = DumpRows.ParseAll(lines);
        if (swapSides)
        {
            rows = SwapBannerSides(rows);
        }

        Assert.True(rows.Count > 100, "The dump should load every visible text row.");
        Assert.Contains(rows, row => row.Text == "Ipswich" && row.X == 1812f && row.Y == 144f);
        Assert.Contains(rows, row => row.Text == "20th in Premier League" && row.X == 1812f && row.Y == 163f);
        Assert.Contains(rows, row => row.Text == "Florentin Claudiu");
        Assert.False(TextRules.IsLikelyBannerManagerName("20th in Premier League"));
        Assert.True(TextRules.IsLikelyBannerManagerName("Florentin Claudiu"));

        if (swapSides)
        {
            Assert.Contains(rows, row => row.Name == "ClubName" && row.Text == "AFC Telford" && row.X < 1000f);
            Assert.Contains(rows, row => row.Text == "Florentin Claudiu" && row.X < 1000f);
            Assert.Contains(rows, row => row.Name == "ClubName" && row.Text == "Ipswich" && row.X >= 1000f);
        }
        else
        {
            Assert.Contains(rows, row => row.Name == "ClubName" && row.Text == "AFC Telford" && row.X >= 1000f);
            Assert.Contains(rows, row => row.Text == "Florentin Claudiu" && row.X >= 1000f);
        }

        Assert.Equal("AFC Telford", BannerClub.Read(rows));
        Assert.Equal("AFC Telford", BannerClub.Read(rows, "Florentin Claudiu"));
    }

    private static List<ScreenTextRow> SwapBannerSides(IReadOnlyList<ScreenTextRow> rows)
    {
        var swapped = new List<ScreenTextRow>(rows.Count);
        foreach (var row in rows)
        {
            var text = row.Text;
            if (row.Y >= 140f && row.Y <= 210f && row.X >= 400f && row.X <= 1700f)
            {
                text = row.Text switch
                {
                    "Ipswich" => "AFC Telford",
                    "AFC Telford" => "Ipswich",
                    "IPS" => "TEL",
                    "TEL" => "IPS",
                    "Sam Peart-Dawes" => "Florentin Claudiu",
                    "Florentin Claudiu" => "Sam Peart-Dawes",
                    _ => row.Text
                };
            }

            swapped.Add(new ScreenTextRow(row.X, row.Y, row.Width, row.Height, row.Name, text, row.OnScreen));
        }

        return swapped;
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
