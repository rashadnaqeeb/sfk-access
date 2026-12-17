using System.Collections.Generic;
using System.Linq;
using SFKAccess.UI;
using SFKAccess.UI.Controls;
using SFKAccess.UI.Graph;
using SuperFantasyKingdom;
using SuperFantasyKingdom.UI;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UI;

namespace SFKAccess.Screens.Game {
	/// <summary>
	/// A unit's sheet: the dwelling where a unit is recruited (<see cref="UIUnitDwelling"/>) and a
	/// unit's full details (<see cref="UIUnitDetails"/>, Space on a unit). Both lay the same parts
	/// out a little differently: the name and level, the stats as an icon beside a number, the
	/// traits as icons in a bar, the abilities with their numbers as icons, and the recruit or
	/// upgrade button with its cost. Each part reads as one line here, its icons as words.
	/// </summary>
	public sealed class UnitSheetScreen: ViewScreen<MonoBehaviour> {
		public override string Key => "game.unit_sheet";
		public override int Layer => Layers.Popup + 1;

		internal static void Register() {
			OverlayScreen.Specific.Add(typeof(UIOverlayUnitDwelling));
			OverlayScreen.Specific.Add(typeof(UIOverlayUnitDetails));
		}

		// The overlay keeps one sheet at a time; a sheet it replaced lingers until the frame ends.
		protected override MonoBehaviour Locate() {
			var catalog = CatalogDetails();
			if (catalog != null) return catalog;
			var open = OverlayScreen.Open(OverlayManager.Instance);
			if (!(open is UIOverlayUnitDwelling) && !(open is UIOverlayUnitDetails)) return null;
			MonoBehaviour found = null;
			foreach (Transform child in open.transform) {
				if (!child.gameObject.activeInHierarchy) continue;
				var sheet = (MonoBehaviour)child.GetComponent<UIUnitDwelling>() ?? child.GetComponent<UIUnitDetails>();
				if (sheet != null) found = sheet;
			}
			return found;
		}

		// The book of pages shows a unit's or hero's details too (the throne room's hero details,
		// a unit's page, the tavern's promotion): one sheet in a container of its own.
		private static UIUnitDetails CatalogDetails() {
			var c = UICatalogManager.Instance;
			if (c == null || !c.IsUnitDetailsOpen() || c.unitDetailsContainer == null) return null;
			UIUnitDetails found = null;
			foreach (Transform child in c.unitDetailsContainer) {
				var sheet = child.GetComponent<UIUnitDetails>();
				if (sheet != null && child.gameObject.activeInHierarchy) found = sheet;
			}
			return found;
		}

		private static bool InCatalog(MonoBehaviour v) {
			var c = UICatalogManager.Instance;
			return c != null && c.unitDetailsContainer != null && v.transform.parent == c.unitDetailsContainer;
		}

		// The sheet is found afresh each time: the game makes a new one for each unit it shows.
		protected override MonoBehaviour Resolve() => Locate();

		protected override bool IsShown(MonoBehaviour v) {
			if (v == null || !v.gameObject.activeInHierarchy) return false;
			if (InCatalog(v)) return UICatalogManager.Instance.IsUnitDetailsOpen();
			var om = OverlayManager.Instance;
			return om != null && om.canvasGroup.interactable;
		}

		protected override object Subject(MonoBehaviour v) => v;

		protected override string Title(MonoBehaviour v) {
			// The details have no header of their own: the frame's may still hold an earlier page's.
			if (v is UIUnitDetails) return Name(v);
			var header = OverlayScreen.Header(v);
			string title = header != null ? TextUtil.StripRichText(header.text) : null;
			return string.IsNullOrWhiteSpace(title) ? Name(v) : title;
		}

