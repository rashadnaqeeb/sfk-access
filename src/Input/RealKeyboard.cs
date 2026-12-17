using UnityEngine.InputSystem;

namespace SFKAccess.Input {
	/// <summary>
	/// The player's keyboard. The game adds a keyboard device of its own, "VirtualKeyboard", through
	/// which its on-screen prompts press their actions (<c>VirtualInputManager</c>); after such a
	/// press <c>Keyboard.current</c> may be that one. The mod reads keys only from the real one,
	/// and blocks only the real one from the game.
	/// </summary>
	public static class RealKeyboard {
		private const string VirtualName = "VirtualKeyboard";

		public static bool IsVirtual(InputDevice device) => device != null && device.name == VirtualName;

		/// <summary>A keyboard the player types on: not the game's virtual one.</summary>
		public static bool IsReal(InputDevice device) => device is Keyboard && !IsVirtual(device);

		private static Keyboard _last;

		public static Keyboard Current {
			get {
				var kb = Keyboard.current;
				if (kb != null && !IsVirtual(kb)) return _last = kb;
				if (_last != null && _last.added) return _last;
				foreach (var device in InputSystem.devices)
					if (device is Keyboard k && !IsVirtual(k)) return _last = k;
				return null;
			}
		}
	}
}
