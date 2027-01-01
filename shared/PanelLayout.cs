using System;

namespace Fm27LeagueTeamReports;

internal readonly struct ClubListLayout
{
    public ClubListLayout(int columns, int rows, int rowHeight, int contentHeight)
    {
        Columns = columns;
        Rows = rows;
        RowHeight = rowHeight;
        ContentHeight = contentHeight;
    }

    public int Columns { get; }
    public int Rows { get; }
    public int RowHeight { get; }
    public int ContentHeight { get; }
}

internal static class PanelLayout
{
    public const int MinClubRowHeight = 34;
    public const int MaxClubRowHeight = 48;
    public const int ScoutRowHeight = 32;
    public const int ScoutNameWidth = 236;
    public const int ScoutJcaOffset = 250;
    public const int ScoutJpaOffset = 310;

    public static ClubListLayout MeasureClubs(int clubCount, int viewHeight)
    {
        if (clubCount <= 0 || viewHeight <= 0)
        {
            return new ClubListLayout(1, 0, MinClubRowHeight, 0);
        }

        var oneColumn = Fit(clubCount, viewHeight);
        if (oneColumn.Rows * MinClubRowHeight <= viewHeight || clubCount <= 24)
        {
            return oneColumn;
        }

        var rows = (clubCount + 1) / 2;
        return Fit(rows, viewHeight, 2, clubCount);
    }

    public static string FitScoutName(string name, int maxChars = 22)
    {
        if (string.IsNullOrEmpty(name) || name.Length <= maxChars)
        {
            return name;
        }

        return name.Substring(0, Math.Max(1, maxChars - 1)) + "…";
    }

    private static ClubListLayout Fit(int rows, int viewHeight, int columns = 1, int clubCount = 0)
    {
        if (clubCount <= 0)
        {
            clubCount = rows;
        }

        var rowHeight = MinClubRowHeight;
        if (rows > 0 && rows * MinClubRowHeight <= viewHeight)
        {
            rowHeight = Math.Min(MaxClubRowHeight, Math.Max(MinClubRowHeight, viewHeight / rows));
        }

        return new ClubListLayout(columns, rows, rowHeight, rows * rowHeight);
    }
}
