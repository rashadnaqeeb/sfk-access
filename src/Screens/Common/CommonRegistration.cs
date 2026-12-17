namespace SFKAccess.Screens.Common {
	/// <summary>Screens both scenes share: the pause menu and the settings.</summary>
	internal static class CommonRegistration {
		public static void RegisterScreens() {
			ScreenManager.Register(new PauseMenuScreen());
			ScreenManager.Register(new SettingsScreen());
			ScreenManager.Register(new CatalogScreen());
		}
	}
}
