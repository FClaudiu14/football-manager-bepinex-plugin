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
    public const string PluginVersion = "1.0.4";

    internal static new ManualLogSource Log { get; private set; } = null!;
    internal static PluginConfig Settings { get; private set; } = null!;
    internal static ReportRunner Runner { get; private set; } = null!;
    internal static bool IsRunning => Runner != null && Runner.IsRunning;

    private static bool _loaded;
    private static int _lastFrame = -1;
    private static int _scanCountdown;
    private static bool _onLeague;
    private static string _lastError = "";
    private static bool _loggedReady;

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
            try
            {
                Harmony.CreateAndPatchAll(typeof(DocumentCachePatch), PluginGuid);
            }
            catch (Exception ex)
            {
                Log.LogWarning("Could not watch UI documents directly: " + ex.Message);
            }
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
            NativeButton.Sync(Runner.IsRunning);

            if (Hotkeys.Pressed(Settings.DumpHotkey.Value))
            {
                var path = UiDump.Write();
                Overlay.Sync(true, "UI dump saved: " + path, false);
                return;
            }

            if (Hotkeys.Pressed(Settings.StartHotkey.Value))
            {
                ToggleRun();
            }

            if (Runner.IsRunning && Hotkeys.Pressed(KeyCode.F7))
            {
                Runner.Stop("Stopped.");
            }

            Runner.Tick();

            if (_scanCountdown > 0 && !Runner.IsRunning)
            {
                _scanCountdown--;
            }
            else
            {
                _scanCountdown = 20;
                try
                {
                    _onLeague = UiScan.LooksLikeLeagueScreen();
                }
                catch (Exception ex)
                {
                    _onLeague = false;
                    LogOnce("League detection failed: " + ex.Message);
                }
            }

            var status = Runner.Status;
            if (Runner.IsRunning || _onLeague || !string.IsNullOrWhiteSpace(status))
            {
                Overlay.Sync(_onLeague || Runner.IsRunning, status, Runner.IsRunning);
                if (_onLeague && !_loggedReady)
                {
                    _loggedReady = true;
                    Log.LogInfo("League screen detected. Get Team Reports button should be visible.");
                }
            }
        }
        catch (Exception ex)
        {
            LogOnce("Team report helper tick failed: " + ex);
        }
    }

    private static void LogOnce(string message)
    {
        if (message == _lastError)
        {
            return;
        }

        _lastError = message;
        Log.LogError(message);
    }
}
