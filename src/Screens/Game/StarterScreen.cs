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
	/// The witch's aid at the start of a run (<see cref="UIOverlayStarterResources"/>): orbs earned
	/// in earlier runs buy extra starting resources. Each resource is a stepper (right adds an orb's
	/// worth, left takes it back), then the orbs left to spend and the button that starts.
	/// </summary>
	public sealed class StarterScreen: OverlayView<UIOverlayStarterResources> {
		public override string Key => "game.starter";
		public override int Layer => Layers.Popup + 1;

		internal static void Register() => OverlayScreen.Specific.Add(typeof(UIOverlayStarterResources));

		protected override bool IsShown(UIOverlayStarterResources v) {
			var om = OverlayManager.Instance;
			return v.gameObject.activeInHierarchy && om != null && OverlayScreen.Open(om) == v && v.m_Running;
		}

		protected override string Title(UIOverlayStarterResources v) {
			var header = v.transform.Find("HeaderContainer/Header/Text")?.GetComponent<TMP_Text>();
			return header != null ? TextUtil.StripRichText(header.text) : null;
		}

		// The game's own cancel takes back the last orb spent; the page cannot be left without
		// starting.
		protected override void Close(UIOverlayStarterResources v) { }

		protected override void Build(GraphBuilder b, UIOverlayStarterResources v) {
			b.BeginStop("starter");
			var description = v.transform.Find("Panel/Description")?.GetComponent<TMP_Text>();
			if (description != null) b.Text(description);
			foreach (var option in v.startingOptions) {
				var o = option;
				b.Add(o, () => {
					var node = GraphNodes.Slider(() => Name(o), () => Amount(o), null);
					node.StateText = ControlNodes.Unrefused(() => Amount(o));
					node.OnAdjust = (sign, large) => {
						if (sign > 0 && v.m_OptionsLeft <= 0) ControlNodes.Refuse(() => Loc.T("kingdom.starter.none"));
						else if (sign < 0 && v.GetResource(o.index) <= 0) ControlNodes.Refuse();
						else if (sign > 0) o.OnClick();
						else o.OnCancel();
					};
					return node;
				});
			}
			b.Line("starter:left", () => Loc.T("kingdom.starter.left", new { left = v.m_OptionsLeft, total = v.m_OptionsTotal }));
			var start = v.okayButton != null ? v.okayButton.GetComponent<Button>() : null;
			if (start != null) b.Add(start, () => ControlNodes.Button(start));
		}

		private static string Name(UIOverlayStarterOption o) {
			var data = RaceManager.Instance != null ? RaceManager.Instance.GetResourceData(o.resourceType) : null;
			return data != null ? data.stringTitle.GetLocalizedString() : o.resourceType.ToString();
		}

		// "2", or "2 plus 1" with an orb spent on it.
		private static string Amount(UIOverlayStarterOption o) {
			int extra = o.overlayStarter.GetResource(o.index);
			return extra > 0
				? Loc.T("kingdom.starter.extra", new { amount = o.m_UnlockedAmount, extra })
				: o.m_UnlockedAmount.ToString();
		}
	}
}
