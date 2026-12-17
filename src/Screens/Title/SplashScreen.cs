using SFKAccess.UI;
using SFKAccess.UI.Graph;
using SuperFantasyKingdom.TitleScreen;

namespace SFKAccess.Screens.Title {
	/// <summary>
	/// The title's opening: the intro, then "Press any button". The game waits for any key through
	/// the legacy input class, which the mod does not hold back, so a real key press works by
	/// itself. Enter here does what the game's Escape does on the splash
	/// (<see cref="TitleScreenManager.Close()"/>): it skips to the menu. There is no button to press.
	/// </summary>
	public sealed class SplashScreen: ViewScreen<TitleScreenManager> {
		public override string Key => "title.splash";
		public override int Layer => Layers.Base;

		protected override TitleScreenManager Locate() => TitleScreenManager.Instance;

		protected override bool IsShown(TitleScreenManager m)
			=> !m.m_ButtonPressed && !m.message.activeSelf && !m.menu.activeSelf;

		protected override void Build(GraphBuilder b, TitleScreenManager m) {
			var prompt = m.splash != null ? m.splash.GetComponentInChildren<TitleScreenPressButtonFadeTween>(true) : null;
			var text = prompt != null ? prompt.GetComponent<TMPro.TMP_Text>() : null;
			b.AddItem(ControlId.Structural("splash:start"),
				GraphNodes.Button(() => text != null && !string.IsNullOrWhiteSpace(text.text) ? text.text : Loc.T("title.splash.start"),
					() => { if (TitleScreenManager.Instance != null) TitleScreenManager.Instance.Close(); }));
		}
	}
}
