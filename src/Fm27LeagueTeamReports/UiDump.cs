using System;
using System.IO;
using System.Text;
using BepInEx;

namespace Fm27LeagueTeamReports;

internal static class UiDump
{
    public static string Write()
    {
        var path = Path.Combine(Paths.BepInExRootPath, "fm27-team-reports-dump.txt");
        var builder = new StringBuilder();
        builder.AppendLine($"FM27 team reports UI dump {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        builder.AppendLine($"League screen: {UiScan.LooksLikeLeagueScreen()}");
        builder.AppendLine($"Club page: {UiScan.LooksLikeClubPage()}");
        builder.Append(UiScan.Describe());
        builder.AppendLine("Clubs:");
        foreach (var club in UiScan.CollectLeagueClubs())
        {
            builder.AppendLine("  " + club);
        }

        builder.AppendLine("Visible text:");
        foreach (var node in UiScan.CollectTextNodes())
        {
            builder.AppendLine($"{node.Bound.x:0},{node.Bound.y:0} {node.Bound.width:0}x{node.Bound.height:0} [{node.Name}] {node.Text}");
        }

        File.WriteAllText(path, builder.ToString());
        Plugin.Log.LogInfo($"Wrote UI dump to {path}");
        return path;
    }
}
