namespace SFKAccess.Screens.Title {
	/// <summary>The title scene: the splash, the welcome message, the main menu, and the new game
	/// flow that opens from Play (the throne room and its rooms).</summary>
	internal static class TitleRegistration {
		public static void RegisterScreens() {
			ScreenManager.Register(new SplashScreen());
			ScreenManager.Register(new WelcomeScreen());
			ScreenManager.Register(new TitleMenuScreen());
			ScreenManager.Register(new HeroSelectScreen());
			ScreenManager.Register(new ContinueScreen());
			ScreenManager.Register(new TitleMessageScreen());
			ScreenManager.Register(new PowerUpsScreen());
			ScreenManager.Register(new KingdomLevelScreen());
		}
	}
}
