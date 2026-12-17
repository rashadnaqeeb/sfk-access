using System;
using SuperFantasyKingdom;
using SuperFantasyKingdom.Buildings;
using SuperFantasyKingdom.Clickable;
using UnityEngine;
using UnityEngine.Localization;

namespace SFKAccess.Map {
	/// <summary>
	/// The spoken name of a thing on the map, in the game's words where the game has any: a
	/// building's title, a deposit's, a shop's or a quest's title, a unit's name. Many of the
	/// world's places the game shows only as pictures, with no title anywhere; those are named by
	/// the mod's table (<c>map.thing.&lt;class&gt;</c>), as the icons in its texts are.
	/// </summary>
	public static class ThingNames {
		/// <summary>The name of a thing the map found (see <see cref="MapThings"/>). Never null.</summary>
		public static string Of(Component thing) {
			string name = null;
			try {
				name = GameName(thing);
			} catch (Exception e) {
				LogOnce.Error("[map] naming " + thing.GetType().Name, e);
			}
			if (!string.IsNullOrWhiteSpace(name)) return TextUtil.StripRichText(name).Trim();
			return ModName(thing);
		}

		private static string GameName(Component thing) {
			// Props the game gives no title, named from the scene; a titled thing keeps its title
			// whatever its object is called.
			if (MapThings.IsFlagSpot(thing)) return Loc.T("map.thing.flag_spot");
			if (thing is Destroyable || thing is RaceUnlockablePlaceholder || thing is Sign || thing is PermanentReward
				|| thing is BuildingTrade || thing.GetType() == typeof(ClickableSprite)) {
				string scene = SceneName(thing.name);
				if (scene != null) return scene;
			}
			switch (thing) {
				case BuildingGate _: return null; // a guest's building, but the guest is a caravan
				case SuperFantasyKingdom.UI.UIArrowRoad road: return RoadLine(road);
				case BuildingWorldGuest home: {
					string guest = ActorTitle(DialogueManager.Instance != null ? DialogueManager.Instance.GetActor(home.guest) : null);
					return guest != null ? Loc.T("map.thing.guest_home", new { name = guest }) : null;
				}
				case BuildingHospital hospital: return Text(hospital.stringHospital);
				case BuildingRandomItem random: return ItemName(random.m_Item);
				case DragItem drag: return ItemName(drag.m_ItemIdentifier);
				case BuildingTutorial hint: {
					string text = Text(hint.stringTooltip);
					return text != null ? Loc.T("map.thing.hint", new { text }) : null;
				}
				case Sign sign: {
					string text = FirstLine(sign.GetComponent<DialogueCollection>());
					if (text == null) return null;
					return Loc.T(sign.name.StartsWith("Statue", StringComparison.Ordinal) ? "map.thing.statue" : "map.thing.sign", new { text });
				}
				case UnitQuest trapped: {
					string unit = UnitName(trapped.entityIdentifier);
					return unit != null ? Loc.T("map.thing.trapped", new { name = unit }) : null;
				}
				case UnlockKingdomHero hero:
					return hero.m_Hero != null ? Loc.T("map.thing.hero_unlock", new { name = hero.m_Hero.GetName() }) : null;
				case PermanentReward reward:
					return ResourceManager.Instance != null ? ResourceManager.Instance.GetResourcesTitle(reward.reward.type) : null;
				case WorldGuestPlaceholder visitor:
					return visitor.m_Guest != null ? ActorTitle(visitor.m_Guest.GetDialogueCollection()?.GetActor()) : null;
				case RaceUnlockablePlaceholder blocked:
					return ActorTitle(blocked.GetComponent<DialogueCollection>()?.GetActor()) ?? Text(blocked.stringText);
				case Destroyable spot: {
					// The heroes' old haunts, each with its memory to tell.
					var actor = spot.GetComponent<DialogueCollection>()?.GetActor();
					string hero = actor != null ? Text(actor.stringName) : null;
					return hero != null ? Loc.T("map.thing.memory", new { name = hero }) : null;
				}
				case SuperFantasyKingdom.UI.UIBuildingWorldOverlay worldOverlay:
					return worldOverlay.buildingWorld != null ? worldOverlay.buildingWorld.GetTitle() : null;
				case BuildingButton plot: return PlotName(plot.size);
				case BuildingSpotWorld spot: return PlotName(spot.size);
				case RepairableBuilding ruin: return ruin.toSpawn != null ? Loc.T("map.thing.damaged", new { name = Text(ruin.toSpawn.stringTitle) }) : null;
				case SuperFantasyKingdom.UI.UIBuildingOverlay overlay: {
					var building = overlay.GetComponent<Building>();
					return building != null ? building.GetTitle() : null;
				}
				case ResourceDeposit deposit: return Text(deposit.stringTitle);
				case BuildingUnitDwelling dwelling: { string unit = UnitName(dwelling.unitIdentifier); return unit == null ? null : Loc.T("map.thing.dwelling", new { name = unit }); }
				case BuildingQuest quest: return Text(quest.stringTitle);
				case BuildingObjectShop shop: return Text(shop.stringTitle);
				case BuildingGuildOld guild: return Text(guild.stringTitle);
				case BuildingShop shop: return Text(shop.stringTitle);
				case BuildingSuperPortal portal: return Text(portal.stringTitle);
				case BuildingWorldPirates pirates: return Text(pirates.stringTitle);
				case BuildingWorldStartingResource start: return Text(start.stringTitle);
				case BuildingMiniBoss boss: return Text(boss.stringTitle);
				case BuildingTradingPost post: return Text(post.title);
				case WorldResource pile: return Loc.T("map.thing.resource_pile", new { amount = pile.GetAmount(), resource = Screens.Kingdom.ResourceIcons.Title(pile.GetResourceType()) });
				case WorldItem item: return Text(item.stringTitle);
				case WorldRelic relic: return Text(relic.stringTitle);
				case Trap trap: return Text(trap.stringTitle);
				case Ranker ranker: return Text(ranker.stringTitle);
				case DropChest chest: return Text(chest.stringChest);
				case BuildingWorld world: return world.GetTitle();
				case Entity entity: return entity.GetName();
			}
			return null;
		}

