namespace SFKAccess.Screens.Tavern {
	/// <summary>The tavern scene, where each night is spent.</summary>
	internal static class TavernRegistration {
		public static void RegisterScreens() => ScreenManager.Register(new TavernScreen());
	}
}
