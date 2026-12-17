using SFKAccess.Input;
using SFKAccess.Map;
using SFKAccess.Map.Scanner;

namespace SFKAccess.Screens.Kingdom {
	/// <summary>The kingdom map, its scanner and its HUD.</summary>
	internal static class KingdomRegistration {
		public static void RegisterInput() {
			KingdomMap.RegisterInput();
			KingdomScanner.Instance.Reset();
			KingdomScanner.Instance.RegisterInput();
			InputManager.MapAnywhere = () => KingdomMap.Loaded ? InputCategory.MapAnywhere : (InputCategory?)null;
		}

		public static void RegisterSettings() {
			MapSettings.Register();
			ScannerSettings.Register();
		}

		public static void RegisterScreens() {
			KingdomMap.RegisterScreens();
			GamePointer.Install();
			var screen = new KingdomScreen();
			KingdomMap.Screen = screen;
			ScreenManager.Register(screen);
			HudStops.Register(KingdomMap.Hud);
			BuildingSelectionScreen.Register();
			ScreenManager.Register(new BuildingSelectionScreen());
			BuildingOverlayScreen.Register();
			ScreenManager.Register(new BuildingOverlayScreen());
			ScreenManager.Register(new FormationScreen());
			CalendarScreen.Register();
			ScreenManager.Register(new CalendarScreen());
			BoardScreen.Register();
			ScreenManager.Register(new BoardScreen());
		}

		public static void Dispose() {
			GamePointer.Dispose();
			KingdomScanner.Instance.Reset();
			ScannerSettings.Reset();
			MapSettings.Reset();
		}
	}
}
