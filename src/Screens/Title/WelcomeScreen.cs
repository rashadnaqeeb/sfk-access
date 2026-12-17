using SFKAccess.UI.Controls;
using SFKAccess.UI.Graph;
using SuperFantasyKingdom.TitleScreen;

namespace SFKAccess.Screens.Title {
	/// <summary>The message the game shows once, the first time it starts: its texts and its button.
	/// Escape does what the game's does, <see cref="TitleScreenManager.CloseMessage"/>.</summary>
	public sealed class WelcomeScreen: ViewScreen<TitleScreenManager> {
		public override string Key => "title.welcome";
		public override int Layer => Layers.Popup;

		protected override TitleScreenManager Locate() => TitleScreenManager.Instance;

		protected override bool IsShown(TitleScreenManager m) => m.message != null && m.message.activeInHierarchy;

		protected override void Build(GraphBuilder b, TitleScreenManager m) => new ViewReader(b).Read(m.message.transform);

		protected override void Close(TitleScreenManager m) => m.CloseMessage();
	}
}
