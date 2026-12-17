namespace SFKAccess.Screens.Game {
	/// <summary>The screens of a run: conversations, the HUD, overlays and the kingdom map.</summary>
	internal static class GameRegistration {
		public static void RegisterScreens() {
			ScreenManager.Register(new DialogueScreen());
			ScreenManager.Register(new OverlayScreen());
			ScreenManager.Register(new UnitSheetScreen());
			UnitSheetScreen.Register();
			ScreenManager.Register(new MerchantScreen());
			MerchantScreen.Register();
			ScreenManager.Register(new QuestScreen());
			QuestScreen.Register();
			ScreenManager.Register(new StarterScreen());
			StarterScreen.Register();
			ScreenManager.Register(new GameOverScreen());
			GameOverScreen.Register();
		}
	}
}
