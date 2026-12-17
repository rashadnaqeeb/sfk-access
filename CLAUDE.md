# SFK Access

Screen-reader mod for Super Fantasy Kingdom, for blind players. A BepInEx plugin in C#. The framework (speech, screens, settings, keys, dev tools) comes from Stormwatcher, the Against the Storm mod, in `../stormwatcher`.

Names: players see "SFK Access". The assemblies and namespaces are `SFKAccess`, the plugin GUID is `com.accessibility.sfk`.

`docs/design.md` says why the mod is the way it is, and settles design questions. `docs/strings.md` covers the string tables.

## Game facts

- Super Fantasy Kingdom, Steam app 2289750, Early Access. Unity 2021.3.45, Mono, namespace `SuperFantasyKingdom` (with `.UI`, `.Clickable`, `.Buildings`, `.TitleScreen` and others).
- BepInEx 5.4.23, target `net472`, Harmony from BepInEx. The game's own `ModManager` is an empty stub.
- Managers are singletons with a static `Instance`: `OverlayManager`, `TooltipManager`, `PauseMenuManger` (the game's spelling), `GamepadManager`, `RaceManager`, `GameManager`.
- `GameManager.GameState` is a static enum: Init, Loading, Starting, Running, Survived, Lose, Win, GiveUp, Unload.
- Input is Unity's new Input System, one `PlayerInput` per scene (`GamepadManager.Instance.GetPlayerInput()`), with the maps UI, Overlay, Game and Tavern. A few places still read the legacy `Input` class: the title screen's and credits' any key, Shift and Ctrl as modifiers, and the calendar's close key. The mod reads keys only through `Keyboard.current`, inside `src/Input`; code elsewhere asks `KeyState`.
- Sound is FMOD, not Unity audio: `FMODUnity.RuntimeManager.PlayOneShot("event:/SFX/UI/...")`.
- Text is Unity Localization, 18 languages. The selected locale's code, lower-cased, names the mod's language folder.
- Tooltips appear on pointer enter, through `TooltipManager.Instance`. `src/UI/Tooltips/TooltipReader.cs` reads them by sending the enter and exit itself.
- The map is 2D tilemaps: roads (which also set walking speed), fog, and the rest. Building plots are fixed: `BuildingButton`s from `RaceManager.GetBuildingButtons()` in town, `BuildingSpotWorld`s outside it. `GridManager` is the army's formation grid, not the map.
- The owner plays the Windows build on a Mac through NotProton, with Sommelier for speech.

## Hard rules

- The mod owns all input. While one of its screens is up, the game gets no keyboard: `FocusMode` takes the keyboard out of every game input action asset, and clears the game's selected UI object. A game key the player needs is added back as a mod key.
- Never rely on the game's focus or its gamepad navigation. They were made for players who can see the screen and do not reach every control. Screens build their own graph of the live controls.
- Press the game's buttons. A screen sends the live control a real click, or sets the live toggle, slider, dropdown or text field. It does not call what the button would have called, except where the player has no control to press; each such call says why.
- Read live. Take state from the game at the moment of speaking. Cache nothing the game can change.
- Typed access. `Assembly-CSharp` is referenced publicized, so private members are ordinary code. Reflection is a last resort and each use says why.
- Read the game's own class before writing its screen.
- Localize every string the mod speaks. No English in code. Each area has its own table under `assets/locale/en/`. Text from the game is already localized: pass it through.
- Say only words the game shows players, never the code's names.
- Role words ("button") and positions ("3 of 10") come from the control type and the announcer, each a setting. Never write them into a label.
- Only speech that answers a key the player just pressed may interrupt. Everything the game starts queues. `Tts.Speak` queues by default.
- No screen is reached by a key alone. Every screen a key opens also has a button in a Tab stop that is always there, said with its key so players learn it. On the map that is the HUD's Screens stop (`HudStops.ScreenKeys`).
- Everything the module hooks must be undone in Dispose, or a hot reload doubles it.
- A build never copies into a game folder. Deploying is a separate script.

## Where code goes

- A screen: `src/Screens/<Area>/`, registered from that area's `<Area>Registration.cs`. Its keys go in the same file's `RegisterInput`, its strings in `assets/locale/en/<area>.json`, keys starting with the area name.
- Pressing a game control: `src/UI/Controls` (`Press` and the node factories).
- Descriptions: a node's tooltip part, spoken with it after its value. The game's tooltips are read whole on landing (`TooltipReader.DescriptionOf`); a screen with its own text uses `.WithText(header, body)`. There is no details page: if long tooltips become a problem, revisit. Space is `ui.sheet`: it opens the game's own details window for what a node shows (`NodeVtable.OnSheet`), such as a unit's sheet.
- The map, its cursor and the scanner: `src/Map` (not written yet).
- The mod's own menu, settings and key bindings: `src/Screens/Mod`.

## Build

Three projects, one solution (`SFKAccess.slnx`):

- `host/` builds `SFKAccess.dll`, the BepInEx plugin, from `src/Host` only: entry, tick, module loader, dev server core. Changing it needs a game restart.
- `module/` builds `SFKAccess.Module.dll` from everything else under `src/`. The host loads it from bytes; it hot-reloads.
- `tests/` compiles the parts that need no game by link and tests them.

Commands, run natively on the Mac from the repo root:

- `dotnet build` builds all three. `dotnet build module/SFKAccess.Module.csproj` builds the module alone.
- `dotnet test` runs the unit tests.
- `python3 tools/strings/loc.py check` checks the string tables. After changing, renaming or removing an English string, run `python3 tools/strings/loc.py record` and commit what it writes.
- `python3 -m unittest discover tools/strings/tests` tests the string tools.

Facts that are easy to get wrong:

- A build only compiles, then stages its output in `build/<Configuration>/`.
- The projects compile against the rig's game copy, `~/sfk-rig/game` (`Paths.props`), or the `GameDir` in a gitignored `Directory.Build.props`.
- Mono allows private member access at run time because the module is built with unsafe code enabled. Do not remove `AllowUnsafeBlocks`.
- The module's assembly name carries a timestamp in Debug builds. Do not remove it: Mono would hand back the old image and the reload would silently do nothing.
- Dev code is inside `#if DEBUG`. A Release build has no dev server and no mute.
- The dev eval compiles C# 6: no `out var`. End the code with an expression to see its value.

## The test rig

`~/sfk-rig` is a private copy of the game and its Wine prefix. Read `~/sfk-rig/NOTES.md` before using it.

- `tools/rig/setup.sh ~/sfk-rig` builds it. `deploy.sh`, `launch.sh` and `stop.sh` take the same path. Every script refuses paths under Steam's folder. Never touch the owner's real copy of the game unless they ask.
- The dev server (debug builds, loopback, port 8775) drives the game and shows what the mod says.
- The rig must never make a sound or take focus. The deploy's mute marker silences speech and FMOD, the prefix has no audio driver, and the launch points Sommelier's forwarder at a dead port. Do not undo any of these.
- The rig cannot run while the owner's copy of the game runs. Ask before launching it if the owner may be playing.
- The rig runs under the owner's Steam account: play time counts, and achievements can unlock.
- The decompiled game is `~/sfk-rig/game-source`, and a copy is in `game-source/` here (gitignored).

## Documents

- Everything written here is read with a screen reader: headings, plain lists, short sentences. No tables and no diagrams.
- Never push, tag or publish without the owner's word. Commit on main.