		// The world's one-off places, known only by the scene's own names for them. The first
		// match wins, so the specific comes before the general.
		// loc-used: map.obj.*
		private static readonly (string part, string key)[] Scene = {
			("Boulder", "map.obj.boulder"),
			("TreeStump", "map.obj.tree_stump"),
			("SuperMetalTrade", "map.obj.super_metal_trader"),
			("SuperMetal", "map.obj.super_metal"),
			("Floatsam", "map.obj.flotsam"),
			("Shards", "map.obj.shards"),
			("Tombstone", "map.obj.grave"),
			("Grave", "map.obj.grave"),
			("CoinMaker", "map.obj.coin_stamper"),
			("GateClosed", "map.obj.gate"),
			("EndBossHome", "map.obj.ruins"),
			("MonsterHunterWorldDialogue", "map.obj.adventurer"),
			("Billboard", "map.obj.billboard"),
		};

		private static string SceneName(string name) {
			if (name == "Key") return Loc.T("map.obj.key");
			foreach (var (part, key) in Scene)
				if (name.IndexOf(part, StringComparison.Ordinal) >= 0) return Loc.T(key);
			return null;
		}

		/// <summary>An actor's title (the Builder), else its name (Gideon); null for none.</summary>
		private static string ActorTitle(Actor actor) {
			if (actor == null) return null;
			return Text(actor.stringTitle) ?? Text(actor.stringName);
		}

		/// <summary>The first line its talk opens with: what a sign says.</summary>
		private static string FirstLine(DialogueCollection talk) {
			var dialogues = talk != null ? talk.Dialogues : null;
			if (dialogues == null || dialogues.Length == 0 || dialogues[0] == null) return null;
			var lines = dialogues[0].dialogue;
			if (lines == null || lines.Length == 0) return null;
			string text = Text(lines[0].stringText);
			return text?.Split('\n')[0].Trim();
		}

