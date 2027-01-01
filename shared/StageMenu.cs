using System;
using System.Collections.Generic;

namespace Fm27LeagueTeamReports;

internal static class StageMenu
{
    public static TableCell? SecondDropdown(IReadOnlyList<TableCell> cells)
    {
        var row = new List<TableCell>();
        foreach (var cell in cells)
        {
            if (!IsDropdownLabel(cell))
            {
                continue;
            }

            row.Add(cell);
        }

        row.Sort((a, b) => a.X.CompareTo(b.X));
        return row.Count >= 2 ? row[1] : null;
    }

    private static bool IsDropdownLabel(TableCell cell)
    {
        if (!string.Equals(cell.Name, "label", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (cell.Y < 100f || cell.Y > 160f || cell.X < 0f || cell.X > 1400f)
        {
            return false;
        }

        if (TextRules.SameName(cell.Text, "Stages") ||
            TextRules.SameName(cell.Text, "Overview") ||
            TextRules.SameName(cell.Text, "Current Season") ||
            TextRules.SameName(cell.Text, "Round"))
        {
            return false;
        }

        return cell.Text.Length >= 3;
    }

    public static bool IsOpenMenuItem(TableCell menu, TableCell item)
    {
        if (item.Y < menu.Y + 12f || item.Y > menu.Y + 220f)
        {
            return false;
        }

        return item.X >= menu.X - 24f && item.X <= menu.X + 260f;
    }

    public static bool IsSubmenuItem(TableCell parent, TableCell item)
    {
        if (item.Y < parent.Y - 8f || item.Y > parent.Y + 180f)
        {
            return false;
        }

        return item.X >= parent.X + Math.Max(40f, parent.Width) - 12f &&
               item.X <= parent.X + Math.Max(40f, parent.Width) + 200f;
    }
}
