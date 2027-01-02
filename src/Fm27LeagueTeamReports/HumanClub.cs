using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine.UIElements;

namespace Fm27LeagueTeamReports;

internal static class HumanClub
{
    private static string? _cached;
    private static bool _searchedGame;

    public static string? Read(IReadOnlyList<string> leagueClubs)
    {
        if (TextRules.IsUsableManagedClubName(_cached))
        {
            return MatchLeague(_cached, leagueClubs) ?? _cached;
        }

        _cached = null;
        _searchedGame = false;

        var fromUi = ReadFromUi(leagueClubs);
        if (TextRules.IsUsableManagedClubName(fromUi))
        {
            _cached = MatchLeague(fromUi, leagueClubs) ?? fromUi;
            Plugin.Log.LogInfo("Managed club from the screen: " + _cached);
            return _cached;
        }

        var rawGame = StripSquadSize(ReadFromGame());
        if (!string.IsNullOrWhiteSpace(rawGame) && !TextRules.IsUsableManagedClubName(rawGame))
        {
            Plugin.Log.LogInfo("Ignored a game-data name that is not a club: " + rawGame);
        }

        var fromGame = TextRules.PreferManagedClubName(null, rawGame);
        if (!string.IsNullOrWhiteSpace(fromGame))
        {
            var matched = MatchLeague(fromGame, leagueClubs);
            if (leagueClubs.Count > 0 && matched == null)
            {
                Plugin.Log.LogInfo("Ignored a game-data name that is not in this league: " + fromGame);
            }
            else
            {
                _cached = matched ?? fromGame;
                Plugin.Log.LogInfo("Managed club from game data: " + _cached);
                return _cached;
            }
        }

        Plugin.Log.LogInfo("Managed club was not found on the match banner.");
        return null;
    }

    public static void Remember(string clubName)
    {
        if (TextRules.IsUsableManagedClubName(clubName))
        {
            _cached = clubName;
        }
    }

    public static bool Matches(string clubName, string? managedClub)
    {
        if (string.IsNullOrWhiteSpace(clubName) || string.IsNullOrWhiteSpace(managedClub))
        {
            return false;
        }

        return TextRules.ClubNamesMatch(clubName, managedClub);
    }

