using SFKAccess.UI.Controls;
using SFKAccess.UI.Graph;
using SuperFantasyKingdom;

namespace SFKAccess.Screens.Common {
	/// <summary>The game's menu during a run: Resume, Settings, Tutorials, Achievements, Retry or
	/// Restart, Give up, Exit, as the game shows them. Escape is the game's Resume.</summary>
	public sealed class PauseMenuScreen: ViewScreen<PauseMenuManger> {
		public override string Key => "common.pause";
		public override int Layer => Layers.Popup + 10;

		protected override PauseMenuManger Locate() => PauseMenuManger.Instance;

		protected override bool IsShown(PauseMenuManger m) => m.IsOpen() && m.pauseMenu.gameObject.activeInHierarchy;

		protected override string Title(PauseMenuManger m) {
			var header = m.pauseMenu.Find("Overlay/Menu/HeaderContainer/Header/Text")?.GetComponent<TMPro.TMP_Text>();
			return header != null ? TextUtil.StripRichText(header.text) : Loc.T("common.pause.title");
		}

		// The header is the screen's name, and the Back prompt is Escape.
		protected override void Build(GraphBuilder b, PauseMenuManger m) =>
			new ViewReader(b).Skip(m.pauseMenu.Find("Overlay/Menu/HeaderContainer"), m.pauseMenu.Find("Overlay/ButtonPrompt")).Read(m.pauseMenu);

		protected override void Close(PauseMenuManger m) => m.Resume();
	}
}
