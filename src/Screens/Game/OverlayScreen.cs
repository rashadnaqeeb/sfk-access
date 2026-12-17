using System;
using System.Collections.Generic;
using SFKAccess.UI.Controls;
using SFKAccess.UI.Graph;
using SuperFantasyKingdom;
using SuperFantasyKingdom.UI;
using TMPro;
using UnityEngine;

namespace SFKAccess.Screens.Game {
	/// <summary>
	/// Any overlay of the run the mod has no screen of its own for: the game's one overlay frame
	/// (<see cref="OverlayManager"/>) with whatever the open overlay put in it, read top to bottom.
	/// Its name is the frame's header. Escape closes it where the game lets the player close it
	/// (the game's own Cancel); an overlay the player must answer (a tutorial page, a choice)
	/// stays.
	///
	/// An overlay with a screen of its own is named in <see cref="Specific"/>, and this screen
	/// stands aside for it.
	/// </summary>
	public sealed class OverlayScreen: ViewScreen<OverlayManager> {
		/// <summary>The overlay kinds other screens cover.</summary>
		public static readonly HashSet<Type> Specific = new HashSet<Type>();

		// A subclass (the cards page is a merchant) goes to its parent's screen too.
		private static bool IsSpecific(Type type) {
			for (; type != null; type = type.BaseType)
				if (Specific.Contains(type)) return true;
			return false;
		}

		public override string Key => "game.overlay";
		public override int Layer => Layers.Popup;

		protected override OverlayManager Locate() => OverlayManager.Instance;

		protected override bool IsShown(OverlayManager om) {
			var open = Open(om);
			return open != null && !IsSpecific(open.GetType()) && om.canvasGroup.interactable
				&& om.m_CurrentlyActive != null && om.m_CurrentlyActive.activeInHierarchy;
		}

		/// <summary>The open overlay, or null. A card shown on its own (<see cref="UIRelicDetails"/>)
		/// comes first. Most are a <see cref="UIOverlayBase"/> the manager
		/// keeps as the open one; a message box (<see cref="UIOverlayMessage"/>) is put into an
		/// empty frame without that, and the one kept may be the overlay it went over.</summary>
		public static Component Open(OverlayManager om) {
			if (om == null || om.m_CurrentlyActive == null) return null;
			// A card shown on its own (Enter on a relic in the relics list; a building's or spell's
			// card): the manager's card view, over whatever was open (OpenRelicCard and the like).
			if (om.relicDetails != null && om.relicDetails.IsActive() && om.relicDetails.gameObject.activeInHierarchy) return om.relicDetails;
			if (!om.IsOpen()) return null;
			if (om.m_CurrentlyOpen != null && om.m_CurrentlyOpen.gameObject.activeInHierarchy) return om.m_CurrentlyOpen;
			var message = om.m_CurrentlyActive.GetComponentInChildren<UIOverlayMessage>(false);
			if (message != null) return message;
			// A box the game put aside to open another over it (a unit's sheet over the hermit's
			// pick) comes back in the backup frame when that one closes, and the manager still
			// keeps the closed one as open: the overlay in the frame stands for it.
			if (om.backup != null && om.m_CurrentlyActive == om.backup.gameObject) {
				var back = om.backup.GetComponentInChildren<UIOverlayBase>(false);
				if (back != null) return back;
			}
			// The bounty board and the dungeon are put into the selection frame without the manager
			// keeping an overlay open: the page in the frame stands for it.
			var selection = om.GetOverlaySelection();
			if (selection == null || !selection.gameObject.activeInHierarchy) return null;
			foreach (Transform page in selection) {
				if (!page.gameObject.activeInHierarchy) continue;
				// A page without a script of its own ("OverlayQuest(Clone)") belongs to the frame's
				// overlay of that name (UIOverlayQuest).
				string owner = "UI" + page.name.Replace("(Clone)", "").Trim();
				foreach (var o in selection.GetComponents<UIOverlayBase>())
					if (o != null && o.GetType().Name == owner) return o;
				foreach (var c in page.GetComponents<MonoBehaviour>())
					if (c != null && !(c is UIFontSwitcher) && (c.GetType().Namespace ?? "").StartsWith("SuperFantasyKingdom", StringComparison.Ordinal)) return c;
			}
			return null;
		}

		// One overlay object serves many pages in turn (each tutorial page is the same one): a
		// new header is a new page.
		protected override object Subject(OverlayManager om) {
			var open = Open(om);
			var header = Header(open);
			return open.GetInstanceID() + "|" + (header != null ? header.text : MessageText(open));
		}

		protected override string Title(OverlayManager om) {
			var shown = ShownCard(Open(om));
			if (shown != null) return Cards.Of(shown).Name?.Invoke();
			var message = MessageText(Open(om));
			if (message != null) return message;
			var header = Header(Open(om));
			return header != null && header.gameObject.activeInHierarchy ? TextUtil.StripRichText(header.text) : null;
		}

