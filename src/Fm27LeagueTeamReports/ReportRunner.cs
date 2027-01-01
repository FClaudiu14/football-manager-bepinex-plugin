using System;
using System.Collections.Generic;
using UnityEngine;

namespace Fm27LeagueTeamReports;

internal sealed class ClubPlan
{
    public ClubPlan(string name)
    {
        Name = name;
    }

    public string Name { get; }
    public List<string> Squads { get; } = new();
    public int Done { get; set; }
}

internal sealed class ReportRunner
{
    private enum Step
    {
        Idle,
        CollectClubs,
        OpenClubMenu,
        WaitForTeamReportItem,
        OpenSquadMenu,
        CollectSquads,
        RequestSquad,
        WaitForScouts,
        ChooseScout,
        NextSquad,
        CloseMenu,
        WaitForLeague,
        Finished,
        Failed
    }

    private readonly PluginConfig _config;
    private readonly List<ClubPlan> _clubs = new();
    private readonly List<string> _scouts = new();
    private readonly HashSet<string> _textsBeforeScoutList = new(StringComparer.OrdinalIgnoreCase);

    private Step _step = Step.Idle;
    private float _stepStarted;
    private float _nextActionAt;
    private float _pausedAt;
    private int _clubIndex;
    private int _squadIndex;
    private int _leagueWaitAttempts;
    private bool _discovering;
    private string _status = "";
    private string _currentClub = "";
    private string _currentSquad = "";
    private string _chosenScout = "";

    public ReportRunner(PluginConfig config)
    {
        _config = config;
    }

    public bool IsRunning => _step is not Step.Idle and not Step.Finished and not Step.Failed;
    public bool IsDiscovering => _discovering && IsRunning;
    public string Status => _status;
    public IReadOnlyList<ClubPlan> Clubs => _clubs;
    public IReadOnlyList<string> Scouts => _scouts;
    public string ChosenScout => _chosenScout;

    public void ChooseScout(string scout)
    {
        _chosenScout = scout;
    }

    public void Prepare()
    {
        if (IsRunning)
        {
            return;
        }

        _clubs.Clear();
        _scouts.Clear();
        _clubIndex = 0;
        _squadIndex = 0;
        _leagueWaitAttempts = 0;
        _discovering = true;
        _currentClub = "";
        _currentSquad = "";
        SetStep(Step.CollectClubs, "Reading the clubs in this league...");
        Plugin.Log.LogInfo("Reading clubs, squads, and scouts for the report panel.");
    }

    public void Start()
    {
        if (IsRunning)
        {
            return;
        }

        if (_clubs.Count == 0)
        {
            Prepare();
            return;
        }

        if (string.IsNullOrWhiteSpace(_chosenScout))
        {
            _status = "Pick a scout before Start.";
            return;
        }

        _clubIndex = 0;
        _squadIndex = 0;
        _leagueWaitAttempts = 0;
        _discovering = false;
        foreach (var club in _clubs)
        {
            club.Done = 0;
        }

        SetStep(Step.OpenClubMenu, $"Starting with {_clubs[0].Name}.");
        Plugin.Log.LogInfo("League team reports started with scout " + _chosenScout + ".");
    }

    public void Stop(string reason)
    {
        if (!IsRunning && _step != Step.Failed)
        {
            _status = reason;
            _step = Step.Idle;
            _discovering = false;
            return;
        }

        Plugin.Log.LogInfo("League team reports stopped: " + reason);
        _status = reason;
        _step = Step.Idle;
        _discovering = false;
        if (Win32.IsGameForeground())
        {
            Win32.PressEscape();
        }
    }

