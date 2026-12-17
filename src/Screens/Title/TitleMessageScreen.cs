using SFKAccess.Screens.Game;
using SFKAccess.UI;
using SFKAccess.UI.Controls;
using SFKAccess.UI.Graph;
using SuperFantasyKingdom.TitleScreen;
using SuperFantasyKingdom.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SFKAccess.Screens.Title {
	/// <summary>
	/// The throne room's message box (<see cref="TitleScreenHeroSelectionManager.GetUiOverlayMessage"/>):
	/// research an item for a Super Metal, melt duplicates down, free a prisoner, unlock a hero,
	/// or a refusal such as "Unlocked at Kingdom Level 15". The message is the title; the buttons
	/// follow, a price said as "1 Super Metal". Escape presses Cancel, as the game's Back does.
	/// </summary>
	public sealed class TitleMessageScreen: ViewScreen<UIOverlayMessage> {
		public override string Key => "title.message";
		public override int Layer => Layers.Popup;

		protected override UIOverlayMessage Locate() => TitleScreenHeroSelectionManager.Instance?.uiOverlayMessage;

		protected override bool IsShown(UIOverlayMessage m) => m.transform.parent != null && m.transform.parent.gameObject.activeInHierarchy;

		protected override object Subject(UIOverlayMessage m) => Message(m);

		protected override string Title(UIOverlayMessage m) => Message(m);

		private static string Message(UIOverlayMessage m) {
			var text = m.transform.Find("Message")?.GetComponent<TMP_Text>();
			return text != null ? TextUtil.StripRichText(text.text).Trim() : null;
		}

		protected override void Build(GraphBuilder b, UIOverlayMessage m) {
			b.BeginStop("buttons");
			var buy = m.transform.Find("Buttons/BuyButton");
			var buyButton = buy != null && buy.gameObject.activeInHierarchy ? buy.GetComponent<Button>() : null;
			if (buyButton != null) {
				var icon = buy.Find("Icon");
				if (icon != null && icon.gameObject.activeSelf) b.Add(buyButton, () => ControlNodes.Button(buyButton, () => OverlayScreen.Price(buy)));
				else b.Button(buyButton);
			}
			var cancel = m.transform.Find("Buttons/Cancel")?.GetComponent<Button>();
			if (cancel != null && cancel.gameObject.activeInHierarchy) b.Button(cancel);
			var tutorial = m.transform.Find("Tutorial")?.GetComponent<Button>();
			if (tutorial != null && tutorial.gameObject.activeInHierarchy) b.Button(tutorial);
			if (buyButton != null) b.SetStart(ControlNodes.Id(buyButton));
		}

		protected override void Close(UIOverlayMessage m) {
			if (m.transform.Find("Buttons/Cancel") != null) m.TriggerCancel();
		}
	}
}
