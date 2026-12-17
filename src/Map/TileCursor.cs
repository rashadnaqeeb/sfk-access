using System;
using SuperFantasyKingdom;
using UnityEngine;

namespace SFKAccess.Map {
	/// <summary>
	/// The kingdom map's cursor: one tile, moved by the arrows and by the tools (scanner, the home
	/// key). Every move reads the tile aloud and brings the game's camera along, as the game's own
	/// camera moves do (<see cref="GameCamera.SetTarget"/>), so a sighted helper sees what the
	/// player hears about.
	///
	/// The position is the mod's own state and belongs to one loaded run: a new run, or the next
	/// day's scene, starts with the cursor on the castle.
	/// </summary>
	public sealed class TileCursor {
		private Vector2Int _position;
		private object _map; // the RaceManager the position belongs to

		/// <summary>Raised after the cursor moved to another tile, by any means.</summary>
		public event Action<Vector2Int> Moved;

		/// <summary>The cursor's tile, in the mod's coordinates (the castle is 0, 0).</summary>
		public Vector2Int Position {
			get { Ensure(); return _position; }
		}

		private void Ensure() {
			object map = RaceManager.Instance;
			if (ReferenceEquals(map, _map)) return;
			_map = map;
			_position = Vector2Int.zero;
		}

		/// <summary>The cursor's tile as spoken on a move.</summary>
		public string Describe() => TileReadout.Describe(Position);

		public void Announce() => Speak(Describe());

		/// <summary>Move one tile. At the edge of the map the cursor stays and says so.</summary>
		public void Step(Vector2Int delta) {
			if (!KingdomMap.Loaded) return;
			var target = Position + delta;
			if (!MapGrid.InBounds(target)) {
				Speak(Loc.T("map.cursor.edge"));
				return;
			}
			Place(target);
			Announce();
		}

		/// <summary>Move in a direction to the first tile that reads differently from this one,
		/// saying how many tiles that was. Units and monsters are left out of the comparison. With
		/// no change before the edge of the map, the cursor stays.</summary>
		public void Skip(Vector2Int delta) {
			if (!KingdomMap.Loaded) return;
			string here = TileReadout.Describe(Position, includeCreatures: false, coordinates: false);
			var probe = Position;
			int count = 0;
			while (true) {
				probe += delta;
				count++;
				if (!MapGrid.InBounds(probe)) {
					Speak(Loc.T("map.cursor.skip.none"));
					return;
				}
				if (TileReadout.Describe(probe, includeCreatures: false, coordinates: false) != here) break;
			}
			Place(probe);
			Speak(Localization.Plurals.Text("map.cursor.skip.tiles", count, new { count, tile = Describe() }));
		}

		/// <summary>Put the cursor on a tile (a tool). With <paramref name="announce"/> the tile is
		/// read as on any move. False when the tile is off the map.</summary>
		public bool JumpTo(Vector2Int tile, bool announce = true) {
			if (!KingdomMap.Loaded || !MapGrid.InBounds(tile)) return false;
			Place(tile);
			if (announce) Announce();
			return true;
		}

		private void Place(Vector2Int tile) {
			Ensure();
			bool moved = tile != _position;
			_position = tile;
			var camera = GameCamera.Instance;
			if (camera != null && !camera.IsCutscene()) camera.SetTarget(MapGrid.WorldOf(tile), 40f);
			if (!moved) return;
			var listeners = Moved;
			if (listeners == null) return;
			foreach (Action<Vector2Int> listener in listeners.GetInvocationList()) {
				try {
					listener(tile);
				} catch (Exception e) {
					Main.Log?.Error("[map] cursor listener threw: " + e);
				}
			}
		}

		private static void Speak(string text) => Tts.Speak(text, interrupt: true);

		internal void ClearListeners() => Moved = null;
	}
}
