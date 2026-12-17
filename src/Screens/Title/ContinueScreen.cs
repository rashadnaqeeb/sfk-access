using SFKAccess.Screens.Game;
using SFKAccess.UI;
using SFKAccess.UI.Controls;
using SFKAccess.UI.Graph;
using SuperFantasyKingdom.TitleScreen;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SFKAccess.Screens.Title {
	/// <summary>
	/// Play with a run saved: the run's glory, curse, day and playtime (or a challenge's name),
	/// then Continue, and New cycle, which gives the run up for a new one. Escape goes back to the
	/// menu, as the game's does.
	/// </summary>
	public sealed class ContinueScreen: ViewScreen<TitleScreenManager> {
		public override string Key => "title.continue";
		public override int Layer => Layers.Panel;

		protected override TitleScreenManager Locate() => TitleScreenManager.Instance;

		protected override bool IsShown(TitleScreenManager m) =>
			m.m_ContinueOpen && m.continueOverlay != null && m.continueOverlay.activeInHierarchy && !m.m_StartedSceneTransition;

		protected override string Title(TitleScreenManager m) => Loc.T("title.continue.title");

		protected override void Close(TitleScreenManager m) => m.Close();

		protected override void Build(GraphBuilder b, TitleScreenManager m) {
			var overlay = m.continueOverlay.transform;
			b.BeginStop("run");
			var stats = overlay.Find("Panel/Panel");
			if (stats != null) {
				foreach (Transform row in stats) {
					if (!row.gameObject.activeSelf) continue;
					var r = row;
					b.Line(r, () => Stat(r));
				}
			}
			var resume = overlay.Find("Panel/Cancel")?.GetComponent<Button>();
			if (resume != null) b.Button(resume);
			var cycle = overlay.Find("Panel/BuyButton")?.GetComponent<Button>();
			if (cycle != null) {
				var text = cycle.transform.Find("Text")?.GetComponent<TMP_Text>();
				var reason = cycle.transform.Find("Reason")?.GetComponent<TMP_Text>();
				b.Add(cycle, () => ControlNodes.Button(cycle, () => text != null ? Cards.Text(text) : null)
					.WithValue(() => reason != null ? Cards.Text(reason) : null));
			}
		}

		// "Day: 6", "Glory: 8"; a challenge's row is its name alone.
		private static string Stat(Transform row) {
			var title = row.Find("Title")?.GetComponent<TMP_Text>();
			var amount = row.Find("Amount")?.GetComponent<TMP_Text>();
			string label = title != null ? Cards.Text(title) : null;
			string value = amount != null ? GameOverScreen.Amount(amount.text, label) : null;
			if (string.IsNullOrWhiteSpace(value)) return label;
			return string.IsNullOrWhiteSpace(label) ? value : Loc.T("kingdom.gameover.stat", new { label, amount = value });
		}
	}
}
