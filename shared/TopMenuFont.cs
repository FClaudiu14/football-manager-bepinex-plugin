using System;

namespace Fm27LeagueTeamReports;

internal static class TopMenuFont
{
    // FM27 primary navigation uses thematic-md: FM Universe at 16px.
    // The CLUB text box on that row is 20px tall in the FM27 UI dump.
    public const int FontPx = 16;
    public const int LabelBoxPx = 20;

    public static int PixelSize(int clubScreenHeight)
    {
        var height = Math.Max(1, clubScreenHeight);
        return Math.Max(12, (int)Math.Round(height * (double)FontPx / LabelBoxPx));
    }

    public static bool IsSfnt(byte[] data, int offset)
    {
        if (data == null || offset < 0 || offset + 4 > data.Length)
        {
            return false;
        }

        if (data[offset] == (byte)'O' && data[offset + 1] == (byte)'T' && data[offset + 2] == (byte)'T' && data[offset + 3] == (byte)'O')
        {
            return true;
        }

        return data[offset] == 0x00 && data[offset + 1] == 0x01 && data[offset + 2] == 0x00 && data[offset + 3] == 0x00;
    }
}
