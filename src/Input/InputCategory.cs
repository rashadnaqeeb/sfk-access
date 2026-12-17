namespace SFKAccess.Input {
	/// <summary>
	/// The input layer an action belongs to. Screens declare which categories they use
	/// (<see cref="SFKAccess.Screens.Screen.InputCategories"/>, in priority order); the live set
	/// is the union of every active screen's declaration, walked from the focused screen outward, plus
	/// <see cref="Global"/>. An identical chord bound in two live categories resolves to the
	/// higher-priority one (shadowing): the map screen can list [UI, Map] while a HUD list is
	/// focused and [Map, UI] while the map has the keyboard, so the same arrows move through the
	/// list or move the map cursor. Conflict prevention therefore only applies within a category.
	/// </summary>
	public enum InputCategory {
		/// <summary>Always live, whatever screen is up and whether or not focus mode is on.</summary>
		Global,
		/// <summary>Menu navigation: arrows, Tab, Enter, Escape and the rest of the keys every menu
		/// shares. Dispatched into the navigator first.</summary>
		UI,
		/// <summary>The kingdom's tile map and its shortcuts: the tile cursor, the scanner, speed and
		/// pause, the quick readouts.</summary>
		Map,
		/// <summary>Keys that exist only inside a map mode (road building, placing): they outrank the
		/// map's own while the mode is active.</summary>
		MapMode,
		/// <summary>Keys that work anywhere in a run, panels and popups included: pause.</summary>
		MapAnywhere,
	}
}
