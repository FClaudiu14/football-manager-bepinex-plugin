# Changelog

All notable changes to FM27 League Team Reports.

## 1.1.16

- On Premier League, the helper reads AFC Telford from the match banner and skips only that club.
- A short club code is not saved as your club. Brazil and Colombia no longer reuse FOR.

## 1.1.15

- After Refresh scouts, the helper clicks CLUB, then the league name under the club name, to return to the league.
- The helper skips only the real managed club. A short club code such as FOR no longer matches AFC Telford or Fortaleza F.C.
- GTR text is 2 sizes larger and sits a few pixels lower, to match the other items in the top row.

## 1.1.14

- Start reads the clubs on the league that is open now. A later Start on another league no longer reuses the previous league's club list.
- After the first Stages click, the helper keeps looking for Stages in the dropdown and clicks it when it is there.
- GTR is a bit smaller and narrower, to sit closer to TRAINING and CLUB.

## 1.1.13

- After Start, the helper clicks Stages, then clicks Stages again in the dropdown that opened. Only then it clicks the League Table dropdown once and chooses League Table, League Stage, Overall Table, or League Overview.
- After that choice, it starts reading clubs. It does not click the same dropdown again.
- GTR is a little smaller, the same gray as TRAINING and CLUB, and has no down arrow.

## 1.1.12

- Restores the Stages path that opened the full club table in 1.1.9 and 1.1.10. After Start, the helper opens Stages, chooses the option that shows every club, then continues.
- If League Stage opens the season preview instead of the full club table, the helper goes back and chooses League Table.
- GTR uses the same top-menu font, size, and color as PORTAL, SQUAD, TACTICS, RECRUITMENT, TRAINING, and CLUB.

## 1.1.11

- GTR sits on the same top row as PORTAL, SQUAD, TACTICS, RECRUITMENT, TRAINING, and CLUB, with the same font, size, and color.
- The helper stays slower while opening the league Stages page, then uses the faster speed after it starts opening clubs for team reports.

## 1.1.10

- Menu steps wait less between clicks, and still wait until each menu is open.
- The league control is the text GTR in the top menu, next to CLUB, in the same font and size as the other top menu items.
- A league the helper has not seen before still opens Stages and chooses League Stage, League Table, League Overview, or Overall Table, whichever shows every club.
- If the scout list is late, the helper opens the club menu again instead of stopping at once.

## 1.1.9

- On Stages, the helper opens the second dropdown and chooses League Stage, League Table, or Overall Table, whichever shows the full club list.
- Group tables with only some of the clubs are not used to start the reports.
- The helper reads every squad shown in the Get Team Report menu, including clubs with 4 or more squads.

## 1.1.8

- The helper remembers each finished squad, not only finished clubs.
- If you stop and press Start again, squads that already got a report are skipped, and the helper continues from the next unfinished squad.
- That squad memory stays until Football Manager is fully closed, and Reset Progress clears it.

## 1.1.7

- The helper checks for the confirmation popup only on the first team report after the game is launched.
- If that first popup does not appear, the helper continues and skips the confirmation check for later reports in that game session.
- After opening the second Stages dropdown, the helper chooses League Table or Overall Table from that menu.
- A leftover League Table label from another page is no longer clicked in place of Overall Table.

## 1.1.6

- After the first team-report confirmation in a game session, later squads no longer wait for that popup.
- A squad is counted done after that first confirmation, or straight away on later squads once the popup has already been confirmed.
- On Stages, the helper clicks the second dropdown on the line below Stages, even when that dropdown is named for the current stage.
- After that dropdown opens, the helper chooses League Table or Overall Table.

## 1.1.5

- The helper skips only your own club. In this save that club is AFC Telford.
- A club such as Bournemouth is no longer marked as your club just because its page or menu looked similar.
- If Get Team Report is on the menu, the helper continues the report instead of skipping the club.
- If a menu stays open, the helper still tries to go back to the league.

