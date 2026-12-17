using System;
using System.Collections.Generic;
using SFKAccess.Screens;
using SuperFantasyKingdom;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

namespace SFKAccess {
	/// <summary>
	/// Takes the keyboard away from the game while a mod screen has it, and leaves the mouse alone.
	/// The mod owns every key: a game key the player needs comes back as a mod key that presses the
	/// game's control, never by letting the game's binding through.
	///
	/// The game reads its keys through Unity's Input System, in one <c>PlayerInput</c> per scene
	/// (title, game, tavern), whose action asset has the maps UI, Overlay, Game and Tavern. The
	/// EventSystem's UI module (Navigate, Submit, Cancel) reads an action asset too. An action asset
	/// can be limited to a set of devices (<c>InputActionAsset.devices</c>): while blocking, each
	/// asset in play is limited to every device but the keyboard, so none of the game's actions
	/// sees a key. The mod reads the keyboard device itself, which is untouched. The asset's own
	/// device list is put back when blocking ends. <c>PlayerInput</c> rewrites that list when it
	/// pairs devices again (a scheme switch), so the check runs every frame.
	///
	/// The game also polls a few keys through the old <c>UnityEngine.Input</c> class, which this
	/// does not reach: "press any key" on the title screen and in the credits, Shift and Ctrl as
	/// click modifiers, and the calendar's own close key. The screens that meet those deal with them.
	///
	/// The UI module is a second path: it sends Submit to whatever uGUI control is selected, and a
	/// click (or the mod's own synthetic click) selects a button. While blocking, <see cref="Tick"/>
	/// clears that selection every frame, unless it is a text field the player is typing in.
	///
	/// Blocking is on only while focus mode is active AND a mod screen is focused AND that screen
	/// does not hand the raw keyboard to the game. With no mod screen up (loading) the game keeps
	/// all its keys.
	/// </summary>
	public static class FocusMode {
		public static bool Active { get; private set; }

		/// <summary>True while the game's keyboard actions are being kept from it.</summary>
		public static bool Blocking => BlockingScreen != null;

		private static int _latchFrame = -1;
		private static Screen _latched;

		// The screen that blocks the game's keys: the one this frame's tick saw, even after it has
		// left the stack. A key the mod acts on can close the screen that was blocking; the game,
		// polling later in the same frame, must still not see that key.
		private static Screen BlockingScreen => _latchFrame == UnityEngine.Time.frameCount ? _latched : BlockingScreenNow;

		private static Screen BlockingScreenNow {
			get {
				if (!Active) return null;
				var screen = ScreenManager.Current;
				return screen != null && !screen.CapturesRawInput ? screen : null;
			}
		}

		// Each asset the mod has limited, with the device list it had before (null = all devices).
		private static readonly Dictionary<InputActionAsset, InputDevice[]> _limited = new Dictionary<InputActionAsset, InputDevice[]>();
		private static readonly List<InputActionAsset> _inPlay = new List<InputActionAsset>();

		/// <summary>Turn focus mode off and give every asset its devices back (module unload).</summary>
		public static void Reset() => Set(false);

		public static void Set(bool on) {
			if (on == Active) return;
			_latchFrame = -1;
			_latched = null;
			Active = on;
			if (!on) ReleaseAll();
		}

		/// <summary>Per frame, before the mod's input poll. The game's scripts run after the mod's
		/// tick (the host's ticker runs first), so a key is kept from the game in the frame it is
		/// pressed.</summary>
		public static void Tick() {
			_latched = BlockingScreenNow;
			_latchFrame = UnityEngine.Time.frameCount;
			if (_latched == null) {
				ReleaseAll();
				return;
			}
			try {
				HoldScheme();
				FindAssets(_inPlay);
				foreach (var asset in _inPlay) Limit(asset);
			} catch (Exception e) {
				LogOnce.Error("[focus] keeping the keyboard from the game threw", e);
			}

			var eventSystem = EventSystem.current;
			if (eventSystem == null || eventSystem.currentSelectedGameObject == null) return;
			if (UI.Controls.GameState.TypingInField) return;
			eventSystem.SetSelectedGameObject(null);
		}

