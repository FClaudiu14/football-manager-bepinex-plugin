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
        OpenClubArea,
        WaitForClubArea,
        OpenStaffPage,
        WaitForStaffPage,
        OpenRecruitmentTab,
        WaitForRecruitment,
        ChooseScoutingFilter,
        ReadRecruitmentScouts,
        ScrollRecruitment,
        LeaveStaff,
        OpenClubLeague,
        WaitForLeagueAfterStaff,
        OpenStagesTab,
        WaitForStagesDropdown,
        ClickStagesAgain,
        WaitForStagesPage,
        OpenStageMenu,
        ChooseStageTable,
        WaitForStageTable,
        ReadStageClubs,
        ScrollStageTable,
        ScrollStageHome,
        OpenClub,
        WaitForClub,
        OpenClubMenu,
        WaitForTeamReportItem,
        OpenSquadMenu,
        CollectSquads,
        RequestSquad,
        WaitForScouts,
        ChooseScout,
        ConfirmReport,
        NextSquad,
        ReturnToLeague,
        WaitForLeague,
        Finished,
        Failed
    }

    private readonly PluginConfig _config;
    private readonly List<ClubPlan> _clubs = new();
    private readonly List<ScoutRow> _scouts = new();
    private readonly HashSet<string> _textsBeforeScoutList = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, ClubPlan> _sessionProgress = new(StringComparer.OrdinalIgnoreCase);

    private Step _step = Step.Idle;
    private float _stepStarted;
    private float _nextActionAt;
    private int _clubIndex;
    private int _squadIndex;
    private int _leagueWaitAttempts;
    private int _menuRetries;
    private int _scoutScrolls;
    private int _scoutIdleScrolls;
    private int _reportClicks;
    private bool _hidPopupAgain;
    private bool _popupConfirmedThisSession;
    private bool _sawPopupThisReport;
    private bool _hoveredLeagueTable;
    private bool _stageMenuClicked;
    private bool _readingScouts;
    private string _status = "";
    private string _currentClub = "";
    private string _currentSquad = "";
    private string _chosenScout = "";
    private string _managedClub = "";
    private bool _resumeStartAfterScouts;
    private bool _readingClubs;
    private bool _startAfterClubs;
    private bool _continueRunAfterClubs;
    private int _stageScrolls;
    private int _stageIdleScrolls;
    private readonly List<string> _stageClubs = new();
    private readonly List<ScoutRow> _cachedScouts = new();

    public ReportRunner(PluginConfig config)
    {
        _config = config;
        foreach (var scout in ScoutCache.Load())
        {
            _cachedScouts.Add(scout);
        }
    }

    public bool IsRunning => _step is not Step.Idle and not Step.Finished and not Step.Failed;
    public bool IsReadingScouts => _readingScouts && IsRunning;
    public bool IsReadingClubs => _readingClubs && IsRunning;
    public string Status => _status;
    public IReadOnlyList<ClubPlan> Clubs => _clubs;
    public IReadOnlyList<ScoutRow> Scouts => _scouts;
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

        RememberVisibleProgress();
        if (_clubs.Count == 0)
        {
            foreach (var saved in _sessionProgress.Values)
            {
                var plan = new ClubPlan(saved.Name);
                RestoreSessionProgress(plan);
                _clubs.Add(plan);
            }
        }

        _clubIndex = 0;
        _squadIndex = 0;
        _menuRetries = 0;
        _scoutScrolls = 0;
        _resumeStartAfterScouts = false;
        _startAfterClubs = false;
        RestoreCachedScouts();
        _readingScouts = false;
        _readingClubs = false;
        _step = Step.Idle;
        if (_scouts.Count > 0)
        {
            _status = "Pick a scout, then press Start.";
            Plugin.Log.LogInfo("Using the saved scout list. Pick a scout, then press Start.");
            return;
        }

        _status = "Press Refresh scouts to read the scout list.";
        Plugin.Log.LogInfo(_status);
    }

    public void RefreshScouts()
    {
        if (IsRunning)
        {
            return;
        }

        BeginScoutRead("Opening Club to read the recruitment staff...");
    }

    public void ResetProgress()
    {
        if (IsRunning)
        {
            return;
        }

        _sessionProgress.Clear();
        foreach (var club in _clubs)
        {
            club.Done = 0;
            club.Squads.Clear();
        }

        _clubIndex = 0;
        _squadIndex = 0;
        _status = _scouts.Count > 0 ? "Progress cleared. Pick a scout, then press Start." : "Progress cleared. Press Refresh scouts to read the scout list.";
        Plugin.Log.LogInfo("Finished club and squad progress was cleared. The saved scout list was kept.");
    }

    public void Start()
    {
        if (IsRunning)
        {
            return;
        }

        if (_scouts.Count == 0)
        {
            _status = "Press Refresh scouts, then pick a scout.";
            return;
        }

        if (string.IsNullOrWhiteSpace(_chosenScout))
        {
            _status = "Pick a scout, then press Start.";
            return;
        }

        if (_clubs.Count == 0 || !UiScan.StageTableReady() || !SavedClubsMatchCurrentLeague())
        {
            _startAfterClubs = true;
            BeginClubRead("Opening Stages to read the league table...");
            return;
        }

        _clubIndex = 0;
        _squadIndex = 0;
        _leagueWaitAttempts = 0;
        _menuRetries = 0;
        _readingScouts = false;
        foreach (var club in _clubs)
        {
            RestoreSessionProgress(club);
            if (_config.SkipOwnClub.Value && HumanClub.Matches(club.Name, _managedClub))
            {
                club.Skipped = true;
            }
        }

        SetStep(Step.OpenClub, "Starting the team reports.");
        Plugin.Log.LogInfo("League team reports started with scout " + _chosenScout + ".");
    }

    private bool SavedClubsMatchCurrentLeague()
    {
        var visible = UiScan.CollectLeagueClubs();
        if (visible.Count < 2)
        {
            return false;
        }

        var matches = 0;
        foreach (var club in _clubs)
        {
            foreach (var name in visible)
            {
                if (TextRules.SameName(club.Name, name))
                {
                    matches++;
                    break;
                }
            }

            if (matches >= 2)
            {
                return true;
            }
        }

        return matches >= 1 && _clubs.Count <= 2;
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
        _readingClubs = false;
        _startAfterClubs = false;
        _continueRunAfterClubs = false;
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
            case Step.OpenClubArea:
                OpenClubArea();
                break;
            case Step.WaitForClubArea:
                WaitForClubArea();
                break;
            case Step.OpenStaffPage:
                OpenStaffPage();
                break;
            case Step.WaitForStaffPage:
                WaitForStaffPage();
                break;
            case Step.OpenRecruitmentTab:
                OpenRecruitmentTab();
                break;
            case Step.WaitForRecruitment:
                WaitForRecruitment();
                break;
            case Step.ChooseScoutingFilter:
                ChooseScoutingFilter();
                break;
            case Step.ReadRecruitmentScouts:
                ReadRecruitmentScouts();
                break;
            case Step.ScrollRecruitment:
                ScrollRecruitment();
                break;
            case Step.LeaveStaff:
                LeaveStaff();
                break;
            case Step.OpenClubLeague:
                OpenClubLeague();
                break;
            case Step.WaitForLeagueAfterStaff:
                WaitForLeagueAfterStaff();
                break;
            case Step.OpenStagesTab:
                OpenStagesTab();
                break;
            case Step.WaitForStagesDropdown:
                WaitForStagesDropdown();
                break;
            case Step.ClickStagesAgain:
                ClickStagesAgain();
                break;
            case Step.WaitForStagesPage:
                WaitForStagesPage();
                break;
            case Step.OpenStageMenu:
                OpenStageMenu();
                break;
            case Step.ChooseStageTable:
                ChooseStageTable();
                break;
            case Step.WaitForStageTable:
                WaitForStageTable();
                break;
            case Step.ReadStageClubs:
                ReadStageClubs();
                break;
            case Step.ScrollStageTable:
                ScrollStageTable();
                break;
            case Step.ScrollStageHome:
                ScrollStageHome();
                break;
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
            case Step.ConfirmReport:
                ConfirmReport();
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

    private void OpenClubArea()
    {
        if (UiScan.FindVisibleText("Recruitment Team", 140f) != null || UiScan.CollectRecruitmentScouts().Count > 0)
        {
            SetStep(Step.ChooseScoutingFilter, "Reading the recruitment staff...");
            return;
        }

        var club = UiScan.FindVisibleText("CLUB", 40f) ?? UiScan.FindByText("CLUB");
        if (club == null)
        {
            if (TimedOut())
            {
                FinishScoutRead("Could not open Club to read the scouts.");
            }

            return;
        }

        if (!UiClick.LeftClick(club))
        {
            PauseClick();
            return;
        }

        SetStep(Step.WaitForClubArea, "Opening Club...");
    }

    private void WaitForClubArea()
    {
        if (UiScan.FindByText("Staff") != null || UiScan.FindVisibleText("Recruitment Team", 160f) != null)
        {
            SetStep(Step.OpenStaffPage, "Opening Staff...");
            return;
        }

        if (TimedOut())
        {
            FinishScoutRead("The Club screen did not open.");
        }
    }

    private void OpenStaffPage()
    {
        if (UiScan.FindVisibleText("Recruitment Team", 160f) != null)
        {
            SetStep(Step.ChooseScoutingFilter, "Recruitment Team is open.");
            return;
        }

        var staff = UiScan.FindByText("Staff");
        if (staff == null)
        {
            if (TimedOut())
            {
                FinishScoutRead("Could not find Staff.");
            }

            return;
        }

        if (!UiClick.LeftClick(staff))
        {
            PauseClick();
            return;
        }

        SetStep(Step.WaitForStaffPage, "Opening Staff...");
    }

    private void WaitForStaffPage()
    {
        if (UiScan.FindByText("Recruitment Team") != null)
        {
            SetStep(Step.OpenRecruitmentTab, "Opening Recruitment Team...");
            return;
        }

        if (TimedOut())
        {
            FinishScoutRead("The Staff screen did not open.");
        }
    }

    private void OpenRecruitmentTab()
    {
        var tab = UiScan.FindByText("Recruitment Team");
        if (tab == null)
        {
            if (TimedOut())
            {
                FinishScoutRead("Could not find Recruitment Team.");
            }

            return;
        }

        if (!UiClick.LeftClick(tab))
        {
            PauseClick();
            return;
        }

        SetStep(Step.WaitForRecruitment, "Opening Recruitment Team...");
    }

    private void WaitForRecruitment()
    {
        if (UiScan.FindByText("Scouting") != null || UiScan.FindByText("Scout") != null || TimedOut())
        {
            SetStep(Step.ChooseScoutingFilter, "Selecting the Scouting filter...");
            return;
        }
    }

    private void ChooseScoutingFilter()
    {
        if (UiScan.CollectRecruitmentScouts().Count > 0 && UiScan.FindByText("Scouting") != null)
        {
            SetStep(Step.ReadRecruitmentScouts, "Reading scouts with JCA and JPA...");
            return;
        }

        var scouting = UiScan.FindByText("Scouting");
        if (scouting != null)
        {
            UiClick.LeftClick(scouting);
            SetStep(Step.ReadRecruitmentScouts, "Reading scouts with JCA and JPA...");
            return;
        }

        var filter = UiScan.FindByText("Filter") ?? UiScan.FindByText("Filter", exact: false);
        if (filter != null)
        {
            UiClick.LeftClick(filter);
        }

        if (TimedOut())
        {
            SetStep(Step.ReadRecruitmentScouts, "Reading scouts with JCA and JPA...");
        }
    }

    private void ReadRecruitmentScouts()
    {
        var found = UiScan.CollectRecruitmentScouts();
        if (found.Count == 0 && _scouts.Count == 0)
        {
            if (TimedOut())
            {
                FinishScoutRead("No staff with Club Job Scout or Chief Scout were found.");
            }

            return;
        }

        var before = _scouts.Count;
        MergeScouts(found);
        if (_scouts.Count > before)
        {
            _scoutIdleScrolls = 0;
        }
        else if (_scoutScrolls > 0)
        {
            _scoutIdleScrolls++;
        }

        if (_scoutScrolls < 24 && _scoutIdleScrolls < 2)
        {
            SetStep(Step.ScrollRecruitment, "Scrolling the recruitment list for more scouts...");
            return;
        }

        if (_scouts.Count == 0)
        {
            if (TimedOut())
            {
                FinishScoutRead("No staff with Club Job Scout or Chief Scout were found.");
            }

            return;
        }

        foreach (var scout in _scouts)
        {
            Plugin.Log.LogInfo($"Scout {scout.Name} JCA {scout.Jca} JPA {scout.Jpa}");
        }

        SetStep(Step.LeaveStaff, "Scout list read. Returning to the league...");
    }

    private void ScrollRecruitment()
    {
        if (!UiClick.ScrollWindowCenter(-5))
        {
            Plugin.Log.LogWarning("The recruitment list could not be scrolled from the screen center.");
        }

        _scoutScrolls++;
        SetStep(Step.ReadRecruitmentScouts, "Reading more scouts...");
    }

    private void MergeScouts(List<ScoutRow> found)
    {
        foreach (var scout in found)
        {
            var exists = false;
            foreach (var seen in _scouts)
            {
                if (TextRules.SameName(seen.Name, scout.Name))
                {
                    exists = true;
                    break;
                }
            }

            if (!exists && TextRules.IsLikelyScoutName(scout.Name))
            {
                _scouts.Add(scout);
            }
        }
    }

    private void LeaveStaff()
    {
        if (OnLeaguePage())
        {
            FinishScoutRead(_scouts.Count == 0 ? "No scouts were found." : "Pick a scout, then press Start.");
            return;
        }

        var club = UiScan.FindVisibleText("CLUB", 40f) ?? UiScan.FindByText("CLUB");
        if (club == null)
        {
            if (TimedOut())
            {
                FinishScoutRead("Scouts were read, but CLUB was not found.");
            }

            return;
        }

        if (!UiClick.LeftClick(club))
        {
            PauseClick();
            return;
        }

        SetStep(Step.OpenClubLeague, "Opening Club to return to the league...");
    }

    private void OpenClubLeague()
    {
        if (OnLeaguePage())
        {
            FinishScoutRead(_scouts.Count == 0 ? "No scouts were found." : "Pick a scout, then press Start.");
            return;
        }

        var league = UiScan.LooksLikeClubPage() ? UiScan.FindClubLeagueLink() : null;
        if (league == null)
        {
            if (TimedOut())
            {
                if (_leagueWaitAttempts < 4)
                {
                    _leagueWaitAttempts++;
                    SetStep(Step.LeaveStaff, "Trying to get back to the league...");
                    return;
                }

                FinishScoutRead("Scouts were read, but the league name under the club was not found.");
            }

            return;
        }

        if (!UiClick.LeftClick(league))
        {
            PauseClick();
            return;
        }

        SetStep(Step.WaitForLeagueAfterStaff, "Returning to the league...");
    }

    private void WaitForLeagueAfterStaff()
    {
        if (OnLeaguePage())
        {
            FinishScoutRead(_scouts.Count == 0 ? "No scouts were found." : "Pick a scout, then press Start.");
            return;
        }

        if (TimedOut())
        {
            if (_leagueWaitAttempts < 4)
            {
                _leagueWaitAttempts++;
                SetStep(Step.LeaveStaff, "Trying to get back to the league...");
                return;
            }

            FinishScoutRead("Scouts were read, but the league screen did not come back.");
        }
    }

    private void OpenClub()
    {
        while (_clubIndex < _clubs.Count && ShouldSkip(_clubs[_clubIndex]))
        {
            if (_clubs[_clubIndex].Skipped || (_config.SkipOwnClub.Value && HumanClub.Matches(_clubs[_clubIndex].Name, _managedClub)))
            {
                MarkSkipped(_clubs[_clubIndex].Name);
            }
            else
            {
                Plugin.Log.LogInfo("Skipping " + _clubs[_clubIndex].Name + ": squad reports already finished.");
            }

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

        if (MenuStillOpen())
        {
            CloseOpenMenu();
            if (!TimedOut())
            {
                return;
            }
        }

        if (!OnLeaguePage() && !TimedOut())
        {
            return;
        }

        if (!UiScan.StageTableReady())
        {
            _continueRunAfterClubs = true;
            BeginClubRead("Opening Stages before the next club...");
            return;
        }

        _currentClub = _clubs[_clubIndex].Name;
        _squadIndex = SquadProgress.NextUnfinished(_clubs[_clubIndex].Done, _clubs[_clubIndex].Squads.Count);
        _menuRetries = 0;
        _reportClicks = 0;
        var node = UiScan.FindLeagueClub(_currentClub);
        if (node == null)
        {
            ScrollStageTableForClub();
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
        if (!OnLeaguePage() &&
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
        var title = UiScan.FindClubTitle(_currentClub);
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
        if (UiScan.FindByText(_config.GetTeamReportLabel.Value) != null)
        {
            SetStep(Step.OpenSquadMenu, "Choosing a squad...");
            return;
        }

        if (_config.SkipOwnClub.Value &&
            HumanClub.Matches(_currentClub, _managedClub) &&
            UiScan.MenuLooksLikeOwnClub(_currentClub))
        {
            MarkSkipped(_currentClub);
            CloseOpenMenu();
            SetStep(Step.ReturnToLeague, "Skipping " + _currentClub + ": this is your club.");
            return;
        }

        if (UiScan.ConfirmPopupOpen())
        {
            SetStep(Step.ConfirmReport, "Confirming the team report...");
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

        if (ReadSquadNames().Count > 0)
        {
            SetStep(Step.CollectSquads, "Reading the squads for this club...");
            return;
        }

        UiClick.LeftClick(item);
        _reportClicks = 1;
        SetStep(Step.CollectSquads, "Clicking Get Team Report...");
    }

    private void CollectSquads()
    {
        var found = ReadSquadNames();
        if (found.Count == 0)
        {
            var report = UiScan.FindByText(_config.GetTeamReportLabel.Value);
            if (report != null && _reportClicks < 3)
            {
                if (_reportClicks == 1)
                {
                    UiClick.LeftClickArrow(report);
                }
                else
                {
                    UiClick.LeftClick(report);
                }

                _reportClicks++;
            }

            if (TimedOut())
            {
                Fail($"No squads appeared for {_currentClub}.");
            }

            return;
        }

        var club = _clubs[_clubIndex];
        club.Squads.Clear();
        club.Squads.AddRange(found);
        club.Done = SquadProgress.NextUnfinished(club.Done, club.Squads.Count);
        _squadIndex = club.Done;
        RememberClub(club);
        Plugin.Log.LogInfo($"{_currentClub} squads: {string.Join(", ", club.Squads)}");
        if (club.Done > 0 && club.Done < club.Squads.Count)
        {
            Plugin.Log.LogInfo("Skipping " + club.Done + " finished squad report(s) for " + _currentClub + ".");
        }

        if (IsFinished(club))
        {
            SetStep(Step.ReturnToLeague, $"Finished {_currentClub}.");
            return;
        }

        SetStep(Step.RequestSquad, $"{_currentClub}: {club.Squads.Count} squads.");
    }

    private void RequestSquad()
    {
        var club = _clubs[_clubIndex];
        _squadIndex = SquadProgress.NextUnfinished(Math.Max(_squadIndex, club.Done), club.Squads.Count);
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

        var squad = UiScan.FindSquadMenuItem(_currentSquad, report, _currentClub);
        if (squad == null)
        {
            UiClick.Hover(report);
            if (TimedOut())
            {
                Fail($"Could not find {_currentSquad} in the Get Team Report list.");
            }

            return;
        }

        if (!UiClick.LeftClick(squad))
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
        if (FindChosenScout() != null)
        {
            SetStep(Step.ChooseScout, $"Assigning {_chosenScout} to {_currentSquad}...");
            return;
        }

        if (!TimedOut())
        {
            return;
        }

        if (_menuRetries < 2)
        {
            _menuRetries++;
            SetStep(Step.OpenClubMenu, $"Opening the {_currentClub} menu again for {_currentSquad}...");
            return;
        }

        Fail($"The scout list did not appear for {_currentSquad}.");
    }

    private void ChooseScout()
    {
        var node = FindChosenScout();
        if (node == null)
        {
            var anchor = CurrentSquadNode() ?? FindVisibleScoutAnchor();
            if (anchor != null)
            {
                UiClick.Scroll(anchor, -120);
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
        RememberClub(_clubs[_clubIndex]);
        Plugin.Log.LogInfo($"Requested {_currentSquad} with {_chosenScout}.");
        _hidPopupAgain = false;
        _sawPopupThisReport = false;
        if (_popupConfirmedThisSession)
        {
            SetStep(Step.NextSquad, $"{_currentClub}: {_clubs[_clubIndex].Done}/{_clubs[_clubIndex].Squads.Count}");
            return;
        }

        SetStep(Step.ConfirmReport, "Confirming the team report...");
    }

    private void ConfirmReport()
    {
        if (UiScan.ConfirmPopupOpen())
        {
            _sawPopupThisReport = true;
            var hide = UiScan.FindHidePopupAgain();
            if (hide != null && !_hidPopupAgain)
            {
                UiClick.LeftClickCheckbox(hide);
                _hidPopupAgain = true;
                PauseClick();
                return;
            }

            var yes = UiScan.FindPopupYes();
            if (yes != null)
            {
                UiClick.LeftClick(yes);
                PauseClick();
                return;
            }

            if (TimedOut())
            {
                Fail("The team report confirmation did not close.");
            }

            return;
        }

        if (_sawPopupThisReport)
        {
            _popupConfirmedThisSession = true;
            SetStep(Step.NextSquad, $"{_currentClub}: {_clubs[_clubIndex].Done}/{_clubs[_clubIndex].Squads.Count}");
            return;
        }

        if (_popupConfirmedThisSession)
        {
            SetStep(Step.NextSquad, $"{_currentClub}: {_clubs[_clubIndex].Done}/{_clubs[_clubIndex].Squads.Count}");
            return;
        }

        if ((Time.unscaledTime - _stepStarted) < 1.2f)
        {
            return;
        }

        _popupConfirmedThisSession = true;
        SetStep(Step.NextSquad, $"{_currentClub}: {_clubs[_clubIndex].Done}/{_clubs[_clubIndex].Squads.Count}");
    }

    private void NextSquad()
    {
        _squadIndex++;
        if (_squadIndex >= _clubs[_clubIndex].Squads.Count)
        {
            RememberClub(_clubs[_clubIndex]);
            SetStep(Step.ReturnToLeague, $"Finished {_currentClub}.");
            return;
        }

        _reportClicks = 0;
        _menuRetries = 0;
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
            if (TimedOut())
            {
                ClickBack(true);
            }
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
        if (!UiScan.StageTableReady())
        {
            _continueRunAfterClubs = true;
            BeginClubRead("Opening Stages for the next club...");
            return;
        }

        SetStep(Step.OpenClub, "Back on the league screen.");
    }

    private bool LeagueReady()
    {
        return OnLeaguePage() && !MenuStillOpen();
    }

    private static bool OnLeaguePage()
    {
        return UiScan.LooksLikeLeagueScreen() || UiScan.LooksLikeLeagueMenu() || UiScan.StageTableReady();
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

    private void ClickBack(bool evenIfMenuOpen = false)
    {
        if (MenuStillOpen())
        {
            CloseOpenMenu();
            if (!evenIfMenuOpen)
            {
                return;
            }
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
        return club.Skipped ||
               IsFinished(club) ||
               (_config.SkipOwnClub.Value && HumanClub.Matches(club.Name, _managedClub));
    }

    private static bool IsFinished(ClubPlan club)
    {
        return SquadProgress.ClubFinished(club.Done, club.Squads.Count);
    }

    private void RememberClub(ClubPlan club)
    {
        var copy = new ClubPlan(club.Name)
        {
            Done = club.Done,
            Skipped = club.Skipped
        };
        copy.Squads.AddRange(club.Squads);
        _sessionProgress[club.Name] = copy;
    }

    private void RememberVisibleProgress()
    {
        foreach (var club in _clubs)
        {
            if (club.Squads.Count > 0 || club.Done > 0)
            {
                RememberClub(club);
            }
        }
    }

    private void RestoreSessionProgress(ClubPlan plan)
    {
        if (!_sessionProgress.TryGetValue(plan.Name, out var saved))
        {
            return;
        }

        plan.Done = saved.Done;
        plan.Skipped = saved.Skipped || plan.Skipped;
        plan.Squads.Clear();
        plan.Squads.AddRange(saved.Squads);
    }

    private void MarkSkipped(string clubName)
    {
        if (!string.IsNullOrWhiteSpace(_managedClub) && !HumanClub.Matches(clubName, _managedClub))
        {
            Plugin.Log.LogInfo("Not marking " + clubName + " as your club. Your club is " + _managedClub + ".");
            return;
        }

        if (string.IsNullOrWhiteSpace(_managedClub))
        {
            Plugin.Log.LogInfo("Not marking " + clubName + " as your club. Your club is unknown.");
            return;
        }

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
        if (report == null)
        {
            return names;
        }

        foreach (var node in UiScan.CollectTeamReportSquadNodes(report, _currentClub))
        {
            AddUnique(names, node.Text);
        }

        return names;
    }

    private UiNode? FindChosenScout()
    {
        return UiScan.FindScoutPickerItem(_chosenScout, CurrentSquadNode());
    }

    private UiNode? FindVisibleScoutAnchor()
    {
        foreach (var scout in _scouts)
        {
            var node = UiScan.FindScoutPickerItem(scout.Name, CurrentSquadNode());
            if (node != null)
            {
                return node;
            }
        }

        return null;
    }

    private UiNode? CurrentSquadNode()
    {
        var report = UiScan.FindByText(_config.GetTeamReportLabel.Value);
        return UiScan.FindSquadMenuItem(_currentSquad, report, _currentClub);
    }

    private void BeginScoutRead(string status)
    {
        _readingScouts = true;
        _leagueWaitAttempts = 0;
        _scoutScrolls = 0;
        _scoutIdleScrolls = 0;
        SetStep(Step.OpenClubArea, status);
    }

    private void BeginClubRead(string status)
    {
        _readingClubs = true;
        _stageScrolls = 0;
        _stageIdleScrolls = 0;
        _menuRetries = 0;
        _stageMenuClicked = false;
        _stageClubs.Clear();
        _clubs.Clear();
        _managedClub = "";
        SetStep(Step.OpenStagesTab, status);
    }

    private void OpenStagesTab()
    {
        if (UiScan.OnStagesPage())
        {
            if (UiScan.StageTableReady())
            {
                SetStep(Step.ReadStageClubs, "Reading every team from the Stages table...");
                return;
            }

            SetStep(Step.OpenStageMenu, "Checking the stage menu...");
            return;
        }

        var tab = UiScan.FindCompetitionTab("Stages");
        if (tab == null)
        {
            if (TimedOut())
            {
                Fail("The Stages tab was not found.");
            }

            return;
        }

        if (!UiClick.LeftClick(tab))
        {
            PauseClick();
            return;
        }

        SetStep(Step.WaitForStagesDropdown, "Opening the Stages menu...");
    }

    private void WaitForStagesDropdown()
    {
        if (UiScan.FindStagesMenuItem() != null)
        {
            SetStep(Step.ClickStagesAgain, "Clicking Stages again...");
            return;
        }

        if ((Time.unscaledTime - _stepStarted) < 1.2f)
        {
            return;
        }

        if (UiScan.OnStagesPage())
        {
            SetStep(Step.OpenStageMenu, "Checking the stage menu...");
            return;
        }

        if (StagesTimedOut())
        {
            Fail("The Stages menu did not open.");
        }
    }

    private void ClickStagesAgain()
    {
        var item = UiScan.FindStagesMenuItem();
        if (item == null)
        {
            if ((Time.unscaledTime - _stepStarted) < 1.2f)
            {
                return;
            }

            if (UiScan.StageTableReady())
            {
                SetStep(Step.ReadStageClubs, "Reading every team from the Stages table...");
                return;
            }

            if (UiScan.OnStagesPage())
            {
                SetStep(Step.OpenStageMenu, "Checking the stage menu...");
                return;
            }

            if (StagesTimedOut())
            {
                Fail("The second Stages click was not found.");
            }

            return;
        }

        if (!UiClick.LeftClick(item))
        {
            PauseClick();
            return;
        }

        SetStep(Step.WaitForStagesPage, "Opening Stages...");
    }

    private void WaitForStagesPage()
    {
        if (UiScan.OnStagesPage())
        {
            SetStep(Step.OpenStageMenu, "Checking the stage menu...");
            return;
        }

        if (StagesTimedOut())
        {
            Fail("The Stages page did not open.");
        }
    }

    private void OpenStageMenu()
    {
        var menu = UiScan.FindStageMenu();
        if (UiScan.StageTableReady())
        {
            SetStep(Step.ReadStageClubs, "Reading every team from the Stages table...");
            return;
        }

        _hoveredLeagueTable = false;

        if (menu == null)
        {
            if (StagesTimedOut())
            {
                Fail("The stage menu was not found.");
            }

            return;
        }

        if (UiScan.StageMenuOpen())
        {
            SetStep(Step.ChooseStageTable, "Choosing the full league table...");
            return;
        }

        if (_stageMenuClicked)
        {
            SetStep(Step.ChooseStageTable, "Choosing the full league table...");
            return;
        }

        if (!UiClick.LeftClick(menu))
        {
            PauseClick();
            return;
        }

        _stageMenuClicked = true;
        SetStep(Step.ChooseStageTable, "Choosing the full league table...");
    }

    private void ChooseStageTable()
    {
        if (!UiScan.StageMenuOpen())
        {
            if (StagesTimedOut())
            {
                Fail("The full league table option was not in the stage menu.");
            }

            return;
        }

        var labels = UiScan.StageMenuChoiceLabels();
        var choice = StageChoice.Preferred(labels);
        if (choice == "League Table" && !_hoveredLeagueTable)
        {
            var leagueTable = UiScan.FindLeagueTableMenuItem();
            if (leagueTable != null)
            {
                UiClick.Hover(leagueTable);
                _hoveredLeagueTable = true;
                PauseClick();
                return;
            }
        }

        if (_hoveredLeagueTable)
        {
            var leagueStage = UiScan.FindStageChoice("League Stage");
            if (leagueStage != null)
            {
                choice = "League Stage";
            }
            else if ((Time.unscaledTime - _stepStarted) < 1.2f)
            {
                return;
            }
        }

        if (choice == null)
        {
            if (StagesTimedOut())
            {
                Fail("The full league table option was not in the stage menu.");
            }

            return;
        }

        var item = UiScan.FindStageChoice(choice);
        if (item == null)
        {
            if (StagesTimedOut())
            {
                Fail(choice + " was not found in the stage menu.");
            }

            return;
        }

        if (!UiClick.LeftClick(item))
        {
            PauseClick();
            return;
        }

        SetStep(Step.WaitForStageTable, "Opening the " + choice + " table...");
    }

    private void WaitForStageTable()
    {
        if (UiScan.StageTableReady())
        {
            SetStep(Step.ReadStageClubs, "Reading every team from the Stages table...");
            return;
        }

        if (UiScan.LooksLikeGroupTables() && (Time.unscaledTime - _stepStarted) > 1.2f)
        {
            _stageMenuClicked = false;
            SetStep(Step.OpenStageMenu, "Opening the full league table...");
            return;
        }

        if (StagesTimedOut())
        {
            Fail("The Stages table did not appear.");
        }
    }

    private void ReadStageClubs()
    {
        var before = _stageClubs.Count;
        foreach (var name in UiScan.CollectMainLeagueClubs())
        {
            AddUnique(_stageClubs, name);
        }

        if (_stageClubs.Count > before)
        {
            _stageIdleScrolls = 0;
            Plugin.Log.LogInfo("Stages table clubs so far: " + _stageClubs.Count);
        }
        else
        {
            _stageIdleScrolls++;
        }

        if (_stageIdleScrolls >= 2 || _stageScrolls >= 16)
        {
            _stageScrolls = 0;
            _stageIdleScrolls = 0;
            SetStep(Step.ScrollStageHome, "Returning to the top of the Stages table...");
            return;
        }

        SetStep(Step.ScrollStageTable, "Scrolling the Stages table for more teams...");
    }

    private void ScrollStageHome()
    {
        if (_stageClubs.Count > 0 && UiScan.FindLeagueClub(_stageClubs[0]) != null)
        {
            FinishClubRead();
            return;
        }

        var anchor = UiScan.FindStageTableAnchor();
        if (anchor != null)
        {
            UiClick.Hover(anchor);
            UiClick.Scroll(anchor, 120);
        }
        else
        {
            UiClick.ScrollWindowCenter(5);
        }

        _stageScrolls++;
        if (_stageScrolls >= 16)
        {
            FinishClubRead();
            return;
        }

        SetStep(Step.ScrollStageHome, "Returning to the top of the Stages table...");
    }

    private void ScrollStageTable()
    {
        ScrollStageTableForClub();
        _stageScrolls++;
        SetStep(Step.ReadStageClubs, "Reading more teams from the Stages table...");
    }

    private void ScrollStageTableForClub()
    {
        var anchor = UiScan.FindStageTableAnchor();
        if (anchor != null)
        {
            UiClick.Hover(anchor);
            UiClick.Scroll(anchor, -120);
            return;
        }

        UiClick.ScrollWindowCenter(-5);
    }

    private void FinishClubRead()
    {
        _readingClubs = false;
        _clubs.Clear();
        _managedClub = "";
        foreach (var club in _stageClubs)
        {
            var plan = new ClubPlan(club);
            RestoreSessionProgress(plan);
            _clubs.Add(plan);
        }

        _managedClub = HumanClub.Read(_stageClubs) ?? UiScan.FindManagedClub() ?? "";
        foreach (var club in _clubs)
        {
            if (_config.SkipOwnClub.Value && HumanClub.Matches(club.Name, _managedClub))
            {
                club.Skipped = true;
            }
        }

        Plugin.Log.LogInfo($"Panel loaded {_clubs.Count} clubs from Stages. Managed club: {(_managedClub.Length == 0 ? "unknown" : _managedClub)}.");
        if (!string.IsNullOrWhiteSpace(_managedClub))
        {
            Plugin.Log.LogInfo("Skipping " + _managedClub + ": this is your club.");
        }

        if (_startAfterClubs)
        {
            _startAfterClubs = false;
            _step = Step.Idle;
            Start();
            return;
        }

        if (_continueRunAfterClubs)
        {
            _continueRunAfterClubs = false;
            SetStep(Step.OpenClub, "Back on the Stages table.");
            return;
        }

        _step = Step.Idle;
        if (_scouts.Count > 0)
        {
            _status = "Pick a scout, then press Start.";
        }
        else
        {
            _status = "Press Refresh scouts to read the scout list.";
        }

        Plugin.Log.LogInfo(_status);
    }

    private void RestoreCachedScouts()
    {
        _scouts.Clear();
        foreach (var scout in _cachedScouts)
        {
            if (TextRules.IsLikelyScoutName(scout.Name))
            {
                _scouts.Add(scout);
            }
        }
    }

    private void RememberScouts()
    {
        if (_scouts.Count == 0)
        {
            return;
        }

        _cachedScouts.Clear();
        foreach (var scout in _scouts)
        {
            if (TextRules.IsLikelyScoutName(scout.Name))
            {
                _cachedScouts.Add(scout);
            }
        }

        ScoutCache.Save(_cachedScouts);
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
        _nextActionAt = Time.unscaledTime + StepDelay();
        Plugin.Log.LogInfo(status);
    }

    private void PauseClick()
    {
        _nextActionAt = Time.unscaledTime + (FastClubPace() ? 0.04f : 0.12f);
    }

    private bool FastClubPace()
    {
        return _step is Step.OpenClub or Step.WaitForClub or Step.OpenClubMenu
            or Step.WaitForTeamReportItem or Step.OpenSquadMenu or Step.CollectSquads
            or Step.RequestSquad or Step.WaitForScouts or Step.ChooseScout
            or Step.ConfirmReport or Step.NextSquad;
    }

    private float StepDelay()
    {
        if (FastClubPace())
        {
            return Math.Max(0.03f, Math.Min(0.08f, _config.ClickDelayMs.Value / 1000f));
        }

        return Math.Max(0.08f, Math.Min(0.18f, _config.ClickDelayMs.Value / 1000f));
    }

    private bool TimedOut()
    {
        return (Time.unscaledTime - _stepStarted) * 1000f >= _config.StepTimeoutMs.Value;
    }

    private bool StagesTimedOut()
    {
        return (Time.unscaledTime - _stepStarted) * 1000f >= Math.Max(_config.StepTimeoutMs.Value, 15000);
    }

    private void FinishScoutRead(string status)
    {
        _readingScouts = false;
        RememberScouts();
        if (_resumeStartAfterScouts && _scouts.Count > 0 && !string.IsNullOrWhiteSpace(_chosenScout))
        {
            _resumeStartAfterScouts = false;
            var stillThere = false;
            foreach (var scout in _scouts)
            {
                if (TextRules.SameName(scout.Name, _chosenScout))
                {
                    stillThere = true;
                    break;
                }
            }

            if (stillThere)
            {
                _step = Step.Idle;
                Start();
                return;
            }
        }

        _resumeStartAfterScouts = false;
        _step = Step.Idle;
        _status = _scouts.Count == 0 ? status : "Pick a scout, then press Start.";
        Plugin.Log.LogInfo(_status);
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
