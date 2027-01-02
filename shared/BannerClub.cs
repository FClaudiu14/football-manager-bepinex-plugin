using System;
using System.Collections.Generic;

namespace Fm27LeagueTeamReports;

internal static class BannerClub
{
    public static string? Read(IReadOnlyList<ScreenTextRow> rows)
    {
        return Read(rows, null);
    }

    public static string? Read(IReadOnlyList<ScreenTextRow> rows, string? humanManager)
    {
        var managerName = TextRules.Normalize(humanManager);
        if (managerName.Length > 0)
        {
            var named = ClubBesideManager(rows, managerName);
            if (TextRules.IsUsableManagedClubName(named))
            {
                return named;
            }
        }

        string? offScreen = null;
        foreach (var manager in rows)
        {
            if (!IsBannerManager(manager))
            {
                continue;
            }

            if (managerName.Length > 0 && !TextRules.SameName(manager.Text, managerName))
            {
                continue;
            }

            var club = ClubNameAbove(rows, manager);
            if (!TextRules.IsUsableManagedClubName(club) || IsNextOpponent(rows, club))
            {
                continue;
            }

            if (manager.OnScreen)
            {
                return club;
            }

            offScreen ??= club;
        }

        return offScreen ?? ClubOppositeOpponent(rows);
    }

    public static bool IsBannerManager(ScreenTextRow row)
    {
        if (!IsBannerSlot(row) || row.Y < 160f || row.Y > 230f)
        {
            return false;
        }

        return TextRules.IsLikelyBannerManagerName(row.Text);
    }

    private static bool IsBannerSlot(ScreenTextRow row)
    {
        // The match banner can sit off to the left of the visible page, with a
        // negative X, and still name the two clubs and managers.
        return row.Height > 1f && row.Width > 1f && row.Y > -20f;
    }

    private static string? ClubBesideManager(IReadOnlyList<ScreenTextRow> rows, string managerName)
    {
        string? offScreen = null;
        foreach (var manager in rows)
        {
            if (!IsBannerSlot(manager) || !TextRules.SameName(manager.Text, managerName))
            {
                continue;
            }

            if (manager.Y < 160f || manager.Y > 230f)
            {
                continue;
            }

            var club = ClubNameAbove(rows, manager);
            if (!TextRules.IsUsableManagedClubName(club))
            {
                continue;
            }

            if (manager.OnScreen)
            {
                return club;
            }

            offScreen ??= club;
        }

        return offScreen;
    }

    private static string? ClubNameAbove(IReadOnlyList<ScreenTextRow> rows, ScreenTextRow manager)
    {
        foreach (var club in rows)
        {
            if (!IsBannerSlot(club) || club.Height < 16f)
            {
                continue;
            }

            if (!string.Equals(club.Name, "ClubName", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (club.Y + club.Height < manager.Y - 8f || club.Y > manager.Y)
            {
                continue;
            }

            if (Math.Abs(club.X - manager.X) > 140f)
            {
                continue;
            }

            var name = StripSquadSize(club.Text);
            if (!TextRules.IsUsableManagedClubName(name) || TextRules.SameName(name, manager.Text))
            {
                continue;
            }

            return name;
        }

        return null;
    }

    private static string? ClubOppositeOpponent(IReadOnlyList<ScreenTextRow> rows)
    {
        var opponent = NextOpponent(rows);
        string? found = null;
        foreach (var manager in rows)
        {
            if (!IsBannerManager(manager))
            {
                continue;
            }

            var club = ClubNameAbove(rows, manager);
            if (!TextRules.IsUsableManagedClubName(club))
            {
                continue;
            }

            if (!string.IsNullOrWhiteSpace(opponent) &&
                (TextRules.SameName(club, opponent) || TextRules.ClubNamesMatch(club, opponent)))
            {
                continue;
            }

            if (found != null && !TextRules.SameName(found, club) && !TextRules.ClubNamesMatch(found, club))
            {
                return null;
            }

            found = club;
        }

        return found;
    }

    private static bool IsNextOpponent(IReadOnlyList<ScreenTextRow> rows, string? club)
    {
        var opponent = NextOpponent(rows);
        if (string.IsNullOrWhiteSpace(opponent) || string.IsNullOrWhiteSpace(club))
        {
            return false;
        }

        return TextRules.SameName(club, opponent) || TextRules.ClubNamesMatch(club, opponent);
    }

    private static string? NextOpponent(IReadOnlyList<ScreenTextRow> rows)
    {
        foreach (var row in rows)
        {
            if (!row.OnScreen || row.Y > 50f || row.X < 1500f)
            {
                continue;
            }

            if (TextRules.ContainsName(row.Text, "In ") || TextRules.SameName(row.Text, "Continue"))
            {
                continue;
            }

            if (TextRules.IsLikelyClubName(row.Text) && row.Y >= 20f)
            {
                return TextRules.Normalize(row.Text);
            }
        }

        return null;
    }

    private static string StripSquadSize(string? value)
    {
        var text = TextRules.Normalize(value);
        if (text.Length == 0)
        {
            return "";
        }

        var lastSpace = text.LastIndexOf(' ');
        if (lastSpace > 0 && int.TryParse(text[(lastSpace + 1)..], out _))
        {
            return text[..lastSpace];
        }

        return text;
    }
}
