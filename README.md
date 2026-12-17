# SFK Access

A screen reader mod for Super Fantasy Kingdom, for blind players. It speaks the game and lets you play it with the keyboard.

**This mod is incomplete, and it is likely never to be complete.** Parts of the game are not covered, some screens may not read well, and you may get stuck in places where only a sighted player could carry on. There are no releases. It is shared as it is, for anyone who wants to try it, build on it or learn from it.

## What it covers

- The title screen, the run setup and the mod's own menu and settings.
- The kingdom map: a tile cursor with the castle at 0,0, a description of each tile, and a scanner that lists buildings, plots, resources, pickups, the army, formation spots and enemies.
- The HUD: resources, which you can track so changes are spoken, the clock, the hero, and a list of every screen with the key that opens it.
- Building, workers, the army formation, guests and merchants, laws, relics, the calendar, and the tavern at night.
- Spoken events: the time of day, combat, bosses, morning taxes and the feast, each of which can be turned off.

## Building it

The mod is a BepInEx 5 plugin in C#, made of a small host and a hot-reloadable module. It builds with the .NET SDK against the game's own assemblies; `Paths.props` says where it looks for them. The design and the reasoning behind it are in `docs/design.md`, and `docs/devlog.md` records what was learned about the game along the way.

The framework (speech, screens, settings, keys, dev tools) comes from [Stormwatcher](https://github.com/rashadnaqeeb/stormwatcher), the Against the Storm mod.

## License

MIT. See `LICENSE`.
