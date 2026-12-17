using System;
using SuperFantasyKingdom;

namespace SFKAccess {
	/// <summary>
	/// The spoken word for an icon inside the game's texts (<c>&lt;sprite name=ResourceCoins&gt;</c>).
	/// A resource's icon is named by the game itself, through the kingdom's resource data, when a
	/// kingdom is loaded; every other icon, and a resource's outside a run, by the table
	/// <c>icons.json</c>, keyed <c>icons.&lt;sprite name&gt;</c>. An icon with neither is dropped,
	/// and logged once.
	/// </summary>
	public static partial class TextUtil {
		private const string KeyIconPrefix = "button_keyboard_";

		/// <summary>The spoken word for an icon by its sprite name, or null when it has none.</summary>
		public static string IconName(string sprite) {
			string spoken = null;
			ResolveIcon(sprite, ref spoken);
			return spoken;
		}

		// The icons of a unit's traits (class, movement, role), of damage types, elements, targeting
		// and kingdoms, named by the game's own titles for them. Built once a game helper exists.
		private static System.Collections.Generic.Dictionary<string, string> _traits;

		private static string TraitIcon(string name) {
			var helper = Helper.Instance;
			if (helper == null) return null;
			if (_traits == null) {
				var map = new System.Collections.Generic.Dictionary<string, string>();
				// A picture standing for several values (a fallback such as the banish icon) says
				// none of them.
				var shared = new System.Collections.Generic.HashSet<string> { "IconBanish", "IconYes" };
				void Add<T>(Func<T, UnityEngine.Sprite> sprite, Func<T, string> title) where T : struct, Enum {
					foreach (T value in Enum.GetValues(typeof(T))) {
						try {
							var s = sprite(value);
							string t = title(value);
							if (s == null || string.IsNullOrWhiteSpace(t)) continue;
							string word = StripRichText(t);
							if (map.TryGetValue(s.name, out string had) && had != word) shared.Add(s.name);
							else map[s.name] = word;
						} catch {
							// a value the helper has no picture or title for
						}
					}
				}
				Add<UnitAttackType>(helper.GetAttackType, helper.GetAttackTypeTitle);
				Add<UnitMobility>(helper.GetMobility, helper.GetMobilityTitle);
				Add<UnitRole>(helper.GetRole, helper.GetRoleTitle);
				Add<DamageTypes>(helper.GetDamageTypeSprite, helper.GetDamageTypeTitle);
				Add<DamageElement>(helper.GetDamageElementSprite, helper.GetElementTitle);
				Add<TargetingMode>(helper.GetTargetingSprite, helper.GetTargetingTitle);
				foreach (Races race in Enum.GetValues(typeof(Races))) {
					try {
						string t = helper.GetKingdomTitle(race);
						string icon = "Icon" + helper.GetRaceString(race, uppercase: true);
						if (!string.IsNullOrWhiteSpace(t) && !map.ContainsKey(icon)) map[icon] = StripRichText(t);
					} catch {
						// a race with no kingdom
					}
				}
				foreach (string name2 in shared) map.Remove(name2);
				if (map.Count == 0) return null;
				_traits = map;
			}
			return _traits.TryGetValue(name, out string word) ? word : null;
		}

		static partial void ResolveIcon(string name, ref string spoken) {
			if (string.IsNullOrEmpty(name)) return;
			// A key the game names in a tutorial ("press <sprite name=button_keyboard_t>"): the
			// game's picture of the key bound to one of its actions. The mod's key for the same
			// action is spoken; with none, the game's key by its name.
			if (name.StartsWith(KeyIconPrefix, StringComparison.Ordinal)) {
				string path = name.Substring(KeyIconPrefix.Length);
				// The modifiers' pictures are named without a side.
				if (path == "alt" || path == "ctrl" || path == "shift") path = "Left" + path;
				UnityEngine.InputSystem.Key keyCode;
				if (Enum.TryParse(path, true, out keyCode) && keyCode != UnityEngine.InputSystem.Key.None) {
					string modKey = Input.GameActions.ModKeyFor(keyCode);
					spoken = modKey != null ? Input.InputManager.KeyOf(modKey) : Input.KeyboardBinding.KeyName(keyCode);
					return;
				}
			}
			// The mouse in a tutorial: what the mod's keys do instead. The wheel over a building
			// sets its jobs (E and Q on the map); the left button clicks (Enter).
			if (name == "button_mouse_scroll") {
				spoken = Loc.T("icons.mouse.scroll", new { add = Input.InputManager.KeyOf("map.workers.add"), remove = Input.InputManager.KeyOf("map.workers.remove") });
				return;
			}
			if (name == "button_mouse_left") {
				spoken = Input.InputManager.KeyOf("map.tile.activate");
				return;
			}
			if (name.StartsWith("Resource", StringComparison.Ordinal)) {
				string type = name.Substring("Resource".Length);
				if (type.EndsWith("Alt", StringComparison.Ordinal)) type = type.Substring(0, type.Length - 3);
				if (Enum.TryParse(type, out ResourceType resource)) {
					try {
						if (RaceManager.Instance != null && ResourceManager.Instance != null) {
							string title = ResourceManager.Instance.GetResourcesTitle(resource);
							if (!string.IsNullOrWhiteSpace(title)) { spoken = title; return; }
						}
					} catch (Exception e) {
						LogOnce.Error("[icons] resource title " + name, e);
					}
				}
			}
			string trait = TraitIcon(name);
			if (trait != null) { spoken = trait; return; }
			// loc-used: icons.*
			string key = "icons." + name;
			if (Localization.LocalizationManager.TableOf(key) != null) { spoken = Loc.T(key); return; }
			LogOnce.Warning("[icons] no word for icon " + name);
		}
	}
}
