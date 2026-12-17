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

namespace SFKAccess.Screens.Common {
	/// <summary>
	/// The game's book of pages (<see cref="UICatalogManager"/>): Unlocks with its pages of
	/// achievements, heroes, units, relics, items and bosses, and the pickers the title's castle
	/// opens in it (the jail, the armory, the starting relic and unit, power-ups).
	///
	/// A page is its rules text and a grid of picture buttons. The game shows an entry's title and
	/// description only while it is hovered; the screen asks the page for them by the entry's key
	/// instead (<see cref="HandlerKey"/>), so every entry is named at once. Enter presses the
	/// entry as a click does (in a picker that picks it), Space reads its description. The page
	/// buttons turn to the previous and next page.
	///
	/// Escape goes back as the game's own Escape does there.
	/// </summary>
	public sealed class CatalogScreen: ViewScreen<UICatalogManager> {
		public override string Key => "common.catalog";
		public override int Layer => Layers.Popup + 30;

		protected override UICatalogManager Locate() => UICatalogManager.Instance;

		protected override bool IsShown(UICatalogManager c) =>
			c.m_ActiveCatalog != null && c.grid != null && c.grid.gameObject.activeInHierarchy && !c.IsUnitDetailsOpen();

		protected override object Subject(UICatalogManager c) => c.m_ActiveCatalog;

		protected override string Title(UICatalogManager c) => TextUtil.StripRichText(c.catalogTitle.text);

		protected override void Build(GraphBuilder b, UICatalogManager c) {
			var page = c.m_ActiveCatalog;
			b.AddItem(ControlId.Structural("catalog:rules"), GraphNodes.Text(() => TextUtil.StripRichText(page.GetDescription())));
			foreach (Transform entry in c.grid) {
				if (!entry.gameObject.activeInHierarchy) continue;
				var button = entry.GetComponent<Button>();
				if (button == null) continue;
				Entry(b, page, button);
			}
			Page(b, c.prev, "common.catalog.prev");
			Page(b, c.next, "common.catalog.next");
		}

		private static void Entry(GraphBuilder b, UICatalog page, Button button) {
			b.Add(button, () => ControlNodes.Button(button, () => Name(page, button))
				.WithValue(() => Spoken.Join(Stock(page, button), Shown(button)))
				.WithText(() => Name(page, button), () => Description(page, button)));
		}

		// The entry's title, from the page by its key. An entry with no key (the "none" choice of a
		// picker) is named by what it shows, or its tooltip.
		private static string Name(UICatalog page, Button button) {
			string key = HandlerKey.Of(button);
			string title = key != null ? page.GetTitle(key) : null;
			if (!string.IsNullOrWhiteSpace(title)) return TextUtil.StripRichText(title);
			string label = ControlLabels.Of(button);
			return !string.IsNullOrWhiteSpace(label) ? label : Loc.T("common.catalog.none");
		}

		private static string Description(UICatalog page, Button button) {
			string key = HandlerKey.Of(button);
			if (key == null) return null;
			string text = page.GetDescription(key);
			// An achievement ends in a tick or a cross and then the words "Unlocked" or "Not
			// unlocked": the words say it, the mark is left out. (A unit's lines keep theirs: there
			// the mark is the only yes or no.)
			if (page is SuperFantasyKingdom.UI.UICatalogAchievements && text != null)
				text = text.Replace("<sprite name=IconYes>", "").Replace("<sprite name=IconBanish>", "");
			// An item is its kingdom, a blank line, then what it does: keep them apart.
			if (page is UICatalogItems && text != null) text = text.Replace("\n \n", ". ");
			return TextUtil.StripRichText(text);
		}

		// What the entry itself shows in words: a cost, a count.
		private static string Shown(Button button) {
			var parts = new List<string>();
			foreach (var text in button.GetComponentsInChildren<TMP_Text>(false)) {
				string s = TextUtil.StripRichText(text.text);
				if (!string.IsNullOrWhiteSpace(s)) parts.Add(s);
			}
			return parts.Count == 0 ? null : string.Join(", ", parts);
		}

		// An armory entry: how many are in stock and free to equip, or that none is owned yet (the
		// count is a plain picture text the general reading leaves out).
		// loc-used: common.catalog.stock, common.catalog.unowned
		private static string Stock(UICatalog page, Button button) {
			if (!(page is UICatalogArmory)) return null;
			string key = HandlerKey.Of(button);
			if (key == null) return null;
			int owned = PermanentDataManager.Instance.GetAmountInArmory(key);
			if (owned <= 0) return Loc.T("common.catalog.unowned");
			int free = owned - TitleScreenHeroSelectionManager.Instance.GetSelectedItemsAmount(key);
			return Localization.Plurals.Text("common.catalog.stock", free, new { count = free });
		}

		// The page arrows are pictures with no name.
		// loc-used: common.catalog.prev, common.catalog.next
		private static void Page(GraphBuilder b, GameObject arrow, string label) {
			if (arrow == null || !arrow.activeInHierarchy) return;
			var button = arrow.GetComponentInChildren<Button>();
			if (button != null) b.Add(button, () => ControlNodes.Button(button, () => Loc.T(label)));
		}

		protected override void Close(UICatalogManager c) {
			if (TitleScreenManager.Instance != null) {
				var heroes = TitleScreenHeroSelectionManager.Instance;
				if (heroes != null && heroes.Back()) return;
				TitleScreenManager.Instance.Close();
			} else if (PauseMenuManger.Instance != null) {
				PauseMenuManger.Instance.Close();
			}
		}
	}
}
