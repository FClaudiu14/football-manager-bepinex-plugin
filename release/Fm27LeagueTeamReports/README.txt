# FM27 League Team Reports

BepInEx plugin for Football Manager 27 on Windows. It adds a **Get Team Reports** button on the league screen and requests a team report for every squad of every club in that league.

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

4. Start the game and load your save.

## Use

1. Open the league overview or league table, the screen that lists the clubs.
2. Click **Get Team Reports** in the top bar, just left of the settings icons. The button appears only while a league page is open.
3. Leave the game focused and do not click around while it runs.
4. A status line shows which club and squad it is working on.
5. Click **Stop Team Reports**, or press `F8` again, to cancel.

If the button does not appear, stay on the league screen and press `F8`.

By default the plugin rotates through the scouts in the list, so the reports are not all piled onto one person. To always use one scout, edit:

`Football Manager 27\BepInEx\config\fm27.league.teamreports.cfg`

Set `RotateScouts` to `false` and set `PreferredScout` to that scout's name.

## If something goes wrong

1. Stay on the screen that failed.
2. Press `F9`. This writes `BepInEx\fm27-team-reports-dump.txt`.
3. Also keep `BepInEx\LogOutput.log`.

Those two files show what the plugin could see on screen.

The first version follows the same menus you already use. A game patch or a different skin can move those menus, and then the helper may need a small update.

## Build from source

Needs the .NET 8 SDK.

```bash
dotnet test tests/Fm27LeagueTeamReports.Tests/Fm27LeagueTeamReports.Tests.csproj -c Release
dotnet build src/Fm27LeagueTeamReports/Fm27LeagueTeamReports.csproj -c Release
```

The plugin DLL is written to `src/Fm27LeagueTeamReports/bin/Release/Fm27LeagueTeamReports.dll`.

Current release: 1.0.7. This build walks the league screen with the child lookup this FM27 build actually has, so the league page can be recognised and the button can appear.
