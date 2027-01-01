using System;
using System.Collections.Generic;
using UnityEngine;

namespace Fm27LeagueTeamReports;

internal sealed class ReportRunner
{
    private enum Step
    {
        Idle,
        CollectClubs,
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
    private readonly List<string> _clubs = new();
    private readonly List<string> _squads = new();
    private readonly List<string> _done = new();

    private Step _step = Step.Idle;
    private float _stepStarted;
    private float _nextActionAt;
    private int _clubIndex;
    private int _squadIndex;
    private int _scoutAssignments;
    private int _leagueWaitAttempts;
    private string _status = "";
    private string _currentClub = "";
    private string _currentSquad = "";
    private readonly HashSet<string> _textsBeforeScoutList = new(StringComparer.OrdinalIgnoreCase);

    public ReportRunner(PluginConfig config)
    {
        _config = config;
    }

    public bool IsRunning => _step is not Step.Idle and not Step.Finished and not Step.Failed;
    public string Status => _status;

    public void Start()
    {
        if (IsRunning)
        {
            return;
        }

        _clubs.Clear();
        _squads.Clear();
        _done.Clear();
        _clubIndex = 0;
        _squadIndex = 0;
        _scoutAssignments = UnityEngine.Random.Range(0, 17);
        _leagueWaitAttempts = 0;
        _currentClub = "";
        _currentSquad = "";
        SetStep(Step.CollectClubs, "Reading the clubs in this league...");
        Plugin.Log.LogInfo("League team reports started.");
    }

    public void Stop(string reason)
    {
        if (!IsRunning && _step != Step.Failed)
        {
            _status = reason;
            _step = Step.Idle;
            return;
        }

        Plugin.Log.LogInfo("League team reports stopped: " + reason);
        _status = reason;
        _step = Step.Idle;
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
            _status = "Paused: click back into Football Manager.";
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
            case Step.CollectClubs:
                CollectClubs();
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
        for (var i = 0; i < limit; i++)
        {
            _clubs.Add(clubs[i]);
        }

        Plugin.Log.LogInfo($"Found {_clubs.Count} clubs.");
        SetStep(Step.OpenClub, $"Found {_clubs.Count} clubs. Starting with {_clubs[0]}.");
    }

    private void OpenClub()
    {
        if (_clubIndex >= _clubs.Count)
        {
            Finish();
            return;
        }

        _currentClub = _clubs[_clubIndex];
        _squads.Clear();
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

        if (!UiClick.LeftClick(node))
        {
            PauseClick();
            return;
        }

        SetStep(Step.WaitForClub, $"Opening {_currentClub} ({_clubIndex + 1}/{_clubs.Count})...");
    }