		protected override void Close(MonoBehaviour v) {
			if (InCatalog(v)) {
				var powerUps = SuperFantasyKingdom.TitleScreen.TitleScreenHeroPowerUps.Instance;
				if (powerUps != null && powerUps.IsOpen()) powerUps.Close();
				else UICatalogManager.Instance.Close();
				return;
			}
			var om = OverlayManager.Instance;
			if (om != null && om.CanCloseOverlay()) om.Cancel();
		}

		protected override void Build(GraphBuilder b, MonoBehaviour v) {
			var panel = v.transform.Find("Panel");
			if (panel == null) return;
			b.BeginStop("sheet");
			var intro = panel.Find("Name.1")?.GetComponent<TMP_Text>();
			if (intro != null) b.Text(intro);
			b.Line("sheet:name", () => NameLine(v, panel));

			foreach (var stats in new[] { panel.Find("Top/Stats"), panel.Find("Sidebar/Stats"), panel.Find("Sidebar/Damage") }) {
				if (stats == null) continue;
				foreach (Transform stat in stats) {
					var row = stat;
					b.Line(row, () => StatLine(row));
				}
			}

			var bar = panel.Find("Top/Bar");
			if (bar != null) b.Line(bar, () => BarLine(v, bar));
			b.Line("sheet:items", () => ItemsLine(v));

			var abilities = panel.Find("Content/Abilities");
			if (abilities != null) {
				foreach (Transform ability in abilities) {
					var row = ability;
					b.Line(row, () => AbilityLine(v, row));
				}
			}

			var details = panel.Find("Top/Title/Details")?.GetComponent<Button>();
			if (details != null)
				b.Add(details, () => ControlNodes.Button(details, () => Str(v, "stringDetails") ?? Loc.T("kingdom.unit.details")));

			var container = panel.Find("Content/ButtonContainer") ?? panel.Find("Sidebar/ButtonContainer");
			var buy = container != null ? container.Find("Button")?.GetComponent<Button>() : null;
			if (buy != null) {
				b.Add(buy, () => ControlNodes.Button(buy, () => BuyLabel(container, buy)));
				if (buy.interactable) b.SetStart(ControlNodes.Id(buy));
			}
			// "Full": no room left for another unit, said under the button.
			var full = container != null ? container.Find("ButtonLabel")?.GetComponent<TMP_Text>() : null;
			if (full != null) b.Text(full);
		}

		private static UnitBase Unit(MonoBehaviour v) => v is UIUnitDwelling d ? d.m_Unit : v is UIUnitDetails u ? u.m_Unit : null;

		private static string Name(MonoBehaviour v) {
			var unit = Unit(v);
			return unit != null ? TextUtil.StripRichText(unit.GetName()) : null;
		}

		// "Swordsman, level 2, rank 1, experience 3 of 5"
		private static string NameLine(MonoBehaviour v, Transform panel) {
			var parts = new List<string>();
			var name = panel.Find("Top/Title/Name")?.GetComponent<TMP_Text>();
			parts.Add(name != null ? TextUtil.StripRichText(name.text) : Name(v));
			var unit = Unit(v);
			var level = v is UIUnitDetails details ? details.textLevel : null;
			if (level != null && level.gameObject.activeInHierarchy) parts.Add(TextUtil.StripRichText(level.text));
			var rank = v is UIUnitDetails r ? r.rank : v is UIUnitDwelling dw ? dw.rank : null;
			if (rank != null && rank.gameObject.activeInHierarchy && unit != null) parts.Add(Loc.T("kingdom.unit.rank", new { rank = unit.GetRank() }));
			var xp = v is UIUnitDetails x ? x.textExperience : null;
			if (xp != null && xp.gameObject.activeInHierarchy && !string.IsNullOrWhiteSpace(xp.text)) {
				string[] pair = xp.text.Split('/');
				parts.Add(pair.Length == 2
					? Loc.T("kingdom.unit.experience", new { have = pair[0].Trim(), need = pair[1].Trim() })
					: Loc.T("kingdom.unit.experience_max", new { text = TextUtil.StripRichText(xp.text) }));
			}
			if (unit != null && unit.Exists() && unit.IsDead()) parts.Add(Loc.T("kingdom.unit.dead"));
			parts.RemoveAll(string.IsNullOrWhiteSpace);
			return string.Join(", ", parts);
		}

