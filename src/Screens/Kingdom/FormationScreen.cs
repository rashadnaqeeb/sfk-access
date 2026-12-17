using System.Collections.Generic;
using SFKAccess.UI;
using SFKAccess.UI.Controls;
using SFKAccess.UI.Graph;
using SuperFantasyKingdom;
using SuperFantasyKingdom.UI;
using UnityEngine;

namespace SFKAccess.Screens.Kingdom {
	/// <summary>
	/// The army's formation: the spots in front of the castle where units stand and fight
	/// (<see cref="GridManager"/>, one <see cref="UIGridButton"/> per spot). A spot's number is its
	/// column times ten plus its row: five columns, west to east, and five rows, from inside the
	/// castle (row 1) through the towers and walls (row 2) out to the field (rows 3 to 5, row 5
	/// furthest out). Who stands beside whom matters: many abilities act on neighbours. Further
	/// out, the camp's tents hold units at rest.
	///
	/// First the status and a help line on what each kind of spot does. Then a table of the five
	/// rows, furthest out first, and their five columns, with the camp's tents as its last row. Enter
	/// on a unit picks it up and Enter on another spot puts it there, swapping with a unit
	/// already there, as the game's drag does. A new recruit waits to be placed: the screen opens
	/// by itself then, and Enter on a spot places it; Escape lets the game place it. A locked spot
	/// is bought when a unit is put there (the game asks first). Space reads a unit's details.
	/// The A key on the map opens the screen at any time of the day.
	/// </summary>
	public sealed class FormationScreen: Screen {
		private const int Columns = 5;
		private const int Rows = 5;

		/// <summary>Opened by the player (the A key), as against the game's call to place a recruit.</summary>
		internal static bool Requested;

		/// <summary>An item lying on the map, to be given to a unit (or to the general, who
		/// takes items to grow stronger): the game's drag of an item onto the formation.</summary>
		internal static DragItem Item;

		/// <summary>Enter on an item on the map: open the formation to choose who gets it.</summary>
		internal static bool GiveItem(Component thing) {
			if (!(thing is DragItem item) || item.m_Done) return false;
			if (DaytimeManager.Instance != null && !DaytimeManager.Instance.IsWorkTime()) {
				Tts.Speak(Loc.T("kingdom.formation.item_night"), interrupt: true);
				return true;
			}
			Item = item;
			Requested = true;
			return true;
		}

		// The general's spot, shown during the game's drag of an item.
		private const int General = 97;

		// The spot whose unit is picked up, or null.
		private UIGridButton _held;

		public override string Key => "kingdom.formation";
		public override int Layer => Layers.Popup - 1;
		public override string ScreenName => Loc.T("kingdom.formation.title");

		public override bool IsActive() {
			if (!Map.KingdomMap.Loaded || GridManager.Instance == null) {
				Requested = false;
				return false;
			}
			var overlays = OverlayManager.Instance;
			if (overlays != null && overlays.IsOpen()) return false;
			var pause = PauseMenuManger.Instance;
			if (pause != null && pause.IsOpen()) return false;
			if (DaytimeManager.Instance != null && !DaytimeManager.Instance.IsWorkTime() && !Placing) {
				Requested = false; // the grid is put away for the night
				return false;
			}
			return Requested || Placing;
		}

		// A recruit waits on the game's holding spot (100) to be placed.
		private static bool Placing => GridManager.Instance != null && GridManager.Instance.IsInSelectButtonMode();

		public override void OnPush() => _held = null;

		public override void OnPop() {
			Drop();
			Requested = false;
			Item = null;
		}

		public override IEnumerable<ElementAction> GetActions() {
			yield return new ElementAction(ActionIds.Back, () => {
				if (_held != null) {
					Drop();
					Tts.Speak(Loc.T("kingdom.formation.dropped"), interrupt: true);
					return;
				}
				Item = null;
				if (Placing) {
					GridManager.Instance.CancelNewUnitMode();
					return;
				}
				Requested = false;
			});
		}

