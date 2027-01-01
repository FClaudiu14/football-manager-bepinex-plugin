using Fm27LeagueTeamReports;
using Xunit;

namespace Fm27LeagueTeamReports.Tests;

public class PanelLayoutTests
{
    [Fact]
    public void TwentyClubs_FillThePanelInOneColumn()
    {
        var layout = PanelLayout.MeasureClubs(20, 850);
        Assert.Equal(1, layout.Columns);
        Assert.Equal(20, layout.Rows);
        Assert.True(layout.RowHeight >= PanelLayout.MinClubRowHeight);
        Assert.True(layout.ContentHeight >= 800);
        Assert.True(layout.ContentHeight <= 850);
    }

    [Fact]
    public void FortyClubs_UseTwoColumns()
    {
        var layout = PanelLayout.MeasureClubs(40, 850);
        Assert.Equal(2, layout.Columns);
        Assert.Equal(20, layout.Rows);
    }

    [Fact]
    public void ScoutName_StopsBeforeJca()
    {
        var shortened = PanelLayout.FitScoutName("Carlos Eugênio de Alvarenga Cintra Junior");
        Assert.True(shortened.Length <= 22);
        Assert.EndsWith("…", shortened);
        Assert.True(PanelLayout.ScoutNameWidth < PanelLayout.ScoutJcaOffset);
    }
}
