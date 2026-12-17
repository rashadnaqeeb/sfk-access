using SFKAccess.Settings;

namespace SFKAccess.Map {
	/// <summary>The player's map settings (settings path <c>map.*</c>).</summary>
	public static class MapSettings {
		private static BoolSetting _coordinates;
		private static BoolSetting _longDirections;

		/// <summary>Whether every tile readout ends with its coordinates.</summary>
		public static bool Coordinates => _coordinates != null && _coordinates.Value;

		/// <summary>Whether directions are spoken long ("2 northeast") instead of short ("2ne").</summary>
		public static bool LongDirections => _longDirections != null && _longDirections.Value;

		internal static void Register() {
			var category = new CategorySetting("map", "map.settings", localizationKey: "map.settings");
			_coordinates = new BoolSetting("coordinates", "map.settings.coordinates", true, "map.settings.coordinates");
			_longDirections = new BoolSetting("longDirections", "map.settings.longDirections", false, "map.settings.longDirections");
			category.Add(_coordinates);
			category.Add(_longDirections);
			ModSettings.Root.Add(category);
		}

		internal static void Reset() {
			_coordinates = null;
			_longDirections = null;
		}
	}
}
