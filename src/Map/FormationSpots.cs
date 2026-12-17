using System.Collections.Generic;
using SuperFantasyKingdom;
using SuperFantasyKingdom.UI;
using UnityEngine;

namespace SFKAccess.Map {
	/// <summary>
	/// The army's formation spots as places on the map. Each spot is an object in the world and a
	/// unit put there stands exactly on it (<see cref="GridManager"/>), so the spots have fixed
	/// tiles: north of the town, the castle's row, then the towers and walls over the moat, then
	/// the field's three rows beyond it; the camp's tents lie around the town. Only spots the game
	/// shows are listed: towers and walls appear once built.
	/// </summary>
	public static class FormationSpots {
		// The holding spot for a recruit, and the general's: not places on the map.
		private const int Holding = 100;
		private const int General = 97;

		/// <summary>Every spot shown now, not under fog.</summary>
		public static IEnumerable<UIGridButton> All() {
			var race = RaceManager.Instance;
			if (race == null || GridManager.Instance == null) yield break;
			var seen = new HashSet<int>();
			foreach (var spot in race.GetGridButtons()) {
				if (!IsPlace(spot) || !seen.Add(spot.gridPosition)) continue;
				if (MapGrid.Fogged(TileOf(spot))) continue;
				yield return spot;
			}
		}

		/// <summary>Whether the spot is one the player can see on the map now.</summary>
		public static bool IsPlace(UIGridButton spot) =>
			spot != null && spot.gameObject.activeSelf && spot.gridPosition != Holding && spot.gridPosition != General
			&& spot.type != GridButtonType.None && spot.type != GridButtonType.Item;

		public static Vector2Int TileOf(UIGridButton spot) => MapGrid.TileOf(spot.transform.position);

		/// <summary>The spots on a tile.</summary>
		public static List<UIGridButton> At(Vector2Int tile) {
			var found = new List<UIGridButton>();
			foreach (var spot in All())
				if (TileOf(spot) == tile) found.Add(spot);
			return found;
		}

		/// <summary>The spot's name: its row and column of the formation, or a camp tent.</summary>
		// loc-used: kingdom.formation.row.*, kingdom.formation.column.*
		public static string Name(UIGridButton spot) {
			if (spot.type == GridButtonType.Tent) return Loc.T("map.spot.tent");
			int row = spot.gridPosition % 10, column = spot.gridPosition / 10 + 1;
			return Loc.T("map.spot", new {
				row = Loc.T("kingdom.formation.row." + row),
				column = Loc.T("kingdom.formation.column." + column),
			});
		}

		/// <summary>The spot's row, the same for every spot in it: the scanner lists a row as one
		/// item with each spot an instance. The tents are one row.</summary>
		public static string RowName(UIGridButton spot) =>
			spot.type == GridButtonType.Tent ? Loc.T("map.spot.tent") : Loc.T("kingdom.formation.row." + spot.gridPosition % 10);

		/// <summary>Who stands on the spot, or that it is empty or locked.</summary>
		public static string State(UIGridButton spot) {
			var unit = GridManager.Instance != null ? GridManager.Instance.GetUnitByGridPosition(spot.gridPosition) : null;
			if (unit != null) return TextUtil.StripRichText(unit.GetName());
			return Unfilled(spot);
		}

		/// <summary>"empty", or "locked" with its price; null when a unit stands there.</summary>
		public static string Unfilled(UIGridButton spot) {
			if (GridManager.Instance != null && GridManager.Instance.GetUnitByGridPosition(spot.gridPosition) != null) return null;
			if (!spot.IsUnlocked() && spot.GetPrice() > 0)
				return Localization.Plurals.Text("kingdom.formation.locked", spot.GetPrice(), new { price = spot.GetPrice() });
			return Loc.T("kingdom.formation.empty");
		}
	}
}
