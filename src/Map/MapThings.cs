using System.Collections.Generic;
using SuperFantasyKingdom;
using SuperFantasyKingdom.Clickable;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SFKAccess.Map {
	/// <summary>
	/// What stands on the map, read live from the game.
	///
	/// A thing the player can point at is found the way the mouse finds it: by its collider, on
	/// the game's "UI" physics layer. So a building is on every tile its picture covers, and a tile
	/// holds what a click in its middle could reach. A thing whose collider the game has switched
	/// off (a place no road reaches yet) cannot be clicked and is not on any tile.
	///
	/// Under the fog of war nothing is found: the player cannot see there.
	/// </summary>
	public static class MapThings {
		private const int UiLayer = 5;
		// Short of a whole tile: Physics2D widens every shape by its contact offset, and a box of
		// almost a tile would touch the one-tile colliders of the plots beside it.
		private static readonly Vector2 TileBox = new Vector2(0.9f, 0.9f);
		private static readonly Collider2D[] _hits = new Collider2D[32];

		/// <summary>The things a click on the tile could reach, most important first: buildings and
		/// plots, then places of the world, then deposits.</summary>
		public static List<Component> At(Vector2Int tile) {
			var found = new List<Component>();
			if (MapGrid.Fogged(tile)) return found;
			int count = Physics2D.OverlapBoxNonAlloc(MapGrid.WorldOf(tile), TileBox, 0f, _hits, 1 << UiLayer);
			for (int i = 0; i < count; i++) {
				var thing = ThingOf(_hits[i]);
				if (thing != null && !found.Contains(thing)) found.Add(thing);
			}
			foreach (var spot in FlagSpots())
				if (MapGrid.TileOf(spot.transform.position) == tile) found.Add(spot);
			found.Sort((a, b) => Rank(a).CompareTo(Rank(b)));
			return found;
		}

		/// <summary>The army's units and the monsters standing on a tile.</summary>
		public static List<Entity> CreaturesAt(Vector2Int tile) {
			var found = new List<Entity>();
			if (MapGrid.Fogged(tile)) return found;
			foreach (var e in Creatures())
				if (MapGrid.TileOf(e.transform.position) == tile) found.Add(e);
			return found;
		}

		/// <summary>Every unit of the army and every monster on the map.</summary>
		public static IEnumerable<Entity> Creatures() {
			var units = UnitManager.Instance != null ? UnitManager.Instance.GetAllUnits() : null;
			var hero = UnitManager.Instance != null ? UnitManager.Instance.GetHero() : null;
			bool heroListed = false;
			if (units != null)
				foreach (var u in units)
					if (u != null && u.gameObject.activeInHierarchy) {
						if (ReferenceEquals(u, hero)) heroListed = true;
						yield return u;
					}
			if (hero != null && !heroListed && hero.gameObject.activeInHierarchy) yield return hero;
			var monsters = CombatManager.Instance != null ? CombatManager.Instance.GetAllMonsters() : null;
			if (monsters != null)
				foreach (var m in monsters)
					if (m != null && m.gameObject.activeInHierarchy) yield return m;
		}

		/// <summary>Every thing on the map the player could point at now, wherever it is.</summary>
		public static IEnumerable<Component> All() {
			foreach (var c in Object.FindObjectsOfType<Collider2D>()) {
				if (c.gameObject.layer != UiLayer || !c.enabled) continue;
				var thing = ThingOf(c);
				if (thing != null) yield return thing;
			}
			foreach (var spot in FlagSpots()) yield return spot;
		}

		/// <summary>While the geologist's flag is being placed: the spots the game offers for it,
		/// buttons it puts on the map (no colliders), each on its tile.</summary>
		public static IEnumerable<UnityEngine.UI.Button> FlagSpots() {
			var flags = FlagManager.Instance;
			if (flags == null || !flags.m_InFlagMode) yield break;
			foreach (Transform child in flags.transform) {
				if (!child.gameObject.activeInHierarchy) continue;
				var button = child.GetComponent<UnityEngine.UI.Button>();
				if (button != null && button.interactable) yield return button;
			}
		}

		/// <summary>Whether a thing is one of the geologist's spots.</summary>
		public static bool IsFlagSpot(Component thing) =>
			thing is UnityEngine.UI.Button && FlagManager.Instance != null && thing.transform.parent == FlagManager.Instance.transform;

		/// <summary>The game object a collider belongs to as a thing the player points at: the
		/// object with its pointer handlers. Null for a collider that is no such thing.</summary>
		public static Component ThingOf(Collider2D collider) {
			if (collider == null) return null;
			var t = collider.transform;
			for (int depth = 0; depth < 3 && t != null; depth++, t = t.parent) {
				var clickable = t.GetComponent<ClickableSprite>();
				if (clickable != null) return clickable.isActiveAndEnabled ? clickable : null;
				var deposit = t.GetComponent<ResourceDeposit>();
				if (deposit != null) return deposit;
				var rebuild = t.GetComponent<Rebuild>();
				if (rebuild != null) return rebuild;
				var pet = t.GetComponent<PetClickable>();
				if (pet != null) return pet;
			}
			return null;
		}

		/// <summary>The tile a thing is on: the one its position rounds to.</summary>
		public static Vector2Int TileOf(Component thing) => MapGrid.TileOf(thing.transform.position);

		/// <summary>Every tile a thing covers: the tiles its collider reaches into.</summary>
		public static IEnumerable<Vector2Int> Footprint(Component thing) {
			var collider = thing.GetComponentInChildren<Collider2D>();
			if (collider == null || !collider.enabled) { yield return TileOf(thing); yield break; }
			var b = collider.bounds;
			var min = MapGrid.Round(b.min + new Vector3(0.01f, 0.01f)) - MapGrid.Origin;
			var max = MapGrid.Round(b.max - new Vector3(0.01f, 0.01f)) - MapGrid.Origin;
			for (int y = min.y; y <= max.y; y++)
				for (int x = min.x; x <= max.x; x++)
					yield return new Vector2Int(x, y);
		}

		// Plots and buildings, then places of the world, then deposits and the rest.
		private static int Rank(Component thing) {
			switch (thing) {
				case UnityEngine.UI.Button _: return 0; // a geologist's spot, while placing the flag
				// A plot first: a building's clickable box can spill onto the plot beside it.
				case BuildingButton _: return 0;
				case BuildingSpotWorld _: return 0;
				case SuperFantasyKingdom.UI.UIBuildingOverlay _: return 1;
				case RepairableBuilding _: return 1;
				case BuildingWorld _: return 2;
				case ClickableSprite _: return 3;
				case ResourceDeposit _: return 4;
				default: return 5;
			}
		}

		/// <summary>Click a thing as the mouse would: the left button's click on the object that
		/// handles it. The game's own checks (night, a pause, a cutscene) apply.</summary>
		public static bool Click(Component thing) {
			var system = EventSystem.current;
			if (thing == null || system == null) return false;
			var target = ExecuteEvents.GetEventHandler<IPointerClickHandler>(thing.gameObject);
			if (target == null) return false;
			var data = new PointerEventData(system) {
				button = PointerEventData.InputButton.Left,
				clickCount = 1,
				position = Vector2.zero,
				pointerPress = target,
				pointerClick = target,
			};
			return ExecuteEvents.Execute(target, data, ExecuteEvents.pointerClickHandler);
		}

		/// <summary>Whether a thing does anything when clicked.</summary>
		public static bool Clickable(Component thing) =>
			thing != null && ExecuteEvents.GetEventHandler<IPointerClickHandler>(thing.gameObject) != null;
	}
}
