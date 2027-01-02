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
    public const string PluginVersion = "0.9.4";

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
        HeffemFonts.Load();
        FmMenuFont.Load();
        if (HeffemFonts.TitleLoaded)
        {
            Log.LogInfo("GTR top menu font: Heffem Title.");
        }
        else if (FmMenuFont.Loaded)
        {
            Log.LogInfo("GTR top menu font: FM Universe.");
        }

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

        try
        {
            Application.runInBackground = true;
        }
        catch (Exception ex)
        {
            Log.LogWarning("Could not keep the helper running in the background: " + ex.Message);
        }

        _loaded = true;
        Log.LogInfo($"{PluginName} 0.9.4 beta loaded. Open a league screen and click GTR, or press {Settings.StartHotkey.Value}.");
    }

    internal static void TogglePanel()
    {
        if (!_loaded)
        {
            return;
        }

        if (ProgressPanel.IsOpen)
        {
            ClosePanel();
            return;
        }

        if (!_onLeague)
        {
            Log.LogInfo("Open a league page before using Team Reports.");
            return;
        }

        ProgressPanel.Show();
        Runner.LoadPanel();
    }

    internal static void ClosePanel()
    {
        if (Runner.IsRunning)
        {
            Runner.Stop("Stopped.");
        }

        ProgressPanel.Hide();
    }

    internal static void StartFromPanel()
    {
        if (!_loaded || Runner.IsRunning || Runner.IsReadingScouts)
        {
            return;
        }

        Runner.Start();
    }

    internal static void RefreshScoutsFromPanel()
    {
        if (!_loaded || Runner.IsRunning || Runner.IsReadingScouts)
        {
            return;
        }

        Runner.RefreshScouts();
    }

    internal static void ResetProgressFromPanel()
    {
        if (!_loaded || Runner.IsRunning || Runner.IsReadingScouts)
        {
            return;
        }

        Runner.ResetProgress();
    }

    internal static void ToggleRun()
    {
        TogglePanel();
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
            if (Hotkeys.Pressed(Settings.DumpHotkey.Value))
            {
                try
                {
                    var path = UiDump.Write();
                    Plugin.Log.LogInfo("UI dump saved: " + path);
                }
                catch (Exception ex)
                {
                    LogOnce("UI dump failed: " + ex.Message);
                }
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
                    _onLeague = UiScan.LooksLikeLeagueMenu();
                }
                catch (Exception ex)
                {
                    _onLeague = false;
                    LogOnce("League detection failed: " + ex.Message);
                }
            }

            var status = Runner.Status;
            NativeButton.Sync(_onLeague || Runner.IsRunning || ProgressPanel.IsOpen, Runner.IsRunning, status);
            ProgressPanel.Sync(_onLeague || ProgressPanel.IsOpen);
            if (_onLeague && !_loggedReady)
            {
                _loggedReady = true;
                Log.LogInfo("League screen detected. Get Team Reports button should be visible.");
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