## 1.1.4

- After reading the Stages table, the helper clicks the club name in that main league table.
- It no longer clicks the same club name in the smaller table on the right, which did not open the club page.

## 1.1.3

- If the Stages league table is already on screen, the helper accepts it and reads every club name.
- Other League Table labels on the same page no longer make the helper think the table is missing.
- Refresh scouts, Reset Progress, Close, and Start are bold again. The button text is a bit smaller than 1.1.2.

## 1.1.2

- After Start, the helper clicks Stages, then clicks Stages again. Only after that does it click the second dropdown below, which is League Table or Overall Table.
- The helper does not click the first dropdown that Stages opens.
- If you are already on the Stages page when you press Start, the helper does not click Stages again. It continues from the second dropdown.
- Refresh scouts, Reset Progress, Close, and Start use regular text, not bold.

## 1.1.1

- The report button and F8 only open the panel. They do not click Stages or start the run.
- After Start, the helper opens Stages, clicks Stages again if needed, then uses the League Table or Overall Table dropdown.
- The Stages dropdown can say League Table, with League Stage checked. The helper does not look only for Overall Table.
- Waits between menu clicks are shorter. The helper still waits until each menu is open before the next click.

## 1.1

- After a league finishes, only the club line shows the squad count. Squad names under it no longer repeat that count.
- The club list scrolls faster, and the scroll bar can be clicked and dragged.
- Refresh scouts, Reset Progress, Close, and Start use the same larger bold button text.
- The club list is clipped so it stays below the header while scrolling.
- The TEAM REPORTS title is a bit bigger.
- The club list is read from the Stages table. The helper opens Stages, chooses League Stage or Overall Table, then reads every team. This is used for leagues other than the Premier League as well.

## 1.0.18

- Reset Progress clears the finished-club memory, so the next Start requests those team reports again.
- Reset Progress does not clear the saved scout list.
- Finished clubs are still remembered until Football Manager is fully closed, unless Reset Progress is pressed.

## 1.0.17

- Opening the panel shows the saved scout list. It does not visit Recruitment Team by itself.
- Refresh scouts reads the scout list, including the scroll, and saves it until the next Refresh scouts.
- Squad clicks stay on the Get Team Report submenu. A club name in the league table is not treated as a squad.
- The panel keeps each club's squad count, such as 3/3, after the reports finish.
- The Scout Team popup is confirmed by clicking the checkbox to the left of Do not show this message again, then Yes.
- Clubs whose squad reports all finished are skipped if Start is pressed again, until Football Manager is fully closed.
- Stadium and facilities labels are not treated as scout names. Menu names that end with string#2 are cleaned before a squad is chosen.

## 1.0.16

- Recruitment Team is clicked in the center of the screen, then scrolled with the mouse wheel until no new scouts appear.
- After a scout is chosen, the Scout Team popup is confirmed: the helper ticks Do not show this message again when that box is there, then clicks Yes.
- Any later Yes/No popup is confirmed with Yes, then the helper continues with the other squads and clubs.
- Club dashboard labels such as Estimated Value and Youth Coaching are not treated as scout names.

## 1.0.15

- Recruitment Team is scrolled from the center of the screen with real mouse-wheel notches until no new scouts appear.
- Get Team Report is clicked, not only hovered, so the squad submenu can open. The helper then picks each squad and the chosen scout.
- Facility labels such as Youth Recruitment and Average Age are not treated as scout names.

## 1.0.14

- After the club-name right-click, only the Get Team Report submenu counts as a squad list. Club-page labels such as Premier League are ignored.
- The panel hides while the helper is clicking, so it cannot cover Get Team Report. Press F8 to cancel.
- Recruitment Team is scrolled with the cursor over a scout until no new scouts appear. Chief Scout is included.
- The helper first tries to read scouts from the same kind of live game data Heffem uses. If that list is not safe, it still reads Recruitment Team.

