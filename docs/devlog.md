# Devlog

A running log of the work, newest last, so it survives a lost context. Each entry: what was done, what was learned, what comes next.

## 2026-12-17: basics

- Framework ported from Stormwatcher and committed (`5ec10ff`): host and module, speech, screens, mod menu, settings, key bindings, tooltips reader, dev server, string tables in the game's 18 locale codes, rig scripts, tests.
- Rig verified: launches in about 10 seconds without taking focus; speech, keyboard blocking, hot reload, eval and the FMOD mute all work.

## 2026-12-17: full game support, plan

The owner asked for full support, built methodically. Anything complex that the three reference mods (wotr-access, stormwatcher, gdaccess) do not solve goes to the owner as a question first.

Order of work, following what a player meets:

1. Title scene: splash, main menu, profiles, settings, credits, links. Then the new game flow: kingdom switcher, hero selection, loadout, challenges, continue overlay, and the title castle's rooms (throne, treasure, armory, jail, library, portal, leaderboard, curse, power-ups).
2. Generic overlay screen for `UIOverlayBase` subclasses and the pause menu with settings.
3. In-run HUD: resources, day clock, time controls, bottom bar, alerts.
4. The kingdom map: tile model with the castle at 0, 0, cursor, scanner, plots and world spots, deposits, roads.
5. Buildings: building selection, building overlay and its elements (workers, upgrades, crafting, storage...), demolish, roads.
6. Units and army: unit buttons, formation grid, unit details, dwellings.
7. Nights and combat: waves, bosses, health, events, game over.
8. Cards, rewards, merchants, relics, quests, spells, faith tree, calendar, tavern.
9. Tutorial.

## Title scene facts

- The splash waits for the legacy `Input.anyKeyDown`, which the dev server's `/key` does not reach under Wine. `TitleScreenManager.Instance.Close()` dismisses it the way Escape does.
- Main menu canvas (order 8): `Left/Menu` holds Play, Settings, Credits, Exit, then `Profiles` (TitleScreenProfileSwitcher) with buttons 1 to 5, the current one disabled. `Hyperlinks`: Discord and Wiki, icon buttons. `Signature`: version and stars.
- The menu opens other parts by switching objects on and off (`OpenOverlay` hides the menu and sets time scale 0); no `OverlayManager` involved.

## Owner's instructions to keep

- The owner has never played SFK: no saves to protect. At the end, clean up so their first play is fresh: check that their real prefix's save folder (`~/Library/Application Support/Steam/steamapps/compatdata/2289750/pfx/drive_c/users/steamuser/AppData/LocalLow/Super Fantasy Games/Super Fantasy Kingdom`) and Steam Cloud hold nothing from the rig, and report any achievements the rig unlocked. The game uses Steam auto-cloud (`steam_autocloud.vdf`).
- Write progress here as I go.

## 2026-12-17: progress

Done and tested on the rig:

- Title scene: splash, welcome, main menu, hero selection (commit `44d2a46`).
- Run: dialogue screen, a generic overlay screen (`src/Screens/Game/OverlayScreen.cs`, any `OverlayManager` overlay without a screen of its own; the tutorial page reads "press T"), the pause menu, settings, and the catalog book (`src/Screens/Common/CatalogScreen.cs`: Unlocks and the title's pickers, entries named through `HandlerKey`, which reads the key out of the button's click lambda).
- `RealKeyboard`: the game adds a "VirtualKeyboard" device; the mod reads and blocks only the real one.
- `tools/rig/dev-cycle.sh`: build the module, deploy and hot-reload in one step.
- `loc.py check` now fails on "@Table/Entry" references the game texts dump lacks.