    public void Tick()
    {
        if (!IsRunning)
        {
            return;
        }

        if (Time.unscaledTime < _nextActionAt)
        {
            return;
        }

        if (!Win32.IsGameForeground())
        {
            if (_pausedAt <= 0f)
            {
                _pausedAt = Time.unscaledTime;
            }

            _status = "Paused: click back into Football Manager.";
            return;
        }

        if (_pausedAt > 0f)
        {
            var pausedFor = Time.unscaledTime - _pausedAt;
            _stepStarted += pausedFor;
            _nextActionAt += pausedFor;
            _pausedAt = 0f;
        }

        try
        {
            Advance();
        }
        catch (Exception ex)
        {
            Fail("The helper hit an error: " + ex.Message);
            Plugin.Log.LogError(ex.ToString());
        }
    }

    private void Advance()
    {
        switch (_step)
        {
            case Step.CollectClubs:
                CollectClubs();
                break;
            case Step.OpenClubMenu:
                OpenClubMenu();
                break;
            case Step.WaitForTeamReportItem:
                WaitForTeamReportItem();
                break;
            case Step.OpenSquadMenu:
                OpenSquadMenu();
                break;
            case Step.CollectSquads:
                CollectSquads();
                break;
            case Step.RequestSquad:
                RequestSquad();
                break;
            case Step.WaitForScouts:
                WaitForScouts();
                break;
            case Step.ChooseScout:
                ChooseScout();
                break;
            case Step.NextSquad:
                NextSquad();
                break;
            case Step.CloseMenu:
                CloseMenu();
                break;
            case Step.WaitForLeague:
                WaitForLeague();
                break;
        }
    }

    private void CollectClubs()
    {
        if (!UiScan.LooksLikeLeagueScreen() && !TimedOut())
        {
            _status = "Open the league table or league overview, then start again.";
            if (TimedOut())
            {
                Fail(_status);
            }

            return;
        }

        var clubs = UiScan.CollectLeagueClubs();
        if (clubs.Count < 2)
        {
            if (TimedOut())
            {
                Fail("Could not read the club list. Open the league table, press F9, and send the dump file.");
            }

            return;
        }

        var cap = Math.Max(64, _config.MaxClubs.Value);
        var limit = Math.Min(clubs.Count, cap);
        _clubs.Clear();
        for (var i = 0; i < limit; i++)
        {
            _clubs.Add(new ClubPlan(clubs[i]));
        }

        Plugin.Log.LogInfo($"Found {_clubs.Count} clubs.");
        SetStep(Step.OpenClubMenu, $"Found {_clubs.Count} clubs. Reading {_clubs[0].Name}.");
    }

    private void OpenClubMenu()
    {
        if (_clubIndex >= _clubs.Count)
        {
            FinishPass();
            return;
        }

        _currentClub = _clubs[_clubIndex].Name;
        _squadIndex = 0;
        var node = UiScan.FindLeagueClub(_currentClub);
        if (node == null)
        {
            if (TimedOut())
            {
                Fail($"Could not find {_currentClub} on the league screen.");
            }

            return;
        }

        if (!UiClick.RightClick(node))
        {
            PauseClick();
            return;
        }

        SetStep(Step.WaitForTeamReportItem, $"Opening the {_currentClub} menu ({_clubIndex + 1}/{_clubs.Count})...");
    }

    private void WaitForTeamReportItem()
    {
        var item = UiScan.FindByText(_config.GetTeamReportLabel.Value);
        if (item != null)
        {
            SetStep(Step.OpenSquadMenu, "Choosing a squad...");
            return;
        }

        if (TimedOut())
        {
            if (_config.SkipOwnClub.Value)
            {
                Plugin.Log.LogInfo($"Skipping {_currentClub}: Get Team Report was not offered.");
                SetStep(Step.CloseMenu, $"Skipping {_currentClub}.");
                return;
            }

            Fail($"Get Team Report did not appear for {_currentClub}.");
        }
    }

