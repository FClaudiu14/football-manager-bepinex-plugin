using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Fm27LeagueTeamReports;

internal static class TextRules
{
    private static readonly HashSet<string> IgnoredLabels = new(StringComparer.OrdinalIgnoreCase)
    {
        "overview", "table", "fixtures", "results", "news", "transfers", "history",
        "statistics", "stats", "team report", "get team report", "apply for job",
        "declare interest in job", "in-game editor", "continue", "search", "messages",
        "portal", "squad", "tactics", "recruitment", "training", "club", "competitions",
        "pos", "p", "w", "d", "l", "pts", "gd", "gf", "ga", "form", "club", "team",
        "played", "points", "home", "away", "main stadium", "used capacity", "surface",
        "stadium condition", "pitch dimensions", "year built", "season ticket holders",
        "average season ticket price", "average ticket price", "key people", "veterans",
        "league history", "nickname", "region", "nation", "division", "professional status",
        "year founded", "reputation", "chairman", "head coach", "captain", "get team reports",
        "stop", "dump ui"
    };

    public static string StripMarkup(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        var builder = new StringBuilder(text.Length);
        var inside = false;
        foreach (var ch in text)
        {
            if (ch == '<')
            {
                inside = true;
                continue;
            }

            if (ch == '>')
            {
                inside = false;
                continue;
            }

            if (!inside)
            {
                builder.Append(ch);
            }
        }

        return builder.ToString();
    }

    public static string Normalize(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        var trimmed = StripMarkup(text).Trim();
        trimmed = StringSuffix.Replace(trimmed, string.Empty).Trim();
        var builder = new StringBuilder(trimmed.Length);
        var pendingSpace = false;
        foreach (var ch in trimmed)
        {
            if (char.IsWhiteSpace(ch))
            {
                pendingSpace = builder.Length > 0;
                continue;
            }

            if (pendingSpace)
            {
                builder.Append(' ');
                pendingSpace = false;
            }

            builder.Append(ch);
        }

        return builder.ToString();
    }

    public static string Fold(string? text)
    {
        var normalized = Normalize(text).ToLowerInvariant();
        var formD = normalized.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(formD.Length);
        foreach (var ch in formD)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
            {
                builder.Append(ch);
            }
        }