		// "Power 3": the label (a word, or an icon read as one) then the number.
		private static string StatLine(Transform stat) {
			string label = Read(stat.Find("Text"));
			string amount = Read(stat.Find("Amount"));
			if (string.IsNullOrWhiteSpace(amount)) return null;
			return string.IsNullOrWhiteSpace(label) ? amount : label + " " + amount;
		}

		// "Kingdom Human, Class Melee, Movement Infantry, Role Tank, Weakness Toxic, cannot stand on a tower"
		private static string BarLine(MonoBehaviour v, Transform bar) {
			var parts = new List<string>();
			var unit = Unit(v);
			foreach (Transform trait in bar) {
				if (!trait.gameObject.activeInHierarchy) continue;
				if (trait.name == "Tower" && unit != null) {
					string tower = Str(v, unit.IsPossibleLocation(GridButtonType.Tower) ? "stringTowerYes" : "stringTowerNo");
					if (!string.IsNullOrWhiteSpace(tower)) { parts.Add(tower); continue; }
				}
				string text = Read(trait.Find("Name"));
				if (string.IsNullOrWhiteSpace(text)) continue;
				parts.Add(text.TrimStart('|', ' '));
			}
			return string.Join(", ", parts);
		}

		private static string ItemsLine(MonoBehaviour v) {
			var unit = Unit(v);
			if (!(v is UIUnitDetails) || unit == null || !unit.Exists() || !unit.CanEquipItem()) return null;
			var names = new List<string>();
			foreach (string id in unit.GetItems().Take(3)) names.Add(ItemTitle(id));
			if (unit.HasTargetingItem()) names.Add(ItemTitle(unit.GetTargetingItem()));
			names.RemoveAll(string.IsNullOrWhiteSpace);
			return names.Count == 0 ? Loc.T("kingdom.unit.no_items") : Loc.T("kingdom.unit.items", new { items = string.Join(", ", names) });
		}

		private static string ItemTitle(string id) {
			var item = AddressablesManager.Instance != null ? AddressablesManager.Instance.GetItem(id) : null;
			return item != null ? TextUtil.StripRichText(item.GetTitle()) : null;
		}

