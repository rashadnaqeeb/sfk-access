using System.Collections.Generic;
using System.Linq;
using SFKAccess.UI;
using SFKAccess.UI.Controls;
using SFKAccess.UI.Graph;
using SuperFantasyKingdom;
using SuperFantasyKingdom.TitleScreen;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SFKAccess.Screens.Common {
	/// <summary>
	/// The game's settings, from the title's menu or the pause menu. The page has two columns of
	/// sections, each under a heading ("Game", "Volume"): here one tree, each section a group that
	/// Right opens, then a second stop with the page's buttons (the tutorial, giving up, the reset).
	/// The game's key bindings page is left out: the mod owns the keyboard, and its own keys are in
	/// the mod's menu.
	///
	/// Escape goes back the way the game's own Escape does: to the title's menu or the pause menu.
	/// </summary>
	public sealed class SettingsScreen: ViewScreen<UISettings> {
		public override string Key => "common.settings";
		public override int Layer => Layers.Popup + 20;

		protected override UISettings Locate() =>
			PauseMenuManger.Instance != null ? PauseMenuManger.Instance.settings : null;

		protected override bool IsShown(UISettings s) => s.m_SettingsMenu != null && s.m_SettingsMenu.gameObject.activeInHierarchy;

		protected override string Title(UISettings s) => Loc.T("common.settings.title");

		// The reset confirmation and the resolution confirmation are parts of the same page that
		// the game shows over it: while one is up, only it is read.
		protected override object Subject(UISettings s) =>
			s.resetMessage.activeInHierarchy ? "reset" : s.revertResolutionMessageContainer.activeInHierarchy ? "resolution" : null;

		protected override void Build(GraphBuilder b, UISettings s) {
			if (s.resetMessage.activeInHierarchy) { new ViewReader(b).Read(s.resetMessage.transform); return; }
			if (s.revertResolutionMessageContainer.activeInHierarchy) { new ViewReader(b).Read(s.revertResolutionMessageContainer.transform); return; }
			var input = PauseMenuManger.Instance != null ? PauseMenuManger.Instance.inputButton : null;
			// The game's key bindings page is left out.
			var reader = new ViewReader(b).Skip(input);
			var buttons = new List<Transform>();
			b.BeginStop("settings");
			foreach (var column in Columns(s)) {
				ControlId section = null;
				for (int i = 0; i < column.childCount; i++) {
					var row = column.GetChild(i);
					if (!row.gameObject.activeInHierarchy || (input != null && row == input.transform)) continue;
					var heading = Heading(row);
					if (heading != null) {
						if (section != null) b.EndGroup();
						section = ControlId.Structural("settings:" + column.name + "/" + row.name);
						b.BeginGroup(section, GraphNodes.Group(() => heading.text, searchInside: true));
						continue;
					}
					if (row.GetComponent<Button>() != null) { buttons.Add(row); continue; }
					// A closed section is not read: the build runs several times a second.
					if (section == null || b.IsExpanded(section)) reader.Read(row);
				}
				if (section != null) b.EndGroup();
			}
			if (buttons.Count == 0) return;
			b.BeginStop("buttons");
			foreach (var row in buttons) reader.Read(row);
		}

		// The page's two columns, left first: "Menu" (the screen's own settings, then the game's)
		// and "MenuSound" (the interface, then the volumes, then the buttons).
		private static IEnumerable<Transform> Columns(UISettings s) {
			var columns = new List<Transform>();
			foreach (var name in new[] { "Overlay/Menu", "Overlay/MenuSound" }) {
				var column = s.m_SettingsMenu.Find(name);
				if (column != null && column.gameObject.activeInHierarchy) columns.Add(column);
			}
			return columns.OrderBy(c => c.position.x);
		}

		// A row that is only a text, with no control in it, heads a section: "Game", "Volume".
		private static TMP_Text Heading(Transform row) {
			var text = row.GetComponent<TMP_Text>();
			if (text == null || string.IsNullOrWhiteSpace(text.text)) return null;
			return row.GetComponentInChildren<Selectable>(false) == null ? text : null;
		}

		protected override void Close(UISettings s) {
			if (s.resetMessage.activeInHierarchy) { s.CloseResetMessage(); return; }
			if (TitleScreenManager.Instance != null) TitleScreenManager.Instance.Close();
			else if (PauseMenuManger.Instance != null) PauseMenuManger.Instance.Close();
		}
	}
}