        return builder.ToString().Normalize(NormalizationForm.FormC);
    }

    public static bool SameName(string? left, string? right)
    {
        var a = Fold(left);
        var b = Fold(right);
        return a.Length > 0 && a == b;
    }

    public static bool ContainsName(string? haystack, string? needle)
    {
        var a = Fold(haystack);
        var b = Fold(needle);
        return b.Length > 0 && a.Contains(b, StringComparison.Ordinal);
    }

    public static bool ClubNamesMatch(string? left, string? right)
    {
        if (SameName(left, right))
        {
            return true;
        }

        var a = Fold(left);
        var b = Fold(right);
        if (a.Length < 5 || b.Length < 5)
        {
            return false;
        }

        return a.Contains(b, StringComparison.Ordinal) || b.Contains(a, StringComparison.Ordinal);
    }

    public static bool IsUsableManagedClubName(string? text)
    {
        var value = Normalize(text);
        if (!IsLikelyClubName(value) || value.Length < 5)
        {
            return false;
        }

        if (LooksLikeGameObjectName(value))
        {
            return false;
        }

        return true;
    }

    public static bool LooksLikeGameObjectName(string? text)
    {
        var value = Normalize(text);
        if (value.Length == 0)
        {
            return false;
        }

        return value.IndexOf("Module", StringComparison.OrdinalIgnoreCase) >= 0 ||
               value.IndexOf("Clone", StringComparison.OrdinalIgnoreCase) >= 0 ||
               value.IndexOf("GameObject", StringComparison.OrdinalIgnoreCase) >= 0 ||
               value.IndexOf('(') >= 0;
    }

    public static bool IsLeagueMenuPage(string? competition, int tabs)
    {
        return !string.IsNullOrWhiteSpace(competition) && tabs >= 3;
    }

    public static string? PreferManagedClubName(string? bannerClub, string? otherClub)
    {
        if (IsUsableManagedClubName(bannerClub))
        {
            return Normalize(bannerClub);
        }

        if (IsUsableManagedClubName(otherClub))
        {
            return Normalize(otherClub);
        }

        return null;
    }

    public static bool IsIgnoredLabel(string? text)
    {
        return IgnoredLabels.Contains(Normalize(text));
    }

    public static bool IsLikelyClubName(string? text)
    {
        var value = Normalize(text);
        if (value.Length < 3 || value.Length > 72)
        {
            return false;
        }

        if (IsIgnoredLabel(value) || IsMostlyNumeric(value) || LooksLikeDate(value))
        {
            return false;
        }

        if (value.Any(char.IsDigit) && value.Count(char.IsLetter) < 3)
        {
            return false;
        }

        if (value.IndexOf("seater", StringComparison.OrdinalIgnoreCase) >= 0 ||
            value.IndexOf("all-seater", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            return false;
        }

        return value.Any(char.IsLetter);
    }

    public static bool IsLikelyBannerManagerName(string? text)
    {
        var value = Normalize(text);
        if (!value.Contains(' ') || value.Any(char.IsDigit))
        {
            return false;
        }

        var folded = Fold(value);
        if (folded.Contains(" in ", StringComparison.Ordinal) ||
            folded.Contains("premier league", StringComparison.Ordinal) ||
            folded.Contains("league", StringComparison.Ordinal))
        {
            return false;
        }

        return IsLikelyScoutName(value);
    }

    public static bool IsLikelyScoutName(string? text)
    {
        var value = Normalize(text);
        if (value.Length < 3 || value.Length > 60)
        {
            return false;
        }

        if (IsIgnoredLabel(value) || IsMostlyNumeric(value))
        {
            return false;
        }

        var letters = value.Count(char.IsLetter);
        if (letters < 3)
        {
            return false;
        }

        var folded = Fold(value);
        if (folded is "average age" or "youth recruitment" or "youth coaching" or "estimated value" or "senior squad" or "scouting" or "recruitment team" or "club job")
        {
            return false;
        }

        // Scout rows are person names. A single token is allowed, but menu verbs are not.
        if (folded.Contains("report", StringComparison.Ordinal) ||
            folded.Contains("recruitment", StringComparison.Ordinal) ||
            folded.Contains("average age", StringComparison.Ordinal) ||
            folded.Contains("estimated value", StringComparison.Ordinal) ||
            folded.Contains("youth coaching", StringComparison.Ordinal) ||
            folded.Contains("coaching", StringComparison.Ordinal) ||
            folded.Contains("stadium", StringComparison.Ordinal) ||
            folded.Contains("facilit", StringComparison.Ordinal) ||
            folded.Contains("corporate", StringComparison.Ordinal) ||
            value.Contains("job", StringComparison.OrdinalIgnoreCase) ||
            value.Contains(':') ||
            value.StartsWith("Navigation", StringComparison.OrdinalIgnoreCase) ||
            value.StartsWith("Jump to", StringComparison.OrdinalIgnoreCase) ||
            value.StartsWith("Go To", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return true;
    }

    public static bool IsLikelySquadName(string? text, string? clubName)
    {
        var value = Normalize(text);
        var folded = Fold(value);
        if (folded.EndsWith(" overview", StringComparison.Ordinal) ||
            folded.EndsWith(" squad", StringComparison.Ordinal) ||
            folded.Contains("hold team meeting", StringComparison.Ordinal) ||
            folded.Contains("in-game editor", StringComparison.Ordinal))
        {
            return false;
        }
        if (folded is "first team" or "reserves" or "reserve team" or "b team" or "under 23s" or "under 21s" or "under 20s" or "under 19s" or "under 18s" or "under 17s" or "under 16s")
        {
            return true;
        }

        if (folded.StartsWith("under ", StringComparison.Ordinal) && folded.EndsWith("s", StringComparison.Ordinal))
        {
            return true;
        }

        if (!IsLikelyClubName(value) && !ContainsName(value, clubName))
        {
            return false;
        }

        if (IsIgnoredLabel(value))
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(clubName))
        {
            return false;
        }

        return ContainsName(value, clubName) || Fold(clubName).Contains(Fold(value), StringComparison.Ordinal);
    }

    public static bool IsScoutRole(string? text)
    {
        var folded = Fold(text);
        return folded is "scout" or "chief scout" or "first team scout" or "youth scout" or "recruitment analyst";
    }

    public static bool LooksLikeLeagueTableHeader(IEnumerable<string> labels)
    {
        var folded = labels.Select(Fold).Where(x => x.Length > 0).ToHashSet(StringComparer.Ordinal);
        var hits = 0;
        foreach (var marker in new[] { "pos", "pts", "pld", "played", "gd", "club", "team", "w", "d", "l" })
        {
            if (folded.Contains(marker))
            {
                hits++;
            }
        }

        return hits >= 2 || folded.Contains("league table");
    }

    private static bool IsMostlyNumeric(string value)
    {
        var digits = value.Count(char.IsDigit);
        var letters = value.Count(char.IsLetter);
        return digits > 0 && letters == 0;
    }

    private static bool LooksLikeDate(string value)
    {
        return value.Count(ch => ch == '/' || ch == '-' || ch == '.') >= 2 && value.Any(char.IsDigit);
    }

    private static readonly Regex StringSuffix = new(@"\s+-\s+string#\d+\s*$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
}
