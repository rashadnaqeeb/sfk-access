using SuperFantasyKingdom;
using UnityEngine;

namespace SFKAccess.Screens.Game {
	/// <summary>
	/// A screen over one kind of overlay in the game's overlay frame. The view is the overlay the
	/// frame has open now (<see cref="OverlayScreen.Open"/>), asked for afresh every frame: one
	/// kind may have several objects (the merchant window serves the guests from one object and the
	/// laws and relics lists from another), and keeping the first one found missed the others.
	/// </summary>
	public abstract class OverlayView<T>: ViewScreen<T> where T : Component {
		protected sealed override T Locate() => OverlayScreen.Open(OverlayManager.Instance) as T;

		protected sealed override T Resolve() => Locate();
	}
}
