using System;
using System.Collections.Generic;
using SuperFantasyKingdom;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SFKAccess.UI.Tooltips {
	/// <summary>
	/// From a live game control to what its tooltip shows, without the mouse.
	///
	/// The game has one tooltip, <c>TooltipManager</c>: a box of rich text. A control shows it
	/// when the pointer enters it: its <c>OnPointerEnter</c> (or <c>OnEnter</c>) builds the text
	/// and calls <c>TooltipManager.Display</c>, which sets the text at once. So a read sends the
	/// pointer-enter the mouse would send and takes the text. The game builds the text for the
	/// moment of showing, so it is read once and not watched.
	///
	/// Every tooltip is spoken whole with its control, as the control's description
	/// (<see cref="DescriptionOf"/>): the one <see cref="Controls.FocusShow"/> shows for the focus,
	/// or one read quietly, shown and taken down in the same frame. The map reads the tooltips of
	/// what stands on a tile with <see cref="Read"/>.
	/// </summary>
	public static class TooltipReader {
		// How far above a control its slot may be.
		private const int MaxAncestors = 4;

		/// <summary>What a control's tooltip shows, or null when it has none. Sends the pointer as
		/// the mouse would (a shake, the hover sound) and takes it off again.</summary>
		public static string Read(Component control) {
			if (control == null) return null;
			var target = control.transform;
			if (!target.gameObject.activeInHierarchy) return null;
			try {
				for (int i = 0; i <= MaxAncestors && target != null; i++, target = target.parent) {
					string text = Drive(target.gameObject);
					if (!string.IsNullOrWhiteSpace(text)) return text;
					if (target.GetComponent<Canvas>() != null) break;
				}
				return null;
			} catch (Exception e) {
				Main.Log?.Error("[tooltip] reading " + control.name + " threw: " + e);
				return null;
			}
		}

		/// <summary>The text the game's tooltip shows while <paramref name="show"/> has run, before
		/// <paramref name="hide"/>: for a widget whose own hover method builds the tooltip (a
		/// resource counter's <c>OnEnter</c>). Null when it shows nothing new.</summary>
		public static string Capture(Action show, Action hide) {
			var tooltips = TooltipManager.Instance;
			var text = tooltips != null ? tooltips.text : null;
			if (text == null) return null;
			string before = text.text;
			bool wasOpen = tooltips.IsOpen();
			try {
				show();
				string now = text.text;
				return (tooltips.IsOpen() && (!wasOpen || now != before)) ? now : null;
			} catch (Exception e) {
				LogOnce.Error("[tooltip] capture", e);
				return null;
			} finally {
				try { hide(); } catch (Exception e) { LogOnce.Error("[tooltip] capture hide", e); }
			}
		}

		/// <summary>The name a control's tooltip gives it, read without showing the tooltip. The
		/// game's tooltips can only be read by showing them, so there is none yet.</summary>
		public static string NameOf(Component control) => null;

		/// <summary>The tooltip of a control, all of it, spoken with the control as its
		/// description. A line that only repeats <paramref name="said"/> (the control's name and
		/// value) is left out. The
		/// tooltip FocusShow has up for the focus is read as it shows; any other is read quietly
		/// (<see cref="Quiet"/>).</summary>
		public static string DescriptionOf(Component control, params string[] said)
			=> Describe(Controls.FocusShow.ShownTip(control) ?? Quiet(control, keep: false), said);

		/// <summary>A tooltip text as one spoken line: its paragraphs cleaned and joined, without
		/// any that only repeats what the node already says (<paramref name="said"/>: its name,
		/// its value). Null when nothing is left.</summary>
		public static string Describe(string text, params string[] said) {
			if (string.IsNullOrWhiteSpace(text)) return null;
			var line = new System.Text.StringBuilder();
			foreach (string paragraph in TextUtil.Paragraphs(text)) {
				string clean = TextUtil.StripRichText(paragraph).Trim();
				if (clean.Length == 0 || Repeats(clean, said)) continue;
				if (line.Length > 0) line.Append(".!?:;,\u3002".IndexOf(line[line.Length - 1]) >= 0 ? " " : ". ");
				line.Append(clean);
			}
			return line.Length == 0 ? null : line.ToString();
		}

		private static bool Repeats(string paragraph, string[] said) {
			if (said == null) return false;
			foreach (var s in said)
				if (!string.IsNullOrWhiteSpace(s) && string.Equals(paragraph, TextUtil.StripRichText(s).Trim(), StringComparison.OrdinalIgnoreCase)) return true;
			return false;
		}

		// The last quiet read, so a description asked for again soon does not show the tooltip again.
		private static int _quietId, _quietFrame = -1000;
		private static string _quietText;
		private const int QuietFrames = 30;

		/// <summary>
		/// The text a control's tooltip shows, read the quiet way: the pointer is sent only to its
		/// tooltip triggers (an EventTrigger, a widget's own hover), not to its Selectables (the
		/// highlight, <see cref="Controls.FocusShow"/>'s) or its UIClickable (a shake and the hover
		/// sound). Tried on the control, then on the text that names it, then on its row when the
		/// row holds no other control: a slot's tooltip shared by several controls is none of
		/// theirs.
		///
		/// With <paramref name="keep"/> (FocusShow, for the focus) the tooltip stays shown, and
		/// FocusShow takes it down when focus moves; without, it is taken down in the same frame,
		/// so it is never seen.
		/// </summary>
		public static string Quiet(Component control, bool keep) {
			if (control == null || !control.gameObject.activeInHierarchy) return null;
			int id = control.GetInstanceID();
			if (!keep && id == _quietId && Time.frameCount - _quietFrame < QuietFrames) return _quietText;
			string text = null;
			try {
				if (!QuietDrive(control.gameObject, keep, out text)) {
					var label = Controls.ControlLabels.TextOf(control);
					var row = control.transform.parent;
					if (label != null && label.gameObject != control.gameObject && QuietDrive(label.gameObject, keep, out text)) { }
					else if (row != null && control is UnityEngine.UI.Selectable
						&& row.GetComponentsInChildren<UnityEngine.UI.Selectable>(false).Length == 1) QuietDrive(row.gameObject, keep, out text);
				}
			} catch (Exception e) {
				LogOnce.Error("[tooltip] quiet read of " + control.name, e);
				text = null;
			}
			_quietId = id;
			_quietFrame = Time.frameCount;
			_quietText = text;
			return text;
		}

		// The pointer over one object's tooltip triggers. False when it has none.
		private static bool QuietDrive(GameObject target, bool keep, out string shown) {
			shown = null;
			var tooltips = TooltipManager.Instance;
			var eventSystem = EventSystem.current;
			if (tooltips == null || tooltips.text == null || eventSystem == null) return false;
			var handlers = new List<IPointerEnterHandler>();
			target.GetComponents(handlers);
			handlers.RemoveAll(h => h is UnityEngine.UI.Selectable || h is SuperFantasyKingdom.UI.UIClickable
				|| (h is Behaviour b && !b.isActiveAndEnabled));
			if (handlers.Count == 0) return false;

			var pointer = new PointerEventData(eventSystem) { pointerEnter = target };
			var text = tooltips.text;
			string before = text.text;
			bool wasOpen = tooltips.IsOpen();
			// The game sets the text when it shows the tooltip: a mark left in it tells a tooltip
			// shown again with the same words from none.
			const string mark = "\u0001";
			text.text = mark;
			try {
				foreach (var handler in handlers) handler.OnPointerEnter(pointer);
				if (tooltips.IsOpen() && text.text != mark) shown = text.text;
			} finally {
				if (text.text == mark) text.text = before;
				var exits = new List<IPointerExitHandler>();
				foreach (var handler in handlers)
					if (handler is IPointerExitHandler exit) exits.Add(exit);
				if (keep && shown != null) Controls.FocusShow.TipShown(target, exits);
				else {
					foreach (var exit in exits) exit.OnPointerExit(pointer);
					// A tooltip the focus had up before this read comes back.
					if (wasOpen) Controls.FocusShow.TipAgain();
				}
			}
			return true;
		}

		// Send the pointer over one object and take the tooltip it shows, with the description
		// some things add in the fixed box at the screen's edge (a deposit's keyword). Null when
		// it shows none. A mark left in each text tells words shown again from none: the tooltip
		// may already be up with the same words (the game's own pointer over the same thing).
		private static string Drive(GameObject target) {
			var tooltips = TooltipManager.Instance;
			var eventSystem = EventSystem.current;
			if (tooltips == null || tooltips.text == null || eventSystem == null) return null;
			var handlers = new List<IPointerEnterHandler>();
			target.GetComponents(handlers);
			handlers.RemoveAll(h => h is UnityEngine.UI.Selectable);
			if (handlers.Count == 0) return null;

			var pointer = new PointerEventData(eventSystem) { pointerEnter = target };
			var text = tooltips.text;
			var overlays = OverlayManager.Instance;
			var fixedText = overlays != null ? overlays.textFixedTooltip : null;
			const string mark = "\u0001";
			string before = text.text, fixedBefore = fixedText != null ? fixedText.text : null;
			// Some things show their tooltip only when none is up (a building's title): take down
			// the one the game's own pointer may have up. It comes back with the pointer.
			if (tooltips.IsOpen()) tooltips.Hide();
			text.text = mark;
			if (fixedText != null) fixedText.text = mark;
			string shown = null;
			try {
				foreach (var handler in handlers) {
					if (handler is Behaviour behaviour && !behaviour.isActiveAndEnabled) continue;
					handler.OnPointerEnter(pointer);
				}
				if (tooltips.IsOpen() && text.text != mark) shown = text.text;
				if (shown != null && fixedText != null && fixedText.text != mark && !string.IsNullOrWhiteSpace(fixedText.text))
					shown += "\n" + fixedText.text;
			} finally {
				if (text.text == mark) text.text = before;
				if (fixedText != null && fixedText.text == mark) fixedText.text = fixedBefore;
				foreach (var handler in handlers)
					if (handler is IPointerExitHandler exit && (!(handler is Behaviour b) || b.isActiveAndEnabled)) exit.OnPointerExit(pointer);
			}
			return shown;
		}
	}
}