    private void OpenSquadMenu()
    {
        var item = UiScan.FindByText(_config.GetTeamReportLabel.Value);
        if (item == null)
        {
            if (TimedOut())
            {
                Fail("The Get Team Report menu closed before a squad could be chosen.");
            }

            return;
        }

        UiClick.Hover(item);
        UiClick.LeftClick(item);
        SetStep(Step.CollectSquads, "Reading the squads for this club...");
    }

    private void CollectSquads()
    {
        var found = ReadSquadNames();
        if (found.Count == 0)
        {
            if (TimedOut())
            {
                Fail($"No squads appeared for {_currentClub}.");
            }

            return;
        }

        var club = _clubs[_clubIndex];
        club.Squads.Clear();
        club.Squads.AddRange(found);
        Plugin.Log.LogInfo($"{_currentClub} squads: {string.Join(", ", club.Squads)}");
        SetStep(Step.RequestSquad, $"{_currentClub}: {club.Squads.Count} squads.");
    }

    private void RequestSquad()
    {
        var club = _clubs[_clubIndex];
        if (_squadIndex >= club.Squads.Count)
        {
            SetStep(Step.CloseMenu, $"Finished {_currentClub}.");
            return;
        }

        _currentSquad = club.Squads[_squadIndex];
        if (_discovering && _scouts.Count > 0 && _clubIndex > 0)
        {
            SetStep(Step.CloseMenu, $"Read the squads for {_currentClub}.");
            return;
        }

        if (UiScan.FindByText(_config.GetTeamReportLabel.Value) == null)
        {
            SetStep(Step.OpenClubMenu, $"Reopening the menu for {_currentClub}...");
            return;
        }

        var squad = UiScan.FindByText(_currentSquad);
        if (squad == null || !UiClick.LeftClick(squad))
        {
            PauseClick();
            return;
        }

        _textsBeforeScoutList.Clear();
        foreach (var text in UiScan.VisibleTexts())
        {
            _textsBeforeScoutList.Add(TextRules.Fold(text));
        }

        SetStep(Step.WaitForScouts, $"Reading scouts for {_currentSquad}...");
    }

    private void WaitForScouts()
    {
        var scouts = ReadScoutNames();
        if (scouts.Count > 0)
        {
            foreach (var scout in scouts)
            {
                AddUnique(_scouts, scout);
            }

            if (_discovering)
            {
                SetStep(Step.CloseMenu, "Scout list read. Pick a scout, then press Start.");
                return;
            }

            SetStep(Step.ChooseScout, $"Assigning {_chosenScout} to {_currentSquad}...");
            return;
        }

        if (TimedOut())
        {
            Fail($"The scout list did not appear for {_currentSquad}.");
        }
    }

    private void ChooseScout()
    {
        var node = UiScan.FindByText(_chosenScout);
        if (node == null)
        {
            var scouts = ReadScoutNames();
            if (scouts.Count > 0)
            {
                var anchor = UiScan.FindByText(scouts[0]);
                if (anchor != null)
                {
                    UiClick.Scroll(anchor, -120);
                }
            }

            if (TimedOut())
            {
                Fail($"Could not click scout {_chosenScout}.");
            }

            return;
        }

        if (!UiClick.LeftClick(node))
        {
            PauseClick();
            return;
        }

        _clubs[_clubIndex].Done = _squadIndex + 1;
        Plugin.Log.LogInfo($"Requested {_currentSquad} with {_chosenScout}.");
        SetStep(Step.NextSquad, $"{_currentClub}: {_clubs[_clubIndex].Done}/{_clubs[_clubIndex].Squads.Count}");
    }

    private void NextSquad()
    {
        _squadIndex++;
        if (_squadIndex >= _clubs[_clubIndex].Squads.Count)
        {
            SetStep(Step.CloseMenu, $"Finished {_currentClub}.");
            return;
        }

        SetStep(Step.OpenClubMenu, $"Next squad for {_currentClub}...");
    }

