# FM27 League Team Reports

BepInEx plugin for Football Manager 27 on Windows. Open a league, click GTR, pick a scout, and the plugin requests a team report for every squad of every club shown in that league table.

Normally you right-click each club, pick **Get Team Report**, pick each squad, pick a scout, then move to the next club. This plugin does that loop for you.

**Current release: 1.1.16**

## Download

1. Open the [1.1.16 release page](https://github.com/FClaudiu14/football-manager-bepinex-plugin/releases/tag/v1.1.16).
2. Download **Fm27LeagueTeamReports-1.1.16.zip**.
3. Unzip it. You should see a folder named `Fm27LeagueTeamReports`.

You can also download the same zip from this repository: [release/Fm27LeagueTeamReports-1.1.16.zip](https://github.com/FClaudiu14/football-manager-bepinex-plugin/raw/main/release/Fm27LeagueTeamReports-1.1.16.zip).

The latest download is always on the [Releases](https://github.com/FClaudiu14/football-manager-bepinex-plugin/releases) page.

## What you need

- Football Manager 27 on Windows, from Steam
- BepInEx 6 for Unity IL2CPP, Windows 64-bit, already installed in the FM27 folder

## Install

1. Close Football Manager 27.
2. If an older copy is already installed, delete `BepInEx\plugins\Fm27LeagueTeamReports` first.
3. Copy the unzipped `Fm27LeagueTeamReports` folder into:

   `Football Manager 27\BepInEx\plugins\`

   You should end up with:

   `Football Manager 27\BepInEx\plugins\Fm27LeagueTeamReports\Fm27LeagueTeamReports.dll`

   Keep the three font files in that same folder: `heffem-text.ttf`, `heffem-title.ttf`, and `heffem-num.ttf`.

4. Start the game and load your save.

## How to use

1. Open a league page. Overview is enough for GTR to appear.
2. Click GTR in the top menu, on the same row as PORTAL, SQUAD, TACTICS, RECRUITMENT, TRAINING, and CLUB. GTR appears only while a league page is open.
3. A panel opens. The saved scout list is shown. Opening the panel does not click Stages and does not start the run.
4. If the scout list is empty or out of date, press **Refresh scouts**. The helper opens Club, Staff, Recruitment Team, scrolls until every scout is found, saves that list, then clicks CLUB and the league name under the club name to return to the league.
5. Pick one scout, then press **Start** once. After Start, the helper clicks Stages, clicks Stages again, then opens the second dropdown on the line below Stages. That dropdown can be named League Table, Overall Table, or the current stage. The helper then chooses League Stage, League Table, League Overview, or Overall Table, whichever shows the full club list. This does not depend on the league name. If you are already on the Stages page, it skips the Stages clicks. If the full league table is already on screen, it reads every team from that table, clicks each club name in that table, and requests a report for every squad shown in the Get Team Report menu.
6. While the helper is working, the panel hides so it cannot cover a menu. Press `F8` to cancel.
7. Click Close, the icon again, or press `F8`, to cancel.
8. If you stop and press Start again on the same league, finished clubs and finished squads are skipped until Football Manager is fully closed. The helper continues from the next unfinished squad. If you open a different league and press Start, the helper reads that league's Stages table and does not reuse the previous league's clubs.
9. Press **Reset Progress** if you want the next Start to request those finished clubs and squads again. This does not clear the saved scout list.

If GTR does not appear, stay on the league screen and press `F8`.

The scout you pick in the panel is used for every report in that run.

The helper still clicks the Football Manager screens. The page changes still show. It can keep going if the game is in the background, but this is not a hidden run.

## If something goes wrong

1. Stay on the screen that failed.
2. Press `F9`. This writes `BepInEx\fm27-team-reports-dump.txt`.
3. Also keep `BepInEx\LogOutput.log`.

Those two files show what the plugin could see on screen.

The plugin follows the same menus you already use. A game patch or a different skin can move those menus, and then the helper may need a small update.

## Changelog

Short notes for each version. Full notes are in [CHANGELOG.md](CHANGELOG.md).

- **1.1.16** — Reads AFC Telford from the match banner on Premier League, and does not save a short club code as your club.
- **1.1.15** — Returns to the league through CLUB after reading scouts, skips only the real managed club, and matches GTR more closely to the top row.
- **1.1.14** — Start reads the open league again, and GTR is a bit smaller and narrower.
- **1.1.13** — Clicks Stages, then Stages again, then the League Table dropdown once, and matches GTR to TRAINING and CLUB.
- **1.1.12** — Restores the Stages path that opens the full club table, and matches GTR to the other top menu items.
- **1.1.11** — Puts GTR on the top menu row, and keeps Stages navigation slower than the club reports.
- **1.1.10** — Faster menu steps, GTR next to CLUB, and Stages choices that work on leagues not tested before.
- **1.1.9** — Opens the full Stages table, including League Stage, and reads every squad in the Get Team Report menu.
- **1.1.8** — Remembers finished squads, so a later Start continues from the next unfinished squad.
- **1.1.7** — Continues if the first confirmation popup does not appear, and chooses Overall Table from the open Stages menu.
- **1.1.6** — Skips the confirmation wait after the first report, and opens the Stages table on leagues whose second dropdown uses the stage name.
- **1.1.5** — Does not treat another club as your club, and keeps going after a club page.
- **1.1.4** — Clicks the club name in the Stages league table, not the smaller table on the right.
- **1.1.3** — Reads the visible Stages table, and puts bold back on the panel buttons at a slightly smaller size.
- **1.1.2** — Clicks Stages twice, then the League Table or Overall Table dropdown, and uses regular button text.
- **1.1.1** — Opens the panel without starting, and reads the Stages table only after Start.
- **1.1** — Reads clubs from the Stages table, and tidies the finished panel, scrolling, and buttons.
- **1.0.18** — Adds Reset Progress, which clears finished-club memory and keeps the saved scout list.
- **1.0.17** — Shows the saved scout list, adds Refresh scouts, keeps club progress, and skips finished clubs until the game is closed.
- **1.0.16** — Clicks the Recruitment Team list before scrolling, and confirms the Scout Team popup with Yes.
- **1.0.15** — Scrolls Recruitment Team from the center of the screen, and clicks Get Team Report so the squad submenu opens.
- **1.0.14** — Ignores club-page labels after the right-click, hides the panel while clicking, and scrolls Recruitment Team until every scout is found.
- **1.0.13** — Fills the club list, reads scouts when the panel opens, and uses the Get Team Report squad submenu.
- **1.0.12** — Reads every scout, keeps the club list visible, right-clicks the club name, and uses the Heffem fonts.
- **1.0.11** — Smaller theme-sized panel, scouts from Recruitment Team, and a Close button that stays usable.
- **1.0.10** — Shows every club, skips your own club at once, and reads scouts from the real scout list.
- **1.0.9** — Fixes club clicks that landed too low, and adds the report panel with scout choice and live progress.
- **1.0.8** — Small top-bar icon, shown only on a league page. Reads the clubs actually shown in that league table.
- **1.0.7** — Walks the league screen in a way this FM27 build supports, so the league page can be recognised and the button can appear.
- **1.0.6** — Shows the button on league overview pages, not only the table.
- **1.0.5** — Shows the button only on league pages, and keeps a click from stopping immediately.
- **1.0.4** — Adds a visible **Get Team Reports** button on the Football Manager window.
- **1.0.3** — Finds game screens with the search methods this FM27 build actually has.
- **1.0.2** — Finds game screens without a Unity search call this game does not have.
- **1.0.1** — Stops a keyboard crash that kept the league button from appearing.
- **1.0.0** — First version. Requests a team report for every squad of every club on a league screen.

## Build from source

Needs the .NET 8 SDK.

```bash
dotnet test tests/Fm27LeagueTeamReports.Tests/Fm27LeagueTeamReports.Tests.csproj -c Release
dotnet build src/Fm27LeagueTeamReports/Fm27LeagueTeamReports.csproj -c Release
```

The plugin DLL is written to `src/Fm27LeagueTeamReports/bin/Release/Fm27LeagueTeamReports.dll`.
