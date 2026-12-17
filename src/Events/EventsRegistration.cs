using SFKAccess.Input;
using SFKAccess.Map;
using SFKAccess.Map.Scanner;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SFKAccess.Events {
	/// <summary>
	/// The events area's entry points, called from <see cref="ModuleMain"/>: the history's keys, the
	/// events and their switches, the per-frame tick, and the undoing of all of it.
	/// </summary>
	internal static class EventsRegistration {
		public static void RegisterInput() {
			// Everywhere, so the history can be read under a popup too.
			Step("events.line.prev", Key.UpArrow, -1);
			Step("events.line.next", Key.DownArrow, 1);

			// A map key: it moves the map cursor, so it is live while the map has the keyboard.
			KingdomMap.Keys.Register("map.events.jump", "events.bind.jump", JumpToEvent)
				.AddBinding(Key.Home, shift: true);
		}

		private static void Step(string key, Key arrow, int by)
			=> InputManager.Register(key, "events.bind.line", InputCategory.Global, () => {
				if (!FocusMode.Active || GameEvents.History == null) return;
				GameEvents.History.Step(by);
				Tts.Speak(GameEvents.History.Current ?? Empty, interrupt: true);
			}).Fixed().AddBinding(arrow, alt: true).Repeating();

		private static string Empty => Loc.T("events.history.empty");

		/// <summary>Every event and its switch. Before the saved settings load.</summary>
		public static void RegisterSettings() {
			KingdomEvents.Register();
			TrackedResources.Register();
			CombatEvents.Register();
			TavernEvents.Register();
		}

		/// <summary>After the saved settings have loaded: the dispatcher, the history and the
		/// game's alert patch.</summary>
		public static void Start() {
			GameEvents.Start();
			KingdomEvents.Install();
			TavernEvents.Install();
		}

		public static void Tick() => GameEvents.Tick();

		public static void Dispose() {
			KingdomEvents.Dispose();
			TavernEvents.Dispose();
			GameEvents.Dispose();
		}

		// Move the map cursor to where the history's line happened. Through the scanner's jump, so
		// its Backspace brings the cursor back.
		private static void JumpToEvent() {
			var history = GameEvents.History;
			if (history == null) return;
			if (history.Count == 0) {
				Tts.Speak(Empty, interrupt: true);
				return;
			}
			var place = history.JumpPlace;
			if (place == null) {
				Tts.Speak(Loc.T("events.history.no_place"), interrupt: true);
				return;
			}
			KingdomScanner.Instance.JumpCursor(KingdomScanner.Pos(new Vector2Int(place.Value.X, place.Value.Y)));
		}
	}
}
