# Design

Why the mod is the way it is. The rules in `CLAUDE.md` come from here. Most of this was decided by the owner. Change it only with them.

## Input: the mod owns it

The mod takes all keyboard input, as the owner's other mods do. The game's own keys do not matter much: when a player needs one, the mod adds it back as one of its own keys.

- While a mod screen is up, `src/FocusMode.cs` removes the keyboard from every game input action asset (the scene's `PlayerInput` and the UI input module), each frame, and gives it back when no mod screen is up.
- The game's selected UI object is cleared each frame, so the game's own focus never moves under the player.
- The few places the game reads the legacy `Input` class (any key on the title screen, Shift and Ctrl modifiers, the calendar's close key) are not covered by that. Patch them when a screen meets them.

## Focus: never the game's

The mod does not depend on the game's focus or its gamepad navigation. Gamepad layouts were made for players who can see the screen: they are confusing, and they do not reach every control. Each mod screen builds its own graph of the live controls and moves through it.

## Press the game's buttons

A screen reads and presses the game's live controls. It does not rebuild what they do.

- Press: send the live control a real pointer click. The game's sounds and refusals come along.
- Set: change toggles, sliders, dropdowns and text fields through the Unity control, which fires the game's own listeners.
- Read: take state from the game at the moment of speaking.

A game method is called directly only where the player has no control to press. Each such call names the game's handler it follows.

## The kingdom as a tile map

Building placement matters in this game: jobs pick the nearest deposit and storage, workers walk on roads that change their speed, and amplifiers and decorations reach only a few tiles. A blind player has to know where things are in relation to each other.

- The kingdom is modelled as a tile map with a cursor and a scanner, as in Stormwatcher.
- The castle is at 0, 0. Every other position is relative to it.
- Plot positions are rounded to whole tiles where the rounding makes no real difference, so nothing lands on a half coordinate.

## Speech

- Terse. Role words and positions are on by default, and each can be turned off.
- Only the answer to a key press interrupts. Everything the game starts queues.

## Sounds

The game's sounds are FMOD events. Screens play none of their own, because the pressed controls do. The mod's own windows open and close with the game's menu sounds (`event:/SFX/UI/OpenMenu` and `event:/SFX/UI/Cancel`). Focus movement sounds are not decided yet.

## Other models

The framework comes from Stormwatcher, the Against the Storm mod, which took it from the Wrath of the Righteous mod (`wotr-access`).

## Not decided yet

- Sounds for moving the focus.
- Which of the game's keys come back as mod keys, and on which keys.
- How a player places a building, and what the scanner lists.