		protected override void Build(GraphBuilder b, OverlayManager om) {
			var frame = om.m_CurrentlyActive.transform;
			var header = Header(Open(om));
			var reader = Cards.Hook(new ViewReader(b), b);
			if (header != null) reader.Skip(HeaderContainer(header));
			var message = MessageLabel(Open(om));
			if (message != null) reader.Skip(message.transform); // said as the title
			// A card shown on its own: its name is the title, its text the first line.
			var card = ShownCard(Open(om));
			if (card != null) {
				var text = Cards.Of(card);
				reader.Skip(card.transform);
				if (text.Details != null) b.Line("overlay:card", text.Details);
			}
			// A message box's accept button that shows a price: a number beside a resource's picture.
			var buy = Open(om) is UIOverlayMessage box ? box.transform.Find("Buttons/BuyButton") : null;
			var buyButton = buy != null ? buy.GetComponent<UnityEngine.UI.Button>() : null;
			var icon = buy != null ? buy.Find("Icon") : null;
			if (buyButton != null && icon != null && icon.gameObject.activeSelf)
				reader.Use(buyButton, ControlNodes.Button(buyButton, () => Price(buy)));
			// A choice laid out as a heading over lines of text (the hero's upgrades: the path, then
			// its active and passive skills): the heading names the button, the lines are its value.
			foreach (var choice in frame.GetComponentsInChildren<UnityEngine.UI.Button>(false)) {
				var heading = choice.transform.Find("Header")?.GetComponent<TMP_Text>();
				var lines = choice.transform.Find("Skills");
				if (heading == null || lines == null) continue;
				var c = choice;
				reader.Use(c, ControlNodes.Button(c, () => Cards.Text(heading)).WithValue(() => {
					var parts = new List<string>();
					foreach (var t in lines.GetComponentsInChildren<TMP_Text>(false)) {
						string line = Cards.Text(t);
						if (line != null) parts.Add(line.TrimEnd('.', ' '));
					}
					return string.Join(". ", parts);
				}, live: false));
			}
			reader.Read(frame);
		}

		protected override void Close(OverlayManager om) {
			// A tutorial page closes only by its button: Escape presses it.
			if (Open(om) is UIOverlayTutorial && TutorialManager.Instance != null) {
				TutorialManager.Instance.CloseTutorialOverlay();
				return;
			}
			if (om.CanCloseOverlay()) om.Cancel();
		}

		/// <summary>The header text of the frame an overlay sits in, found as the game finds it
		/// (<see cref="UIOverlayBase.SetHeaderText(string)"/>): up to the frame's "Panel", then
		/// its sibling HeaderContainer.</summary>
		public static TMP_Text Header(Component overlay) {
			for (var t = overlay != null ? overlay.transform : null; t != null; t = t.parent) {
				if (t.name != "Panel") continue;
				var text = t.parent != null ? t.parent.Find("HeaderContainer/Header/Text") : null;
				return text != null ? text.GetComponent<TMP_Text>() : null;
			}
			return null;
		}

		private static UICard ShownCard(Component open) =>
			open is UIRelicDetails details ? details.GetComponentInChildren<UICard>(false) : null;

		// A message box's text: its question or news, said as the screen opens.
		private static Component MessageLabel(Component open) {
			var box = open as UIOverlayMessage;
			var label = box != null ? box.transform.Find("Message") : null;
			return label != null && label.gameObject.activeInHierarchy ? (Component)label.GetComponent<TMP_Text>() ?? label.GetComponent<UnityEngine.UI.Text>() : null;
		}

		private static string MessageText(Component open) {
			var label = MessageLabel(open);
			string text = label is TMP_Text tmp ? tmp.text : label is UnityEngine.UI.Text ui ? ui.text : null;
			return string.IsNullOrWhiteSpace(text) ? null : TextUtil.StripRichText(text).Trim();
		}

		// "1 Coins": the amount, then the resource its picture shows.
		internal static string Price(Transform buy) {
			var amount = buy.Find("Amount")?.GetComponent<TMP_Text>();
			var sprite = buy.Find("Icon")?.GetComponent<UnityEngine.UI.Image>()?.sprite;
			string what = sprite != null ? Kingdom.ResourceIcons.Name(sprite) : null;
			string number = amount != null ? TextUtil.StripRichText(amount.text) : null;
			if (string.IsNullOrWhiteSpace(what)) return number;
			return Loc.T("kingdom.buildsel.cost", new { amount = number, resource = what });
		}

		private static Transform HeaderContainer(TMP_Text header) => header.transform.parent.parent;
	}
}
