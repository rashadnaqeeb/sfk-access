using System.Collections.Generic;
using SFKAccess.Screens.Hud;
using SuperFantasyKingdom;
using SuperFantasyKingdom.UI;
using UnityEngine;

namespace SFKAccess.Events {
	/// <summary>
	/// Resources the player tracks: Enter on a counter in the HUD's resources toggles it, and a
	/// tracked counter's line is said whenever its number changes (checked once a second, so a
	/// counter that ticks fast is said at most that often). Tracking lasts the session: the game
	/// loads the kingdom anew each morning, so a counter is known by its place, not its object.
	/// </summary>
	internal static class TrackedResources {
		private static readonly HashSet<string> _tracked = new HashSet<string>();
		private static readonly Dictionary<string, string> _last = new Dictionary<string, string>();

		/// <summary>A counter's identity across the kingdom's reloads: its path in the scene. Not its
		/// resource, since several counters show the same one (glory and stars twice each).</summary>
		public static string KeyOf(UIResourceAmount amount) {
			string path = "";
			for (var t = amount.transform; t != null; t = t.parent) path = t.name + "/" + path;
			return path;
		}

		public static bool IsTracked(UIResourceAmount amount) => amount != null && _tracked.Contains(KeyOf(amount));

		/// <summary>Track the counter, or stop. The answer says which.</summary>
		// loc-used: hud.track.on, hud.track.off
		public static string Toggle(UIResourceAmount amount) {
			if (amount == null) return null;
			string key = KeyOf(amount);
			bool on = _tracked.Add(key);
			if (!on) _tracked.Remove(key);
			_last[key] = HudLines.AmountText(amount);
			return Loc.T(on ? "hud.track.on" : "hud.track.off", new { name = HudLines.ResourceName(amount) });
		}

		public static void Register() {
			GameEvents.Kingdom("tracked_resources", "game", "events.setting.tracked_resources", e => e.Every(1.0, () => {
				if (_tracked.Count == 0) return;
				var header = UIManager.Instance != null ? UIManager.Instance.transform.Find("UI/HeaderNEW") : null;
				if (header == null) return;
				foreach (var amount in header.GetComponentsInChildren<UIResourceAmount>(true)) {
					string key = KeyOf(amount);
					if (!_tracked.Contains(key)) continue;
					string now = HudLines.AmountText(amount);
					if (_last.TryGetValue(key, out var before) && before == now) continue;
					bool first = before == null;
					_last[key] = now;
					if (!first) e.Say(HudLines.Line(amount));
				}
			}));
		}
	}
}