		public override void Build(GraphBuilder b) {
			var grid = GridManager.Instance;
			if (grid == null) return;
			var spots = Spots();

			b.BeginStop("status");
			b.Line("formation:status", Status);
			b.Line("formation:help", () => Loc.T("kingdom.formation.help"));

			b.BeginStop("grid");
			var sheet = new GraphSheet(b, "formation:");
			sheet.Region(null, ColumnNames());
			for (int row = Rows; row >= 1; row--) {
				var cells = new NodeVtable[Columns];
				for (int col = 0; col < Columns; col++) {
					spots.TryGetValue(col * 10 + row, out var spot);
					cells[col] = Cell(spot, col * 10 + row);
				}
				int r = row;
				sheet.Row(GraphNodes.Text(() => RowName(r)), RowRef(row), cells);
			}
			// The camp's tents, the last row: units at rest. More tents than the formation has
			// columns, so a region of its own, without the column names.
			var tents = new List<NodeVtable>();
			var tentSpots = new List<UIGridButton>(spots.Values);
			tentSpots.Sort((x, y) => x.gridPosition.CompareTo(y.gridPosition));
			foreach (var spot in tentSpots)
				if (spot.type == GridButtonType.Tent && spot.gameObject.activeSelf) tents.Add(Cell(spot, spot.gridPosition));
			if (tents.Count > 0) {
				sheet.Region(null);
				sheet.Row(GraphNodes.Text(() => Loc.T("kingdom.formation.tents")), CampRef, tents.ToArray());
			}
			sheet.Finish();
			b.SetRegion(null);

			var general = Item != null ? grid.GetGridButton(General) : null;
			if (general != null) {
				b.BeginStop("general");
				b.AddItem(ControlId.Referenced(general, "general"), GraphNodes.Button(() => Loc.T("kingdom.formation.general"), () => GiveTo(general)));
			}
		}

		private static readonly object[] _rowRefs = { new object(), new object(), new object(), new object(), new object() };
		private static object RowRef(int row) => _rowRefs[row - 1];
		private static readonly object CampRef = new object();

		// loc-used: kingdom.formation.column.*
		private static string[] ColumnNames() {
			// The row's name is the first cell; the five columns follow it.
			var names = new string[Columns];
			for (int i = 0; i < Columns; i++) names[i] = Loc.T("kingdom.formation.column." + (i + 1));
			return names;
		}

		// loc-used: kingdom.formation.row.*
		private static string RowName(int row) => Loc.T("kingdom.formation.row." + row);

		private static Dictionary<int, UIGridButton> Spots() {
			var spots = new Dictionary<int, UIGridButton>();
			var race = RaceManager.Instance;
			if (race == null) return spots;
			foreach (var g in race.GetGridButtons())
				if (g != null && !spots.ContainsKey(g.gridPosition)) spots[g.gridPosition] = g;
			return spots;
		}

		private string Status() {
			var grid = GridManager.Instance;
			if (Placing) {
				var recruit = grid.GetUnitByGridPosition(100);
				return Loc.T("kingdom.formation.placing", new { unit = UnitName(recruit) });
			}
			if (Item != null) return Loc.T(grid.GetGridButton(General) != null ? "kingdom.formation.giving_general" : "kingdom.formation.giving",
				new { item = Map.ThingNames.ItemName(Item.m_ItemIdentifier) });
			if (_held != null) {
				var unit = grid.GetUnitByGridPosition(_held.gridPosition);
				return Loc.T("kingdom.formation.holding", new { unit = UnitName(unit) });
			}
			return Loc.T("kingdom.formation.hint");
		}

		// ---- One spot ----

		private NodeVtable Cell(UIGridButton spot, int number) {
			if (spot == null) return GraphNodes.Text(() => Loc.T("kingdom.formation.nothing"));
			var node = GraphNodes.Button(() => Describe(spot), () => Activate(spot));
			node.OnSheet = () => Details(spot);
			return node;
		}

