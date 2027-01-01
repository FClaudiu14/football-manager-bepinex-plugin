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
        if (!string.IsNullOrWhiteSpace(_cached) && IsLeagueClub(_cached, leagueClubs))
        {
            return MatchLeague(_cached, leagueClubs);
        }

        _cached = null;

        var fromGame = ReadFromGame();
        var gameClub = MatchLeague(fromGame, leagueClubs);
        if (!string.IsNullOrWhiteSpace(gameClub) && IsLeagueClub(gameClub, leagueClubs))
        {
            _cached = gameClub;
            Plugin.Log.LogInfo("Managed club from game data: " + _cached);
            return _cached;
        }

        var fromUi = ReadFromUi(leagueClubs);
        if (!string.IsNullOrWhiteSpace(fromUi) && IsLeagueClub(fromUi, leagueClubs))
        {
            _cached = fromUi;
            Plugin.Log.LogInfo("Managed club from the screen: " + _cached);
            return _cached;
        }

        return null;
    }

    public static void Remember(string clubName)
    {
        if (!string.IsNullOrWhiteSpace(clubName) && clubName.IndexOf("Module", StringComparison.OrdinalIgnoreCase) < 0)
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

        return TextRules.SameName(clubName, managedClub) ||
               TextRules.ContainsName(managedClub, clubName) ||
               TextRules.ContainsName(clubName, managedClub);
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
                    if (typeName.IndexOf("Human", StringComparison.OrdinalIgnoreCase) < 0 &&
                        typeName.IndexOf("Manager", StringComparison.OrdinalIgnoreCase) < 0)
                    {
                        continue;
                    }

                    var name = ReadClubFromObject(TryStaticValue(type));
                    if (!string.IsNullOrWhiteSpace(name))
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
        try
        {
            foreach (var root in UiScan.FindRoots())
            {
                var found = ReadBindingClub(root, 0);
                var matched = MatchLeague(found, leagueClubs);
                if (!string.IsNullOrWhiteSpace(matched))
                {
                    return matched;
                }
            }
        }
        catch (Exception ex)
        {
            Plugin.Log.LogWarning("Could not read the managed club from the screen bindings: " + ex.Message);
        }

        var opponent = ReadNextOpponent();
        if (!string.IsNullOrWhiteSpace(opponent))
        {
            string? other = null;
            var others = 0;
            foreach (var node in UiScan.CollectTextNodes())
            {
                if (!node.OnScreen || !string.Equals(node.Name, "ClubName", StringComparison.OrdinalIgnoreCase) || node.Bound.y > 220f)
                {
                    continue;
                }

                var matched = MatchLeague(node.Text, leagueClubs);
                if (string.IsNullOrWhiteSpace(matched) || !IsLeagueClub(matched, leagueClubs) || TextRules.SameName(matched, opponent) || TextRules.ContainsName(opponent, matched))
                {
                    continue;
                }

                others++;
                other = matched;
            }

            if (others == 1)
            {
                return other;
            }
        }

        var manager = ReadHumanManagerName();
        if (string.IsNullOrWhiteSpace(manager))
        {
            return null;
        }

        foreach (var node in UiScan.CollectTextNodes())
        {
            if (!node.OnScreen || !string.Equals(node.Name, "ClubName", StringComparison.OrdinalIgnoreCase))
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

                var matched = MatchLeague(node.Text, leagueClubs);
                if (!string.IsNullOrWhiteSpace(matched))
                {
                    return matched;
                }
            }
        }

        return null;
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

    private static bool IsLeagueClub(string? name, IReadOnlyList<string> leagueClubs)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return false;
        }

        foreach (var club in leagueClubs)
        {
            if (Matches(club, name))
            {
                return true;
            }
        }

        return false;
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
            if (Matches(club, cleaned))
            {
                return club;
            }
        }

        return cleaned;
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