    private void CloseMenu()
    {
        if (Win32.IsGameForeground())
        {
            Win32.PressEscape();
        }

        _leagueWaitAttempts++;
        SetStep(Step.WaitForLeague, "Closing the menu...");
    }

    private void WaitForLeague()
    {
        var menuOpen = UiScan.FindByText(_config.GetTeamReportLabel.Value) != null;
        if (!menuOpen && UiScan.LooksLikeLeagueScreen())
        {
            _clubIndex++;
            _leagueWaitAttempts = 0;
            if (_clubIndex >= _clubs.Count)
            {
                FinishPass();
                return;
            }

            SetStep(Step.OpenClubMenu, "Back on the league screen.");
            return;
        }

        if (TimedOut())
        {
            if (_leagueWaitAttempts < 4)
            {
                SetStep(Step.CloseMenu, "Trying to close the menu...");
                return;
            }

            Fail("Could not get back to the league screen.");
        }
    }

    private List<string> ReadSquadNames()
    {
        var names = new List<string>();
        var report = UiScan.FindByText(_config.GetTeamReportLabel.Value);
        foreach (var node in UiScan.FindMenuItems())
        {
            if (!TextRules.IsLikelySquadName(node.Text, _currentClub))
            {
                continue;
            }

            if (TextRules.SameName(node.Text, _config.GetTeamReportLabel.Value))
            {
                continue;
            }

            if (report != null && node.Bound.x + 8f < report.Bound.x)
            {
                continue;
            }

            AddUnique(names, node.Text);
        }

        return names;
    }

    private List<string> ReadScoutNames()
    {
        var names = new List<string>();
        foreach (var node in UiScan.FindMenuItems())
        {
            if (!TextRules.IsLikelyScoutName(node.Text))
            {
                continue;
            }

            if (TextRules.SameName(node.Text, _currentClub) || TextRules.SameName(node.Text, _currentSquad))
            {
                continue;
            }

            if (_clubs[_clubIndex].Squads.Exists(squad => TextRules.SameName(squad, node.Text)))
            {
                continue;
            }

            if (TextRules.SameName(node.Text, _config.GetTeamReportLabel.Value) || TextRules.IsIgnoredLabel(node.Text))
            {
                continue;
            }

            if (_textsBeforeScoutList.Contains(TextRules.Fold(node.Text)))
            {
                continue;
            }

            if (!node.Text.Contains(' ') && !node.Text.Contains('\''))
            {
                continue;
            }

            AddUnique(names, node.Text);
        }

        return names;
    }

    private static void AddUnique(List<string> names, string value)
    {
        foreach (var existing in names)
        {
            if (TextRules.SameName(existing, value))
            {
                return;
            }
        }

        names.Add(TextRules.Normalize(value));
    }

    private void SetStep(Step step, string status)
    {
        _step = step;
        _status = status;
        _stepStarted = Time.unscaledTime;
        _nextActionAt = Time.unscaledTime + Math.Max(0.15f, _config.ClickDelayMs.Value / 1000f);
        Plugin.Log.LogInfo(status);
    }

    private void PauseClick()
    {
        _nextActionAt = Time.unscaledTime + 0.4f;
    }

    private bool TimedOut()
    {
        return (Time.unscaledTime - _stepStarted) * 1000f >= _config.StepTimeoutMs.Value;
    }

    private void FinishPass()
    {
        if (_discovering)
        {
            _discovering = false;
            _step = Step.Idle;
            _status = _scouts.Count == 0
                ? "Clubs and squads are listed. No scouts were found yet."
                : "Pick a scout, then press Start.";
            Plugin.Log.LogInfo(_status);
            return;
        }

        _step = Step.Finished;
        _status = $"Done. Requested reports for {_clubs.Count} clubs.";
        Plugin.Log.LogInfo(_status);
    }

    private void Fail(string reason)
    {
        _step = Step.Failed;
        _discovering = false;
        _status = reason;
        Plugin.Log.LogError(reason);
    }
}
