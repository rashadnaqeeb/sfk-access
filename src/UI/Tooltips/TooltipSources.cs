using UnityEngine.EventSystems;

namespace SFKAccess.UI.Tooltips {
	/// <summary>Which pointer handlers are tooltip triggers. The game's tooltips are all driven by
	/// pointer-enter (<see cref="TooltipReader"/>), and the mod does not yet know any handler that
	/// never shows one, so every handler might.</summary>
	public static class TooltipSources {
		/// <summary>Whether a pointer handler never shows a tooltip (a highlight, a sound).</summary>
		public static bool NeverATooltip(IPointerEnterHandler handler) => false;
	}
}
