using SFKAccess.UI;
using SFKAccess.UI.Controls;
using SFKAccess.UI.Graph;
using SuperFantasyKingdom.TitleScreen;
using TMPro;

namespace SFKAccess.Screens.Title {
	/// <summary>
	/// The kingdom's new level, after a run (<see cref="TitleScreenKingdomLevel"/>): the run's
	/// crowns are counted into the kingdom's experience, and each level gained shows a page of
	/// what it unlocks (coins, a unit, an outpost, a relic, a loadout slot, a jail cell...). The
	/// game reveals the lines one by one and then enables Okay; until then the screen only says
	/// the crowns are being counted, then it reads the page. Escape presses Okay once it can be
	/// pressed.
	/// </summary>
	public sealed class KingdomLevelScreen: ViewScreen<TitleScreenKingdomLevel> {
		public override string Key => "title.kingdom_level";
		public override int Layer => Layers.Popup;

		protected override TitleScreenKingdomLevel Locate() => TitleScreenHeroSelectionManager.Instance?.kingdomLevel;

		protected override bool IsShown(TitleScreenKingdomLevel k) =>
			k.m_IsLeveling || (k.overlayContainer != null && k.overlayContainer.activeInHierarchy);

		private static bool PageReady(TitleScreenKingdomLevel k) =>
			k.overlayContainer != null && k.overlayContainer.activeInHierarchy && k.overlayOkayButton.interactable;

		protected override object Subject(TitleScreenKingdomLevel k) => PageReady(k) ? k.overlayHeadline.text : "counting";

		// loc-used: title.kingdom_level.counting
		protected override string Title(TitleScreenKingdomLevel k) =>
			PageReady(k) ? TextUtil.StripRichText(k.overlayHeadline.text) : Loc.T("title.kingdom_level.counting");

		protected override void Close(TitleScreenKingdomLevel k) {
			if (k.overlayOkayButton.interactable) ControlNodes.Click(k.overlayOkayButton);
		}

		protected override void Build(GraphBuilder b, TitleScreenKingdomLevel k) {
			if (!PageReady(k)) return;
			b.BeginStop("level");
			foreach (var text in new TMP_Text[] {
				k.overlayCoins, k.overlayVariants, k.overlayUnit, k.overlayOutpost, k.overlayRelic, k.overlayLoadout,
				k.overlayJail, k.overlayRoad, k.overlayBoard, k.overlayChallenges, k.overlaySuperMetal,
			}) {
				if (text != null) b.Text(text);
			}
			b.Button(k.overlayOkayButton);
		}
	}
}
