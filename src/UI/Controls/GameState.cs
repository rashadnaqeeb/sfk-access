using SuperFantasyKingdom;
using TMPro;
using UnityEngine.EventSystems;

namespace SFKAccess.UI.Controls {
	/// <summary>Facts about the game as a whole, read live.</summary>
	public static class GameState {
		/// <summary>True while a scene is loading: the game's state is Loading or Unload. A sighted
		/// player sees only the loading screen then, so no mod screen reads anything either.
		/// Outside a run (the title screen) the state stays at its last value, which is never
		/// Loading once a scene is up.</summary>
		public static bool Loading {
			get {
				var state = GameManager.GameState;
				return state == SuperFantasyKingdom.GameState.Loading || state == SuperFantasyKingdom.GameState.Unload;
			}
		}

		/// <summary>True while the keyboard focus is in one of the game's own text fields (a name):
		/// the player is typing, so the mod's keys stand down and every key reaches the field.</summary>
		public static bool TypingInField {
			get {
				var selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
				if (selected == null) return false;
				var input = selected.GetComponent<TMP_InputField>();
				if (input != null) return input.isFocused;
				var legacy = selected.GetComponent<UnityEngine.UI.InputField>();
				return legacy != null && legacy.isFocused;
			}
		}
	}
}
