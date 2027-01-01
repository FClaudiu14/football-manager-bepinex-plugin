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
    public bool Skipped { get; set; }
}

internal sealed class ReportRunner
{
    private enum Step
    {
        Idle,
        OpenClub,
        WaitForClub,
        OpenClubMenu,
        WaitForTeamReportItem,
        OpenSquadMenu,
        CollectSquads,
        RequestSquad,
        WaitForScouts,
        ChooseScout,
        NextSquad,
        ReturnToLeague,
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
    private int _menuRetries;
    private bool _readingScouts;
    private string _status = "";
    private string _currentClub = "";
    private string _currentSquad = "";
    private string _chosenScout = "";
    private string _managedClub = "";

    public ReportRunner(PluginConfig config)
    {
        _config = config;
    }

    public bool IsRunning => _step is not Step.Idle and not Step.Finished and not Step.Failed;
    public bool IsReadingScouts => _readingScouts && IsRunning;
    public string Status => _status;
    public IReadOnlyList<ClubPlan> Clubs => _clubs;
    public IReadOnlyList<string> Scouts => _scouts;
    public string ChosenScout => _chosenScout;
    public string ManagedClub => _managedClub;

    public void ChooseScout(string scout)
    {
        _chosenScout = scout;
    }

    public void LoadPanel()
    {
        if (IsRunning)
        {
            return;
        }

        _clubs.Clear();
        _scouts.Clear();
        _chosenScout = "";
        _clubIndex = 0;
        _squadIndex = 0;
        _menuRetries = 0;
        _managedClub = UiScan.FindManagedClub() ?? "";
        var clubs = UiScan.CollectLeagueClubs();
        foreach (var club in clubs)
        {
            var plan = new ClubPlan(club);
            if (_config.SkipOwnClub.Value && HumanClub.Matches(club, _managedClub))
            {
                plan.Skipped = true;
            }

            _clubs.Add(plan);
        }

        Plugin.Log.LogInfo($"Panel loaded {_clubs.Count} clubs. Managed club: {(_managedClub.Length == 0 ? "unknown" : _managedClub)}.");
        if (!string.IsNullOrWhiteSpace(_managedClub))
        {
            Plugin.Log.LogInfo("Skipping " + _managedClub + ": this is your club.");
        }

        _readingScouts = true;
        SetStep(Step.OpenClub, "Reading your scouts from a club report...");
    }

    public void Start()
    {
        if (IsRunning)
        {
            return;
        }

        if (_clubs.Count == 0)
        {
            _status = "Open a league page, then open this panel again.";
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
        _menuRetries = 0;
        _readingScouts = false;
        foreach (var club in _clubs)
        {
            club.Done = 0;
            club.Squads.Clear();
            if (_config.SkipOwnClub.Value && HumanClub.Matches(club.Name, _managedClub))
            {
                club.Skipped = true;
            }
        }

        SetStep(Step.OpenClub, "Starting the team reports.");
        Plugin.Log.LogInfo("League team reports started with scout " + _chosenScout + ".");
    }

    public void Stop(string reason)
    {
        if (!IsRunning && _step != Step.Failed)
        {
            _status = reason;
            _step = Step.Idle;
            _readingScouts = false;
            return;
        }

        Plugin.Log.LogInfo("League team reports stopped: " + reason);
        _status = reason;
        _step = Step.Idle;
        _readingScouts = false;
        CloseOpenMenu();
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
            case Step.OpenClub:
                OpenClub();
                break;
            case Step.WaitForClub:
                WaitForClub();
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
            case Step.ReturnToLeague:
                ReturnToLeague();
                break;
            case Step.WaitForLeague:
                WaitForLeague();
                break;
        }
    }

