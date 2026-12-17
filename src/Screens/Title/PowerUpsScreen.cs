using System.Text.RegularExpressions;
using SFKAccess.Screens.Game;
using SFKAccess.UI;
using SFKAccess.UI.Controls;
using SFKAccess.UI.Graph;
using SuperFantasyKingdom;
using SuperFantasyKingdom.TitleScreen;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SFKAccess.Screens.Title {
	/// <summary>
	/// A hero's power-ups (<see cref="TitleScreenHeroPowerUps"/>), opened from the picked hero:
	/// orbs earned in runs buy ranks in power, health, range and the rest.
	///
	/// The game picks a power-up with a click, then buys a rank with a second button. Here each
	/// power-up is one button that does both: its value is its rank and the next rank's price,
	/// Enter buys it, Space reads what a rank does. The hero's stats follow, then Reskill (all
	/// orbs back), Okay, and the hero's details. Escape closes, as the game's Back does.
	/// </summary>
	public sealed class PowerUpsScreen: ViewScreen<TitleScreenHeroPowerUps> {
		public override string Key => "title.powerups";
		public override int Layer => Layers.Panel + 10;

		protected override TitleScreenHeroPowerUps Locate() => TitleScreenHeroPowerUps.Instance;

		protected override bool IsShown(TitleScreenHeroPowerUps p) => p.m_IsOpen && p.gameObject.activeInHierarchy;

		protected override object Subject(TitleScreenHeroPowerUps p) => p.m_Hero;

		protected override string Title(TitleScreenHeroPowerUps p) =>
			Loc.T("title.powerups.title", new { hero = p.m_Hero != null ? p.m_Hero.GetName() : "" });

		protected override void Close(TitleScreenHeroPowerUps p) => TitleScreenHeroSelectionManager.Instance.Back();

		protected override void Build(GraphBuilder b, TitleScreenHeroPowerUps p) {
			b.BeginStop("hero");
			b.Line("powerups:orbs", () => Orbs(p));
			// "Human - 50 kills for the next orb": the orb is a picture.
			// loc-used: title.powerups.orb
			b.Line(p.heroRace, () => TextUtil.StripRichText(Regex.Replace(p.heroRace.text, "<sprite name=\"?IconOrb\"?>", Loc.T("title.powerups.orb"))));

			b.BeginStop("powerups").PushList(Loc.T("title.powerups.list"));
			foreach (var button in p.powerUps) {
				if (button == null || !button.gameObject.activeInHierarchy) continue;
				var stat = button.GetStatType();
				var data = p.GetData(stat);
				if (data == null) continue;
				var clickable = button.GetComponent<Selectable>();
				b.Add(button, () => {
					var node = ControlNodes.Button(button, () => data.GetTitle())
						.WithValue(() => Rank(p, stat))
						.WithText(() => data.GetTitle(), () => TextUtil.StripRichText(data.GetDescription()));
					node.OnActivate = () => Buy(p, stat, clickable);
					node.StateText = ControlNodes.Unrefused(() => Spoken.Join(Rank(p, stat), Orbs(p)));
					return node;
				});
			}
			b.PopContext();

			b.BeginStop("stats").PushList(Loc.T("title.powerups.stats"));
			foreach (var row in p.GetComponentsInChildren<CanvasGroup>(false)) {
				var title = row.transform.Find("Title")?.GetComponent<TMP_Text>();
				var amount = row.transform.Find("Amount")?.GetComponent<TMP_Text>();
				if (title == null || amount == null || row.GetComponent<Selectable>() != null) continue;
				b.Line(row, () => Loc.T("kingdom.gameover.stat", new { label = Plain(title.text), amount = Plain(amount.text) }));
			}
			b.PopContext();

			b.BeginStop("buttons");
			// Reskill gives every orb back.
			b.Add(p.resetButton, () => {
				var node = ControlNodes.Button(p.resetButton);
				node.StateText = ControlNodes.Unrefused(() => Orbs(p));
				return node;
			});
			b.Button(p.okayButton);
			var details = p.transform.Find("Container/Details/GameObject/Details")?.GetComponent<Button>()
				?? FindDetails(p);
			if (details != null) b.Button(details, () => Loc.T("title.heroselect.details"));
		}

		private static Button FindDetails(TitleScreenHeroPowerUps p) {
			foreach (var button in p.GetComponentsInChildren<Button>(false))
				if (button.name == "Details") return button;
			return null;
		}

		private static string Orbs(TitleScreenHeroPowerUps p) =>
			Localization.Plurals.Text("title.powerups.orbs", p.GetOrbs(), new { count = p.GetOrbs() });

		private static string Plain(string text) => TextUtil.StripRichText(Regex.Replace(text ?? "", "<sprite[^>]*>", "")).Trim();

		// "Rank 1 of 5, next 4 orbs", or "Rank 5 of 5" at the top.
		// loc-used: title.powerups.rank, title.powerups.rank_next
		private static string Rank(TitleScreenHeroPowerUps p, StatTypes stat) {
			int rank = p.GetStatsValue(stat);
			int max = p.GetData(stat).GetMaxRank();
			int cost = p.GetPowerUpCost(stat);
			return cost > 0
				? Localization.Plurals.Text("title.powerups.rank_next", cost, new { rank, max, cost })
				: Loc.T("title.powerups.rank", new { rank, max });
		}

		// Picks the power-up as the game's click does, then buys a rank if the game's buy button
		// allows it; says why not otherwise.
		// loc-used: title.powerups.maxed, title.powerups.short, title.powerups.unavailable
		private static void Buy(TitleScreenHeroPowerUps p, StatTypes stat, Selectable clickable) {
			if (clickable != null && !clickable.IsInteractable()) {
				ControlNodes.Refuse(() => Loc.T("title.powerups.unavailable"));
				return;
			}
			p.DisplayPowerUp(stat, manually: true);
			int cost = p.GetPowerUpCost(stat);
			if (cost == 0) { ControlNodes.Refuse(() => Loc.T("title.powerups.maxed")); return; }
			if (!p.powerUpButton.interactable) {
				ControlNodes.Refuse(() => Localization.Plurals.Text("title.powerups.short", cost, new { cost, have = p.GetOrbs() }));
				return;
			}
			p.BuyUpgrade();
		}
	}
}
