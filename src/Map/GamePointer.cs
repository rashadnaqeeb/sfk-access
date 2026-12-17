using System;
using HarmonyLib;
using SuperFantasyKingdom;
using UnityEngine;

namespace SFKAccess.Map {
	/// <summary>
	/// The map cursor stands in for the mouse where the game aims at a place rather than at a
	/// thing: the king's spells, the general's and the trapper's targets, the clock's day marker.
	/// All of them ask <c>GamepadManager.GetCursorWorldPosition</c> (and some
	/// <c>GetCursorPosition</c>, on the screen); while the mod holds the keyboard on the kingdom
	/// map both answer with the cursor's tile. The pattern is Stormwatcher's GamePointer.
	///
	/// The patch is installed on load and removed in <see cref="Dispose"/>; a fresh Harmony id per
	/// load keeps an old generation's unpatch from stripping a new one's.
	/// </summary>
	internal static class GamePointer {
		private static Harmony _harmony;

		/// <summary>True while the cursor is the game's pointer.</summary>
		public static bool Held => FocusMode.Active && KingdomMap.Loaded;

		internal static void Install() {
			if (_harmony != null) return;
			var harmony = new Harmony(SFKAccess.Main.Guid + ".pointer." + Guid.NewGuid().ToString("N"));
			try {
				var self = typeof(GamePointer);
				harmony.Patch(AccessTools.Method(typeof(GamepadManager), nameof(GamepadManager.GetCursorWorldPosition)),
					postfix: new HarmonyMethod(self, nameof(WorldPostfix)));
				harmony.Patch(AccessTools.Method(typeof(GamepadManager), nameof(GamepadManager.GetCursorPosition)),
					postfix: new HarmonyMethod(self, nameof(ScreenPostfix)));
				_harmony = harmony;
			} catch (Exception e) {
				SFKAccess.Main.Log?.Error("[pointer] the game's pointer could not be patched; aiming at places is off: " + e);
				try { harmony.UnpatchSelf(); } catch { }
			}
		}

		internal static void Dispose() {
			try { _harmony?.UnpatchSelf(); } catch (Exception e) { SFKAccess.Main.Log?.Error("[pointer] unpatch threw: " + e); }
			_harmony = null;
		}

		/// <summary>Where the cursor is in the world.</summary>
		public static Vector2 World => (Vector2)MapGrid.WorldOf(KingdomMap.Cursor.Position);

		// These run in the game's per-frame code: they never throw.
		private static void WorldPostfix(ref Vector2 __result) {
			try {
				if (Held) __result = World;
			} catch { }
		}

		private static void ScreenPostfix(ref Vector2 __result) {
			try {
				if (!Held || GameCamera.Instance == null) return;
				var camera = GameCamera.Instance.GetCamera();
				if (camera != null) __result = camera.WorldToScreenPoint(World);
			} catch { }
		}
	}
}
