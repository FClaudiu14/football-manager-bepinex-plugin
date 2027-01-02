using System;
using System.Collections.Generic;

namespace Fm27LeagueTeamReports;

internal static class BannerClub
{
    public static string? Read(IReadOnlyList<ScreenTextRow> rows)
    {
        foreach (var manager in rows)
        {
            if (!IsBannerManager(manager))
            {
                continue;
            }

            var club = ClubNameAbove(rows, manager);
            if (TextRules.IsUsableManagedClubName(club))
            {
                return club;
            }
        }

        return RightBannerClubName(rows);
    }

    public static bool IsBannerManager(ScreenTextRow row)
    {
        if (!row.OnScreen || row.X < 1000f || row.Y < 160f || row.Y > 230f)
        {
            return false;
        }

        return TextRules.IsLikelyBannerManagerName(row.Text);
    }

    private static string? ClubNameAbove(IReadOnlyList<ScreenTextRow> rows, ScreenTextRow manager)
    {
        foreach (var club in rows)
        {
            if (!club.OnScreen || club.Height < 16f)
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

    private static string? RightBannerClubName(IReadOnlyList<ScreenTextRow> rows)
    {
        ScreenTextRow? best = null;
        foreach (var row in rows)
        {
            if (!row.OnScreen || row.Height < 16f || row.Y < 90f || row.Y > 220f || row.X < 1000f)
            {
                continue;
            }

            if (!string.Equals(row.Name, "ClubName", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var name = StripSquadSize(row.Text);
            if (!TextRules.IsUsableManagedClubName(name))
            {
                continue;
            }

            if (best == null || row.X > best.Value.X)
            {
                best = row;
            }
        }

        return best == null ? null : StripSquadSize(best.Value.Text);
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