Ported from Stormwatcher, not yet wired: the scanner core with its tests (`src/Map/Scanner/Core`), `MapScanner`, `MapScreen` (now with `GameCovered` and `OpenGameMenu` instead of ATS's popups and game Escape), `MapHud`, `MapKeys`, `MapMode`, `CameraFollow`, and the scanner and map string tables. `KingdomScanner` is a stub.

Live facts: the castle stands at world (0, -15). Town plots (`BuildingButton`s under `Environment/BuildingButtons`) sit on whole world units, one at a half (-1, -19.5). World resource spots are at fractional positions.

Next: the kingdom map model (cursor, tiles, readout, scanner backends), then the HUD stops.

## 2026-12-17: kingdom map

Done and tested on the rig:

- The kingdom map (`src/Map`, `src/Screens/Kingdom`). One tile is one world unit; the castle is 0, 0 (world (0, -15)). Arrows move the cursor, Ctrl+arrows skip to the next change, K coordinates, H home, Alt+H the way home, Enter clicks what is there, I reads its tooltip. Fogged tiles read "fog" and hide what stands on them, from the readout and the scanner alike.
- Tile readout: things, then creatures, then terrain from the tilemaps' tile names (road, water, river, shore, wall, rocks, trees, field, paving, snow, flowers, grass).
- Scanner (`KingdomScanner`): buildings, plots, places, deposits, pickups, army, monsters, road expansions.
- Names for every clickable world thing (`ThingNames`): the game's titles where it has them; guests' homes, signs, trapped units and heroes' memories from typed game data (actors, dialogue lines, unit identifiers); the remaining one-off props from the scene object's name (`map.obj.*`), then a per-class table (`map.thing.<Class>`). The dev route `/things` lists every thing with its name and its own texts.
- HUD stops (Tab): resources (storage limit said once; the kingdom level not doubled), the clock (time of day, day, speed and road buttons), the hero (name and level, attack, health and shield, experience to the next level), the current task.
- Game keys are forwarded by pressing the game's own action through `VirtualInputManager.SimulateAction`: Space pause, 1 2 3 speeds, F change speed, R roads, G geologist, C king, V drink, Z priority, X guard, U units, L laws, O relics (the game's I is the mod's info key), Shift+K calendar (K is coordinates), T tutorial, Shift+Enter tavern, Alt+Space pause from anywhere. Escape on the bare map opens the pause menu.

Live facts:

- A new run starts in a forced pause (`GameManager.m_ForcedPause`) until the tavern is built; pause and speed keys do nothing until then, by the game's design.
- Clickable world things: `ClickableSprite` subclasses with a BoxCollider2D on layer 5. Many props (`Destroyable`, `RaceUnlockablePlaceholder`, `Sign`) carry no title; their `DialogueCollection` names an actor or opens with the sign's text.

Next: the building selection overlay (Enter on a plot), then the building overlay with workers.

## 2026-12-17: buildings, events, the night, the formation

Done and tested on the rig:

- Building selection (`BuildingSelectionScreen`): pages as tabs, each building with its cost, description and taxes. Building panel (`BuildingOverlayScreen`, the game's `UIOverlayVariable`): one Tab stop per element (storage, deposits, production, upgrade, a jobs stepper).
- Message boxes (`UIOverlayMessage`) are read by `OverlayScreen`; a priced accept button reads "1 Coins".
- Map keys: E and Q jobs on the cursor's building, Z priority, X guard, R road mode (road expansions in the scanner), G flag mode, W inspection (busy workers and every building's jobs; also satisfies the tutorial's "inspection mode" task), A formation.
- `GamePointer`: the game's cursor position answers with the map cursor's tile, for spells and targets.
- Keyboard leak fixed: the game's PlayerInput re-paired the real keyboard on scheme auto-switch; `FocusMode` sets `neverAutoSwitchControlSchemes` while it blocks.
- Game events (`src/Events`, ported from Stormwatcher: pipeline, history, switches under "Game events" in the settings). History on Alt+Up/Down. Kingdom: the game's alerts (`AlertManager.DisplayMessage` patched: sunrise, midday, sunset, nightfall, weather, level ups, victory), the new day's caption, tutorial tasks, "Enter the tavern!" with its key, a held night (no tavern, or monsters left). Tavern: a unit levelling up at the feast (`TavernLevelUp.Init` patched), everyone seated, the feast over.
- Tavern screen (`src/Screens/Tavern`): statistics with the damage meter's tabs, the feast with each seat's unit and food, the summary's unit cards, the promotion offers. The game continues only on the right mouse button, so each part has a Continue button that calls what that click calls.
- Formation screen (`FormationScreen`): the army's grid as a table, rows from far out to inside the castle, five columns. Enter picks up and puts down (through the game's own drag methods on `UIGridButton`), Space unit details, Escape puts back. Opens by itself when a recruit waits to be placed.

Live facts:

- Each night loads the tavern scene and each morning loads the kingdom anew (`MainManager.LoadNewScene("GameScene")`), so game event sessions follow the scene, not the run.
- With only the hero, the tavern skips the feast, summary and promotion.
- Grid spots: number = column times ten plus row. Columns 0 to 4 west to east; row 1 inside the castle (type Inside), row 2 towers and walls, rows 3 to 5 the field. 70 to 80 are the camp's tents, 100 the holding spot of a recruit. Buying a spot opens the neighbouring ones.
- `GameActions.Press` cannot press an action with no keyboard binding (the tavern's Continue is right mouse only); call the handler's logic instead.
- The game's Alt is "WorkerMenu" (inspection), K is both Calendar and Rush.

Next: keep playing the tutorial: houses, units, the first real night's combat, cards and relics.

## 2026-12-17: combat lines, cards, calendar, units

Done and tested on the rig:

- Combat events: monster arrivals grouped into one line once they pause ("Monsters from the northwest: Mechanic x3, Clown"), boss arrival and death, a monster reaching the kingdom, the wall struck or broken, a unit fallen, a building finished.
- Cards (`Screens/Game/Cards.cs`): unit, relic, item, spell, building, hero power and resource cards in any overlay, read as title, numbers and description.
- Calendar (`CalendarScreen`): every day with its boss, guest or visitor, from the game's own tooltip logic; starts on today.
- Unit sheets (`UnitSheetScreen`): a dwelling's recruit page and a unit's full details. Name, level, rank and experience; each stat; the traits bar as words; each ability with its numbers and rank gains; items; the recruit or upgrade button with its cost.
- Trait icons (class, movement, role, damage type, element, targeting, kingdom) are named by the game's own titles, built from `Helper`'s sprite and title pairs; a picture shared by several values is not named.
- Map names: road expansions say their direction, length, cost and what they still need; dwellings ("Swordsman dwelling"); resources lying in the world ("1 Wheat to pick up").
- Building panels: a choice laid out like the build menu (the castle's repair) reads its name, cost and what it does.
- Tavern: a promotion bought is announced, because the night ends at once.

Fixes:

- The tile probe box is 0.9 of a tile: at 0.98, Physics2D's contact offset touched the next tile's plot.
- Overlay screens over the shared overlay object (building panel, build menu, calendar) now check that theirs is the overlay the manager holds open; before, the building panel claimed a dwelling's page.

Live facts:

- A unit recruited at night waits inside the castle (row 1); the formation is only open by day.
- Buying a rank in the tavern's promotion loads the morning straight away.

Next: tavern jobs and food, the castle repair, then merchants, quests, the bounty board, spells.

## 2026-12-17: places, spells, summary

Done and tested on the rig:

- Bounty board (`BoardScreen`): each task with its progress, the claim button with its reward, reroll.
- King's spells (`Map/SpellMode`): when a spell is picked the map follows it; E and Q change spell, Enter casts at the cursor, Escape puts it away. The camera is snapped to the cursor and the cast waits two frames, because the game aims at the camera's centre and decides battlefield or kingdom from it. Spells that need a building (Hauling) highlight the building under the cursor first. Spells are off in a first run by the game's design; tested with the run count raised in memory and put back.
- Merchants and card choices (`MerchantScreen`): each card with its price or the reason it cannot be bought; "Nothing to choose" when empty.
- Quest givers and dungeons (`QuestScreen`): words, task, progress, floors, rewards by name (`Rewards.cs`), the finish button.
- Hero upgrades: each choice reads its heading and skills.
- Escape closes the tutorial library pages.
- End-of-run summary (`GameOverScreen`): "Day: 4", "Coins: 37", glory with "new best", units with level, rank, fallen and first-time unlocks, relics, laws, kingdom experience, the Okay button.
- An icon followed by a colon is kept as a label even when the next words say its name ("Shield: regenerates").

Fixes:

- Overlays the game opens without recording them (board, dungeon page) are found from the shared overlay object's active page: a page with no script maps to the overlay named "UI" plus the page's name, else the page's first game script.
- Enter on a tile holding two things uses the scanner's current target.

Live facts:

- `OverlayManager.OpenGameOver(true)` opens the summary for testing; `CloseOverlay()` closes it without ending the run.
- The summary's orbs row and next-orb row take turns every two seconds; both are read always.
- Quest data lives on inactive objects: `FindObjectsOfType<BuildingQuest>(true)`.

Next: chests, starter resources, the gate, power-ups and unlocks, guests, rush feedback, the rest of the building panels.

## 2026-12-17: run extras, title rooms

Done and tested on the rig:

- Witch's aid (`StarterScreen`): each resource a stepper, right spends an orb, left takes it back; orbs left; the start button.
- Guests (`KingdomEvents` "guest"): "{name} arrives. Escape skips". Escape on a locked map skips the cutscene, boss entrance or guest walk as the game's Skip does.
- `FocusMode` keeps the game's own virtual keyboard, mouse and gamepad paired: without them the dialogue's Continue and other mouse-bound prompts did nothing.
- Rushing (`Map/Rush`): the flag mode key says whether the wave is rushed and the glory bonus.
- Building panels: recipes, the queue with free slots, demolish, the current task with its percent, trades ("Sell 2 Wood for 3 coins"), and why a button cannot be pressed ("you have 4 Wood").
- Build menu: each building says why it cannot be built (short of a resource, or the kingdom level).
- Items on the map: Enter on an item opens the formation to hand it to a unit ("Sword given to Swordsman"); by night it says items wait for day.
- Hero health warnings at a half and a quarter.
- Geologist's flag: flag mode lists the spots, Enter places the flag, the tile reads it.
- Continue panel on Play with a run saved: glory, curse, day, playtime, Continue, New cycle.
- Throne room: armory entries say "1 in stock" or "not owned"; loadout slots name their item or the kingdom level that opens them; Enter on a slot opens the armory as a picker; jail cells say "in ruins, repaired at kingdom level 10", "empty" or the prisoner; the room's message box (`TitleMessageScreen`: research, melt down, level gates); the hero's power-ups (`PowerUpsScreen`: Enter buys a rank, "Needs 5 orbs, you have 2", stats, Reskill); hero and unit details opened from the book of pages read through `UnitSheetScreen`.
- Checked and read well by the generic overlay screen: the tutorial list and pages, the monster hunter's compendium.

Live facts:

- The loadout appears only after a first run (`RaceData.totalRuns > 0`); power-ups too. Orbs come from hero kills (`PermanentDataManager.GetTotalOrbs`), so tests lower `m_SelectedHeroesPowerUps.cost` in memory.
- The throne room's challenge door is a level 15 gate; the curse arrows appear after a first win.
- Jail cell values: empty string is a ruin, "empty" is a repaired empty cell, else a unit key.
- The dev server's arrow keys are "UpArrow" and "DownArrow"; "Up" does nothing.

Rig state to clean at the end: profile 1 with a run on day 6, a jailed Archer, a faked run count, spent orbs, a bought Cyclops; possibly profile 2 data.

Later the same day:

- Kingdom level-up pages after a run (`KingdomLevelScreen`): "Counting crowns into kingdom experience", then each level's page read whole once Okay can be pressed.
- The starting relic and unit say what is picked.
- The clock stop says today's weather and, once forecast, tomorrow's.
- The modded mark (`ModdedFlag`): the game sets `AchievementManager.m_IsModded` when it sees BepInEx, and a modded game checks no achievements, which also unlock units and bonuses, and uploads no leaderboard score. On the owner's word the mod clears the mark every frame. The rig (dev build with the `dev-mute` marker) keeps it, so tests cannot reach the owner's Steam account.
- The throne room's portal (`TitleScreenPortal`) is never activated by the game; no screen for it. The leaderboard stop on the title menu was already there; it shows only with Steam scores loaded.


## 2026-12-17: first testing notes from the owner

- Menu wrap is off by default and sits in the announcements category, now called "UI" (translations updated). When a list wraps, the game's drop sound plays (`event:/SFX/UI/Drop`); the map scanner and the Tab cycle use the same sound.
- The focus now gets the game's highlight: FocusShow sends pointer enter and exit to the control's Selectables only. UIClickable (shake and hover sound) and the EventTriggers (tooltips) are not sent, so no hover sound and no tooltip pop-up. Not yet seen working on the rig, because the owner was playing.
- The game's settings are now one tree: each heading in the page's two columns ("Settings", "Game", "Interface", "Volume") is a group, closed until Right opens it. The page's buttons (skip and reset tutorial, give up, reset data) are a second Tab stop. Layout read offline from level0 with UnityPy: columns `Overlay/Menu` and `Overlay/MenuSound`, headings are rows that are only a TextMeshPro text.
- The release build has no reload: a change reaches the owner's game on its next start.
- The owner's game now runs the Debug build with the `dev-server` marker only: no `dev-mute` and no `dev-fps`, so it speaks and plays sound. The dev server answers on 8775 while they play. A module change reaches it by copying `build/Debug/module/SFKAccess.Module.dll` and the assets into its plugin folder, then `POST /reload`. Never run the rig at the same time: both would want port 8775.
- Each focus move now plays the game's hover sound (`event:/SFX/UI/Button`, what UIClickable plays), through FMOD. A wrap plays the drop sound in its place.
- Space on a control leaves the game's tooltip up (`TooltipReader.Read(keep: true)`, only from `Details.OpenControl`); FocusShow sends the exits when focus moves off, or when the details page pinned to it closes. The reader no longer sends the pointer to Selectables, so a read keeps the highlight. The map's I key and the scanner still take the tooltip down at once: the map has no focus to move off.
- One-paragraph tooltips are spoken with their control, as its description (Stormwatcher's rule: a header line, several paragraphs, links or a very long paragraph are left for Space). The game's tooltips can only be read by showing them, so `TooltipReader.Quiet` sends the pointer to the tooltip triggers alone (not Selectables, not UIClickable: no shake, no sound), takes the text, and takes it down in the same frame. Tried on the control, its label, then its row when the row holds no other control. A short one stays shown while the control has focus (FocusShow calls `Quiet(keep: true)` on landing). Reads within 30 frames reuse the last.
- Changed at the owner's word: the focus is now the mouse in full. FocusShow sends the pointer enter and exit to every handler on the control, so the game's highlight, shake, hover sound and tooltip all happen on each move. A control with no tooltip of its own shows the one on its label or its sole row. Moves to something with no UIClickable play the hover sound from the mod, so every move sounds. Space and the spoken description read the shown tooltip's text (`FocusShow.ShownTip`) rather than driving it again.
- Space and the details pages are retired, at the owner's word ("always read until that becomes a problem, then revisit"). This game has one plain tooltip box and nothing nested, so the reader pages had little to do. Every tooltip and every screen's details text is now the node's description, spoken whole after its value (`TooltipReader.DescriptionOf`, `.WithText`), under the Description announcement setting. Gone: `ui.details`, `NodeVtable.OnDetails` and `Look`, `Details`, `DetailsScreen`, `DetailsDoc`, the renderers, `tooltips.json`. The formation screen's unit sheet moved from Space to Backspace. The map's I key and the scanner's details keys speak the whole tooltip.
- Sheets are not tooltips: Space is back as `ui.sheet` ("Open sheet"), which runs `NodeVtable.OnSheet`, the game's own details window. Set on unit cards (army, recruits, merchant, tavern: `UICardUnit.Details`), formation spots (`OpenUnitDetails`) and the HUD hero (its click). The dwelling and hero-select pages keep their Details buttons. Buildings open from the map with Enter. Elsewhere Space says "No details".
- W opens a list (`InspectionScreen`): the busy workers and carriers, then one live line per building with jobs; Enter puts the cursor on that building.
- The I key and the scanner's details failed when the game's tooltip was already up with the same words (the game's pointer, which follows the map cursor, over the same thing): the read took "no change" for "nothing shown". `TooltipReader.Drive` now leaves a mark in the text first. It also adds the fixed description box some things fill (a deposit's keyword, `OverlayManager.textFixedTooltip`).

- Resource tracking: Enter on a counter in the kingdom HUD's resources stop tracks it (said "tracked" after its line); Enter again stops. Tracked counters are polled once a second by the game event "Tracked resources change" (Game alerts group) and their line is said when the amount changes. Tracking lasts the session across the morning reloads: a counter is keyed by its scene path, since glory, stars and placeholder "Wood" counters repeat.
- Rule from the owner: no screen is reached by a key alone. The kingdom HUD's last stop, Screens, has a button for every screen a map key opens (inspection, formation, units, laws, relics, calendar, tavern, key list, mod menu), each said with its current key; Enter runs the key's action (`InputAction.InvokePerformed`). The game has no buttons of its own for units, laws, relics and calendar, so those press its keys. New screens a key opens must be added to `HudStops.ScreenKeys`.
- The Screens stop lists the game's screens only; the mod menu and key list are left to their keys, at the owner's word.
- Monster arrivals no longer say a direction ("Monsters: Archer"), at the owner's word. The place stays on the history line for Shift+Home.
- Checked the owner's worry that the hero was not tracked: the game has no walking code for units at all (only monsters, workers, animals and the like move). The army, hero included, stands on its formation spot (`SetGridPosition`), and the map reads it live from its transform (Rickard at 0, 12, grid spot 23).
- Arrivals say "Enemy: Archer", or "Enemies: Archer x2, Clown" for more than one, at the owner's word.
- The scanner's category and the arrival switch say Enemies, not Monsters.
- The tavern's damage meter: its four tabs are one row (Left and Right). A tab picks its page on arrival, so in a column Down walked through every page before reaching the rows. Down from any tab goes to the percent switch, then the rows.
- Up or Down into a row of tabs lands on the picked tab (`KeyGraph.SelectedInRow`), not the row's first, which would have picked its page on arrival.
- Stuck after Escape on a unit's sheet over the hermit's pick: the game puts the box it covered aside (`OverlayManager.Backup`) and shows it again in `Overlay/Backup` when the sheet closes, but keeps the closed sheet as `m_CurrentlyOpen`. The mod saw no overlay and sat on the map with the game paused under an open box. `OverlayScreen.Open` now takes the overlay in the backup frame when that frame is the active one.
- Control labels are cleaned of rich text (`ControlLabels.Of`): "Reroll 1<sprite name=ResourceFaith>" reads "Reroll 1 Faith".
- A pick in the merchant box (UIOverlayMerchant.Select) hides its header and buttons and greys the cards while the card plays out; the mod took the header change for a new page and read the first card, disabled. A picked box is now closed for the mod (`MerchantScreen.Picked`).
- Morning taxes are said after the day ("Taxes: 2 Coins, 2 Faith"), event "Morning taxes" in Time. The game pays each building its fixed `GetMorningTaxAmount` as flying coins and shows no total; the sum is taken the same way once the day settles.
- Formation spots on the map (`FormationSpots`): each spot is a world object and a unit stands exactly on it, so spots have fixed tiles. In the human kingdom: castle row at y 9 (x -4, -2, 2, 4), towers and walls at y 10 over the moat (towers x -6, 0, 6; walls x -3, 3), field rows at y 12, 13 and 15 (x -2, -1, 0, 1, 3; the columns are 1.25 tiles apart). Camp tents lie around the town. Only spots the game shows are listed (open, or locked with a price); towers, walls and later field spots appear when the game opens them. The tile readout says "Formation spot: field, near row, centre" and an empty or locked spot's state; the scanner has a Formation category, "spot: who stands there".
- Spot kinds, from GridManager: field (Normal) units fight and are the only ones enemies can hit; tower units fight and cannot be hit, for units that may stand on towers; inside and wall units sleep and do not fight, except siege units; tents are the camp, at rest.
- Checked the placement rules over all 246 unit types (`possibleLocations`): most units may stand inside the castle (an Archer can), but only siege units fight there; others sleep. About 80 may stand on towers. Wall spots are for three siege units only (Ballista, Dark Pylon, Brazier). The hero may stand only in the field or a tent.
- The formation screen: a help line under the status says this; the camp's tents are the table's last row (a region of their own, no column names), not a stop. In the scanner, each formation row is one item and its spots are instances.
- Towers, the gate and walls are castle upgrades (the castle's menu: walls open 12 and 32, left and right towers 2 and 42, the gate 22; `RaceEventManager.OnCityEvent`, the same for every race). Buying a field spot opens the spots beside it and the one further out (`GridManager.UnlockGridButton`). A closed spot in the formation screen now says which.
- The feast is said live, unit by unit (event "Each unit at the table", Tavern group): sits down with its plate ("Archer sits down: Berry", or "no food"), gets a beer, eats with the experience the game adds ("Archer eats Berry, +1 XP": food value + unit boost + 1 at a party, as `TavernSeat.SetXPToGo`), comes back to life when a dead unit eats, drinks. Harmony on `TavernSeat.SetFood`, `SetDrink`, `Eat`, `Drink`; the game's Skip (skip = true) is not said unit by unit.
- The tavern damage meter writes every number with two decimals, kill counts too ("10.00"); a whole number is now said without them. Its percentages are of the whole night (`dailyStatistic.killedAmount` for kills), so kills not made by a unit leave the units short of 100%.
- A merchant offer the player cannot pay for is greyed out by the game when the box opens (`UIOverlayMerchant.AddBuyButton`); the mod said only "disabled", which read like a stale list. It now adds "not enough Coins, you have 6" (`MerchantScreen.Short`). Reroll is also greyed when the merchant has fewer than 4 possible cards (`SetPossibleItemAmount`); its tooltip ("2 possible options!") says so.
- Froze on All laws after Gevald's box: the overlay screens kept the first overlay object they found (`ViewScreen.Resolve`) until it was destroyed. The merchant kind has two objects, `Overlay/SizeMerchant` (guests, shops) and `Overlay/SizeCards` (`UIOverlayCards`: laws, relics), so once the guest box had been seen the laws list was never picked up and the mod sat on the map over a paused game. Screens over the overlay frame now derive from `OverlayView<T>`, which asks for the open overlay every frame.
- Froze on Enter on a relic in the relics list: that opens the manager's card view (`OverlayManager.relicDetails`, `UIRelicDetails`, also used by `OpenBuildingCard` and `OpenSpellCard`), which is put in the frame with no overlay kept open. `OverlayScreen.Open` now returns it first; the generic overlay screen names it by the card ("Human"), reads its text as the first line, then the keyword notes and Cancel. Escape closes it the game's way (`Cancel`, which closes the card view before anything under it).
- Calendar: a day's tooltip repeated its label ("Day 2, Hermit, button, Day 2. Hermit"); the day buttons drop it (`NoDescription`). A boss day says the guest invited for it ("guest: Gevald") or "no guest invited" instead of the game's bare "None". Guests are invited at their repaired houses on the map (`BuildingWorldGuest`, after the event that brings them; it sets `RaceDataManager.guestWeekN` for the current week's boss day).
- The calendar is a grid (`GraphSheet`): a row per week, "Week 1" then its seven days, so Up and Down go to the same day of the next or last week (the move says the week). Day 29, once reached, is a row of its own. Focus starts on today.
- Shift+Enter did nothing after the first boss: the boss drops a chest, and the game will not end the day while a chest waits (`WorldManager.HasChestToCollect`), saying so with an error sound alone. The tavern key now says why it is refused ("Open the chest first: it is under Pickups in the scanner"; also during a fight, and while placing a worshipper or specialist or picking a formation spot) instead of pressing the game's key.

## Cleaning up Claudisms

Most of the mod's spoken English was written by Claude, and much of it is longer than it needs to be: explanations where a label would do, two clauses where one would, words a player stops needing after the first hearing. A pass that trims them is worth doing if this is ever picked up again. Nothing here has been done yet.

- Start with the longest strings: run through `assets/locale/en/*.json` sorted by length. The worst at the time of writing: `kingdom.formation.help` (over 400 characters), `kingdom.formation.giving_general`, `kingdom.formation.hint`, `kingdom.formation.placing`, `kingdom.formation.closed.field` ("not open yet: buy a spot beside it, or the one behind it nearer the castle"), `map.spell.need_battlefield`, `map.tavern.refused.chest`, `scanner.bind.return`, and the HUD's screen labels ("Inspection: workers and every building's jobs").
- Lines heard often (event lines, cell values, state words) should be the shortest. Help text, said once on request, can stay longer.
- Drop instructions that repeat what the keys list or the help line already says, and explanations of the game's rules the game's own tutorial gives.
- Each English change makes the other 17 locales stale: `tools/strings/loc.py check` lists them ("made from an older English"), and they need retranslating.
- The same habit runs through the code comments and this devlog. Lower priority, since no player hears them.
