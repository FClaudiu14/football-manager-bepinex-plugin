using Fm27LeagueTeamReports;
using Xunit;

namespace Fm27LeagueTeamReports.Tests;

public class ScoutPickerTests
{
    private static readonly string[] Scouts =
    {
        "Joe O'Brien",
        "Luke Charnley",
        "Nick Theslof"
    };

    [Fact]
    public void Rotate_CyclesThroughTheList()
    {
        Assert.Equal("Joe O'Brien", ScoutPicker.Pick(Scouts, 0, "Nick Theslof", true));
        Assert.Equal("Luke Charnley", ScoutPicker.Pick(Scouts, 1, "Nick Theslof", true));
        Assert.Equal("Nick Theslof", ScoutPicker.Pick(Scouts, 2, "Nick Theslof", true));
        Assert.Equal("Joe O'Brien", ScoutPicker.Pick(Scouts, 3, "Nick Theslof", true));
    }

    [Fact]
    public void PreferredScout_IsUsedWhenRotationIsOff()
    {
        Assert.Equal("Nick Theslof", ScoutPicker.Pick(Scouts, 4, "nick theslof", false));
    }

    [Fact]
    public void MissingPreferredScout_FallsBackToTheList()
    {
        Assert.Equal("Luke Charnley", ScoutPicker.Pick(Scouts, 1, "Someone Else", false));
    }
}
