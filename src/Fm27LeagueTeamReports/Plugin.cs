using System;
using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using UnityEngine;

namespace Fm27LeagueTeamReports;

[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
[BepInProcess("fm.exe")]
public sealed class Plugin : BasePlugin
{
    public const string PluginGuid = "fm27.league.teamreports";
    public const string PluginName = "FM27 League Team Reports";
    public const string PluginVersion = "1.0.0";

    internal static new ManualLogSource Log { get; private set; } = null!;
    internal static PluginConfig Settings { get; private set; } = null!;
    internal static ReportRunner Runner { get; private set; } = null!;
    internal static bool IsRunning => Runner != null && Runner.IsRunning;

    private static bool _loaded;
    private static int _lastFrame = -1;

    public override void Load()
    {
        Log = base.Log;
        Settings = PluginConfig.Bind(Config);
        Runner = new ReportRunner(Settings);

        if (!Settings.Enabled.Value)
        {
            Log.LogInfo($"{PluginName} is disabled in the config file.");
            return;
        }

        try
        {
            Harmony.CreateAndPatchAll(typeof(TickPatch), PluginGuid);
            Harmony.CreateAndPatchAll(typeof(TickPatchFallback), PluginGuid);
        }
        catch (Exception ex)
        {
            Log.LogError($"Could not start the UI helper: {ex}");
            return;
        }

        _loaded = true;
        Log.LogInfo($"{PluginName} {PluginVersion} loaded. Open a league screen and click Get Team Reports, or press {Settings.StartHotkey.Value}.");
    }

    internal static void ToggleRun()
    {
        if (!_loaded)
        {
            return;
        }

        if (Runner.IsRunning)
        {
            Runner.Stop("Stopped.");
            return;
        }

        Runner.Start();
    }

    internal static void Tick()
    {
        if (!_loaded || Settings == null || Runner == null)
        {
            return;
        }

        var frame = Time.frameCount;
        if (frame == _lastFrame)
        {
            return;
        }

        _lastFrame = frame;

        try
        {
            if (Input.GetKeyDown(Settings.DumpHotkey.Value))
            {
                var path = UiDump.Write();
                Runner.Stop("");
                Overlay.Sync(UiScan.LooksLikeLeagueScreen(), "UI dump saved: " + path, false);
                return;
            }

            if (Input.GetKeyDown(Settings.StartHotkey.Value))
            {
                ToggleRun();
            }

            if (Runner.IsRunning && Input.GetKeyDown(KeyCode.F7))
            {
                Runner.Stop("Stopped.");
            }

            Runner.Tick();

            var onLeague = false;
            try
            {
                onLeague = UiScan.LooksLikeLeagueScreen();
            }
            catch (Exception ex)
            {
                Log.LogDebug("League detection failed: " + ex.Message);
            }

            var status = Runner.Status;
            if (Runner.IsRunning || onLeague || !string.IsNullOrWhiteSpace(status))
            {
                Overlay.Sync(onLeague || Runner.IsRunning, status, Runner.IsRunning);
            }
        }
        catch (Exception ex)
        {
            Log.LogError("Team report helper tick failed: " + ex);
        }
    }
}
