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
	/// The bounty board (<see cref="UIBoard"/>): three tasks (defense, combat, the kingdom), each
	/// with its progress, a button that claims its reward of shards once done, and a reroll. Each
	/// task is a line with its buttons after it.
	/// </summary>
	public sealed class BoardScreen: OverlayView<UIBoard> {
		public override string Key => "kingdom.board";
		public override int Layer => Layers.Popup + 1;

		internal static void Register() => OverlayScreen.Specific.Add(typeof(UIBoard));

		protected override bool IsShown(UIBoard v) {
			var om = OverlayManager.Instance;
			return v.gameObject.activeInHierarchy && om != null && om.canvasGroup.interactable && OverlayScreen.Open(om) == v;
		}

		protected override string Title(UIBoard v) {
			var header = OverlayScreen.Header(v);
			return header != null ? TextUtil.StripRichText(header.text) : null;
		}

		protected override void Close(UIBoard v) => v.Close();

		protected override void Build(GraphBuilder b, UIBoard v) {
			b.BeginStop("tasks");
			var intro = v.transform.Find("Text (TMP)")?.GetComponent<TMP_Text>();
			if (intro != null) b.Text(intro);
			Task(b, v.textDefense, v.amountDefense, v.buttonDefense, v.buttonAmountDefense, v.rerollDefense, v.doneDefense);
			Task(b, v.textCombat, v.amountCombat, v.buttonCombat, v.buttonAmountCombat, v.rerollCombat, v.doneCombat);
			Task(b, v.textCity, v.amountCity, v.buttonCity, v.buttonAmountCity, v.rerollCity, v.doneCity);
			var back = v.cancel != null ? v.cancel.GetComponentInChildren<Button>(true) : null;
			if (back != null) b.Button(back);
		}

		// "Recruit any unit, 2 of 3", then "Claim the reward, 1 Shards" and "Reroll".
		private static void Task(GraphBuilder b, TMP_Text text, TMP_Text amount, Button claim, TMP_Text reward, Button reroll, GameObject done) {
			if (done != null && done.activeInHierarchy) {
				b.Line(done.transform, () => Loc.T("kingdom.board.done"));
				return;
			}
			if (text == null) return;
			b.Line(text, () => {
				string task = TextUtil.StripRichText(text.text).TrimEnd('.', ' ');
				string progress = amount != null ? amount.text.Split('/') is string[] p && p.Length == 2
					? Loc.T("kingdom.board.progress", new { have = p[0].Trim(), need = p[1].Trim() })
					: TextUtil.StripRichText(amount.text) : null;
				return string.IsNullOrWhiteSpace(progress) ? task : task + ", " + progress;
			});
			if (claim != null)
				b.Add(claim, () => ControlNodes.Button(claim, () => Loc.T("kingdom.board.claim", new {
					amount = reward != null ? reward.text : "",
					resource = ResourceIcons.Title(ResourceType.Shards),
				})));
			if (reroll != null) b.Add(reroll, () => ControlNodes.Button(reroll, () => Loc.T("kingdom.board.reroll")));
		}
	}
}