		// What opening a road costs: "4 Wood", or free.
		// "road expansion to the north, 9 tiles, 1 Stone": which way the new road runs, how many
		// stretches long it is, and its price.
		// loc-used: map.dir.long.*
		private static string RoadLine(SuperFantasyKingdom.UI.UIArrowRoad road) {
			string cost = RoadCost(road);
			var data = RoadBuilder.Instance != null && !string.IsNullOrEmpty(road.m_RoadIdentifier) ? RoadBuilder.Instance.GetRoad(road.m_RoadIdentifier) : null;
			if (data == null || data.parts == null || data.parts.Count == 0)
				return Loc.T("map.thing.road_expansion", new { cost });
			// The stretches are in the road's own space (the world's, or a far road's local one):
			// first to last gives the way, their count the length.
			var way = data.parts[data.parts.Count - 1].Position - data.parts[0].Position;
			if (way.sqrMagnitude < 0.01f) return Loc.T("map.thing.road_expansion", new { cost });
			string dir = Loc.T("map.dir.long." + Octant(way));
			int length = data.parts.Count;
			string line = Localization.Plurals.Text("map.thing.road_expansion_to", length, new { dir, count = length, cost });
			string need = RoadNeeds(data);
			return need != null ? Loc.T("map.thing.road_needs", new { line, need }) : line;
		}

		// What the road still waits for, as the arrow's tooltip shows it: glory, the kingdom's
		// level or stars. Null when nothing.
		private static string RoadNeeds(Road road) {
			if (road.requiredStars > 0 && RaceDataManager.Instance != null && RaceDataManager.Instance.GetStars() < road.requiredStars)
				return Loc.T("map.thing.road_needs.stars", new { count = road.requiredStars });
			if (road.requiredGlory > 0 && WorldManager.Instance != null && WorldManager.Instance.GetGlory() < road.requiredGlory)
				return Loc.T("map.thing.road_needs.glory", new { count = road.requiredGlory });
			if (road.requiredKingdomLevel > 0 && RaceDataManager.Instance != null && RaceDataManager.Instance.GetKingdomLevel() < road.requiredKingdomLevel)
				return Loc.T("map.thing.road_needs.level", new { count = road.requiredKingdomLevel });
			return null;
		}

		private static readonly string[] Octants = { "e", "ne", "n", "nw", "w", "sw", "s", "se" };

		internal static string Octant(Vector2 way) {
			float angle = Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg;
			int index = Mathf.RoundToInt(angle / 45f);
			return Octants[((index % 8) + 8) % 8];
		}

		private static string RoadCost(SuperFantasyKingdom.UI.UIArrowRoad road) {
			if (RoadBuilder.Instance == null || string.IsNullOrEmpty(road.m_RoadIdentifier)) return Loc.T("kingdom.buildsel.free");
			var cost = RoadBuilder.Instance.GetCost(road.m_RoadIdentifier);
			if (cost.type == ResourceType.None || cost.amount <= 0) return Loc.T("kingdom.buildsel.free");
			string title = ResourceManager.Instance != null ? TextUtil.StripRichText(ResourceManager.Instance.GetResourcesTitle(cost.type)) : cost.type.ToString();
			return Loc.T("kingdom.buildsel.cost", new { amount = cost.amount, resource = title });
		}

		internal static string ItemName(string identifier) {
			if (string.IsNullOrEmpty(identifier) || AddressablesManager.Instance == null) return null;
			var item = AddressablesManager.Instance.GetItem(identifier);
			return item != null ? item.GetTitle() : null;
		}

		// loc-used: map.plot.*
		private static string PlotName(BuildingSize size) => Loc.T("map.plot." + size);

		// loc-used: map.thing.*
		private static string ModName(Component thing) {
			for (var type = thing.GetType(); type != null && type != typeof(MonoBehaviour); type = type.BaseType) {
				string key = "map.thing." + type.Name;
				if (Localization.LocalizationManager.TableOf(key) != null) return Loc.T(key);
			}
			LogOnce.Warning("[map] no name for " + thing.GetType().Name + " (" + thing.name + ")");
			return Loc.T("map.thing.unknown");
		}

		private static string UnitName(string identifier) {
			if (string.IsNullOrEmpty(identifier) || AddressablesManager.Instance == null) return null;
			var unit = AddressablesManager.Instance.GetUnit(identifier);
			return unit != null ? unit.GetName() : null;
		}

		/// <summary>A game text with no arguments, or null when it is empty or needs some.</summary>
		public static string Text(LocalizedString text) {
			if (text == null || text.IsEmpty) return null;
			try {
				string s = text.GetLocalizedString();
				return string.IsNullOrWhiteSpace(s) || s.Contains("{0}") ? null : s;
			} catch {
				return null; // a text that wants arguments
			}
		}
	}
}