    private void OpenClub()
    {
        while (_clubIndex < _clubs.Count && ShouldSkip(_clubs[_clubIndex]))
        {
            MarkSkipped(_clubs[_clubIndex].Name);
            _clubIndex++;
        }

        if (_clubIndex >= _clubs.Count)
        {
            if (_readingScouts)
            {
                FinishScoutRead("No club offered a scout list.");
            }
            else
            {
                Finish();
            }

            return;
        }

        if (MenuStillOpen() || (!UiScan.LooksLikeLeagueScreen() && !TimedOut()))
        {
            CloseOpenMenu();
            return;
        }

        _currentClub = _clubs[_clubIndex].Name;
        _squadIndex = 0;
        _menuRetries = 0;
        var node = UiScan.FindLeagueClub(_currentClub);
        if (node == null)
        {
            if (TimedOut())
            {
                Fail($"Could not find {_currentClub} on the league screen.");
            }

            return;
        }

        if (!UiClick.LeftClick(node))
        {
            PauseClick();
            return;
        }

        SetStep(Step.WaitForClub, $"Opening {_currentClub} ({_clubIndex + 1}/{_clubs.Count})...");
    }

    private void WaitForClub()
    {
        if (!UiScan.LooksLikeLeagueScreen() &&
            (UiScan.LooksLikeClubPage() || UiScan.FindClubTitle(_currentClub) != null))
        {
            SetStep(Step.OpenClubMenu, $"Opened {_currentClub}.");
            return;
        }

        if (TimedOut())
        {
            Fail($"The {_currentClub} page did not open.");
        }
    }

    private void OpenClubMenu()
    {
        var title = UiScan.FindClubTitle(_currentClub) ?? UiScan.FindClubTitle();
        if (title == null)
        {
            if (TimedOut())
            {
                Fail($"Could not find the {_currentClub} name to right-click.");
            }

            return;
        }

        if (!UiClick.RightClick(title))
        {
            PauseClick();
            return;
        }

        SetStep(Step.WaitForTeamReportItem, $"Opening the {_currentClub} menu...");
    }

    private void WaitForTeamReportItem()
    {
        if (UiScan.MenuLooksLikeOwnClub(_currentClub))
        {
            MarkSkipped(_currentClub);
            CloseOpenMenu();
            SetStep(Step.ReturnToLeague, "Skipping " + _currentClub + ": this is your club.");
            return;
        }

        if (UiScan.FindByText(_config.GetTeamReportLabel.Value) != null)
        {
            SetStep(Step.OpenSquadMenu, "Choosing a squad...");
            return;
        }

        if (!TimedOut())
        {
            return;
        }

        if (_menuRetries < 3)
        {
            _menuRetries++;
            CloseOpenMenu();
            SetStep(Step.OpenClubMenu, $"Trying the {_currentClub} menu again...");
            return;
        }

        Fail($"Get Team Report did not appear for {_currentClub}.");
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
            SetStep(Step.ReturnToLeague, $"Finished {_currentClub}.");
            return;
        }

        _currentSquad = club.Squads[_squadIndex];
        var report = UiScan.FindByText(_config.GetTeamReportLabel.Value);
        if (report == null)
        {
            SetStep(Step.OpenClubMenu, $"Reopening the menu for {_currentClub}...");
            return;
        }

        var squad = UiScan.FindSquadMenuItem(_currentSquad, report);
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

        SetStep(Step.WaitForScouts, _readingScouts
            ? "Reading the scout list..."
            : $"Choosing {_chosenScout} for {_currentSquad}...");
    }

    private void WaitForScouts()
    {
        var found = ReadScoutNames();
        if (_readingScouts)
        {
            if (found.Count > 0)
            {
                _scouts.Clear();
                _scouts.AddRange(found);
                Plugin.Log.LogInfo("Team scouts: " + string.Join(", ", _scouts));
                CloseOpenMenu();
                SetStep(Step.ReturnToLeague, "Scout list read. Returning to the league...");
                return;
            }

            if (TimedOut())
            {
                Fail("The scout list did not appear.");
            }

            return;
        }

        if (UiScan.FindByText(_chosenScout) != null || found.Count > 0)
        {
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
            SetStep(Step.ReturnToLeague, $"Finished {_currentClub}.");
            return;
        }

        SetStep(Step.OpenClubMenu, $"Next squad for {_currentClub}...");
    }

