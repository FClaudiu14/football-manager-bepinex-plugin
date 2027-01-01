using System;
using System.Collections.Generic;

namespace Fm27LeagueTeamReports;

internal readonly struct TableCell
{
    public TableCell(string text, string name, float x, float y, float width, float height)
    {
        Text = text;
        Name = name;
        X = x;
        Y = y;
        Width = width;
        Height = height;
    }

    public string Text { get; }
    public string Name { get; }
    public float X { get; }
    public float Y { get; }
    public float Width { get; }
    public float Height { get; }
}

internal static class LeagueTable
{
    public static List<TableCell> ClubsForCompetition(IReadOnlyList<TableCell> cells, string? competition)
    {
        var table = ChooseTable(cells, competition);
        var clubs = new List<TableCell>();
        if (table == null)
        {
            return clubs;
        }

        var positions = new List<TableCell>();
        foreach (var cell in cells)
        {
            if (!IsPosition(cell) || cell.Y <= table.Value.HeaderY + 4f)
            {
                continue;
            }

            if (Math.Abs(cell.X - table.Value.PosX) > 28f)
            {
                continue;
            }

            positions.Add(cell);
        }

        positions.Sort((a, b) => a.Y.CompareTo(b.Y));
        foreach (var position in positions)
        {
            TableCell? club = null;
            foreach (var cell in cells)
            {
                if (Math.Abs(cell.Y - position.Y) > 10f)
                {
                    continue;
                }

                if (cell.X < table.Value.TeamX - 24f || cell.X >= table.Value.StatX - 4f)
                {
                    continue;
                }

                if (!TextRules.IsLikelyClubName(cell.Text) || TextRules.SameName(cell.Text, competition))
                {
                    continue;
                }

                if (club == null || cell.X < club.Value.X)
                {
                    club = cell;
                }
            }

            if (club != null)
            {
                clubs.Add(club.Value);
            }
        }

        return clubs;
    }

    private static TableBand? ChooseTable(IReadOnlyList<TableCell> cells, string? competition)
    {
        TableBand? best = null;
        foreach (var team in cells)
        {
            if (!TextRules.SameName(team.Text, "Team") && !TextRules.SameName(team.Text, "Club"))
            {
                continue;
            }

            TableCell? pos = null;
            TableCell? stat = null;
            foreach (var cell in cells)
            {
                if (Math.Abs(cell.Y - team.Y) > 8f)
                {
                    continue;
                }

                if (TextRules.SameName(cell.Text, "Pos") && cell.X < team.X)
                {
                    pos = cell;
                }

                if ((TextRules.SameName(cell.Text, "Pld") || TextRules.SameName(cell.Text, "Pts")) && cell.X > team.X)
                {
                    if (stat == null || cell.X < stat.Value.X)
                    {
                        stat = cell;
                    }
                }
            }

            if (pos == null || stat == null)
            {
                continue;
            }

            var title = TitleAbove(cells, team);
            var matches = !string.IsNullOrWhiteSpace(competition) && TextRules.ContainsName(title, competition);
            var band = new TableBand(pos.Value.X, team.X, stat.Value.X, team.Y, matches);
            if (best == null ||
                (band.MatchesCompetition && !best.Value.MatchesCompetition) ||
                (band.MatchesCompetition == best.Value.MatchesCompetition && band.TeamX < best.Value.TeamX))
            {
                best = band;
            }
        }

        return best;
    }

    private static string TitleAbove(IReadOnlyList<TableCell> cells, TableCell team)
    {
        string title = "";
        var bestY = float.MinValue;
        foreach (var cell in cells)
        {
            if (cell.Y >= team.Y - 4f || cell.Y < team.Y - 90f)
            {
                continue;
            }

            if (cell.X < team.X - 90f || cell.X > team.X + 180f)
            {
                continue;
            }

            if (cell.Y > bestY && cell.Text.Length >= 3)
            {
                bestY = cell.Y;
                title = cell.Text;
            }
        }

        return title;
    }

    private static bool IsPosition(TableCell cell)
    {
        if (string.Equals(cell.Name, "Position", StringComparison.OrdinalIgnoreCase))
        {
            return int.TryParse(cell.Text, out _);
        }

        return false;
    }

    private readonly struct TableBand
    {
        public TableBand(float posX, float teamX, float statX, float headerY, bool matchesCompetition)
        {
            PosX = posX;
            TeamX = teamX;
            StatX = statX;
            HeaderY = headerY;
            MatchesCompetition = matchesCompetition;
        }

        public float PosX { get; }
        public float TeamX { get; }
        public float StatX { get; }
        public float HeaderY { get; }
        public bool MatchesCompetition { get; }
    }
}
