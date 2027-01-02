# FM27 League Team Reports

This is a helper for Football Manager 27 on Windows. It asks for a team report for every squad of every club in the league you have open.

Without this helper, you would right-click each club, choose Get Team Report, choose each squad, choose a scout, and then move to the next club. The helper does that loop for you.

**This build is 0.9.4 beta.**

## Download

1. Open the [0.9.4 beta release page](https://github.com/FClaudiu14/football-manager-bepinex-plugin/releases/tag/v0.9.4-beta).
2. Download **Fm27LeagueTeamReports-0.9.4-beta.zip**.
3. Unzip it. You should see a folder named `Fm27LeagueTeamReports`.

The latest download is always on the [Releases](https://github.com/FClaudiu14/football-manager-bepinex-plugin/releases) page.

## What you need

- Football Manager 27 on Windows, from Steam
- BepInEx 6 for this game, already installed in the Football Manager 27 folder

## How to install

1. Close Football Manager 27.
2. If an older copy of this helper is already installed, delete the folder `BepInEx\plugins\Fm27LeagueTeamReports`.
3. Copy the unzipped `Fm27LeagueTeamReports` folder into:

   `Football Manager 27\BepInEx\plugins\`

   You should then have this file:

   `Football Manager 27\BepInEx\plugins\Fm27LeagueTeamReports\Fm27LeagueTeamReports.dll`

   Keep these three font files in that same folder:

   - `heffem-text.ttf`
   - `heffem-title.ttf`
   - `heffem-num.ttf`

4. Start the game and load your save.

## How to use GTR

1. Open a league page. The Overview page is enough.
2. Look at the top menu, on the same row as PORTAL, SQUAD, TACTICS, RECRUITMENT, TRAINING, and CLUB.
3. Click **GTR**. GTR appears only while a league page is open.
4. A panel opens. Opening the panel does not start the reports.

If GTR does not appear, stay on the league page and press **F8**.

## Refresh scouts

If the scout list is empty or out of date, press **Refresh scouts**.

The helper opens Club, then Staff, then Recruitment Team. It scrolls until every scout is found and saves that list. Then it clicks CLUB, and clicks the league name under the club name, so you return to the league.

Wait until the scout list is back on the panel before you press Start.

## Start

1. Click one scout in the list.
2. Press **Start** once.

The helper then opens the league table, reads every club, and requests a team report for every squad of each club. It skips your own club.

While the helper is working, the panel hides so it cannot cover a menu. You can still see the game screens change.

If you stop and press Start again on the same league, clubs and squads that already finished are skipped until you fully close Football Manager. The helper continues from the next unfinished squad.

If you open a different league and press Start, the helper reads that league's table.

## Reset Progress

Press **Reset Progress** if you want the next Start to request those finished clubs and squads again.

Reset Progress keeps the saved scout list.

## F8 and F9

- **F8** opens the panel, or closes it. If the helper is working, F8 stops it.
- **F9** saves a picture of the text on the current screen. The file is `BepInEx\fm27-team-reports-dump.txt`.

You can also close the panel with Close, or by clicking GTR again.

## If something goes wrong

1. Stay on the screen that failed.
2. Press **F9**.
3. Also keep the file `BepInEx\LogOutput.log`.

Those two files show what the helper could see on screen.

The helper uses the same menus you already use. A game patch or a different skin can move those menus, and then the helper may need a small update.
