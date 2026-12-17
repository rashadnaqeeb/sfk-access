using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SFKAccess.UI.Controls {
	/// <summary>
	/// Shows the game where the mod's focus is, as the mouse resting there would, for a sighted
	/// onlooker: the control's own highlight and its list scrolled so that it can be seen.
	///
	/// The pointer is sent over the control as the mouse would be: every pointer handler on it
	/// gets the enter, and the exit when focus moves off. So the Selectable takes its highlighted
	/// look, the game's UIClickable shakes it and plays the hover sound, and its EventTriggers show
	/// the tooltip. A control with no tooltip of its own shows the one on the text that names it,
	/// or on its row when the row holds no other control (<see cref="Tooltips.TooltipReader.Quiet"/>).
	/// A move to something with no UIClickable plays the hover sound here, so every move sounds; a
	/// move that went round from one end of a list to the other also plays the game's drop sound.
	///
	/// The tooltip stays until focus moves off the control.
	/// </summary>
	public static class FocusShow {
		private static Component _shown;

		/// <summary>A move the player made, to this control (null for a line with no game object):
		/// the game's hover sound, unless the control's UIClickable plays it when the pointer comes over.</summary>
		public static void Moved(Component to) {
			if (to != null && to.GetComponent<SuperFantasyKingdom.UI.UIClickable>() is SuperFantasyKingdom.UI.UIClickable own && own.isActiveAndEnabled) return;
			Play(HoverSound);
		}

		/// <summary>The move went round from one end of a list to the other.</summary>
		public static void Wrapped() => Play(WrapSound);

		/// <summary>The text of the game's tooltip while it shows for <paramref name="control"/>,
		/// the focus. Null for another control, or when none shows.</summary>
		public static string ShownTip(Component control) {
			if (control == null || !ReferenceEquals(control, _shown)) return null;
			var tooltips = SuperFantasyKingdom.TooltipManager.Instance;
			return tooltips != null && tooltips.IsOpen() && tooltips.text != null ? tooltips.text.text : null;
		}

		// What the game plays when the mouse comes over a button (UIClickable), and when something
		// is dropped into place.
		private const string HoverSound = "event:/SFX/UI/Button", WrapSound = "event:/SFX/UI/Drop";

		private static void Play(string sound) {
			try {
				if (FMODUnity.RuntimeManager.IsInitialized) FMODUnity.RuntimeManager.PlayOneShot(sound);
			} catch (Exception e) {
				Graph.GraphErrors.Report("focus sound threw: " + e.Message);
			}
		}

		/// <summary>The game object focus is on now, or null for none. Called every frame.</summary>
		public static void On(Component control) {
			if (ReferenceEquals(control, _shown)) return;
			var left = _shown;
			_shown = control;
			try {
				TipDown();
				Point(left, over: false);
				if (control == null) return;
				Point(control, over: true);
				ScrollTo(control);
				// No tooltip of its own: the one on its name or its row.
				var tooltips = SuperFantasyKingdom.TooltipManager.Instance;
				if (tooltips != null && !tooltips.IsOpen()) Tooltips.TooltipReader.Quiet(control, keep: true);
			} catch (Exception e) {
				Graph.GraphErrors.Report("showing the focus threw: " + e.Message);
			}
		}

		// The pointer over or off the control: every handler on it, as the mouse.
		private static readonly List<MonoBehaviour> _handlers = new List<MonoBehaviour>();
		private static void Point(Component control, bool over) {
			if (control == null) return; // also a destroyed one
			var eventSystem = EventSystem.current;
			if (eventSystem == null) return;
			var pointer = new PointerEventData(eventSystem) { pointerEnter = control.gameObject };
			control.GetComponents(_handlers);
			foreach (var handler in _handlers) {
				if (handler == null || !handler.isActiveAndEnabled) continue;
				try {
					if (over) (handler as IPointerEnterHandler)?.OnPointerEnter(pointer);
					else (handler as IPointerExitHandler)?.OnPointerExit(pointer);
				} catch (Exception e) {
					Graph.GraphErrors.Report("the pointer " + (over ? "over " : "off ") + control.name + " threw: " + e.Message);
				}
			}
		}

		// The object whose tooltip a read left up, and its handlers, sent the pointer's exit when focus moves.
		private static GameObject _tipAt;
		private static List<IPointerExitHandler> _tipHandlers;

		/// <summary>A quiet read for the focus (<see cref="Tooltips.TooltipReader.Quiet"/>) left the
		/// game's tooltip up, shown by the pointer over <paramref name="at"/>: these handlers take it
		/// down when focus moves off.</summary>
		public static void TipShown(GameObject at, List<IPointerExitHandler> handlers) {
			if (_tipAt != null && _tipAt != at) TipDown();
			_tipAt = at;
			_tipHandlers = handlers;
		}

		/// <summary>Show the focus's tooltip again, after a read of another took it down: its
		/// tooltip triggers alone, so it does not shake again.</summary>
		public static void TipAgain() {
			var eventSystem = EventSystem.current;
			if (eventSystem == null) return;
			if (_shown != null) {
				var own = new List<IPointerExitHandler>();
				_shown.GetComponents(own);
				Enter(_shown.gameObject, own, eventSystem);
			}
			if (_tipAt != null && _tipHandlers != null) Enter(_tipAt, _tipHandlers, eventSystem);
		}

		private static void Enter(GameObject at, List<IPointerExitHandler> handlers, EventSystem eventSystem) {
			var pointer = new PointerEventData(eventSystem) { pointerEnter = at };
			foreach (var handler in handlers) {
				if (!(handler is IPointerEnterHandler enter) || handler is SuperFantasyKingdom.UI.UIClickable || handler is Selectable) continue;
				if (handler is Behaviour behaviour && (behaviour == null || !behaviour.isActiveAndEnabled)) continue;
				try {
					enter.OnPointerEnter(pointer);
				} catch (Exception e) {
					Graph.GraphErrors.Report("showing the tooltip again threw: " + e.Message);
				}
			}
		}

		private static void TipDown() {
			var at = _tipAt;
			var handlers = _tipHandlers;
			_tipAt = null;
			_tipHandlers = null;
			if (at == null || handlers == null) return; // also a destroyed one
			var eventSystem = EventSystem.current;
			if (eventSystem == null) return;
			var pointer = new PointerEventData(eventSystem) { pointerEnter = at };
			foreach (var handler in handlers) {
				if (handler is Behaviour behaviour && (behaviour == null || !behaviour.isActiveAndEnabled)) continue;
				try {
					handler.OnPointerExit(pointer);
				} catch (Exception e) {
					Graph.GraphErrors.Report("taking the tooltip down threw: " + e.Message);
				}
			}
		}

		// Move every list the control is in just far enough that the whole control is inside its window.
		private static void ScrollTo(Component control) {
			var target = control.transform as RectTransform;
			if (target == null) return;
			for (var scroll = control.GetComponentInParent<ScrollRect>(); scroll != null;
				scroll = scroll.transform.parent != null ? scroll.transform.parent.GetComponentInParent<ScrollRect>() : null) {
				if (scroll.content == null || !target.IsChildOf(scroll.content)) continue;
				var window = scroll.viewport != null ? scroll.viewport : (RectTransform)scroll.transform;
				var item = RectTransformUtility.CalculateRelativeRectTransformBounds(window, target);
				Vector2 shift = Vector2.zero;
				if (scroll.vertical) shift.y = Into(item.min.y, item.max.y, window.rect.yMin, window.rect.yMax, keepMax: true);
				if (scroll.horizontal) shift.x = Into(item.min.x, item.max.x, window.rect.xMin, window.rect.xMax, keepMax: false);
				if (shift == Vector2.zero) continue;
				scroll.StopMovement();
				scroll.content.position += window.TransformVector(shift);
			}
		}

		// How far to move a span so it lies inside a window. One longer than the window shows its
		// start: the top (the larger y), or the left (the smaller x).
		private static float Into(float min, float max, float low, float high, bool keepMax) {
			if (max - min > high - low) return keepMax ? high - max : low - min;
			if (max > high) return high - max;
			return min < low ? low - min : 0f;
		}

		/// <summary>Take the highlight off and forget the focus (module Dispose).</summary>
		public static void Reset() {
			try {
				TipDown();
				Point(_shown, over: false);
			} catch (Exception e) {
				Graph.GraphErrors.Report("taking the highlight off threw: " + e.Message);
			}
			_shown = null;
		}
	}
}
