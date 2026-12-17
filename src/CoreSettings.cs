using System;
using System.Linq;
using SFKAccess.Input;
using SFKAccess.Settings;
using SFKAccess.UI.Announcements;
using SFKAccess.UI.Graph;

namespace SFKAccess {
	/// <summary>
	/// The settings every area shares: the per-kind and per-control-type announcement toggles (which
	/// the graph announcer consults live), and the key bindings, one row per registered action, grouped
	/// by input category. Built before the saved settings load, so saved values override the defaults.
	/// </summary>
	internal static class CoreSettings {
		/// <summary>The announcement settings, and the announcer's hooks that read them.</summary>
		public static void Register() {
			AnnouncementRegistry.RegisterDefaults();
			GraphAnnouncer.PartFilter = (type, part) => AnnouncementRegistry.PartEnabled(type?.Key, part.Kind);
			GraphAnnouncer.ExpandedStateText = expanded => Loc.T(expanded ? "common.role.expanded" : "common.role.collapsed");
			GraphAnnouncer.PositionText = (index, count) => Loc.T("common.nav.position", new { index, count });
		}

		private static BoolSetting _wrap;

		/// <summary>Whether a menu goes round from its last line to its first. Off until the
		/// settings are built, and by default.</summary>
		public static bool MenuWrap => _wrap != null && _wrap.Value;

		/// <summary>In the UI category, with the announcements.</summary>
		public static void RegisterMenuWrap(CategorySetting ui)
			=> ui.Add(_wrap = new BoolSetting("menu_wrap", "common.settings.menu_wrap", false, "common.settings.menu_wrap") { SortPriority = -10 });

		/// <summary>The player's choice of submenus in place of treeviews.</summary>
		public static void RegisterSubmenus(CategorySetting general) {
			const string key = "common.settings.submenus";
			var setting = new BoolSetting("submenus", key, false, key) { DescriptionKey = "common.settings.submenus.description" };
			setting.Changed += on => GraphAnnouncer.SubmenuText = on ? () => Loc.T("common.role.submenu") : (Func<string>)null;
			general.Add(setting);
		}

		/// <summary>The key bindings tree: settings path <c>bindings.&lt;category&gt;.&lt;action key&gt;</c>.
		/// Call after every area has registered its input.</summary>
		public static void RegisterBindings() {
			const string inputKey = "common.settings.input";
			var bindings = new CategorySetting("bindings", inputKey, localizationKey: inputKey);
			foreach (InputCategory cat in Enum.GetValues(typeof(InputCategory))) {
				string id = cat.ToString().ToLowerInvariant();
				string catKey = "common.settings.input." + id;
				var group = new CategorySetting(id, catKey, localizationKey: catKey);
				foreach (var a in InputManager.Actions.Where(a => a.Category == cat && !a.IsFixed))
					group.Add(new BindingSetting(a));
				if (group.Children.Count > 0) bindings.Add(group);
			}
			ModSettings.Root.Add(bindings);
		}

		/// <summary>Unhook the announcer (module Dispose).</summary>
		public static void Reset() {
			GraphAnnouncer.PartFilter = null;
			GraphAnnouncer.ExpandedStateText = null;
			GraphAnnouncer.PositionText = null;
			GraphAnnouncer.SubmenuText = null;
			_wrap = null;
		}
	}
}
