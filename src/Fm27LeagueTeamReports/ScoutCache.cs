using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;

namespace Fm27LeagueTeamReports;

internal static class ScoutCache
{
    public static string FilePath => Path.Combine(Paths.ConfigPath, "fm27-team-reports-scouts.txt");

    public static List<ScoutRow> Load()
    {
        var rows = new List<ScoutRow>();
        try
        {
            if (!File.Exists(FilePath))
            {
                return rows;
            }

            foreach (var line in File.ReadAllLines(FilePath))
            {
                var parts = line.Split('|');
                if (parts.Length < 3)
                {
                    continue;
                }

                var name = TextRules.Normalize(parts[0]);
                var jca = parts[1].Trim();
                var jpa = parts[2].Trim();
                if (!TextRules.IsLikelyScoutName(name) || (!name.Contains(' ') && !name.Contains('\'')))
                {
                    continue;
                }

                rows.Add(new ScoutRow(name, jca, jpa));
            }
        }
        catch (Exception ex)
        {
            Plugin.Log.LogWarning("Could not read the saved scout list: " + ex.Message);
        }

        return rows;
    }

    public static void Save(IReadOnlyList<ScoutRow> scouts)
    {
        try
        {
            Directory.CreateDirectory(Paths.ConfigPath);
            var lines = new List<string>();
            foreach (var scout in scouts)
            {
                if (!TextRules.IsLikelyScoutName(scout.Name))
                {
                    continue;
                }

                lines.Add(scout.Name + "|" + scout.Jca + "|" + scout.Jpa);
            }

            File.WriteAllLines(FilePath, lines);
            Plugin.Log.LogInfo("Saved " + lines.Count + " scouts.");
        }
        catch (Exception ex)
        {
            Plugin.Log.LogWarning("Could not save the scout list: " + ex.Message);
        }
    }
}
