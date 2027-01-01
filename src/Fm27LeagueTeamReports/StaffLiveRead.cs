using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;

namespace Fm27LeagueTeamReports;

internal static class StaffLiveRead
{
    public static List<ScoutRow> TryRead()
    {
        var rows = new List<ScoutRow>();
        try
        {
            var human = FindHuman();
            if (human == null)
            {
                Plugin.Log.LogInfo("No safe live scout list: the human manager object was not found.");
                return rows;
            }

            var club = ReadMember(human, "Club", "club", "Team", "team");
            if (club == null)
            {
                Plugin.Log.LogInfo("No safe live scout list: the managed club object was not found.");
                return rows;
            }

            foreach (var staff in EnumerateStaff(club))
            {
                var job = ReadText(staff, "Job", "ClubJob", "job", "Role", "role");
                if (!TextRules.IsScoutRole(job) && !TextRules.SameName(job, "Scout") && !TextRules.SameName(job, "Chief Scout"))
                {
                    continue;
                }

                var name = ReadText(staff, "Name", "FullName", "PersonName", "KnownAs", "name");
                var jca = ReadRating(staff, "JudgingPlayerAbility", "JCA", "judgingPlayerAbility");
                var jpa = ReadRating(staff, "JudgingPlayerPotential", "JPA", "judgingPlayerPotential");
                if (!TextRules.IsLikelyScoutName(name) || (!name!.Contains(' ') && !name.Contains('\'')) || jca == null || jpa == null)
                {
                    continue;
                }

                var exists = false;
                foreach (var seen in rows)
                {
                    if (TextRules.SameName(seen.Name, name))
                    {
                        exists = true;
                        break;
                    }
                }

                if (!exists)
                {
                    rows.Add(new ScoutRow(name!, jca, jpa));
                }
            }
        }
        catch (Exception ex)
        {
            Plugin.Log.LogWarning("Live scout read failed: " + ex.Message);
            rows.Clear();
        }

        if (rows.Count < 3)
        {
            Plugin.Log.LogInfo("No safe live scout list. Reading Recruitment Team instead.");
            rows.Clear();
            return rows;
        }

        Plugin.Log.LogInfo("Live scout list: " + rows.Count + " scouts.");
        return rows;
    }

    private static object? FindHuman()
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
                if (typeName.IndexOf("BindingSubsystem", StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                var instance = TryStaticValue(type);
                var human = ReadMember(instance, "Human", "human");
                if (human != null)
                {
                    return human;
                }

                var fromPath = ReadPath(instance, "Human") ?? ReadPath(instance, "human");
                if (fromPath != null)
                {
                    return fromPath;
                }
            }
        }

        return null;
    }

    private static List<object> EnumerateStaff(object club)
    {
        var items = new List<object>();
        foreach (var name in new[] { "Staff", "staff", "RecruitmentTeam", "Employees", "NonPlayers" })
        {
            var value = ReadMember(club, name);
            foreach (var item in Enumerate(value))
            {
                items.Add(item);
            }

            if (items.Count > 0)
            {
                return items;
            }
        }

        return items;
    }

    private static IEnumerable<object> Enumerate(object? raw)
    {
        if (raw == null)
        {
            yield break;
        }

        if (raw is IEnumerable enumerable and not string)
        {
            foreach (var item in enumerable)
            {
                if (item != null)
                {
                    yield return item;
                }
            }

            yield break;
        }

        var countValue = ReadMember(raw, "Count", "Length", "count");
        if (countValue == null || !int.TryParse(countValue.ToString(), out var count) || count <= 0 || count > 200)
        {
            yield break;
        }

        var indexer = raw.GetType().GetProperty("Item");
        if (indexer == null)
        {
            yield break;
        }

        for (var i = 0; i < count; i++)
        {
            object? item = null;
            try
            {
                item = indexer.GetValue(raw, new object[] { i });
            }
            catch (Exception)
            {
                // Skip a staff row the game replaced.
            }

            if (item != null)
            {
                yield return item;
            }
        }
    }

    private static object? ReadPath(object? root, string path)
    {
        if (root == null)
        {
            return null;
        }

        foreach (var methodName in new[] { "GetValue", "Get", "Resolve", "Find" })
        {
            try
            {
                var method = root.GetType().GetMethod(methodName, new[] { typeof(string) });
                if (method != null)
                {
                    return method.Invoke(root, new object[] { path });
                }
            }
            catch (Exception)
            {
                // Try the next lookup.
            }
        }

        return ReadMember(root, path);
    }

    private static string? ReadText(object value, params string[] names)
    {
        var member = ReadMember(value, names);
        var text = member as string ?? member?.ToString();
        return string.IsNullOrWhiteSpace(text) ? null : TextRules.Normalize(text);
    }

    private static string? ReadRating(object value, params string[] names)
    {
        var member = ReadMember(value, names);
        if (member == null)
        {
            var attributes = ReadMember(value, "Attributes", "attributes", "StaffAttributes");
            if (attributes != null)
            {
                member = ReadMember(attributes, names);
            }
        }

        if (member == null)
        {
            return null;
        }

        if (!int.TryParse(member.ToString(), out var rating))
        {
            return null;
        }

        return rating is >= 1 and <= 20 ? rating.ToString() : null;
    }

    private static object? TryStaticValue(Type type)
    {
        foreach (var name in new[] { "Instance", "instance", "Current" })
        {
            try
            {
                var property = type.GetProperty(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
                if (property != null)
                {
                    return property.GetValue(null);
                }
            }
            catch (Exception)
            {
                // Keep looking.
            }
        }

        return null;
    }

    private static object? ReadMember(object? value, params string[] names)
    {
        if (value == null)
        {
            return null;
        }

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
}
