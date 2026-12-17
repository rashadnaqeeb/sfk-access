using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SFKAccess.UI.Controls {
	/// <summary>
	/// Shows what the game shows when its own focus lands on a control, for one moment, and reads
	/// it. The game wires most of its hover panels (a hero's card, the kingdom level, the armory's
	/// counts) as Select and Deselect event triggers, the events its gamepad focus sends; this
	/// sends the same two around a read, so the text is the game's own, filled in by the game.
	/// No pointer events: those also shake the control and play its hover sound.
	/// </summary>
	public static class Hover {
		/// <summary>Select the control, run <paramref name="read"/>, deselect it. Null when the
		/// control is gone or the read throws.</summary>
		public static string Read(Component control, Func<string> read) {
			if (control == null) return null;
			var go = control.gameObject;
			var data = new BaseEventData(EventSystem.current);
			try {
				ExecuteEvents.Execute(go, data, ExecuteEvents.selectHandler);
				return read();
			} catch (Exception e) {
				LogOnce.Error("[hover] read on " + go.name, e);
				return null;
			} finally {
				try { ExecuteEvents.Execute(go, data, ExecuteEvents.deselectHandler); } catch (Exception e) { LogOnce.Error("[hover] deselect " + go.name, e); }
			}
		}

		/// <summary>Join the shown, non-empty texts, each cleaned, as one paragraph per text.</summary>
		public static string Texts(params TMPro.TMP_Text[] texts) {
			var parts = new System.Collections.Generic.List<string>();
			foreach (var t in texts) {
				if (t == null) continue;
				string s = TextUtil.StripRichText(t.text);
				if (!string.IsNullOrWhiteSpace(s)) parts.Add(s.Trim());
			}
			return parts.Count == 0 ? null : string.Join("\n", parts);
		}
	}
}
