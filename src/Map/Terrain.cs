using System;
using System.Collections.Generic;
using SuperFantasyKingdom;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace SFKAccess.Map {
	/// <summary>
	/// What the ground of a tile looks like: water, trees, snow, a road. The game paints its map
	/// with tilemaps (Terrain, Water, Transition, Default, Foreground, Animated, Windy, WindyBG and
	/// the road) and keeps no word for the ground; the word comes from the family of the painted
	/// tile ("Water", "GrassTree2", "Snow"), in the mod's table.
	///
	/// Only the game's road map matters to play: a road tile speeds walkers up, and ground with no
	/// road tile cannot be walked by the castle's wagons.
	/// </summary>
	public static class Terrain {
		public const string Grass = "grass";
		public const string Water = "water";
		public const string River = "river";
		public const string Shore = "shore";
		public const string Snow = "snow";
		public const string Trees = "trees";
		public const string Rocks = "rocks";
		public const string Wall = "wall";
		public const string Paving = "paving";
		public const string Road = "road";
		public const string Field = "field";
		public const string Flowers = "flowers";

		private static object _mapsFor;
		private static readonly List<Tilemap> _maps = new List<Tilemap>();

		/// <summary>The ground words of a tile, most telling first, each once. Grass alone is
		/// spoken only when nothing else is there (<see cref="Ground"/>).</summary>
		public static List<string> At(Vector2Int tile) {
			var words = new List<string>();
			var cell = MapGrid.CellOf(tile);
			var race = RaceManager.Instance;
			var road = race != null ? race.GetRoadTilemap() : null;
			if (road != null && IsRoad(road.GetTile(cell))) words.Add(Road);
			foreach (var map in Maps()) {
				var t = map.GetTile(cell);
				if (t == null) continue;
				string word = WordOf(map.name, t.name);
				if (word != null && word != Grass && !words.Contains(word)) words.Add(word);
			}
			words.Sort((a, b) => Order(a).CompareTo(Order(b)));
			return words;
		}

		/// <summary>The plain ground word for a tile with nothing else to say: grass or snow.</summary>
		public static string Ground(Vector2Int tile) {
			var cell = MapGrid.CellOf(tile);
			foreach (var map in Maps()) {
				if (map.name != "Terrain") continue;
				var t = map.GetTile(cell);
				if (t != null && t.name.StartsWith("Snow", StringComparison.Ordinal)) return Snow;
			}
			return Grass;
		}

		// A road tile the player built: the road map's own tiles, not its plain ground ("Roads-105",
		// the ground's walking cost).
		private static bool IsRoad(TileBase tile) =>
			tile != null && !tile.name.StartsWith("Roads-", StringComparison.Ordinal) && !tile.name.StartsWith("Grass", StringComparison.Ordinal);

		private static string WordOf(string map, string tile) {
			if (map == "Water") return tile.StartsWith("Beach", StringComparison.Ordinal) ? Shore : Water;
			if (tile.StartsWith("River", StringComparison.Ordinal)) return River;
			if (tile.StartsWith("Coast", StringComparison.Ordinal) || tile.StartsWith("WaterAndBeach", StringComparison.Ordinal)) return Shore;
			if (tile.StartsWith("Water", StringComparison.Ordinal)) return Water;
			if (tile.StartsWith("Tree", StringComparison.Ordinal) || tile.StartsWith("GrassTree", StringComparison.Ordinal)
				|| tile.StartsWith("SnowTree", StringComparison.Ordinal)) return Trees;
			if (tile.StartsWith("Snow", StringComparison.Ordinal)) return Snow;
			if (tile.StartsWith("Stone", StringComparison.Ordinal)) return Rocks;
			if (tile.StartsWith("Buildings-Walls", StringComparison.Ordinal)) return Wall;
			if (tile.StartsWith("Floors", StringComparison.Ordinal)) return Paving;
			if (tile.StartsWith("Wheat", StringComparison.Ordinal)) return Field;
			if (tile.StartsWith("Flowers", StringComparison.Ordinal)) return Flowers;
			return Grass;
		}

		private static int Order(string word) {
			switch (word) {
				case Road: return 0;
				case Water: return 1;
				case River: return 2;
				case Shore: return 3;
				case Wall: return 4;
				case Rocks: return 5;
				case Trees: return 6;
				case Field: return 7;
				case Paving: return 8;
				case Snow: return 9;
				default: return 10;
			}
		}

		// The painted tilemaps of the loaded map: the road map's siblings, without the road map.
		private static List<Tilemap> Maps() {
			var race = RaceManager.Instance;
			if (ReferenceEquals(_mapsFor, race) && _maps.Count > 0 && _maps[0] != null) return _maps;
			_maps.Clear();
			_mapsFor = race;
			var road = race != null ? race.GetRoadTilemap() : null;
			var parent = road != null ? road.transform.parent : null;
			if (parent == null) return _maps;
			foreach (var map in parent.GetComponentsInChildren<Tilemap>(true))
				if (map != road) _maps.Add(map);
			return _maps;
		}

		/// <summary>The spoken word.</summary>
		// loc-used: map.ground.*
		public static string Say(string word) => Loc.T("map.ground." + word);
	}
}
