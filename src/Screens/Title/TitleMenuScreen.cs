using SFKAccess.UI;
using SFKAccess.UI.Controls;
using SFKAccess.UI.Graph;
using SuperFantasyKingdom;
using SuperFantasyKingdom.TitleScreen;
using UnityEngine;
using UnityEngine.UI;

namespace SFKAccess.Screens.Title {
	/// <summary>
	/// The main menu of the title scene. Tab stops: the menu (Play, Settings, Credits, Exit); the
	/// profiles 1 to 5, the current one marked; the other kingdom, when the game offers a switch;
	/// the links (Discord and the wiki); the leaderboard, when the game shows it; the version and
	/// the stars.
	///
	/// The game hides the menu whenever something opens over it (new game, settings, achievements,
	/// the continue panel), so the screen is active exactly while the menu object is.
	/// </summary>
	public sealed class TitleMenuScreen: ViewScreen<TitleScreenManager> {
		public override string Key => "title.menu";
		public override int Layer => Layers.Base;

		protected override TitleScreenManager Locate() => TitleScreenManager.Instance;

		protected override bool IsShown(TitleScreenManager m) => m.menu != null && m.menu.activeInHierarchy;

		protected override void Build(GraphBuilder b, TitleScreenManager m) {
			var menu = m.menu.transform;
			var profiles = menu.GetComponentInChildren<TitleScreenProfileSwitcher>(false);

			b.BeginStop("main").PushContext(Loc.T("title.menu.title"), Loc.T("common.role.list"));
			foreach (var button in menu.GetComponentsInChildren<Button>(false)) {
				if (profiles != null && button.transform.IsChildOf(profiles.transform)) continue;
				if (!button.interactable && string.IsNullOrWhiteSpace(ControlLabels.Of(button))) continue; // the logo
				b.Button(button);
			}
			b.PopContext();

			if (profiles != null) {
				b.BeginStop("profiles").PushContext(Loc.T("title.menu.profiles"), Loc.T("common.role.list"));
				var buttons = new[] { profiles.buttonOne, profiles.buttonTwo, profiles.buttonThree, profiles.buttonFour, profiles.buttonFive };
				for (int i = 0; i < buttons.Length; i++) {
					var button = buttons[i];
					int number = i + 1;
					// The game marks the current profile by switching its button off.
					b.Add(button, () => ControlNodes.PickedWhenOff(button, () => Loc.T("title.menu.profile", new { number })));
				}
				b.PopContext();
			}

			var switcher = m.kingdomSwitcher != null ? m.kingdomSwitcher.GetComponentInChildren<TitleScreenKingdomSwitchButton>(false) : null;
			if (switcher != null) {
				b.BeginStop("kingdom");
				var orb = switcher.GetComponent<Button>();
				b.Button(orb, () => Loc.T("title.menu.switch_kingdom", new { kingdom = SwitcherName(switcher) }));
			}

			if (m.hyperlinks != null && m.hyperlinks.activeInHierarchy) {
				b.BeginStop("links").PushContext(Loc.T("title.menu.links"), Loc.T("common.role.list"));
				foreach (var button in m.hyperlinks.GetComponentsInChildren<Button>(false))
					b.Button(button, () => LinkName(button));
				b.PopContext();
			}

			var board = m.leaderboard != null ? m.leaderboard.GetComponent<TitleScreenLeaderboard>() : null;
			if (board != null && board.container != null && board.container.activeInHierarchy) {
				b.BeginStop("leaderboard").PushContext(Loc.T("title.menu.leaderboard"), Loc.T("common.role.list"));
				var list = board.container.GetComponentInChildren<Button>(false);
				b.Button(list, () => board.textType.text);
				foreach (var name in board.textNames) {
					if (name == null || !name.gameObject.activeInHierarchy) continue;
					int i = System.Array.IndexOf(board.textNames, name);
					var score = board.textScores != null && i < board.textScores.Length ? board.textScores[i] : null;
					b.Line(name, () => score != null ? Loc.T("title.menu.leaderboard_entry", new { name = name.text, score = score.text }) : name.text);
				}
				b.PopContext();
			}

			b.BeginStop("signature");
			b.Line(m.stars, () => Loc.T("title.menu.stars", new { stars = SFKAccess.Screens.Game.GameOverScreen.Amount(m.stars.text, TextUtil.IconName("ResourceStar")) }));
			b.Text(m.version);
		}

		// The switch's own words for the other kingdom; while it is still locked, the stars it needs.
		private static string SwitcherName(TitleScreenKingdomSwitchButton switcher) {
			var text = switcher.GetComponentInChildren<TMPro.TMP_Text>(false);
			return text != null && !string.IsNullOrWhiteSpace(text.text) ? text.text : Loc.T("title.menu.kingdom_locked");
		}

		// The two links are pictures with no text: named by their objects.
		private static string LinkName(Button button) {
			switch (button.name) {
				case "Discord": return Loc.T("title.menu.discord");
				case "Wiki": return Loc.T("title.menu.wiki");
				default: return ControlLabels.Of(button) ?? button.name;
			}
		}
	}
}
