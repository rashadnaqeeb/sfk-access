using System.Collections.Generic;
using SuperFantasyKingdom;
using SuperFantasyKingdom.Clickable;
using UnityEngine;

namespace SFKAccess.Map.Scanner {
	/// <summary>
	/// The kingdom map's scanner. Its categories, outermost first: the town's buildings, the empty
	/// plots, the world's places, deposits, the army, monsters, and road expansions. Everything is
	/// read live from the game on each scan (<see cref="MapThings"/>); nothing under the fog of war
	/// is listed.
	/// </summary>
	public sealed class KingdomScanner: MapScanner {
		public static readonly KingdomScanner Instance = new KingdomScanner();

		public const string Buildings = "buildings";
		public const string Plots = "plots";
		public const string World = "world";
		public const string Deposits = "deposits";
		public const string Pickups = "pickups";
		public const string Flags = "flags";
		public const string Army = "army";
		public const string Monsters = "monsters";
		public const string Formation = "formation";
		public const string Roads = "roads";

		public override string Id => "kingdom";
		public override string MapName => Loc.T("map.name");
		public override bool Loaded => KingdomMap.Loaded;
		protected override object MapIdentity => KingdomMap.Loaded ? RaceManager.Instance : null;
		protected override MapKeys Keys => KingdomMap.Keys;

		public override ScanPos? Cursor {
			get {
				if (!KingdomMap.Loaded) return null;
				var p = KingdomMap.Cursor.Position;
				return new ScanPos(p.x, p.y);
			}
		}

		protected override void MoveCursor(ScanPos position) => KingdomMap.Cursor.JumpTo(Tile(position), announce: false);

		protected override string Describe(ScanPos position) => TileReadout.Describe(Tile(position));

		protected override void PlaceDetails(ScanPos position, bool quick) {
			Tts.Speak(KingdomMap.TooltipsAt(Tile(position)) ?? Loc.T("map.info.none"), interrupt: true);
		}

		protected override void PlaceLook(ScanPos position) => Tts.Speak(TileReadout.Describe(Tile(position)), interrupt: true);

		protected override void BeepScale(out double panSteps, out double stepsPerSemitone) {
			panSteps = 30;
			stepsPerSemitone = 2;
		}

		protected override IScanGeometry CreateGeometry(ScanDirectionWords words)
			=> new SquareGeometry(words, position => TileReadout.Coordinates(Tile(position)));

		// loc-used: scanner.kingdom.*
		protected override void BuildTaxonomy(ScanTaxonomy taxonomy) {
			foreach (var key in new[] { Flags, Buildings, Plots, World, Deposits, Pickups, Army, Formation, Monsters, Roads })
				taxonomy.Add(new ScanCategoryDef(key, ScanLabel.Key("scanner.kingdom." + key)));
		}

		protected override IEnumerable<IScanBackend> CreateBackends() {
			yield return new ThingsBackend();
			yield return new CreaturesBackend();
			yield return new FormationBackend();
		}

		internal static Vector2Int Tile(ScanPos p) => new Vector2Int(p.X, p.Y);
		internal static ScanPos Pos(Vector2Int t) => new ScanPos(t.x, t.y);
	}

	/// <summary>Everything the player can point at: buildings, plots, places, deposits, road arrows.</summary>
	internal sealed class ThingsBackend: IScanBackend {
		public string Name => "kingdom.things";

		public static string CategoryOf(Component thing) {
			switch (thing) {
				case UnityEngine.UI.Button _: return KingdomScanner.Flags;
				case SuperFantasyKingdom.UI.UIArrowRoad _: return KingdomScanner.Roads;
				case SuperFantasyKingdom.UI.UIBuildingWorldOverlay _: return KingdomScanner.World;
				case SuperFantasyKingdom.UI.UIBuildingOverlay _: return KingdomScanner.Buildings;
				case RepairableBuilding _: return KingdomScanner.Buildings;
				case BuildingButton _: return KingdomScanner.Plots;
				case BuildingSpotWorld _: return KingdomScanner.Plots;
				case ResourceDeposit _: return KingdomScanner.Deposits;
				case Rebuild _: return KingdomScanner.Deposits;
				// Things to click once and collect: loot, chests, dropped items.
				case Destroyable spot: // one with talk is a place in a story: a boulder, a hero's memory
					return spot.GetComponent<DialogueCollection>() != null ? KingdomScanner.World : KingdomScanner.Pickups;
				case PermanentReward _: return KingdomScanner.Pickups;
				case DropChest _: return KingdomScanner.Pickups;
				case DragItem _: return KingdomScanner.Pickups;
				case BuildingRandomItem _: return KingdomScanner.Pickups;
				case WorldItem _: return KingdomScanner.Pickups;
				case WorldRelic _: return KingdomScanner.Pickups;
				default: return KingdomScanner.World;
			}
		}

