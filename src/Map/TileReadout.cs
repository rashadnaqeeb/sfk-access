using System.Collections.Generic;
using UnityEngine;

namespace SFKAccess.Map {
	/// <summary>
	/// What the cursor says on a tile: what stands there, who stands there, then the ground, then
	/// (when the setting is on) the coordinates. Under the fog of war, only that it is unexplored.
	/// </summary>
	public static class TileReadout {
		public static string Describe(Vector2Int tile, bool includeCreatures = true, bool coordinates = true) {
			var parts = new List<string>();
			if (MapGrid.Fogged(tile)) {
				parts.Add(Loc.T("map.tile.fog"));
			} else {
				foreach (var thing in MapThings.At(tile)) {
					parts.Add(ThingNames.Of(thing));
					string jobs = Workers.Jobs(thing);
					if (jobs != null) parts.Add(jobs);
				}
				var flags = SuperFantasyKingdom.FlagManager.Instance;
				if (flags != null && flags.HasFlag() && MapGrid.TileOf(flags.GetFlagPosition()) == tile) parts.Add(Loc.T("map.flag.here"));
				// A formation spot: its unit is said with the creatures, an empty or locked spot says so.
				foreach (var spot in FormationSpots.At(tile)) {
					parts.Add(FormationSpots.Name(spot));
					string unfilled = FormationSpots.Unfilled(spot);
					if (unfilled != null) parts.Add(unfilled);
				}
				if (includeCreatures)
					foreach (var creature in MapThings.CreaturesAt(tile)) parts.Add(ThingNames.Of(creature));
				foreach (var word in Terrain.At(tile)) parts.Add(Terrain.Say(word));
				if (parts.Count == 0) parts.Add(Terrain.Say(Terrain.Ground(tile)));
			}
			if (coordinates && MapSettings.Coordinates) parts.Add(Coordinates(tile));
			return string.Join(", ", parts);
		}

		/// <summary>A tile's coordinates as spoken, x then y from the castle.</summary>
		public static string Coordinates(Vector2Int tile) => Loc.T("map.cursor.coordinates", new { x = tile.x, y = tile.y });
	}
}
