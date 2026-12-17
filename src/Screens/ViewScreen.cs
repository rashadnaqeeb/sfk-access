using System;
using System.Collections.Generic;
using SFKAccess.UI;
using SFKAccess.UI.Graph;
using UnityEngine;

namespace SFKAccess.Screens {
	/// <summary>
	/// A screen over one of the game's own views: an overlay, a panel, a part of the title scene.
	/// The screen is active while the game shows the view and goes away with it; a subclass says
	/// how to find the view, how to tell it is shown, and what the screen contains.
	///
	/// The view is found once (<see cref="Locate"/>) and only the reference kept: everything spoken
	/// is read from the view at the moment of speaking. A view the game destroys (a scene change)
	/// is looked for again.
	///
	/// When the view turns to a new <see cref="Subject"/> while shown, the screen starts afresh in
	/// place: its name is spoken again and focus goes to the top.
	/// </summary>
	public abstract class ViewScreen<T>: Screen where T : Component {
		// How often a view that is not there is looked for. Finding may scan the scene.
		private const float LocateEvery = 0.5f;

		private T _view;
		private float _nextLocate;
		private int _shownSince = -1;
		private object _subject;
		private bool _subjectFailed;

		/// <summary>The live view while the screen is active, else null.</summary>
		protected T View { get; private set; }

		public override string Key => "view." + typeof(T).Name.ToLowerInvariant();
		public override int Layer => Layers.Panel;

		/// <summary>Find the view object, shown or not; null when it does not exist now. Called at
		/// most twice a second while the view is missing. Take it from where the game already holds
		/// it (a static <c>Instance</c>, a field of a manager) before searching the scene.</summary>
		protected abstract T Locate();

		/// <summary>Whether the game is showing the view now.</summary>
		protected abstract bool IsShown(T view);

		/// <summary>What the screen contains, declared fresh from the live view on every render.</summary>
		protected abstract void Build(GraphBuilder b, T view);

		/// <summary>The screen's spoken name: usually the view's own title text. Null is silent.</summary>
		protected virtual string Title(T view) => null;

		/// <summary>What the view is showing, when one view object serves many things in turn. When
		/// it changes, the screen starts afresh. Null means the view has no such subject.</summary>
		protected virtual object Subject(T view) => null;

		/// <summary>Escape. The default does nothing: a view with a close button or a back handler
		/// says so here.</summary>
		protected virtual void Close(T view) { }

		/// <summary>The current view. The default keeps the one <see cref="Locate"/> found until the
		/// game destroys it.</summary>
		protected virtual T Resolve() {
			if (_view != null) return _view;
			if (Time.unscaledTime < _nextLocate) return null;
			_nextLocate = Time.unscaledTime + LocateEvery;
			_view = Locate();
			return _view;
		}

		public sealed override bool IsActive() {
			var view = Resolve();
			bool shown;
			try {
				shown = view != null && IsShown(view);
			} catch (Exception e) {
				LogOnce.Error("[screens] IsShown threw for '" + Key + "'", e);
				shown = false;
			}
			if (!shown) {
				View = null;
				_subject = null;
				_shownSince = -1;
				return false;
			}
			// A view counts from the frame after it appears: the game fills in its texts while
			// showing it. A view swapped or turned to a new subject starts afresh in place.
			object subject;
			try {
				subject = Subject(view);
			} catch (Exception e) {
				if (!_subjectFailed) Main.Log?.Error("[screens] Subject threw for '" + Key + "': " + e.Message);
				_subjectFailed = true;
				subject = _subject;
			}
			if (_shownSince < 0 || !ReferenceEquals(view, View) || !Equals(subject, _subject)) {
				ScreenManager.NoteArrival();
				if (_shownSince >= 0) ScreenManager.Restart(this);
				View = view;
				_subject = subject;
				_shownSince = Time.frameCount;
			}
			return Time.frameCount > _shownSince;
		}

		public sealed override string ScreenName => View != null ? Title(View) : null;

		public sealed override void Build(GraphBuilder b) {
			if (View != null) Build(b, View);
		}

		public override IEnumerable<ElementAction> GetActions() {
			yield return new ElementAction(ActionIds.Back, () => {
				if (View != null) Close(View);
			});
		}
	}
}