		public IEnumerable<ScanEntry> Scan() {
			var seen = new HashSet<Component>();
			foreach (var thing in MapThings.All()) {
				if (!seen.Add(thing)) continue;
				var tile = MapThings.TileOf(thing);
				if (MapGrid.Fogged(tile)) continue;
				yield return new ScanEntry {
					Backend = this,
					Data = thing,
					Position = KingdomScanner.Pos(tile),
					NearestTo = NearestOf(thing),
					Category = CategoryOf(thing),
					Subcategory = ScanTaxonomy.All,
					ItemName = ThingNames.Of(thing),
					Key = "thing:" + thing.GetInstanceID(),
				};
			}
		}

		public bool Validate(ScanEntry entry, ScanPos? cursor) {
			var thing = entry.Data as Component;
			if (thing == null || !thing.gameObject.activeInHierarchy) return false;
			// The geologist's spots are buttons with no collider, there while the flag is placed.
			if (MapThings.IsFlagSpot(thing)) {
				if (!(thing is UnityEngine.UI.Button spot) || !spot.interactable || !FlagManager.Instance.m_InFlagMode) return false;
			}
			else {
				var collider = thing.GetComponentInChildren<Collider2D>();
				if (collider == null || !collider.enabled) return false;
			}
			entry.Position = cursor != null ? NearestOf(thing)(cursor.Value) : KingdomScanner.Pos(MapThings.TileOf(thing));
			return true;
		}

		public string FormatName(ScanEntry entry) => entry.Data is Component thing && thing != null ? ThingNames.Of(thing) : entry.ItemName;

		// A building covers several tiles: the one nearest the cursor.
		private static System.Func<ScanPos, ScanPos> NearestOf(Component thing) => from => {
			var best = MapThings.TileOf(thing);
			int bestDistance = int.MaxValue;
			foreach (var t in MapThings.Footprint(thing)) {
				int d = Mathf.Abs(t.x - from.X) + Mathf.Abs(t.y - from.Y);
				if (d < bestDistance) { bestDistance = d; best = t; }
			}
			return KingdomScanner.Pos(best);
		};
	}

	/// <summary>The formation's spots and the camp's tents: one item per row, each spot an
	/// instance said with who stands there.</summary>
	internal sealed class FormationBackend: IScanBackend {
		public string Name => "kingdom.formation";

		public IEnumerable<ScanEntry> Scan() {
			foreach (var spot in FormationSpots.All())
				yield return new ScanEntry {
					Backend = this,
					Data = spot,
					Position = KingdomScanner.Pos(FormationSpots.TileOf(spot)),
					Category = KingdomScanner.Formation,
					Subcategory = ScanTaxonomy.All,
					ItemName = FormationSpots.RowName(spot), // one item per row, whoever stands there
					Key = "spot:" + spot.gridPosition,
				};
		}

		public bool Validate(ScanEntry entry, ScanPos? cursor) {
			var spot = entry.Data as SuperFantasyKingdom.UI.UIGridButton;
			if (!FormationSpots.IsPlace(spot)) return false;
			entry.Position = KingdomScanner.Pos(FormationSpots.TileOf(spot));
			return true;
		}

		public string FormatName(ScanEntry entry) => entry.Data is SuperFantasyKingdom.UI.UIGridButton spot && spot != null
			? Loc.T("map.spot.item", new { spot = FormationSpots.Name(spot), state = FormationSpots.State(spot) })
			: entry.ItemName;
	}

	/// <summary>The army's units and the monsters.</summary>
	internal sealed class CreaturesBackend: IScanBackend {
		public string Name => "kingdom.creatures";

		public IEnumerable<ScanEntry> Scan() {
			foreach (var e in MapThings.Creatures()) {
				var tile = MapGrid.TileOf(e.transform.position);
				if (MapGrid.Fogged(tile)) continue;
				yield return new ScanEntry {
					Backend = this,
					Data = e,
					Position = KingdomScanner.Pos(tile),
					Category = e is MonsterBase ? KingdomScanner.Monsters : KingdomScanner.Army,
					Subcategory = ScanTaxonomy.All,
					ItemName = ThingNames.Of(e),
					Key = "creature:" + e.GetInstanceID(),
				};
			}
		}

		public bool Validate(ScanEntry entry, ScanPos? cursor) {
			var e = entry.Data as Entity;
			if (e == null || !e.gameObject.activeInHierarchy) return false;
			entry.Position = KingdomScanner.Pos(MapGrid.TileOf(e.transform.position));
			return true;
		}

		public string FormatName(ScanEntry entry) => entry.Data is Entity e && e != null ? ThingNames.Of(e) : entry.ItemName;
	}
}
