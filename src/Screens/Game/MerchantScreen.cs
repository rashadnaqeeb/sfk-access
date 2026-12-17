using System.Collections.Generic;
using SFKAccess.UI;
using SFKAccess.UI.Controls;
using SFKAccess.UI.Graph;
using SuperFantasyKingdom;
using SuperFantasyKingdom.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SFKAccess.Screens.Game {
	/// <summary>
	/// The merchant window (<see cref="UIOverlayMerchant"/>): every shop, guild, guest's offer,
	/// chest and choice of cards. The cards stand in a row with, under each, a buy button that
	/// shows its price as a number beside a resource's picture; a card with no price is clicked
	/// itself. Each offer is one item here: the card's name, its price (or why it cannot be
	/// bought) and what the card shows, its text on Space, and Enter buys it. The window's own
	/// buttons (reroll, minimize, leave) follow.
	/// </summary>
	public sealed class MerchantScreen: OverlayView<UIOverlayMerchant> {
		public override string Key => "game.merchant";
		public override int Layer => Layers.Popup + 1;

		internal static void Register() => OverlayScreen.Specific.Add(typeof(UIOverlayMerchant));

		protected override bool IsShown(UIOverlayMerchant m) {
			var om = OverlayManager.Instance;
			return m.gameObject.activeInHierarchy && om != null && om.canvasGroup.interactable && OverlayScreen.Open(om) == m
				&& !Picked(m);
		}

		// After a pick the box plays out its card for half a second before it closes or the next
		// screen comes: the game hides its header and buttons and greys every card
		// (UIOverlayMerchant.Select). The box is done then; reading it again said each card disabled.
		private static bool Picked(UIOverlayMerchant m) {
			var buttons = m.transform.Find("Panel/Buttons")?.GetComponent<CanvasGroup>();
			var header = m.transform.Find("HeaderContainer");
			return buttons != null && !buttons.interactable && buttons.alpha == 0f
				&& header != null && !header.gameObject.activeSelf;
		}

		// One window serves every shop: a new title or a new set of cards is a new page.
		protected override object Subject(UIOverlayMerchant m) {
			var selection = Selection(m);
			int first = selection != null && selection.childCount > 0 ? selection.GetChild(0).GetInstanceID() : 0;
			return Title(m) + "|" + first;
		}

		protected override string Title(UIOverlayMerchant m) {
			var header = m.transform.Find("HeaderContainer/Header")?.GetComponent<TMP_Text>();
			string title = header != null && header.gameObject.activeInHierarchy ? Cards.Text(header) : null;
			if (title != null) return title;
			// The relics and laws lists leave the header empty and name themselves in the description.
			foreach (string path in new[] { "HeaderContainer/Description", "Panel/Description/Text" }) {
				var text = m.transform.Find(path)?.GetComponent<TMP_Text>();
				if (text != null && (title = Cards.Text(text)) != null) return title.TrimEnd('.');
			}
			return null;
		}

		protected override void Close(UIOverlayMerchant m) {
			var cancel = m.transform.Find("Panel/Buttons/Cancel/Button")?.GetComponent<Button>();
			if (cancel != null && cancel.gameObject.activeInHierarchy && cancel.interactable) {
				cancel.onClick.Invoke();
				return;
			}
			var om = OverlayManager.Instance;
			if (om != null && om.CanCloseOverlay()) om.Cancel();
		}

		private static Transform Selection(UIOverlayMerchant m) =>
			m.transform.Find("Panel/ScrollArea/Viewport/Selection") ?? m.transform.Find("Panel/Selection");

		protected override void Build(GraphBuilder b, UIOverlayMerchant m) {
			b.BeginStop("offers");
			foreach (string path in new[] { "HeaderContainer/Description", "Panel/Description/Text" }) {
				var text = m.transform.Find(path)?.GetComponent<TMP_Text>();
				if (text != null) b.Text(text);
			}

			var selection = Selection(m);
			var buttons = m.transform.Find("Panel/BuyButtons");
			var buys = new List<Button>();
			if (buttons != null)
				foreach (Transform t in buttons) {
					var button = t.GetComponent<Button>();
					if (button != null && t.gameObject.activeInHierarchy) buys.Add(button);
				}
			int index = 0;
			bool started = false;
			if (selection != null) {
				var reader = Cards.Hook(new ViewReader(b), b);
				foreach (Transform slot in selection) {
					if (!slot.gameObject.activeInHierarchy) continue;
					var card = slot.GetComponent<UICard>();
					var buy = index < buys.Count ? buys[index] : null;
					index++;
					if (card == null || buy == null) {
						reader.Read(slot);
						continue;
					}
					var text = Cards.Of(card);
					var offer = buy;
					b.Add(offer, () => {
						var node = ControlNodes.Button(offer, text.Name).WithValue(() => Offer(text, offer), live: false);
						if (text.Details != null) node = node.WithText(text.Name, text.Details);
						node.OnSheet = text.Sheet;
						return node;
					});
					if (!started && offer.interactable) {
						b.SetStart(ControlNodes.Id(offer));
						started = true;
					}
				}
			}

			if (index == 0) b.Line("merchant:empty", () => Loc.T("kingdom.merchant.empty"));

			b.BeginStop("buttons");
			var panelButtons = m.transform.Find("Panel/Buttons");
			if (panelButtons != null) new ViewReader(b).Read(panelButtons);
		}

		// The game greys out an offer the player cannot pay for when the box opens
		// (UIOverlayMerchant.AddBuyButton) and leaves it so; saying only "disabled" read like a
		// broken list. "Not enough Coins, you have 6".
		private static string Short(Button buy, string number, Image icon) {
			if (buy.interactable || number == null || icon == null) return null;
			var type = Kingdom.ResourceIcons.TypeOf(icon.sprite);
			if (!type.HasValue || ResourceManager.Instance == null || !int.TryParse(number.Trim(), out int price)) return null;
			int have = ResourceManager.Instance.GetResourceAvailableAmount(type.Value, false);
			if (have >= price) return null;
			return Loc.T("kingdom.merchant.short", new { resource = Kingdom.ResourceIcons.Title(type.Value), have });
		}

		// "7 Coins, level 1, attack 6": the price (or the reason it cannot be had), then what the
		// card's picture shows.
		private static string Offer(Cards.Text3 text, Button buy) {
			var parts = new List<string>();
			var reason = buy.transform.Find("Reason")?.GetComponent<TMP_Text>();
			string why = reason != null ? Cards.Text(reason) : null;
			if (why != null) parts.Add(why);
			else {
				var amount = buy.transform.Find("Amount")?.GetComponent<TMP_Text>();
				var icon = buy.transform.Find("Icon")?.GetComponent<Image>();
				string number = amount != null ? Cards.Text(amount) : null;
				string what = icon != null && icon.gameObject.activeInHierarchy ? Kingdom.ResourceIcons.Name(icon.sprite) : null;
				if (number != null)
					parts.Add(string.IsNullOrWhiteSpace(what) ? number : Loc.T("kingdom.buildsel.cost", new { amount = number, resource = what }));
				string shortBy = Short(buy, number, icon);
				if (shortBy != null) parts.Add(shortBy);
			}
			string shows = text.Value?.Invoke();
			if (!string.IsNullOrWhiteSpace(shows)) parts.Add(shows);
			return string.Join(", ", parts);
		}
	}
}
