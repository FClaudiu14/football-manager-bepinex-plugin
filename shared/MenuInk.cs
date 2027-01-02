namespace Fm27LeagueTeamReports;

internal static class MenuInk
{
    public static bool IsSolid(int contrast, int strongest)
    {
        if (contrast <= 40)
        {
            return false;
        }

        if (strongest <= 40)
        {
            return contrast > 40;
        }

        return contrast * 100 >= strongest * 55;
    }

    public static int Contrast(int pixel, int background)
    {
        var r = pixel & 0xFF;
        var g = (pixel >> 8) & 0xFF;
        var b = (pixel >> 16) & 0xFF;
        var bgR = background & 0xFF;
        var bgG = (background >> 8) & 0xFF;
        var bgB = (background >> 16) & 0xFF;
        return System.Math.Abs(r - bgR) + System.Math.Abs(g - bgG) + System.Math.Abs(b - bgB);
    }
}
