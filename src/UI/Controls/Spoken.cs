using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace SFKAccess.UI.Controls {
	/// <summary>
	/// The words for the pieces the game's views are built from, read from the live piece at the
	/// moment of speaking: several parts joined as a spoken list, the texts under an object. A screen composes a line from these instead of gluing
	/// text itself.
	/// </summary>
	public static class Spoken {
		/// <summary>The parts that have something to say, joined as a spoken list. Null when none has.</summary>
		public static string Join(IEnumerable<string> parts) {
			var said = new List<string>();
			if (parts != null)
				foreach (string part in parts)
					if (!string.IsNullOrWhiteSpace(part)) said.Add(part.Trim());
			return said.Count == 0 ? null : string.Join(", ", said);
		}

		/// <summary>The same for parts listed in place.</summary>
		public static string Join(params string[] parts) => Join((IEnumerable<string>)parts);

		/// <summary>Every shown, non-empty text under an object, joined, in the order the object
		/// holds them. The game uses both TextMeshPro and Unity's older Text.</summary>
		public static string Texts(Component root) {
			if (root == null) return null;
			var parts = new List<string>();
			foreach (var graphic in root.GetComponentsInChildren<UnityEngine.UI.Graphic>(false)) {
				string said = TextOf(graphic);
				if (said != null && GraphBuilderControls.Shown(graphic)) parts.Add(said);
			}
			return Join(parts);
		}

		/// <summary>The text a graphic shows when it is a text of either kind, else null.</summary>
		public static string TextOf(UnityEngine.UI.Graphic graphic) {
			switch (graphic) {
				case TMP_Text tmp: return tmp.text;
				case UnityEngine.UI.Text legacy: return legacy.text;
				default: return null;
			}
		}
	}
}
