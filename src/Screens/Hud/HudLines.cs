using SFKAccess.UI;
using SFKAccess.UI.Controls;
using SFKAccess.UI.Graph;
using SFKAccess.UI.Tooltips;
using SuperFantasyKingdom.UI;

namespace SFKAccess.Screens.Hud {
	/// <summary>Lines for the game's small HUD widgets, wherever they appear: the title scene's
	/// throne room shows some of them too.</summary>
	public static class HudLines {
		/// <summary>A resource counter: a picture and a number. Its name is the first line of the
		/// tooltip it shows on hover (the game builds that from the resource's own title); the
		/// rest of the tooltip (storage, reserve) is its details.</summary>
		public static NodeVtable ResourceLine(GraphBuilder b, UIResourceAmount amount) {
			return b.Add(amount, () => GraphNodes.Text(() => Line(amount))
				.WithText(() => ResourceName(amount), () => Details(amount)));
		}

		/// <summary>The same in a run's HUD, where Enter tracks the counter: its changes are then
		/// said as they come (<see cref="Events.TrackedResources"/>).</summary>
		// loc-used: hud.tracked
		public static NodeVtable TrackedLine(GraphBuilder b, UIResourceAmount amount) {
			return b.Add(amount, () => {
				var node = GraphNodes.Text(() => Line(amount))
					.WithValue(() => Events.TrackedResources.IsTracked(amount) ? Loc.T("hud.tracked") : null, live: false)
					.WithText(() => ResourceName(amount), () => Details(amount));
				node.OnActivate = () => Tts.Speak(Events.TrackedResources.Toggle(amount), interrupt: true);
				return node;
			});
		}

		/// <summary>Name and number; just the name when it already says the number (the
		/// kingdom level's reads "Kingdom Level 3").</summary>
		public static string Line(UIResourceAmount amount) {
			string name = ResourceName(amount);
			string shown = Shown(amount);
			if (shown.Length > 0 && System.Array.IndexOf(name.Split(' '), shown) >= 0) return name;
			return Loc.T("hud.resource", new { name, amount = AmountText(amount) });
		}

		// The tooltip after its title. A stored resource's tooltip goes on with its storage
		// limit, which the line already says.
		private static string Details(UIResourceAmount amount) {
			string tip = Tooltip(amount);
			bool plain = amount.GetType() == typeof(UIResourceAmount);
			return Rest(tip, plain && amount.displayMaxInTooltip ? 2 : 1);
		}

		/// <summary>The counter's number as shown, and the storage limit where its tooltip shows one.</summary>
		public static string AmountText(UIResourceAmount amount) {
			string shown = Shown(amount);
			var rm = SuperFantasyKingdom.ResourceManager.Instance;
			if (!amount.displayMaxInTooltip || rm == null) return shown;
			return Loc.T("hud.resource.stored", new { amount = shown, max = rm.GetStorageSpaceAmount(amount.type) });
		}

		private static string Shown(UIResourceAmount amount) {
			if (amount.textMeshPro != null && amount.textMeshPro.gameObject.activeInHierarchy) return TextUtil.StripRichText(amount.textMeshPro.text);
			return amount.text != null ? TextUtil.StripRichText(amount.text.text) : "";
		}

		/// <summary>The resource's name. A plain counter's is the resource's own title, which is
		/// what its tooltip opens with; the special counters (kingdom level, workers, food,
		/// happiness) build their tooltip themselves, so theirs is read from it.</summary>
		public static string ResourceName(UIResourceAmount amount) {
			if (amount.GetType() == typeof(UIResourceAmount) && amount.type != SuperFantasyKingdom.ResourceType.None
				&& amount.type != SuperFantasyKingdom.ResourceType.Happiness && SuperFantasyKingdom.ResourceManager.Instance != null) {
				string title = SuperFantasyKingdom.ResourceManager.Instance.GetResourcesTitle(amount.type);
				if (!string.IsNullOrWhiteSpace(title)) return TextUtil.StripRichText(title);
			}
			string tip = Tooltip(amount);
			string first = First(tip);
			return !string.IsNullOrWhiteSpace(first) ? first : amount.type.ToString();
		}

		private static string Tooltip(UIResourceAmount amount) => TooltipReader.Capture(amount.OnEnter, amount.OnLeave);

		private static string First(string text) {
			if (string.IsNullOrWhiteSpace(text)) return null;
			foreach (string p in TextUtil.Paragraphs(text)) return TextUtil.StripRichText(p);
			return null;
		}

		private static string Rest(string text, int skip) {
			if (string.IsNullOrWhiteSpace(text)) return null;
			var parts = new System.Collections.Generic.List<string>();
			foreach (string p in TextUtil.Paragraphs(text)) {
				if (skip > 0) { skip--; continue; }
				parts.Add(TextUtil.StripRichText(p));
			}
			return parts.Count == 0 ? null : string.Join("\n", parts);
		}
	}
}