## 1.0.13

- The club list uses a slightly larger font and fills the panel down to the buttons.
- Scout names are a little larger, and they stay clear of JCA and JPA.
- Opening the panel reads the scouts by itself. You pick one scout and press Start once.
- The scout list is kept, so a later Start does not visit Recruitment Team again unless the list is missing.
- After the club-name right-click, the helper hovers Get Team Report, picks each squad from that submenu, then picks the chosen scout. It does not click Under 21 or the other squad names in the top club menu.

## 1.0.12

- The Recruitment Team list is scrolled until every Club Job Scout is read, with JCA and JPA.
- The club list stays on the panel while a club is opening. Stadium capacity text is not treated as a club.
- After a club opens, the helper right-clicks the club name beside the logo, then Get Team Report, each squad, and the scout chosen in the panel.
- The top-bar icon is clearer and sits just right of the gear.
- The panel uses the Heffem fonts. Long scout names are shortened so JCA and JPA stay visible.
- The helper still clicks the game screens. The panel stays visible, and the page changes still show.

## 1.0.11

- The progress panel is closer to the theme screenshot size, with rounded corners, Segoe UI, and Start and Close buttons.
- Scouts are read from Club, Staff, Recruitment Team, using the Scouting filter. Only Club Job Scout is listed, with JCA and JPA.
- Opening the panel no longer gets stuck closing a menu that was never open.
- The panel can be closed while scouts are being read. The helper keeps going if Football Manager is in the background.
- Your club is skipped only when the name matches a club in the league table.

## 1.0.10

- The panel is nearly as large as the game window, and it uses Segoe UI.
- The panel lists every club from the league table, and the list can scroll if the clubs do not all fit.
- Your own club is read first and skipped at once. A missing Get Team Report no longer skips the next clubs.
- Clicks go to the Football Manager window. A point outside that window is refused.
- The helper opens each club, then right-clicks the club name. Squad rows come from the Get Team Report menu, not from the league table.
- Scout names come from the real scout list. Footer shortcuts such as Navigation: Back are ignored.
- The icon opens the panel only. Start begins the report run after you pick a scout.

## 1.0.9

- Clicks now use the same top-left screen position as the club name, so a found club can be opened.
- The wait timer pauses while Football Manager is not the active window.
- Clicking the top-bar icon opens a large dark panel. It lists the clubs, their squads, live progress, and the scouts. Start begins the report run with the chosen scout.

## 1.0.8

- The league control is a small icon in the top bar, in the same place as the old button.
- The icon appears only while a league page is open.
- The helper reads the clubs from the open league table, so a 14, 20, or 24 club league is not treated as 40 clubs.
- Clicking the icon opens each club in that table, requests a team report for every squad, then returns to the league overview.

## 1.0.7

- Walks the league screen with the child lookup this FM27 build actually has.
- The league page can be recognised, so **Get Team Reports** can appear.

## 1.0.6

- Recognises league pages from their tabs, not only from a standings club list.
- The button can show on the league overview as well as the league table.

## 1.0.5

- Shows **Get Team Reports** only while a league page is open.
- Puts the button in the top bar.
- Fixes a click that stopped immediately because reading the screen crashed.

## 1.0.4

- Adds a visible Windows **Get Team Reports** button on the Football Manager window.
- Scans more of the game screen so the league page can be found.

## 1.0.3

- Uses the Unity search methods this FM27 build actually has, so the plugin can find the game screens.

## 1.0.2

- Finds game screens without `Resources.FindObjectsOfTypeAll`, which this game build does not have.

## 1.0.1

- Stops a crash from `UnityEngine.Input.GetKeyDown`, which this game build does not support.
- Hotkeys now use Windows key state.

## 1.0.0

- First version.
- Adds **Get Team Reports** for a league screen.
- Requests a team report for every squad of every club in that league.
