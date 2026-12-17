using System.Collections.Generic;
using SFKAccess.UI;
using SFKAccess.UI.Controls;
using SFKAccess.UI.Graph;
using SuperFantasyKingdom;
using SuperFantasyKingdom.TitleScreen;
using SuperFantasyKingdom.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SFKAccess.Screens.Title {
	/// <summary>
	/// The throne room, opened by Play: pick a hero, then start. The room is one picture with its
	/// parts as buttons: the heroes' seats at the round table, and around it the throne (the
	/// kingdom's level), the treasure room (achievements), the armory, the three jail cells, the
	/// library (statistics), the portal, the challenge door, the starting relic and unit.
	///
	/// Before a hero is picked the seats are the first stop. Once one is picked the game hides
	/// the seats and shows the hero's loadout, the curse level and Play; those become the first
	/// stop. The room's other parts follow, then the kingdom's resources.
	///
	/// Most parts show a panel only on hover. The game wires those panels to its gamepad focus
	/// (Select and Deselect), so the screen reads them through <see cref="Hover"/>.
	///
	/// Escape does what the game's does: <see cref="TitleScreenHeroSelectionManager.Back"/>, which
	/// closes whatever is open in the room, then the picked hero, then the room.
	/// </summary>
	public sealed class HeroSelectScreen: ViewScreen<TitleScreenHeroSelectionManager> {
		public override string Key => "title.heroselect";
		public override int Layer => Layers.Panel;

		protected override TitleScreenHeroSelectionManager Locate() => TitleScreenHeroSelectionManager.Instance;

		protected override bool IsShown(TitleScreenHeroSelectionManager hs) => hs.m_IsOpen && !hs.m_StartedSceneTransition;

		protected override string Title(TitleScreenHeroSelectionManager hs) => Loc.T("title.heroselect.title");

		// Picking a hero and setting it down again changes the whole room.
		// The picked hero walks to its place first; only then does the game show Play and the
		// loadout, so the screen starts afresh once more when they appear.
		protected override object Subject(TitleScreenHeroSelectionManager hs) {
			if (!hs.m_IsHeroSelected) return null;
			return PlayShown(hs) ? hs.m_SelectedHero : "walking";
		}

		private static bool PlayShown(TitleScreenHeroSelectionManager hs)
			=> hs.playButton != null && hs.playButton.activeInHierarchy;

		protected override void Close(TitleScreenHeroSelectionManager hs) {
			if (!hs.Back() && TitleScreenManager.Instance != null) TitleScreenManager.Instance.Close();
		}

		protected override void Build(GraphBuilder b, TitleScreenHeroSelectionManager hs) {
			var root = hs.library.transform;
			if (!hs.m_IsHeroSelected) {
				Seats(b, hs);
				Rooms(b, hs, root);
			} else if (PlayShown(hs)) {
				Picked(b, hs, root);
			}
		}

		// ---- the seats ----

		private static void Seats(GraphBuilder b, TitleScreenHeroSelectionManager hs) {
			b.BeginStop("seats").PushContext(Loc.T("title.heroselect.heroes"), Loc.T("common.role.list"));
			foreach (var seat in hs.seats) {
				if (seat == null || !GraphBuilderControls.Shown(seat)) continue;
				var button = seat.button;
				string id = seat.GetIdentifier();
				b.Add(button, () => ControlNodes.Button(button, () => HeroName(id))
					.WithValue(() => Unlocked(id) ? null : Loc.T("title.heroselect.locked", new { cost = HeroCost(id) }))
					.WithText(() => HeroName(id), () => Hover.Read(button, () => Hover.Texts(hs.library.textHeroDescription, hs.library.textHeroStatistics))));
			}
			b.PopContext();
		}

		private static string TitleText(TitleScreenHeroSelectionManager hs) {
			var text = hs.title;
			return text != null && text.gameObject.activeInHierarchy && !string.IsNullOrWhiteSpace(text.text)
				? TextUtil.StripRichText(text.text) : Loc.T("title.heroselect.heroes");
		}

		private static Hero Hero(string id) => string.IsNullOrEmpty(id) ? null : AddressablesManager.Instance.GetHero(id);
		private static string HeroName(string id) => Hero(id)?.GetName() ?? id;
		private static int HeroCost(string id) => Hero(id)?.GetCost() ?? 0;
		private static bool Unlocked(string id) => CheatManager.CheatsEnabled || RaceDataManager.Instance.GetUnlockedHeroes().Contains(id);

		// ---- the picked hero ----

		private static void Picked(GraphBuilder b, TitleScreenHeroSelectionManager hs, Transform root) {
			b.BeginStop("hero").PushContext(HeroName(hs.m_SelectedHero), Loc.T("common.role.list"));
			Resources(b, hs);
			b.Button(hs.playButton.GetComponent<Button>());
			if (hs.upgradeButton != null) b.Button(hs.upgradeButton.GetComponent<Button>(), () => Loc.T("title.heroselect.powerups"));
			b.Button(Find<Button>(root, "HeroLoadout/Container/Title/Details"), () => Loc.T("title.heroselect.details"));

			// The curse: a level from 0 to the highest the kingdom has reached, set with two arrows.
			if (hs.curseOverlay != null && hs.curseOverlay.activeInHierarchy && hs.m_MaxCurse > 0) {
				var less = hs.curse.lessCurse;
				var more = hs.curse.moreCurse;
				b.AddItem(ControlId.Structural("hero:curse"), ControlNodes.Stepper(
					() => Loc.T("title.heroselect.curse"),
					() => Loc.T("title.heroselect.curse_value", new { level = hs.m_Curse, max = hs.m_MaxCurse }), less, more));
			}

			// The loadout: the slots for the hero's starting items.
			var slots = Find<Transform>(root, "HeroLoadout/Container/Slots");
			if (slots != null && slots.gameObject.activeInHierarchy) {
				int n = 0;
				foreach (var slot in slots.GetComponentsInChildren<Button>(false)) {
					int number = ++n;
					b.Button(slot, () => Loc.T("title.heroselect.slot", new { number, item = SlotItem(hs, slot) }));
				}
			}
			b.PopContext();
		}

		// The statistics the shelf shows on hover, one line each ("Record: 0 Glory", "Wins: 0").
		// Read at most once a second: the build runs several times a second.
		private static List<string> _stats = new List<string>();
		private static float _statsAt = -10f;
		private static List<string> Statistics(Button shelf, TitleScreenLibrary library) {
			if (UnityEngine.Time.unscaledTime - _statsAt < 1f) return _stats;
			_statsAt = UnityEngine.Time.unscaledTime;
			var lines = new List<string>();
			Hover.Read(shelf, () => {
				foreach (var text in new[] { library.textStatistics, library.textTotal })
					if (text != null && text.gameObject.activeInHierarchy)
						foreach (var paragraph in TextUtil.Paragraphs(text.text)) lines.Add(TextUtil.StripRichText(paragraph).Trim());
				return null;
			});
			_stats = lines;
			return lines;
		}

		// What a loadout slot holds: the item set there, empty, or the kingdom level that opens it.
		// loc-used: title.heroselect.slot_empty, title.heroselect.slot_locked
		private static string SlotItem(TitleScreenHeroSelectionManager hs, Button slot) {
			var loadout = hs.loadout;
			int i = loadout != null ? System.Array.FindIndex(loadout.loadoutSlots, image => image != null && image.transform.parent == slot.transform) : -1;
			if (i < 0) {
				string name = ControlLabels.TooltipName(slot);
				return string.IsNullOrWhiteSpace(name) ? Loc.T("title.heroselect.slot_empty") : name;
			}
			if (i >= loadout.GetLoadoutSlotsAmount())
				return Loc.T("title.heroselect.slot_locked", new { level = loadout.GetRequiredKingdomLevel(i + 1) });
			string key = loadout.m_Loadout[i];
			var item = string.IsNullOrEmpty(key) ? null : AddressablesManager.Instance.GetItem(key);
			return item != null ? item.GetTitle() : Loc.T("title.heroselect.slot_empty");
		}

		// ---- the room ----

		private static void Rooms(GraphBuilder b, TitleScreenHeroSelectionManager hs, Transform root) {
			var library = hs.library;
			b.BeginStop("rooms").PushContext(Loc.T("title.heroselect.rooms"), Loc.T("common.role.list"));
			Resources(b, hs);

			var throne = Find<Button>(root, "ThroneRoom/Button.1");
			b.Add(throne, () => GraphNodes.Text(() => Hover.Read(throne, () => Hover.Texts(library.textKingdomLevel)) ?? Loc.T("title.heroselect.kingdom_level"))
				.WithText(() => Loc.T("title.heroselect.kingdom_level"), () => Hover.Read(throne,
					() => Hover.Texts(library.textKingdomLevel, library.textKingdomExperience, library.textKingdomStartWith, library.textUnlocks))));

			b.Button(Find<Button>(root, "TreasureRoom/Button.1"), () => Loc.T("title.heroselect.achievements"));

			var armory = Find<Button>(root, "Armory/Button.2");
			b.Add(armory, () => ControlNodes.Button(armory, () => Loc.T("title.heroselect.armory"))
				.WithValue(() => Hover.Read(armory, () => Hover.Texts(library.armoryAmount)))
				.WithText(() => Loc.T("title.heroselect.armory"), () => Hover.Read(armory, () => Hover.Texts(library.armoryAmount, library.textRarities))));

			for (int i = 1; i <= 3; i++) {
				int cell = i;
				b.Button(Find<Button>(root, "JailRoom/Jail" + cell + "Button"), () => Loc.T("title.heroselect.jail", new { cell, prisoner = Prisoner(cell) }));
			}

			if (hs.portal != null && GraphBuilderControls.Shown(hs.portal)) {
				b.Button(hs.portal.GetComponent<Button>(), () => Loc.T("title.heroselect.portal"))
					.WithValue(() => Loc.T("title.heroselect.boosters", new { count = hs.portal.textBoosters.text }));
			}

			b.Button(Find<Button>(root, "Challenge/Button"), () => Loc.T("title.heroselect.challenges"));
			// The starting relic and unit: what is picked, paid for from the kingdom's coins.
			var relic = Find<Button>(root, "StarterItem/Image");
			if (relic != null) b.Button(relic, () => Loc.T("title.heroselect.starting_relic"))
				.WithValue(() => Picked(AddressablesManager.Instance.GetRelic(hs.m_StartingRelic ?? "")?.GetTitle()));
			var unit = Find<Button>(root, "StarterUnit/Image");
			if (unit != null) b.Button(unit, () => Loc.T("title.heroselect.starting_unit"))
				.WithValue(() => Picked(string.IsNullOrEmpty(hs.m_StartingUnit) ? null : AddressablesManager.Instance.GetUnit(hs.m_StartingUnit)?.GetName()));

			// The library's shelf: the kingdom's statistics, a group with one line each.
			var shelf = Find<Button>(root, "Library/Button");
			if (shelf != null && GraphBuilderControls.Shown(shelf)) {
				var group = ControlNodes.Id(shelf);
				b.BeginGroup(group, GraphNodes.Group(() => Loc.T("title.heroselect.statistics")));
				if (b.IsExpanded(group)) {
					var lines = Statistics(shelf, library);
					for (int i = 0; i < lines.Count; i++) {
						int line = i;
						b.AddItem(ControlId.Structural("stats:" + line), GraphNodes.Text(() => {
							var now = Statistics(shelf, library);
							return line < now.Count ? now[line] : null;
						}));
					}
				}
				b.EndGroup();
			}
			b.PopContext();
		}

		private static string Picked(string name) => string.IsNullOrWhiteSpace(name) ? Loc.T("common.catalog.none") : TextUtil.StripRichText(name);

		private static string Prisoner(int cell) {
			string id = cell == 1 ? RaceDataManager.Instance.GetJail1() : cell == 2 ? RaceDataManager.Instance.GetJail2() : RaceDataManager.Instance.GetJail3();
			// No cell at all until it is repaired, free, once the kingdom reaches its level.
			// loc-used: title.heroselect.jail_ruined
			if (string.IsNullOrEmpty(id)) return Loc.T("title.heroselect.jail_ruined", new { level = cell * 10 });
			if (id == "empty") return Loc.T("title.heroselect.jail_empty");
			var unit = AddressablesManager.Instance.GetUnit(id);
			return unit != null ? unit.GetName() : id;
		}

		// ---- resources ----

		// The kingdom's coins, faith, shards and super metal along the top: each a picture and a
		// number, with no name the game would give on hover. Named by their icons.
		// The kingdom's resources: a group, closed until Right opens it, at the top of the stop.
		private static void Resources(GraphBuilder b, TitleScreenHeroSelectionManager hs) {
			var group = ControlId.Structural("hero:resources");
			b.BeginGroup(group, GraphNodes.Group(() => Loc.T("title.heroselect.resources")));
			Resource(b, hs.coins, "ResourceCoins");
			Resource(b, hs.faith, "ResourceFaith");
			Resource(b, hs.shards, "IconShards");
			Resource(b, hs.superMetal, "ResourceSuperMetal");
			b.EndGroup();
		}

		private static void Resource(GraphBuilder b, Text amount, string icon) {
			if (amount == null) return;
			b.Line(amount, () => Loc.T("hud.resource", new { name = TextUtil.IconName(icon) ?? icon, amount = amount.text }));
		}

		private static T Find<T>(Transform root, string path) where T : Component {
			var t = root.Find(path);
			return t != null ? t.GetComponent<T>() : null;
		}
	}
}
