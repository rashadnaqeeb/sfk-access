using System;
using System.Collections;
using System.Reflection;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.UI;

namespace SFKAccess.UI.Controls {
	/// <summary>
	/// The key a game control was made for, taken from the handler the game attached to it.
	///
	/// The game builds its catalog pages (achievements, units, relics, the jail, the armory) as
	/// rows of picture buttons, and each button knows which entry it is only through the lambda
	/// the game gave its click or hover: <c>() =&gt; OnSelect(key)</c>. Nothing else on the button
	/// names the entry, and the page shows an entry's title only while it is hovered. So this reads
	/// the lambda's captured variables, by reflection: the runtime listeners of a
	/// <see cref="Button"/>'s onClick and of its <see cref="EventTrigger"/> entries live in
	/// UnityEvent's private call list, and the captured key in a compiler-made class. It is a last
	/// resort, kept to this one class.
	///
	/// What counts as the key, first found wins: a captured string named "key"; then any captured
	/// string; then the name of a captured game asset (an achievement); then a captured number.
	/// </summary>
	public static class HandlerKey {
		private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

		private static FieldInfo _calls;        // UnityEventBase.m_Calls
		private static FieldInfo _runtimeCalls; // InvokableCallList.m_RuntimeCalls
		private static bool _broken;

		/// <summary>The key of the control's entry, or null when it has none that can be read.</summary>
		public static string Of(Component control) {
			if (control == null || _broken) return null;
			try {
				string key = null;
				var button = control.GetComponent<Button>();
				if (button != null) key = FromEvent(button.onClick);
				if (key != null) return key;
				var trigger = control.GetComponent<EventTrigger>();
				if (trigger != null)
					foreach (var entry in trigger.triggers) {
						key = FromEvent(entry.callback);
						if (key != null) return key;
					}
				return null;
			} catch (Exception e) {
				_broken = true;
				LogOnce.Error("[handler key] reading a handler threw; catalog entries go unnamed", e);
				return null;
			}
		}

		private static string FromEvent(UnityEventBase evt) {
			if (evt == null) return null;
			if (_calls == null) {
				_calls = typeof(UnityEventBase).GetField("m_Calls", Fields);
				var list = _calls?.FieldType;
				_runtimeCalls = list?.GetField("m_RuntimeCalls", Fields);
				if (_calls == null || _runtimeCalls == null) {
					_broken = true;
					LogOnce.Warning("[handler key] UnityEvent's call list is not where it was");
					return null;
				}
			}
			var calls = _calls.GetValue(evt);
			if (!(_runtimeCalls.GetValue(calls) is IList runtime)) return null;
			foreach (var call in runtime) {
				var del = DelegateOf(call);
				string key = del != null ? FromTarget(del.Target) : null;
				if (key != null) return key;
			}
			return null;
		}

		// An InvokableCall keeps its delegate in a private field of a delegate type.
		private static Delegate DelegateOf(object call) {
			if (call == null) return null;
			for (var type = call.GetType(); type != null; type = type.BaseType)
				foreach (var field in type.GetFields(Fields | BindingFlags.DeclaredOnly))
					if (typeof(Delegate).IsAssignableFrom(field.FieldType)) return field.GetValue(call) as Delegate;
			return null;
		}

		private static string FromTarget(object target) {
			if (target == null) return null;
			var fields = target.GetType().GetFields(Fields);
			foreach (var f in fields)
				if (f.FieldType == typeof(string) && f.Name == "key") return (string)f.GetValue(target);
			foreach (var f in fields)
				if (f.FieldType == typeof(string)) return (string)f.GetValue(target);
			foreach (var f in fields)
				if (typeof(ScriptableObject).IsAssignableFrom(f.FieldType) && f.GetValue(target) is UnityEngine.Object o && o != null) return o.name;
			foreach (var f in fields)
				if (f.FieldType == typeof(int)) return ((int)f.GetValue(target)).ToString();
			return null;
		}
	}
}