		// "Active: Strikes all targets in a very small area. Physical. Damage multiplier 2x, Cooldown
		// 2.50s, Range 5-18m, Furthest. Rank 1: ..."
		private static string AbilityLine(MonoBehaviour v, Transform ability) {
			var parts = new List<string>();
			string title = Read(ability.Find("Header/Left/Title"));
			string description = Read(ability.Find("Description"));
			parts.Add(string.IsNullOrWhiteSpace(title) ? description : Loc.T("kingdom.unit.ability", new { title, text = description }));
			var kinds = new List<string>();
			foreach (string part in new[] { "Header/Left/DamageType/Icon", "Header/Left/DamageElement/Icon" }) {
				var icon = ability.Find(part);
				if (icon == null || !icon.gameObject.activeInHierarchy) continue;
				var sprite = icon.GetComponent<Image>()?.sprite;
				string word = sprite != null ? TextUtil.IconName(sprite.name) : null;
				if (!string.IsNullOrWhiteSpace(word)) kinds.Add(word);
			}
			if (kinds.Count > 0) parts.Add(string.Join(", ", kinds));
			var stats = ability.Find("Header/Stats");
			if (stats != null && stats.gameObject.activeInHierarchy) {
				var numbers = new List<string>();
				foreach (Transform stat in stats) {
					if (!stat.gameObject.activeInHierarchy) continue;
					if (stat.name == "Targeting") {
						string mode = Read(stat.Find("Text"));
						if (!string.IsNullOrWhiteSpace(mode)) numbers.Add(Loc.T("kingdom.unit.targeting", new { mode }));
						continue;
					}
					if (stat.name == "GridVisualizer") continue;
					string amount = Read(stat.Find("Amount"));
					if (string.IsNullOrWhiteSpace(amount)) continue;
					string label = StatName(v, stat.name, amount);
					numbers.Add(label != null ? label + " " + amount : amount);
				}
				if (numbers.Count > 0) parts.Add(string.Join(", ", numbers));
			}
			var ranks = ability.Find("Ranks");
			if (ranks != null && ranks.gameObject.activeInHierarchy) {
				var lines = new List<string>();
				bool anyKnown = false;
				int n = 0;
				foreach (string name in new[] { "One", "Two", "Three" }) {
					n++;
					var rank = ranks.Find(name);
					if (rank == null || !rank.gameObject.activeInHierarchy) continue;
					string text = Read(rank.Find("Description"));
					if (string.IsNullOrWhiteSpace(text)) continue;
					if (text.Trim('?', ' ').Length == 0) text = Loc.T("kingdom.unit.rank_unknown");
					else anyKnown = true;
					var mark = rank.Find("Image")?.GetComponent<Image>();
					var yes = v is UIUnitDetails d ? d.spriteYes : null;
					bool reached = mark != null && yes != null && mark.sprite == yes;
					if (reached) anyKnown = true;
					lines.Add(Loc.T(reached ? "kingdom.unit.rank_reached" : "kingdom.unit.rank_line", new { rank = n, text }));
				}
				// Nothing found yet: one word for all three.
				if (anyKnown) parts.AddRange(lines);
				else if (lines.Count > 0) parts.Add(Loc.T("kingdom.unit.ranks_unknown"));
			}
			parts.RemoveAll(string.IsNullOrWhiteSpace);
			return string.Join(". ", parts.Select(p => p.TrimEnd('.', ' ')));
		}

		// The words the game's tooltips give these numbers.
		private static string StatName(MonoBehaviour v, string stat, string amount) {
			switch (stat) {
				// The game's own words for this one are a sentence: the icon's word instead.
				case "Attack": return TextUtil.IconName("IconAttack");
				case "Cooldown": return Str(v, "stringCooldown");
				case "Range": return Str(v, "stringRange");
				case "Duration": return Str(v, "stringDuration");
				case "Area": return Str(v, "stringArea");
				case "Speed": return Str(v, "stringSpeed");
				case "MaxHits": return Str(v, "stringPierce");
				case "Amount": return Str(v, "stringAmount");
				default: return null;
			}
		}

		// "Recruit, 4 Coins": the cost as the button draws it, by its pictures.
		private static string BuyLabel(Transform container, Button buy) {
			string label = Read(container.Find("Header/ButtonLabel"));
			string cost = Kingdom.BuildingSelectionScreen.Cost(buy);
			return string.Join(", ", new[] { label, cost }.Where(s => !string.IsNullOrWhiteSpace(s)));
		}

		private static string Read(Transform t) {
			if (t == null || !t.gameObject.activeInHierarchy) return null;
			var parts = new List<string>();
			foreach (var tmp in t.GetComponentsInChildren<TMP_Text>(false)) parts.Add(tmp.text);
			foreach (var ui in t.GetComponentsInChildren<Text>(false)) parts.Add(ui.text);
			string text = TextUtil.StripRichText(string.Join(" ", parts.Where(p => !string.IsNullOrWhiteSpace(p))));
			return string.IsNullOrWhiteSpace(text) ? null : text.Trim();
		}

		private static string Str(MonoBehaviour v, string field) {
			try {
				var s = HarmonyLib.Traverse.Create(v).Field(field).GetValue<LocalizedString>();
				if (s == null) return null;
				string text = TextUtil.StripRichText(s.GetLocalizedString());
				return string.IsNullOrWhiteSpace(text) ? null : text;
			} catch {
				return null;
			}
		}
	}
}