		private string Describe(UIGridButton spot) {
			var grid = GridManager.Instance;
			var unit = grid.GetUnitByGridPosition(spot.gridPosition);
			var parts = new List<string>();
			if (unit != null) parts.Add(UnitLine(unit));
			else if (!spot.gameObject.activeSelf) parts.Add(Closed(spot.gridPosition));
			else if (!spot.IsUnlocked() && spot.GetPrice() > 0) parts.Add(Localization.Plurals.Text("kingdom.formation.locked", spot.GetPrice(), new { price = spot.GetPrice() }));
			else parts.Add(Loc.T("kingdom.formation.empty"));
			string kind = Kind(spot.type);
			if (kind != null) parts.Add(kind);
			if (ReferenceEquals(spot, _held)) parts.Add(Loc.T("kingdom.formation.held"));
			if (Item != null && unit != null) {
				parts.Add(Localization.Plurals.Text("kingdom.formation.items", unit.GetItems().Count, new { count = unit.GetItems().Count }));
				if (!ItemManager.Instance.CanHoldItem(unit, AddressablesManager.Instance.GetItem(Item.m_ItemIdentifier)))
					parts.Add(Loc.T("kingdom.formation.cannot_hold"));
			}
			var moving = Moving();
			if (moving != null && !ReferenceEquals(spot, _held) && !grid.CanUnitEnter(moving, spot.gridPosition))
				parts.Add(Loc.T("kingdom.formation.cannot"));
			return string.Join(", ", parts);
		}

		// What opens a spot that is not open yet. The towers, the gate's tower and the walls are
		// built from the castle (RaceEventManager.OnCityEvent: walls open 12 and 32, the left and
		// right towers 2 and 42, the gate 22). A field spot opens when a spot beside it, or the one
		// behind it nearer the castle, is bought (GridManager.UnlockGridButton opens -10, +10, +1).
		// loc-used: kingdom.formation.closed.*
		private static string Closed(int position) {
			switch (position) {
				case 2: return Loc.T("kingdom.formation.closed.tower_left");
				case 42: return Loc.T("kingdom.formation.closed.tower_right");
				case 22: return Loc.T("kingdom.formation.closed.gate");
				case 12: case 32: return Loc.T("kingdom.formation.closed.walls");
			}
			return position % 10 >= 3 ? Loc.T("kingdom.formation.closed.field") : Loc.T("kingdom.formation.closed");
		}

		// loc-used: kingdom.formation.kind.*
		private static string Kind(GridButtonType type) {
			switch (type) {
				case GridButtonType.Normal: case GridButtonType.None: case GridButtonType.Item: return null;
			}
			return Loc.T("kingdom.formation.kind." + type.ToString().ToLowerInvariant());
		}

		// The unit waiting to go somewhere: the recruit, or the one picked up.
		private UnitBase Moving() {
			var grid = GridManager.Instance;
			if (Placing) return grid.GetUnitByGridPosition(100);
			return _held != null ? grid.GetUnitByGridPosition(_held.gridPosition) : null;
		}

