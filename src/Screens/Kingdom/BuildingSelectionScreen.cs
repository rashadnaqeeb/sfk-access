using System.Collections.Generic;
using SFKAccess.Screens.Game;
using SFKAccess.UI;
using SFKAccess.UI.Controls;
using SFKAccess.UI.Graph;
using SuperFantasyKingdom;
using SuperFantasyKingdom.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SFKAccess.Screens.Kingdom {
	/// <summary>
	/// What to build on a plot (<see cref="UIOverlayBuildingSelection"/>), opened by Enter on an
	/// empty plot or spot. Town plots sort their buildings into four pages (basic, industrial,
	/// special, military); outposts and evolution spots have one list and a line about it.
	///
	/// Two Tab stops: the pages, which turn as the focus lands on them, and the buildings of the
	/// page shown. A building reads its name, cost, what it does and the taxes it collects; one
	/// the kingdom cannot afford or has not unlocked yet says so. Enter builds.
	/// </summary>
	public sealed class BuildingSelectionScreen : OverlayView<UIOverlayBuildingSelection> {
		public override string Key => "kingdom.buildingselection";
		public override int Layer => Layers.Popup + 1;

		internal static void Register() => OverlayScreen.Specific.Add(typeof(UIOverlayBuildingSelection));

		protected override bool IsShown(UIOverlayBuildingSelection s) {
			var om = OverlayManager.Instance;
			// The overlays share one object: shown only while the manager holds this one open.
			return s.gameObject.activeInHierarchy && om != null && om.canvasGroup.interactable && OverlayScreen.Open(om) == s;
		}

		// The header names the page shown; the screen is the same through every page.
		protected override object Subject(UIOverlayBuildingSelection s) => s;

		protected override string Title(UIOverlayBuildingSelection s) {
			var header = OverlayScreen.Header(s);
			return header != null ? TextUtil.StripRichText(header.text) : null;
		}

		protected override void Build(GraphBuilder b, UIOverlayBuildingSelection s) {
			var description = s.outpostDescription;
			if (description != null && description.gameObject.activeInHierarchy && !string.IsNullOrWhiteSpace(description.text)) {
				b.BeginStop("about");
				b.AddItem(ControlId.Structural("buildsel:about"), GraphNodes.Text(() => TextUtil.StripRichText(description.text)));
			}

			var tabs = TabButtons(s);
			if (tabs.Count > 1) {
				b.BeginStop("pages").PushContext(Loc.T("kingdom.buildsel.pages"), Loc.T("common.role.list"));
				for (int i = 0; i < tabs.Count; i++) {
					var tab = tabs[i];
					int page = i + 1;
					b.Tab(tab, () => !tab.interactable, () => PageName(s, page));
				}
				b.PopContext();
			}

			b.BeginStop("buildings");
			var content = ShownPage(s);
			if (content == null) return;
			int count = 0;
			foreach (Transform child in content) {
				if (!child.gameObject.activeInHierarchy) continue;
				var button = child.GetComponent<Button>();
				if (button == null) continue;
				Choice(b, button);
				if (count == 0) b.SetStart(ControlNodes.Id(button)); // the buildings, not the pages
				count++;
			}
			if (count == 0)
				b.AddItem(ControlId.Structural("buildsel:none"), GraphNodes.Text(() => Loc.T("kingdom.buildsel.none")));
		}

		// The page buttons along the top, in the game's order (Tab1 to Tab4); none while the
		// game hides them (an outpost's one list).
		private static List<Button> TabButtons(UIOverlayBuildingSelection s) {
			var list = new List<Button>();
			var row = s.transform.Find("TabsContainer");
			if (row == null || !row.gameObject.activeInHierarchy) return list;
			var tabs = row.Find("Tabs");
			if (tabs == null) return list;
			for (int i = 1; i <= tabs.childCount; i++) {
				var tab = tabs.Find("Tab" + i);
				var button = tab != null ? tab.GetComponent<Button>() : null;
				if (button != null && tab.gameObject.activeInHierarchy) list.Add(button);
			}
			return list;
		}

		// The page's name as its header says it when shown.
		private static string PageName(UIOverlayBuildingSelection s, int page) {
			switch (page) {
				case 1: return ThingName(s.stringBasicBuildings);
				case 2: return ThingName(s.stringIndustrialBuildings);
				case 3: return ThingName(s.stringSpecialBuildings);
				case 4: return ThingName(s.stringMilitaryBuildings);
			}
			return null;
		}

		private static string ThingName(UnityEngine.Localization.LocalizedString text) => Map.ThingNames.Text(text);

		private static Transform ShownPage(UIOverlayBuildingSelection s) {
			for (int i = 1; i <= 4; i++) {
				var page = s.transform.Find("Tab" + i);
				if (page != null && page.gameObject.activeInHierarchy) return page.Find("ScrollArea/Viewport/Content");
			}
			return null;
		}

		private static void Choice(GraphBuilder b, Button button) {
			b.Add(button, () => ControlNodes.Button(button, () => Name(button))
				.WithValue(() => Join(Cost(button), Why(button)))
				.WithText(() => Name(button), () => Details(button)));
		}

		private static string Join(string a, string b) =>
			string.IsNullOrWhiteSpace(a) ? b : string.IsNullOrWhiteSpace(b) ? a : a + ", " + b;

		/// <summary>Why a choice cannot be taken: the resources short ("you have 4 Wood"),
		/// or, with every cost met, the kingdom level it waits for. Null when it can.</summary>
		internal static string Why(Button button) {
			if (button == null || button.interactable) return null;
			var resources = ResourceManager.Instance;
			var cost = button.transform.Find("Cost");
			if (resources == null || cost == null) return null;
			var parts = new List<string>();
			foreach (Transform comp in cost) {
				if (!comp.gameObject.activeInHierarchy) continue;
				var sprite = comp.Find("Icon")?.GetComponent<Image>()?.sprite;
				var type = sprite != null ? ResourceIcons.TypeOf(sprite) : null;
				string text = comp.Find("Amount")?.GetComponent<Text>()?.text;
				if (type == null || !int.TryParse(TextUtil.StripRichText(text ?? "").Trim(), out int need)) continue;
				int have = resources.GetResourceAvailableAmount(type.Value);
				if (have < need) parts.Add(Loc.T("kingdom.buildsel.short", new { resource = ResourceIcons.Title(type.Value), have }));
			}
			return parts.Count > 0 ? string.Join(", ", parts) : Loc.T("kingdom.buildsel.level");
		}

		// The name, without the picture of the taxes it collects.
		internal static string Name(Button button) {
			var name = Label(button.transform, "TextName");
			return name != null ? TextUtil.StripRichText(TextUtil.WithoutSprites(name.text)).Trim() : null;
		}

		// "3 Coins, 2 Wood": each cost the button shows, by its picture.
		internal static string Cost(Button button) {
			var cost = button.transform.Find("Cost");
			var parts = new List<string>();
			if (cost != null)
				foreach (Transform comp in cost) {
					if (!comp.gameObject.activeInHierarchy) continue;
					var amount = comp.Find("Amount");
					var icon = comp.Find("Icon");
					string number = amount != null ? TextUtil.StripRichText(amount.GetComponent<Text>()?.text ?? "") : "";
					var sprite = icon != null ? icon.GetComponent<Image>()?.sprite : null;
					string what = sprite != null ? TextUtil.IconName(sprite.name) ?? sprite.name : "";
					if (number.Length > 0) parts.Add(Loc.T("kingdom.buildsel.cost", new { amount = number, resource = what }));
				}
			// A counter on the picture: how many more of this kind the kingdom may build.
			var left = button.transform.Find("Amount");
			if (left != null && left.gameObject.activeInHierarchy) {
				var text = left.Find("Text")?.GetComponent<Text>();
				if (text != null && !string.IsNullOrWhiteSpace(text.text)) parts.Add(Loc.T("kingdom.buildsel.left", new { count = text.text }));
			}
			return parts.Count == 0 ? Loc.T("kingdom.buildsel.free") : string.Join(", ", parts);
		}

		// What it does (or the kingdom level it waits for), then the taxes it collects.
		internal static string Details(Button button) {
			var parts = new List<string>();
			var description = Label(button.transform, "TextDescription");
			if (description != null && !string.IsNullOrWhiteSpace(description.text)) parts.Add(TextUtil.StripRichText(description.text));
			string taxes = Taxes(button);
			if (taxes != null) parts.Add(Loc.T("kingdom.buildsel.taxes", new { resource = taxes }));
			return parts.Count == 0 ? null : string.Join("\n", parts);
		}

		// The picture after the name: the resource its taxes are paid in.
		private static string Taxes(Button button) {
			var name = Label(button.transform, "TextName");
			if (name == null) return null;
			string icon = null;
			foreach (string sprite in TextUtil.IconsIn(name.text)) { icon = sprite; break; }
			return icon != null ? TextUtil.IconName(icon) ?? icon : null;
		}

		private static TMP_Text Label(Transform under, string name) {
			var t = under.Find(name);
			return t != null && t.gameObject.activeInHierarchy ? t.GetComponent<TMP_Text>() : null;
		}

		protected override void Close(UIOverlayBuildingSelection s) {
			var om = OverlayManager.Instance;
			if (om != null && om.CanCloseOverlay()) om.Cancel();
		}
	}
}
