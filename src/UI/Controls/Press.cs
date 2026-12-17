using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SFKAccess.UI.Controls {
	/// <summary>
	/// Presses the game's live controls with a real pointer click sent through Unity's event
	/// system, so the control's own handlers run: its listeners, its click and failed-click
	/// sounds, its tutorial locks. This is the mod's only way to activate a game control; a screen
	/// never calls the service the control would have called.
	///
	/// Unity's Button and Toggle act on a left click when shown and interactable. The game's
	/// <c>UIClickable</c> beside a control plays the hover and press sounds and the shake from the
	/// same pointer events.
	///
	/// <see cref="Left"/> and <see cref="Right"/> answer whether the control could be used, so the
	/// caller can speak the refusal when it could not.
	/// </summary>
	public static class Press {
		/// <summary>Left click. False when the control could not be used (see <see cref="CanPress"/>).</summary>
		public static bool Left(Component control) => Click(control, PointerEventData.InputButton.Left);

		/// <summary>Right click, for controls that have one.</summary>
		public static bool Right(Component control) => Click(control, PointerEventData.InputButton.Right);

		/// <summary>Whether a click would do the control's job now: it exists, is shown and enabled,
		/// nothing above it blocks it, and its own gate is open (Unity's interactable chain).</summary>
		public static bool CanPress(Component control) {
			if (!CanReceive(control)) return false;
			var selectable = control as Selectable ?? control.GetComponent<Selectable>();
			return selectable == null || selectable.IsInteractable();
		}

		/// <summary>The enabled state a node over this control says: it can be used, or the game is
		/// not showing it at all. A control the game has just hidden is going away with the next
		/// render and must not be read as "disabled" until then. Use this, not <see cref="CanPress"/>,
		/// for a node's enabled part.</summary>
		public static bool Usable(Component control) => !GraphBuilderControls.Shown(control) || CanPress(control);

		/// <summary>Whether Unity would deliver a click to the control at all: it exists, its object
		/// is shown, the component is enabled (some views disable the Button component instead of
		/// its interactable flag), and no CanvasGroup above it has switched interaction or raycasts
		/// off (the tutorial does that to lock the interface).</summary>
		public static bool CanReceive(Component control) {
			if (control == null || !control.gameObject.activeInHierarchy) return false;
			if (control is Behaviour behaviour && !behaviour.isActiveAndEnabled) return false;
			for (Transform t = control.transform; t != null; t = t.parent) {
				var group = t.GetComponent<CanvasGroup>();
				if (group == null || !group.enabled) continue;
				if (!group.interactable || !group.blocksRaycasts) return false;
				if (group.ignoreParentGroups) break;
			}
			return true;
		}

		/// <summary>Send pointer down, up and click to the control's GameObject. Returns whether the
		/// control could be used. A control that cannot be used gets no click.</summary>
		public static bool Click(Component control, PointerEventData.InputButton button) {
			bool usable = CanPress(control);
			if (!usable) return false;
			var eventSystem = EventSystem.current;
			if (eventSystem == null) return false;

			var target = control.gameObject;
			var data = Pointer(eventSystem, target, button);
			ExecuteEvents.Execute(target, data, ExecuteEvents.pointerDownHandler);
			ExecuteEvents.Execute(target, data, ExecuteEvents.pointerUpHandler);
			ExecuteEvents.Execute(target, data, ExecuteEvents.pointerClickHandler);
			ClearSelection(eventSystem);
			return usable;
		}

		// Pointer down selects a Selectable, and the game's UI module sends Enter to the selected
		// object later in the same frame. The key that caused this press must not press anything
		// again: not this control, and not one the click handler selected in its place. A text
		// field the click put the caret in keeps its selection.
		private static void ClearSelection(EventSystem eventSystem) {
			if (eventSystem.currentSelectedGameObject != null && !GameState.TypingInField) eventSystem.SetSelectedGameObject(null);
		}

		private static PointerEventData Pointer(EventSystem eventSystem, GameObject target, PointerEventData.InputButton button) {
			return new PointerEventData(eventSystem) {
				button = button,
				clickCount = 1,
				position = ScreenCentre(target),
				pointerPress = target,
				rawPointerPress = target,
				pointerClick = target,
				selectedObject = target,
				eligibleForClick = true,
				pointerCurrentRaycast = new RaycastResult { gameObject = target },
				pointerPressRaycast = new RaycastResult { gameObject = target },
			};
		}

		private static Vector2 ScreenCentre(GameObject target) {
			var rect = target.transform as RectTransform;
			if (rect == null) return Vector2.zero;
			var canvas = target.GetComponentInParent<Canvas>();
			Camera camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
			return RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(rect.rect.center));
		}

		// ---- the pointer over a control ----

		/// <summary>Tell an object the pointer has come over it, through Unity's event system, as
		/// the mouse would. For the game's views that act on what the mouse is over (the goods ring
		/// marks the good under the pointer).</summary>
		public static void PointerEnter(Component target) => Hover(target, ExecuteEvents.pointerEnterHandler);

		/// <summary>Tell an object the pointer has left it.</summary>
		public static void PointerExit(Component target) => Hover(target, ExecuteEvents.pointerExitHandler);

		private static void Hover<T>(Component target, ExecuteEvents.EventFunction<T> handler) where T : IEventSystemHandler {
			var eventSystem = EventSystem.current;
			if (target == null || eventSystem == null || !target.gameObject.activeInHierarchy) return;
			ExecuteEvents.Execute(target.gameObject, Pointer(eventSystem, target.gameObject, PointerEventData.InputButton.Left), handler);
		}
	}
}