		private void Activate(UIGridButton spot) {
			var grid = GridManager.Instance;
			if (grid == null) return;
			if (!spot.gameObject.activeSelf) {
				Tts.Speak(Loc.T("kingdom.formation.closed"), interrupt: true);
				return;
			}
			var there = grid.GetUnitByGridPosition(spot.gridPosition);

			if (Item != null) { GiveTo(spot); return; }

			// A recruit is placed on an empty spot, as the game's click does.
			if (Placing) {
				if (there != null) {
					Tts.Speak(Loc.T("kingdom.formation.taken"), interrupt: true);
					return;
				}
				var recruit = grid.GetUnitByGridPosition(100);
				if (!grid.CanUnitEnter(recruit, spot.gridPosition)) {
					Tts.Speak(Loc.T("kingdom.formation.cannot"), interrupt: true);
					return;
				}
				if (!UIManager.Instance.IsWorldInteractable()) {
					Tts.Speak(Loc.T("map.activate.refused"), interrupt: true);
					return;
				}
				spot.OnClick();
				// A locked spot asks first, in a message box that says so.
				if (spot.IsUnlocked() && grid.GetUnitByGridPosition(spot.gridPosition) == recruit)
					Tts.Speak(Loc.T("kingdom.formation.placed", new { unit = UnitName(recruit) }), interrupt: true);
				return;
			}

			// Put the held unit down here.
			if (_held != null) {
				var from = _held;
				if (ReferenceEquals(from, spot)) {
					Drop();
					Tts.Speak(Loc.T("kingdom.formation.dropped"), interrupt: true);
					return;
				}
				var unit = grid.GetUnitByGridPosition(from.gridPosition);
				if (unit == null || !grid.CanUnitEnter(unit, spot.gridPosition)
					|| (there != null && (!grid.CanUnitEnter(there, from.gridPosition) || there.IsPinned()))) {
					Tts.Speak(Loc.T("kingdom.formation.cannot"), interrupt: true);
					return;
				}
				spot.InternalOnDrop(from.gridPosition.ToString(), spot.gridPosition.ToString(), spot.transform.position, from.transform.position);
				_held = null;
				from.InternalOnEndDrag(spot.name);
				if (spot.IsUnlocked() && grid.GetUnitByGridPosition(spot.gridPosition) == unit)
					Tts.Speak(there != null
						? Loc.T("kingdom.formation.swapped", new { unit = UnitName(unit), other = UnitName(there) })
						: Loc.T("kingdom.formation.moved", new { unit = UnitName(unit) }), interrupt: true);
				return;
			}

			// Pick up the unit here.
			if (there == null) {
				Tts.Speak(Loc.T("kingdom.formation.empty"), interrupt: true);
				return;
			}
			if (there.IsPinned()) {
				Tts.Speak(Loc.T("kingdom.formation.pinned"), interrupt: true);
				return;
			}
			if (!UIManager.Instance.IsWorldInteractable()) {
				Tts.Speak(Loc.T("map.activate.refused"), interrupt: true);
				return;
			}
			spot.InternalOnBeginDrag();
			_held = spot;
			Tts.Speak(Loc.T("kingdom.formation.picked", new { unit = UnitName(there) }), interrupt: true);
		}

		// Hand the item to the unit on this spot, or to the general, as dropping the game's drag
		// there does. The general asks first, in a message box.
		private void GiveTo(UIGridButton spot) {
			var item = Item;
			var items = ItemManager.Instance;
			if (item == null || items == null) return;
			var grid = GridManager.Instance;
			var unit = spot.gridPosition == General ? null : grid.GetUnitByGridPosition(spot.gridPosition);
			if (spot.gridPosition != General) {
				if (unit == null) { Tts.Speak(Loc.T("kingdom.formation.empty"), interrupt: true); return; }
				if (!items.CanHoldItem(unit, AddressablesManager.Instance.GetItem(item.m_ItemIdentifier))) {
					Tts.Speak(Loc.T("kingdom.formation.cannot_hold"), interrupt: true);
					return;
				}
			}
			if (!UIManager.Instance.IsWorldInteractable()) {
				Tts.Speak(Loc.T("map.activate.refused"), interrupt: true);
				return;
			}
			string name = Map.ThingNames.ItemName(item.m_ItemIdentifier);
			items.SetDragItem(item);
			try {
				spot.InternalOnDrop("DragItem", "", Vector2.zero, Vector2.zero);
			} finally {
				items.SetDragItem(null);
			}
			if (item.m_Done) {
				item.Remove();
				Tts.Speak(Loc.T("kingdom.formation.given", new { item = name, unit = UnitName(unit) }), interrupt: true);
			}
			Item = null;
			Requested = false;
		}

		// Put a held unit back where it was, as letting go of the game's drag does.
		private void Drop() {
			if (_held == null) return;
			var from = _held;
			_held = null;
			try { from.InternalOnEndDrag(null); } catch (System.Exception e) { LogOnce.Error("[formation] drop", e); }
		}

		private static void Details(UIGridButton spot) {
			var unit = GridManager.Instance.GetUnitByGridPosition(spot.gridPosition);
			if (unit != null) OverlayManager.Instance.OpenUnitDetails(unit, isBuilt: true);
		}

		internal static string UnitName(UnitBase unit) => unit == null ? null : TextUtil.StripRichText(unit.GetName());

		private static string UnitLine(UnitBase unit) {
			string line = Loc.T("kingdom.formation.unit", new { name = UnitName(unit), level = unit.GetLevel() });
			if (unit.IsDead()) line = Loc.T("kingdom.formation.dead", new { unit = line });
			return line;
		}
	}
}
