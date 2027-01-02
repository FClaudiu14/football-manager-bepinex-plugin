using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Fm27LeagueTeamReports;

internal static class DumpRows
{
    private static readonly Regex RowPattern = new(
        @"^(-?\d+(?:\.\d+)?),(-?\d+(?:\.\d+)?)\s+(\d+(?:\.\d+)?)x(\d+(?:\.\d+)?)\s+\[([^\]]*)\]\s+(.*)$",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    public static List<ScreenTextRow> ParseAll(IEnumerable<string> lines)
    {
        var rows = new List<ScreenTextRow>();
        foreach (var line in lines)
        {
            if (TryParse(line, out var row))
            {
                rows.Add(row);
            }
        }

        return rows;
    }

    public static bool TryParse(string? line, out ScreenTextRow row)
    {
        row = default;
        if (string.IsNullOrWhiteSpace(line))
        {
            return false;
        }

        var match = RowPattern.Match(line.Trim());
        if (!match.Success)
        {
            return false;
        }

        var x = float.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
        var y = float.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture);
        var width = float.Parse(match.Groups[3].Value, CultureInfo.InvariantCulture);
        var height = float.Parse(match.Groups[4].Value, CultureInfo.InvariantCulture);
        var name = match.Groups[5].Value;
        var text = match.Groups[6].Value;
        row = new ScreenTextRow(x, y, width, height, name, text, IsOnScreen(x, y, width, height));
        return true;
    }

    public static bool IsOnScreen(float x, float y, float width, float height)
    {
        if (width <= 1f || height <= 1f)
        {
            return false;
        }

        return y > -20f && x > -40f;
    }
}
