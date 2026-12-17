using SuperFantasyKingdom;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace SFKAccess.Map {
	/// <summary>
	/// The kingdom as a grid of tiles. One tile is one world unit, the game's own tile (its road
	/// map is laid out so, and its walkers step tile by tile): world point (x, y) with whole x and y
	/// is the middle of a tile. Things the game places between tiles (a plot at y -19.5, a tree at
	/// -9.8) are rounded to the nearest tile.
	///
	/// The mod's coordinates put the castle at 0, 0: a tile's coordinates are its world tile minus
	/// the castle's. Up is north, +y; right is east, +x.
	/// </summary>
	public static class MapGrid {
		private static object _boundsFor;
		private static BoundsInt _bounds;

		/// <summary>The castle's world tile. The game builds the castle at the race's castle
		/// position; while it stands, its own position is used.</summary>
		public static Vector2Int Origin {
			get {
				var city = CityManager.Instance;
				var castle = city != null ? city.GetCastle() : null;
				if (castle != null) return Round(castle.transform.position);
				var race = RaceManager.Instance;
				return race != null ? Round(race.GetCastlePosition()) : Vector2Int.zero;
			}
		}

		/// <summary>The world tile a world point is on.</summary>
		public static Vector2Int Round(Vector3 world) => new Vector2Int(Mathf.RoundToInt(world.x), Mathf.RoundToInt(world.y));

		/// <summary>The mod's tile for a world point.</summary>
		public static Vector2Int TileOf(Vector3 world) => Round(world) - Origin;

		/// <summary>The world point in the middle of a tile.</summary>
		public static Vector3 WorldOf(Vector2Int tile) {
			var w = tile + Origin;
			return new Vector3(w.x, w.y, 0f);
		}

		/// <summary>The world cell of a tile, for the game's tilemaps (their cell (x, y) is world
		/// tile (x, y)).</summary>
		public static Vector3Int CellOf(Vector2Int tile) {
			var w = tile + Origin;
			return new Vector3Int(w.x, w.y, 0);
		}

		/// <summary>Whether a tile is on the map: inside the game's painted ground.</summary>
		public static bool InBounds(Vector2Int tile) {
			var b = WorldBounds;
			var w = tile + Origin;
			return w.x >= b.xMin && w.x < b.xMax && w.y >= b.yMin && w.y < b.yMax;
		}

		/// <summary>The world cells the game paints ground on: every tilemap of the scene's map
		/// together (the fog is a layer over them and is left out). Worked out once per map.</summary>
		public static BoundsInt WorldBounds {
			get {
				var race = RaceManager.Instance;
				if (race == null) return default(BoundsInt);
				if (ReferenceEquals(_boundsFor, race)) return _bounds;
				var road = race.GetRoadTilemap();
				var bounds = road != null ? road.cellBounds : default(BoundsInt);
				var parent = road != null ? road.transform.parent : null;
				if (parent != null)
					foreach (var map in parent.GetComponentsInChildren<Tilemap>(true)) {
						var c = map.cellBounds;
						if (c.size.x == 0 || c.size.y == 0) continue;
						bounds.xMin = Mathf.Min(bounds.xMin, c.xMin);
						bounds.yMin = Mathf.Min(bounds.yMin, c.yMin);
						bounds.xMax = Mathf.Max(bounds.xMax, c.xMax);
						bounds.yMax = Mathf.Max(bounds.yMax, c.yMax);
					}
				_bounds = bounds;
				_boundsFor = race;
				return bounds;
			}
		}

		/// <summary>Whether the fog of war covers a tile: the game's own test (a fog tile over the
		/// point), as its witch makes it.</summary>
		public static bool Fogged(Vector2Int tile) {
			var race = RaceManager.Instance;
			var fog = race != null ? race.GetFogTilemap() : null;
			if (fog == null) return false;
			return fog.GetTile(fog.WorldToCell(WorldOf(tile))) != null;
		}
	}
}
