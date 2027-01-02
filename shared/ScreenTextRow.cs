namespace Fm27LeagueTeamReports;

internal readonly struct ScreenTextRow
{
    public ScreenTextRow(float x, float y, float width, float height, string name, string text, bool onScreen)
    {
        X = x;
        Y = y;
        Width = width;
        Height = height;
        Name = name ?? "";
        Text = text ?? "";
        OnScreen = onScreen;
    }

    public float X { get; }
    public float Y { get; }
    public float Width { get; }
    public float Height { get; }
    public string Name { get; }
    public string Text { get; }
    public bool OnScreen { get; }
}