		// The game's action assets in play now: the current scene's PlayerInput, and the UI module's.
		private static void FindAssets(List<InputActionAsset> into) {
			into.Clear();
			var gamepads = GamepadManager.Instance;
			var player = gamepads != null ? gamepads.GetPlayerInput() : null;
			if (player != null && player.actions != null) into.Add(player.actions);
			var module = EventSystem.current != null ? EventSystem.current.currentInputModule as InputSystemUIInputModule : null;
			if (module != null && module.actionsAsset != null && !into.Contains(module.actionsAsset)) into.Add(module.actionsAsset);
		}

		private static void Limit(InputActionAsset asset) {
			var current = asset.devices;
			if (current.HasValue && !HasKeyboard(current.Value) && HasVirtuals(current.Value) && _limited.ContainsKey(asset)) return;
			// First time, or the game set the list again since (a re-pairing): remember what it set.
			_limited[asset] = current.HasValue ? Copy(current.Value) : null;
			var without = new List<InputDevice>();
			var from = current.HasValue ? (IEnumerable<InputDevice>)current.Value : InputSystem.devices;
			foreach (var device in from)
				if (!Input.RealKeyboard.IsReal(device)) without.Add(device);
			// The game's virtual devices stay, whatever the game paired: the mod presses the game's
			// actions through them (GameActions), as the on-screen prompts do. A prompt bound to the
			// mouse (Continue in a conversation) clicks the virtual mouse; with the scheme held, the
			// game would not pair it on use.
			foreach (var device in GameVirtuals())
				if (!without.Contains(device)) without.Add(device);
			asset.devices = without.ToArray();
		}

		// The game's PlayerInput switches control scheme when a device it has not paired is used,
		// and pairs the real keyboard again; the key that made it switch then reaches the game's
		// actions before the next tick can take the keyboard away. While the mod holds the
		// keyboard the scheme stays as it is.
		private static PlayerInput _held;
		private static bool _heldWas;

		private static void HoldScheme() {
			var gamepads = GamepadManager.Instance;
			var player = gamepads != null ? gamepads.GetPlayerInput() : null;
			if (player == _held) return;
			LetSchemeGo();
			if (player == null) return;
			_held = player;
			_heldWas = player.neverAutoSwitchControlSchemes;
			player.neverAutoSwitchControlSchemes = true;
		}

		private static void LetSchemeGo() {
			if (_held != null) {
				try { _held.neverAutoSwitchControlSchemes = _heldWas; } catch (Exception e) { Main.Log?.Error("[focus] giving the scheme back threw: " + e); }
			}
			_held = null;
		}

		private static void ReleaseAll() {
			LetSchemeGo();
			if (_limited.Count == 0) return;
			foreach (var pair in _limited) {
				try {
					if (pair.Key != null) pair.Key.devices = pair.Value;
				} catch (Exception e) {
					Main.Log?.Error("[focus] giving the keyboard back threw: " + e);
				}
			}
			_limited.Clear();
		}

		// VirtualInputManager's keyboard, mouse and gamepad, and any keyboard named as its.
		private static IEnumerable<InputDevice> GameVirtuals() {
			var manager = VirtualInputManager.Instance;
			if (manager != null) {
				if (manager.virtualKeyboard != null && manager.virtualKeyboard.added) yield return manager.virtualKeyboard;
				if (manager.virtualMouse != null && manager.virtualMouse.added) yield return manager.virtualMouse;
				if (manager.virtualGamepad != null && manager.virtualGamepad.added) yield return manager.virtualGamepad;
			}
			foreach (var device in InputSystem.devices)
				if (Input.RealKeyboard.IsVirtual(device)) yield return device;
		}

		private static bool HasVirtuals(UnityEngine.InputSystem.Utilities.ReadOnlyArray<InputDevice> devices) {
			foreach (var device in GameVirtuals()) {
				bool found = false;
				foreach (var d in devices) if (d == device) { found = true; break; }
				if (!found) return false;
			}
			return true;
		}

		private static bool HasKeyboard(UnityEngine.InputSystem.Utilities.ReadOnlyArray<InputDevice> devices) {
			foreach (var device in devices)
				if (Input.RealKeyboard.IsReal(device)) return true;
			return false;
		}

		private static InputDevice[] Copy(UnityEngine.InputSystem.Utilities.ReadOnlyArray<InputDevice> devices) {
			var copy = new InputDevice[devices.Count];
			for (int i = 0; i < copy.Length; i++) copy[i] = devices[i];
			return copy;
		}
	}
}