    private void ReturnToLeague()
    {
        if (LeagueReady())
        {
            AfterLeagueReturn();
            return;
        }

        CloseOpenMenu();
        ClickBack();
        _leagueWaitAttempts++;
        SetStep(Step.WaitForLeague, "Returning to the league...");
    }

    private void WaitForLeague()
    {
        if (LeagueReady())
        {
            AfterLeagueReturn();
            return;
        }

        if (MenuStillOpen())
        {
            CloseOpenMenu();
        }

        if (TimedOut())
        {
            if (_leagueWaitAttempts < 5)
            {
                SetStep(Step.ReturnToLeague, "Trying to get back to the league...");
                return;
            }

            Fail("Could not get back to the league screen.");
        }
    }

    private void AfterLeagueReturn()
    {
        _leagueWaitAttempts = 0;
        if (_readingScouts && _scouts.Count > 0)
        {
            FinishScoutRead("Pick a scout, then press Start.");
            return;
        }

        _clubIndex++;
        SetStep(Step.OpenClub, "Back on the league screen.");
    }

    private bool LeagueReady()
    {
        return UiScan.LooksLikeLeagueScreen() && !MenuStillOpen();
    }

    private bool MenuStillOpen()
    {
        return UiScan.ClubMenuOpen(_currentClub);
    }

    private void CloseOpenMenu()
    {
        if (!MenuStillOpen() || !Win32.IsGameForeground())
        {
            return;
        }

        Plugin.Log.LogInfo("Closing the open club menu.");
        Win32.PressEscape();
    }

    private void ClickBack()
    {
        if (MenuStillOpen())
        {
            CloseOpenMenu();
            return;
        }

        var back = FindBackControl();
        if (back != null)
        {
            UiClick.LeftClick(back);
            return;
        }

        if (Win32.IsGameForeground() && Win32.TryClientToScreen(28, 28, Screen.width, Screen.height, out var x, out var y))
        {
            Plugin.Log.LogInfo($"Clicking the back arrow at {x},{y}.");
            Win32.LeftClick(x, y);
        }
    }

    private bool ShouldSkip(ClubPlan club)
    {
        return club.Skipped || (_config.SkipOwnClub.Value && HumanClub.Matches(club.Name, _managedClub));
    }

    private void MarkSkipped(string clubName)
    {
        _managedClub = clubName;
        HumanClub.Remember(clubName);
        foreach (var club in _clubs)
        {
            if (HumanClub.Matches(club.Name, clubName))
            {
                club.Skipped = true;
            }
        }

        Plugin.Log.LogInfo("Skipping " + clubName + ": this is your club.");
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
            if (string.Equals(node.Name, "desc", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (!TextRules.IsLikelyScoutName(node.Text) || node.Text.Contains(':'))
            {
                continue;
            }

            if (!node.Text.Contains(' ') && !node.Text.Contains('\''))
            {
                continue;
            }

            if (_textsBeforeScoutList.Contains(TextRules.Fold(node.Text)))
            {
                continue;
            }

            AddUnique(names, node.Text);
        }

        return names;
    }

    private static UiNode? FindBackControl()
    {
        foreach (var node in UiScan.CollectTextNodes())
        {
            if (!node.OnScreen || node.Bound.x > 90f || node.Bound.y > 80f)
            {
                continue;
            }

            if (TextRules.ContainsName(node.Name, "back") || TextRules.ContainsName(node.Text, "back"))
            {
                return node;
            }
        }

        return null;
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

    private void FinishScoutRead(string status)
    {
        _readingScouts = false;
        _step = Step.Idle;
        _status = status;
        Plugin.Log.LogInfo(status);
    }

    private void Finish()
    {
        _step = Step.Finished;
        _status = "Done. Team reports requested.";
        Plugin.Log.LogInfo(_status);
    }

    private void Fail(string reason)
    {
        _step = Step.Failed;
        _readingScouts = false;
        _status = reason;
        Plugin.Log.LogError(reason);
    }
}