    private static string? ReadFromGame()
    {
        if (_searchedGame && !string.IsNullOrWhiteSpace(_cached))
        {
            return _cached;
        }

        _searchedGame = true;
        try
        {
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type[] types;
                try
                {
                    types = assembly.GetTypes();
                }
                catch (Exception)
                {
                    continue;
                }

                foreach (var type in types)
                {
                    var typeName = type.Name ?? "";
                    if (typeName.IndexOf("Module", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        continue;
                    }

                    if (typeName.IndexOf("Human", StringComparison.OrdinalIgnoreCase) < 0 &&
                        typeName.IndexOf("Manager", StringComparison.OrdinalIgnoreCase) < 0)
                    {
                        continue;
                    }

                    var name = ReadClubFromObject(TryStaticValue(type));
                    if (TextRules.IsUsableManagedClubName(name))
                    {
                        return name;
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Plugin.Log.LogWarning("Could not read the managed club from game data: " + ex.Message);
        }

        return null;
    }

    private static string? ReadFromUi(IReadOnlyList<string> leagueClubs)
    {
        var banner = ReadBannerClub(leagueClubs);
        if (TextRules.IsUsableManagedClubName(banner))
        {
            return MatchLeague(banner, leagueClubs) ?? banner;
        }

        var managerClub = ReadClubBesideManager();
        if (TextRules.IsUsableManagedClubName(managerClub))
        {
            return MatchLeague(managerClub, leagueClubs) ?? managerClub;
        }

        var opponentClub = ReadClubOppositeOpponent(leagueClubs);
        if (TextRules.IsUsableManagedClubName(opponentClub))
        {
            return opponentClub;
        }

        try
        {
            foreach (var root in UiScan.FindRoots())
            {
                var found = TextRules.PreferManagedClubName(null, ReadBindingClub(root, 0));
                if (!string.IsNullOrWhiteSpace(found))
                {
                    return MatchLeague(found, leagueClubs) ?? found;
                }
            }
        }
        catch (Exception ex)
        {
            Plugin.Log.LogWarning("Could not read the managed club from the screen bindings: " + ex.Message);
        }

        return null;
    }

    private static string? ReadBannerClub(IReadOnlyList<string> leagueClubs)
    {
        var besideManager = ReadClubAboveBannerManager();
        if (TextRules.IsUsableManagedClubName(besideManager))
        {
            return MatchLeague(besideManager, leagueClubs) ?? besideManager;
        }

        UiNode? rightClub = null;
        UiNode? bannerClub = null;
        UiNode? leagueClub = null;
        var clubCount = 0;
        foreach (var node in UiScan.CollectTextNodes())
        {
            if (!node.OnScreen || node.Bound.height < 16f || node.Bound.y < 90f || node.Bound.y > 220f)
            {
                continue;
            }

            var namedClub = string.Equals(node.Name, "ClubName", StringComparison.OrdinalIgnoreCase);
            if (!namedClub && node.Bound.x < 1000f)
            {
                continue;
            }

            var name = StripSquadSize(node.Text);
            if (!TextRules.IsUsableManagedClubName(name))
            {
                continue;
            }

            if (namedClub)
            {
                clubCount++;
                if (rightClub == null || node.Bound.x > rightClub.Bound.x)
                {
                    rightClub = node;
                }

                if (node.Bound.x >= 1000f && (bannerClub == null || node.Bound.x > bannerClub.Bound.x))
                {
                    bannerClub = node;
                }
            }

            if (node.Bound.x >= 1000f && MatchLeague(name, leagueClubs) != null &&
                (leagueClub == null || node.Bound.x > leagueClub.Bound.x))
            {
                leagueClub = node;
            }
        }

        if (bannerClub != null)
        {
            var bannerName = StripSquadSize(bannerClub.Text);
            return MatchLeague(bannerName, leagueClubs) ?? bannerName;
        }

        if (leagueClub != null)
        {
            return StripSquadSize(leagueClub.Text);
        }

        if (rightClub == null)
        {
            return null;
        }

        if (clubCount == 1 && rightClub.Bound.x < 1000f && ReadClubBesideManager() == null)
        {
            return null;
        }

        return StripSquadSize(rightClub.Text);
    }

    private static string? ReadClubAboveBannerManager()
    {
        foreach (var manager in UiScan.CollectTextNodes())
        {
            if (!manager.OnScreen || manager.Bound.x < 1000f || manager.Bound.y < 160f || manager.Bound.y > 230f)
            {
                continue;
            }

            if (!manager.Text.Contains(' ') || !TextRules.IsLikelyScoutName(manager.Text))
            {
                continue;
            }

            string? named = null;
            string? fallback = null;
            foreach (var club in UiScan.CollectTextNodes())
            {
                if (!club.OnScreen || club.Bound.height < 16f)
                {
                    continue;
                }

                if (club.Bound.y + club.Bound.height < manager.Bound.y - 8f || club.Bound.y > manager.Bound.y)
                {
                    continue;
                }

                if (Math.Abs(club.Bound.x - manager.Bound.x) > 140f)
                {
                    continue;
                }

                var name = StripSquadSize(club.Text);
                if (!TextRules.IsUsableManagedClubName(name) || TextRules.SameName(name, manager.Text))
                {
                    continue;
                }

                if (string.Equals(club.Name, "ClubName", StringComparison.OrdinalIgnoreCase))
                {
                    named = name;
                    break;
                }

                if (club.Bound.x >= 1000f && fallback == null)
                {
                    fallback = name;
                }
            }

            if (!string.IsNullOrWhiteSpace(named))
            {
                return named;
            }

            if (!string.IsNullOrWhiteSpace(fallback))
            {
                return fallback;
            }
        }

        return null;
    }

    private static string? ReadClubBesideManager()
    {
        var manager = ReadHumanManagerName() ?? ReadManagerNameFromBanner();
        if (string.IsNullOrWhiteSpace(manager))
        {
            return null;
        }

        foreach (var node in UiScan.CollectTextNodes())
        {
            if (!node.OnScreen || !string.Equals(node.Name, "ClubName", StringComparison.OrdinalIgnoreCase) || node.Bound.height < 18f)
            {
                continue;
            }

            foreach (var other in UiScan.CollectTextNodes())
            {
                if (!other.OnScreen || !TextRules.SameName(other.Text, manager))
                {
                    continue;
                }

                if (other.Bound.y < node.Bound.y || other.Bound.y > node.Bound.y + 56f)
                {
                    continue;
                }

                if (Math.Abs(other.Bound.x - node.Bound.x) > 120f)
                {
                    continue;
                }

                var name = StripSquadSize(node.Text);
                if (TextRules.IsUsableManagedClubName(name))
                {
                    return name;
                }
            }
        }

        return null;
    }

    private static string? ReadManagerNameFromBanner()
    {
        foreach (var node in UiScan.CollectTextNodes())
        {
            if (!node.OnScreen || !string.Equals(node.Name, "ClubName", StringComparison.OrdinalIgnoreCase) || node.Bound.height < 18f)
            {
                continue;
            }

            if (node.Bound.y < 90f || node.Bound.y > 220f || node.Bound.x < 1000f)
            {
                continue;
            }

            foreach (var other in UiScan.CollectTextNodes())
            {
                if (!other.OnScreen || other.Bound.y < node.Bound.y || other.Bound.y > node.Bound.y + 56f)
                {
                    continue;
                }

                if (Math.Abs(other.Bound.x - node.Bound.x) > 120f)
                {
                    continue;
                }

                if (other.Text.Contains(' ') && TextRules.IsLikelyScoutName(other.Text))
                {
                    return other.Text;
                }
            }
        }

        return null;
    }

    private static string? ReadClubOppositeOpponent(IReadOnlyList<string> leagueClubs)
    {
        var opponent = ReadNextOpponent();
        if (string.IsNullOrWhiteSpace(opponent))
        {
            return null;
        }

        string? other = null;
        var others = 0;
        foreach (var node in UiScan.CollectTextNodes())
        {
            if (!node.OnScreen || !string.Equals(node.Name, "ClubName", StringComparison.OrdinalIgnoreCase) || node.Bound.height < 18f || node.Bound.y > 220f)
            {
                continue;
            }

            var name = StripSquadSize(node.Text);
            if (!TextRules.IsUsableManagedClubName(name) || TextRules.SameName(name, opponent) || TextRules.ClubNamesMatch(name, opponent))
            {
                continue;
            }

            others++;
            other = MatchLeague(name, leagueClubs) ?? name;
        }

        return others == 1 ? other : null;
    }

    private static string? ReadHumanManagerName()
    {
        try
        {
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type[] types;
                try
                {
                    types = assembly.GetTypes();
                }
                catch (Exception)
                {
                    continue;
                }

                foreach (var type in types)
                {
                    if ((type.Name ?? "").IndexOf("Human", StringComparison.OrdinalIgnoreCase) < 0)
                    {
                        continue;
                    }

                    var value = TryStaticValue(type);
                    var name = ReadNamedValue(value, "Name", "FullName", "PersonName", "KnownAs");
                    if (!string.IsNullOrWhiteSpace(name) && name.Contains(' '))
                    {
                        return name;
                    }
                }
            }
        }
        catch (Exception)
        {
            // The human manager name is optional.
        }

        return null;
    }

    private static string? ReadBindingClub(VisualElement element, int depth)
    {
        if (element == null || depth > 40)
        {
            return null;
        }

        foreach (var propertyName in new[] { "bindingPath", "BindingPath", "dataSourcePath", "viewDataKey" })
        {
            try
            {
                var property = element.GetType().GetProperty(propertyName);
                var value = property?.GetValue(element) as string;
                if (string.IsNullOrWhiteSpace(value) || value.IndexOf("human", StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                var text = UiScan.TryCastElement<TextElement>(element)?.text;
                var cleaned = StripSquadSize(text);
                if (!string.IsNullOrWhiteSpace(cleaned))
                {
                    return cleaned;
                }
            }
            catch (Exception)
            {
                // Try the next binding field.
            }
        }

        foreach (var child in UiScan.ChildrenOf(element))
        {
            var found = ReadBindingClub(child, depth + 1);
            if (!string.IsNullOrWhiteSpace(found))
            {
                return found;
            }
        }

        return null;
    }

    private static object? TryStaticValue(Type type)
    {
        foreach (var name in new[] { "Instance", "instance", "Current", "Human", "human" })
        {
            try
            {
                var property = type.GetProperty(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
                if (property != null)
                {
                    return property.GetValue(null);
                }

                var field = type.GetField(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
                if (field != null)
                {
                    return field.GetValue(null);
                }
            }
            catch (Exception)
            {
                // Keep looking.
            }
        }

        return null;
    }

    private static string? ReadClubFromObject(object? value)
    {
        if (value == null)
        {
            return null;
        }

        var team = ReadMember(value, "team", "Team", "club", "Club");
        var name = ReadNamedValue(team ?? value, "Name", "ClubName", "ShortName", "name");
        return StripSquadSize(name);
    }

    private static object? ReadMember(object value, params string[] names)
    {
        foreach (var name in names)
        {
            try
            {
                var property = value.GetType().GetProperty(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                if (property != null)
                {
                    return property.GetValue(value);
                }

                var field = value.GetType().GetField(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                if (field != null)
                {
                    return field.GetValue(value);
                }
            }
            catch (Exception)
            {
                // Try the next member.
            }
        }

        return null;
    }

    private static string? ReadNamedValue(object? value, params string[] names)
    {
        if (value == null)
        {
            return null;
        }

        if (value is string text)
        {
            return text;
        }

        var member = ReadMember(value, names);
        return member as string ?? member?.ToString();
    }

    private static string? ReadNextOpponent()
    {
        foreach (var node in UiScan.CollectTextNodes())
        {
            if (!node.OnScreen || node.Bound.y > 50f || node.Bound.x < 1500f)
            {
                continue;
            }

            if (TextRules.ContainsName(node.Text, "In ") || TextRules.SameName(node.Text, "Continue"))
            {
                continue;
            }

            if (TextRules.IsLikelyClubName(node.Text) && node.Bound.y >= 20f)
            {
                return node.Text;
            }
        }

        return null;
    }

    private static string? MatchLeague(string? raw, IReadOnlyList<string> leagueClubs)
    {
        var cleaned = StripSquadSize(raw);
        if (string.IsNullOrWhiteSpace(cleaned))
        {
            return null;
        }

        foreach (var club in leagueClubs)
        {
            if (TextRules.SameName(club, cleaned))
            {
                return club;
            }
        }

        foreach (var club in leagueClubs)
        {
            if (Matches(club, cleaned))
            {
                return club;
            }
        }

        return null;
    }

    internal static string StripSquadSize(string? value)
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
