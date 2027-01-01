using HarmonyLib;
using UnityEngine.UIElements;

namespace Fm27LeagueTeamReports;

[HarmonyPatch(typeof(UIDocument), "LateUpdate")]
internal static class TickPatch
{
    private static void Postfix()
    {
        Plugin.Tick();
    }
}

[HarmonyPatch(typeof(UIDocument), "DoUpdate")]
internal static class TickPatchFallback
{
    private static void Postfix()
    {
        Plugin.Tick();
    }
}

[HarmonyPatch(typeof(UIDocument), "LateUpdate")]
internal static class DocumentCachePatch
{
    private static void Postfix(UIDocument __instance)
    {
        if (__instance == null)
        {
            UiScan.NoteMissingInstance();
            return;
        }

        UiScan.Remember(__instance);
    }
}
