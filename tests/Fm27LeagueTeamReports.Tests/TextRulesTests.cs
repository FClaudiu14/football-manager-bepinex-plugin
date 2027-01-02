using Fm27LeagueTeamReports;
using Xunit;

namespace Fm27LeagueTeamReports.Tests;

public class TextRulesTests
{
    [Fact]
    public void Normalize_StripsRichTextMarkup()
    {
        Assert.Equal("Premier League", TextRules.Normalize("<color=\"#FFFFFF\"><link=\"0\"><style=\"Embed\">Premier League</style></link></color>"));
        Assert.Equal("Ipswich", TextRules.Normalize("<link=\"0\"><style=\"Norml\">Ipswich</style></link>"));
        Assert.Equal("Tottenham Hotspur", TextRules.Normalize("Tottenham Hotspur - string#2"));
        Assert.True(TextRules.SameName("Tottenham Hotspur Under 21s - string#2", "Tottenham Hotspur Under 21s"));
    }

    [Fact]
    public void SameName_IgnoresAccentsAndSpacing()
    {
        Assert.True(TextRules.SameName("Club Atlético Tucumán", "  club atletico   tucuman "));
    }

    [Fact]
    public void ClubNamesMatch_DoesNotTreatShortCodesAsOtherClubs()
    {
        Assert.True(TextRules.ClubNamesMatch("AFC Telford", "AFC Telford United"));
        Assert.False(TextRules.ClubNamesMatch("FOR", "AFC Telford"));
        Assert.False(TextRules.ClubNamesMatch("Fortaleza F.C.", "FOR"));
        Assert.True(TextRules.ClubNamesMatch("FOR", "FOR"));
        Assert.False(TextRules.ClubNamesMatch("CEC", "AFC Telford"));
    }

    [Fact]
    public void PreferManagedClubName_KeepsTheBannerClub()
    {
        Assert.Equal("AFC Telford", TextRules.PreferManagedClubName("AFC Telford", "FOR"));
        Assert.Equal("AFC Telford", TextRules.PreferManagedClubName("AFC Telford", "Fortaleza F.C."));
        Assert.Null(TextRules.PreferManagedClubName("FOR", "TEL"));
        Assert.False(TextRules.IsUsableManagedClubName("FOR"));
        Assert.True(TextRules.IsUsableManagedClubName("AFC Telford"));
        Assert.False(TextRules.IsUsableManagedClubName("ManagerAppearanceModule(Clone)"));
        Assert.True(TextRules.LooksLikeGameObjectName("ManagerAppearanceModule(Clone)"));
        Assert.False(TextRules.LooksLikeGameObjectName("AFC Telford"));
        Assert.False(TextRules.ClubNamesMatch("AFC Telford", "Fortaleza F.C."));
        Assert.True(TextRules.ClubNamesMatch("AFC Telford", "AFC Telford"));
        Assert.False(TextRules.ClubNamesMatch("Spurs", "AFC Telford"));
    }

    [Fact]
    public void LeagueMenu_ShowsWhenNameAndTabsArePresent()
    {
        Assert.True(TextRules.IsLeagueMenuPage("Premier Division", 8));
        Assert.True(TextRules.IsLeagueMenuPage("Premier League", 8));
        Assert.False(TextRules.IsLeagueMenuPage("Premier Division", 0));
        Assert.False(TextRules.IsLeagueMenuPage(null, 8));
        Assert.False(TextRules.IsLeagueMenuPage("", 8));
    }

    [Fact]
    public void ClubName_RejectsTableHeadersAndNumbers()
    {
        Assert.False(TextRules.IsLikelyClubName("Pts"));
        Assert.False(TextRules.IsLikelyClubName("12"));
        Assert.False(TextRules.IsLikelyClubName("29,500 all-seater"));
        Assert.True(TextRules.IsLikelyClubName("Club Atlético Tucumán"));
        Assert.True(TextRules.IsLikelyClubName("CEC"));
        Assert.True(TextRules.IsLikelyClubName("GRE"));
        Assert.True(TextRules.IsLikelyClubName("FLA"));
    }

    [Fact]
    public void SquadName_AcceptsReserveAndYouthSides()
    {
        Assert.True(TextRules.IsLikelySquadName("Club Atlético Tucumán Reserves", "Club Atlético Tucumán"));
        Assert.True(TextRules.IsLikelySquadName("Club Atlético Tucumán Under 20s", "Club Atlético Tucumán"));
        Assert.True(TextRules.IsLikelySquadName("First Team", "Club Atlético Tucumán"));
        Assert.True(TextRules.IsLikelySquadName("Under 21s", "Club Atlético Tucumán"));
        Assert.False(TextRules.IsLikelySquadName("Get Team Report", "Club Atlético Tucumán"));
        Assert.False(TextRules.IsLikelySquadName("Sunderland Overview", "Sunderland"));
        Assert.False(TextRules.IsLikelySquadName("Sunderland Squad", "Sunderland"));
        Assert.False(TextRules.IsLikelySquadName("AFC Telford United Squad", "AFC Telford"));
        Assert.False(TextRules.IsLikelySquadName("Premier League", "Spurs"));
        Assert.False(TextRules.IsLikelySquadName("Premier League", null));
        Assert.False(TextRules.IsLikelySquadName("Bergvall", "Spurs"));
        Assert.True(TextRules.IsScoutRole("Chief Scout"));
        Assert.True(TextRules.IsScoutRole("Scout"));
    }

    [Fact]
    public void ScoutName_RejectsNavigationLabels()
    {
        Assert.False(TextRules.IsLikelyScoutName("Navigation: Back"));
        Assert.False(TextRules.IsLikelyScoutName("Jump to Bookmarks"));
        Assert.False(TextRules.IsLikelyScoutName("Go To: FM Menu"));
        Assert.True(TextRules.IsLikelyScoutName("Nick Theslof"));
        Assert.False(TextRules.IsLikelyScoutName("Youth Recruitment"));
        Assert.False(TextRules.IsLikelyScoutName("Average Age"));
        Assert.False(TextRules.IsLikelyScoutName("Estimated Value"));
        Assert.False(TextRules.IsLikelyScoutName("Youth Coaching"));
        Assert.False(TextRules.IsLikelyScoutName("AFC Telford Stadium"));
        Assert.False(TextRules.IsLikelyScoutName("Corporate Facilities"));
    }

    [Fact]
    public void LeagueHeader_NeedsTableWords()
    {
        Assert.True(TextRules.LooksLikeLeagueTableHeader(new[] { "Pos", "Club", "Pts" }));
        Assert.False(TextRules.LooksLikeLeagueTableHeader(new[] { "Overview", "Transfers" }));
    }
}
