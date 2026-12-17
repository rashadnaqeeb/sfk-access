using System;
using System.Collections.Generic;
using SuperFantasyKingdom;
using UnityEngine;

namespace SFKAccess.Screens.Kingdom {
	/// <summary>
	/// The resource a picture stands for. The game shows amounts as a number beside a resource's
	/// picture (<see cref="RaceManager.GetResourceIcon"/>), with no word; the picture is looked up
	/// among the race's resource pictures and named by the resource's title.
	/// </summary>
	internal static class ResourceIcons {
		private static RaceManager _for;
		private static readonly Dictionary<Sprite, ResourceType> _bySprite = new Dictionary<Sprite, ResourceType>();

		/// <summary>The resource a picture shows, or null.</summary>
		public static ResourceType? TypeOf(Sprite sprite) {
			if (sprite == null) return null;
			Fill();
			return _bySprite.TryGetValue(sprite, out var type) ? type : (ResourceType?)null;
		}

		/// <summary>The name of what a picture shows: the resource's title, else the icon's word.</summary>
		public static string Name(Sprite sprite) {
			if (sprite == null) return null;
			var type = TypeOf(sprite);
			if (type.HasValue && ResourceManager.Instance != null) {
				string title = ResourceManager.Instance.GetResourcesTitle(type.Value);
				if (!string.IsNullOrWhiteSpace(title)) return TextUtil.StripRichText(title);
			}
			return TextUtil.IconName(sprite.name);
		}

		/// <summary>A resource's name: its title in the run, else the word for its icon (the tavern
		/// has no run loaded), else the game's name for the type.</summary>
		public static string Title(ResourceType type) {
			if (ResourceManager.Instance != null) {
				string title = ResourceManager.Instance.GetResourcesTitle(type);
				if (!string.IsNullOrWhiteSpace(title)) return TextUtil.StripRichText(title);
			}
			return TextUtil.IconName("Resource" + type) ?? type.ToString();
		}

		private static void Fill() {
			var race = RaceManager.Instance;
			if (race == _for) return;
			_for = race;
			_bySprite.Clear();
			if (race == null) return;
			foreach (ResourceType type in Enum.GetValues(typeof(ResourceType))) {
				Sprite sprite = null;
				try { sprite = race.GetResourceIcon(type); } catch { }
				if (sprite != null && !_bySprite.ContainsKey(sprite)) _bySprite[sprite] = type;
			}
		}
	}
}
