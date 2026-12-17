using System;
using System.Collections.Generic;
using SuperFantasyKingdom;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace SFKAccess.Input {
	/// <summary>
	/// The game's own key functions, pressed for the player: its pause, speeds, road mode, tutorial
	/// key and the rest. The mod owns the keyboard, so a game key the player needs is a mod key that
	/// presses the game's action here.
	///
	/// A press goes the way the game's on-screen key prompts go (<c>UIButtonPrompt</c>): the game's
	/// <see cref="VirtualInputManager.SimulateAction"/> sends the action's key on the game's virtual
	/// keyboard, which the mod's keyboard block leaves alone, so the game's own handler runs with
	/// every check it makes.
	///
	/// Each forwarded action is recorded with the mod key that presses it, so a key the game names
	/// in its texts ("press T") can be spoken as the mod key that does the same thing
	/// (<see cref="ModKeyFor"/>).
	/// </summary>
	public static class GameActions {
		// game action path ("Game/Tutorial") -> mod action key
		private static readonly Dictionary<string, string> _forwarded = new Dictionary<string, string>();

		/// <summary>The game's live action, by "Map/Action", or null.</summary>
		public static UnityEngine.InputSystem.InputAction Find(string path) {
			var input = GamepadManager.Instance != null ? GamepadManager.Instance.GetPlayerInput() : null;
			return input != null && input.actions != null ? input.actions.FindAction(path) : null;
		}

		/// <summary>Press the game's action, as its key would. False when the game has no such
		/// action now (another scene) or no way to press it.</summary>
		public static bool Press(string path) {
			var action = Find(path);
			var simulator = VirtualInputManager.Instance;
			if (action == null || simulator == null) {
				LogOnce.Warning("[game actions] cannot press " + path);
				return false;
			}
			simulator.SimulateAction(InputActionReference.Create(action));
			return true;
		}

		/// <summary>Register a mod key that presses a game action. Add its binding on the result.</summary>
		public static InputAction Forward(string modKey, string labelKey, InputCategory category, string path) {
			_forwarded[path] = modKey;
			return InputManager.Register(modKey, labelKey, category, () => Press(path));
		}

		/// <summary>Record that a mod key (registered elsewhere) does what a game action does.</summary>
		public static void Same(string path, string modKey) => _forwarded[path] = modKey;

		/// <summary>The mod key that does what the game's key <paramref name="gameKey"/> does in the
		/// game's run (its key in the Game action map), or null when no mod key stands for it.</summary>
		public static string ModKeyFor(Key gameKey) {
			var input = GamepadManager.Instance != null ? GamepadManager.Instance.GetPlayerInput() : null;
			if (input == null || input.actions == null) return null;
			foreach (var map in input.actions.actionMaps)
				foreach (var action in map.actions) {
					if (!_forwarded.TryGetValue(map.name + "/" + action.name, out var modKey)) continue;
					foreach (var binding in action.bindings) {
						if (binding.isComposite || binding.isPartOfComposite) continue;
						InputControl control;
						try { control = InputSystem.FindControl(binding.effectivePath); } catch { continue; }
						if (control is KeyControl key && key.keyCode == gameKey) return modKey;
					}
				}
			return null;
		}

		internal static void Reset() => _forwarded.Clear();
	}
}
