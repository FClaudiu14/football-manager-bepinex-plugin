# FM27 League Team Reports

BepInEx plugin for Football Manager 27 on Windows. It adds GTR to the top menu of the league screen and requests a team report for every squad of every club shown in that league table.

You play as a manager, open a league, and normally have to right-click each club, pick each squad, pick a scout, then move to the next club. This plugin does that loop for you.

## What you need

- Football Manager 27 on Windows, Steam
- BepInEx 6, Unity IL2CPP, Windows 64-bit, already installed in the FM27 folder

## Install

1. Close Football Manager 27.
2. If an older copy is already installed, delete `BepInEx\plugins\Fm27LeagueTeamReports` first.
3. Copy the `Fm27LeagueTeamReports` folder into:

   `Football Manager 27\BepInEx\plugins\`

   You should end up with:

   `Football Manager 27\BepInEx\plugins\Fm27LeagueTeamReports\Fm27LeagueTeamReports.dll`

   Keep heffem-text.ttf, heffem-title.ttf, and heffem-num.ttf in that same folder.

4. Start the game and load your save.

## Use

1. Open a league page. Overview is enough for GTR to appear.
2. Click GTR in the top menu, on the same row as PORTAL, SQUAD, TACTICS, RECRUITMENT, TRAINING, and CLUB. GTR appears only while a league page is open.
3. A panel opens. The saved scout list is shown. Opening the panel does not click Stages and does not start the run.
4. If the scout list is empty or out of date, press Refresh scouts. The helper opens Club, Staff, Recruitment Team, scrolls until every scout is found, saves that list, then clicks CLUB and the league name under the club name to return to the league.
5. Pick one scout, then press Start once. After Start, the helper clicks Stages, clicks Stages again, then opens the second dropdown on the line below Stages. That dropdown can be named League Table, Overall Table, or the current stage. The helper then chooses League Stage, League Table, League Overview, or Overall Table, whichever shows the full club list. This does not depend on the league name. If you are already on the Stages page, it skips the Stages clicks. If the full league table is already on screen, it reads every team from that table, clicks each club name in that table, and requests a report for every squad shown in the Get Team Report menu.
6. While the helper is working, the panel hides so it cannot cover a menu. Press F8 to cancel.
7. Click Close, the icon again, or press F8, to cancel.
8. If you stop and press Start again on the same league, finished clubs and finished squads are skipped until Football Manager is fully closed. The helper continues from the next unfinished squad. If you open a different league and press Start, the helper reads that league's Stages table and does not reuse the previous league's clubs.
9. Press Reset Progress if you want the next Start to request those finished clubs and squads again. This does not clear the saved scout list.

If the icon does not appear, stay on the league screen and press `F8`.

The scout you pick in the panel is used for every report in that run.

The helper still clicks the Football Manager screens. The page changes still show. It can keep going if the game is in the background, but this is not a hidden run.

## If something goes wrong

1. Stay on the screen that failed.
2. Press `F9`. This writes `BepInEx\fm27-team-reports-dump.txt`.
3. Also keep `BepInEx\LogOutput.log`.

Those two files show what the plugin could see on screen.

The first version follows the same menus you already use. A game patch or a different skin can move those menus, and then the helper may need a small update.

Current release: 1.1.15.