    private void WaitForClub()
    {
        var title = UiScan.FindClubTitle(_currentClub);
        if (title != null && UiScan.LooksLikeClubPage())
        {
            SetStep(Step.OpenClubMenu, $"Requesting reports for {_currentClub}...");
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
                _done.Add(_currentClub + " (skipped)");
                SetStep(Step.ReturnToLeague, $"Skipping {_currentClub}.");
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
        // Some menus open the squad list on hover, others need a click.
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

        _squads.Clear();
        _squads.AddRange(found);
        _squadIndex = 0;
        Plugin.Log.LogInfo($"{_currentClub} squads: {string.Join(", ", _squads)}");
        SetStep(Step.RequestSquad, $"{_currentClub}: {_squads.Count} squads.");
    }

    private void RequestSquad()
    {
        if (_squadIndex >= _squads.Count)
        {
            _done.Add(_currentClub);
            SetStep(Step.ReturnToLeague, $"Finished {_currentClub}.");
            return;
        }

        _currentSquad = _squads[_squadIndex];
        if (UiScan.FindByText(_config.GetTeamReportLabel.Value) == null)
        {
            SetStep(Step.OpenClubMenu, $"Reopening the menu for {_currentSquad}...");
            return;
        }

        if (UiScan.FindByText(_currentSquad) == null)
        {
            SetStep(Step.OpenSquadMenu, "Opening the squad list again...");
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

        SetStep(Step.WaitForScouts, $"Choosing a scout for {_currentSquad}...");
    }

    private void WaitForScouts()
    {
        var scouts = ReadScoutNames();
        if (scouts.Count > 0)
        {
            SetStep(Step.ChooseScout, $"Assigning a scout for {_currentSquad}...");
            return;
        }

        if (TimedOut())
        {
            Fail($"The scout list did not appear for {_currentSquad}.");
        }
    }

    private void ChooseScout()
    {
        var scouts = ReadScoutNames();
        if (scouts.Count == 0)
        {
            if (TimedOut())
            {
                Fail($"No scouts were listed for {_currentSquad}.");
            }

            return;
        }

        var chosen = ScoutPicker.Pick(scouts, _scoutAssignments, _config.PreferredScout.Value, _config.RotateScouts.Value);
        if (chosen == null)
        {
            Fail("Could not choose a scout.");
            return;
        }

        var node = UiScan.FindByText(chosen);
        if (node == null)
        {
            // The preferred scout may be further down the list.
            var anchor = UiScan.FindByText(scouts[0]);
            if (anchor != null)
            {
                UiClick.Scroll(anchor, -120);
            }

            if (TimedOut())
            {
                Fail($"Could not click scout {chosen}.");
            }

            return;
        }

        if (!UiClick.LeftClick(node))
        {
            PauseClick();
            return;
        }

        _scoutAssignments++;
        Plugin.Log.LogInfo($"Requested {_currentSquad} with {chosen}.");
        SetStep(Step.NextSquad, $"{_currentSquad}: {chosen}");
    }

    private void NextSquad()
    {
        _squadIndex++;
        if (_squadIndex >= _squads.Count)
        {
            _done.Add(_currentClub);
            SetStep(Step.ReturnToLeague, $"Finished {_currentClub}.");
            return;
        }

        SetStep(Step.OpenClubMenu, $"Next squad for {_currentClub}...");
    }

    private void ReturnToLeague()
    {
        if (UiScan.LooksLikeLeagueScreen())
        {
            _clubIndex++;
            SetStep(Step.OpenClub, "Back on the league screen.");
            return;
        }

        var back = FindBackControl();
        if (back != null)
        {
            UiClick.LeftClick(back);
        }
        else if (Win32.IsGameForeground())
        {
            // Last resort: the game's own back control is usually the arrow in the top-left corner.
            Win32.LeftClick(18, 18);
        }

        _leagueWaitAttempts++;
        SetStep(Step.WaitForLeague, "Returning to the league...");
    }

    private void WaitForLeague()
    {
        if (UiScan.LooksLikeLeagueScreen())
        {
            _clubIndex++;
            _leagueWaitAttempts = 0;
            SetStep(Step.OpenClub, "Back on the league screen.");
            return;
        }

        if (TimedOut())
        {
            if (_leagueWaitAttempts < 4)
            {
                SetStep(Step.ReturnToLeague, "Trying to get back to the league...");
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

            // Squad choices appear beside or under the Get Team Report item.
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

            if (_squads.Exists(squad => TextRules.SameName(squad, node.Text)))
            {
                continue;
            }

            if (TextRules.SameName(node.Text, _config.GetTeamReportLabel.Value) || TextRules.IsIgnoredLabel(node.Text))
            {
                continue;
            }

            // Ignore names that were already on the club page, such as Key People.
            if (_textsBeforeScoutList.Contains(TextRules.Fold(node.Text)))
            {
                continue;
            }

            // Scout lists are person names, usually two or more words.
            if (!node.Text.Contains(' ') && !node.Text.Contains('\''))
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
            if (node.Bound.x > 80f || node.Bound.y > 70f)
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

    private void Finish()
    {
        _step = Step.Finished;
        _status = $"Done. Requested reports for {_done.Count} clubs.";
        Plugin.Log.LogInfo(_status);
    }

    private void Fail(string reason)
    {
        _step = Step.Failed;
        _status = reason;
        Plugin.Log.LogError(reason);
    }
}
