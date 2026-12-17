using System.Collections.Generic;
using SFKAccess.UI;
using SFKAccess.UI.Controls;
using SFKAccess.UI.Graph;
using SuperFantasyKingdom;
using SuperFantasyKingdom.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SFKAccess.Screens.Game {
	/// <summary>
	/// The summary at the end of a run (<see cref="UIOverlayGameOver"/>), lost or survived: the
	/// outcome, each statistic as "Day: 4", the glory earned, then the units, relics and laws the
	/// kingdom ended with (pictures in the game, named here from their models), the crowns
	/// toward the kingdom level, and the button that leaves. The button stays disabled while the
	/// game counts up the first-time unlocks.
	/// </summary>
	public sealed class GameOverScreen: OverlayView<UIOverlayGameOver> {
		public override string Key => "game.gameover";
		public override int Layer => Layers.Popup + 1;

		internal static void Register() => OverlayScreen.Specific.Add(typeof(UIOverlayGameOver));

		protected override bool IsShown(UIOverlayGameOver v) {
			var om = OverlayManager.Instance;
			return v.gameObject.activeInHierarchy && om != null && OverlayScreen.Open(om) == v && v.m_Panel != null;
		}

		protected override object Subject(UIOverlayGameOver v) => v.m_Panel;

		protected override string Title(UIOverlayGameOver v) {
			var header = OverlayScreen.Header(v);
			return header != null ? TextUtil.StripRichText(header.text) : null;
		}

		// The run is over; the only way on is the button.
		protected override void Close(UIOverlayGameOver v) { }

		protected override void Build(GraphBuilder b, UIOverlayGameOver v) {
			var panel = v.m_Panel;
			b.BeginStop("summary");
			Text(b, panel, "Stats/Description");
			Text(b, panel, "Stats/Kingdom/Text");
			var container = panel.Find("Stats/Container");
			if (container != null) {
				foreach (Transform row in container) {
					if (!row.gameObject.activeSelf && row.name != "Orbs" && row.name != "NextOrb") continue;
					var r = row;
					b.Line("stat:" + r.name, () => StatLine(r));
				}
			}
			var glory = panel.Find("Stats/Glory");
			if (glory != null) b.Line(glory, () => GloryLine(glory));

			var units = panel.Find("Inventory/Units");
			if (units != null) {
				b.BeginStop("units");
				b.PushList(Heading(panel, "Inventory/TitleUnits"));
				foreach (var unit in units.GetComponentsInChildren<UIOverlayGameOverUnit>()) {
					var u = unit;
					b.Line(u.transform, () => UnitLine(u));
				}
				b.PopContext();
			}
			Section(b, panel, "relics", "Inventory/Relics", "Inventory/TitleRelics");
			Section(b, panel, "laws", "Inventory/Laws", "Inventory/TitleLaws");

			b.BeginStop("end");
			var crowns = panel.Find("Inventory/Crowns/Amount")?.GetComponent<TMP_Text>();
			if (crowns != null) b.Line(crowns, () => Loc.T("kingdom.gameover.stat", new { label = Loc.T("kingdom.gameover.experience"), amount = Amount(crowns.text, Loc.T("icons.IconKingdomLevel")) }));
			Text(b, panel, "Inventory/KingdomLevel");
			var done = panel.parent.Find("Done/Button")?.GetComponent<Button>();
			if (done != null) {
				b.Add(done, () => ControlNodes.Button(done));
				b.SetStart(ControlNodes.Id(done));
			}
		}

		private static void Text(GraphBuilder b, Transform panel, string path) {
			var text = panel.Find(path)?.GetComponent<TMP_Text>();
			if (text != null) b.Line(text, () => Cards.Text(text));
		}

		private static string Heading(Transform panel, string path) {
			var text = panel.Find(path)?.GetComponent<TMP_Text>();
			return text != null ? Cards.Text(text) : null;
		}

		private static void Section(GraphBuilder b, Transform panel, string key, string path, string title) {
			var list = panel.Find(path);
			if (list == null) return;
			var relics = list.GetComponentsInChildren<UIOverlayGameOverRelic>();
			if (relics.Length == 0) return;
			b.BeginStop(key);
			b.PushList(Heading(panel, title));
			foreach (var relic in relics) {
				var r = relic;
				b.Line(r.transform, () => RelicLine(r));
			}
			b.PopContext();
		}

		// The orbs earned and the kills to the next orb take turns on screen; both are read always.
		// "Day: 4", "Coins: 37", "Curse: 0, Bonfire 0". The amount repeats the label as its icon;
		// that copy is dropped.
		private static string StatLine(Transform row) {
			string label = Read(row.Find("Text"));
			var amountText = row.Find("Amount")?.GetComponent<TMP_Text>();
			if (amountText == null || !amountText.gameObject.activeSelf) return label;
			string amount = Amount(amountText.text, label);
			if (string.IsNullOrWhiteSpace(amount)) return label;
			return string.IsNullOrWhiteSpace(label) ? amount : Loc.T("kingdom.gameover.stat", new { label, amount });
		}

		private static string GloryLine(Transform glory) {
			var amount = glory.Find("Amount")?.GetComponent<TMP_Text>();
			if (amount == null) return null;
			string label = Loc.T("kingdom.gameover.glory");
			string line = Loc.T("kingdom.gameover.stat", new { label, amount = Amount(amount.text, label) });
			var unlock = glory.Find("Unlock");
			if (unlock != null && unlock.gameObject.activeInHierarchy) line += ", " + Loc.T("kingdom.gameover.best");
			return line;
		}

		// The amount with each icon named, except an icon that only repeats the label; a second
		// icon starts a new part: "<curse> 0 <bonfire> 0" under "Curse" is "0, Bonfire 0".
		internal static string Amount(string source, string label) {
			var parts = new List<string>();
			string current = null;
			foreach (var piece in System.Text.RegularExpressions.Regex.Split(source ?? "", "(<sprite[^>]*>)")) {
				if (piece.StartsWith("<sprite", System.StringComparison.OrdinalIgnoreCase)) {
					if (!string.IsNullOrWhiteSpace(current)) parts.Add(current.Trim());
					string icon = TextUtil.StripRichText(piece)?.Trim();
					current = string.Equals(icon, label, System.StringComparison.OrdinalIgnoreCase) ? "" : icon + " ";
				}
				else current += TextUtil.StripRichText(piece);
			}
			if (!string.IsNullOrWhiteSpace(current)) parts.Add(current.Trim());
			return string.Join(", ", parts);
		}

		// "Swordsman Level 3, rank 2", "Ballista x2", plus the game's note when the unit was
		// played for the first time.
		private static string UnitLine(UIOverlayGameOverUnit entry) {
			var unit = entry.m_Unit;
			if (unit == null) return null;
			var parts = new List<string>();
			string name = unit.GetName();
			if (unit.GetMobility() != UnitMobility.Siege) name += " " + entry.stringLevel.GetLocalizedString(unit.GetLevel());
			var amount = entry.transform.Find("Amount");
			if (amount != null && amount.gameObject.activeInHierarchy) {
				string count = Read(amount.Find("Text"));
				if (!string.IsNullOrWhiteSpace(count)) name = Loc.T("events.combat.spawn_count", new { name, count });
			}
			parts.Add(name);
			if (unit.HasRanks() && unit.GetRank() > 0) parts.Add(Loc.T("kingdom.unit.rank", new { rank = unit.GetRank() }));
			if (unit.IsDead()) parts.Add(Loc.T("kingdom.unit.dead"));
			Note(entry.transform, entry.m_GainedKingdomLevel ? entry.stringGainedKingdomLevel.GetLocalizedString() : null, parts);
			var orb = entry.transform.Find("Orb");
			if (orb != null && orb.gameObject.activeInHierarchy) parts.Add(Loc.T("kingdom.gameover.orb"));
			return string.Join(", ", parts);
		}

		private static string RelicLine(UIOverlayGameOverRelic entry) {
			var relic = entry.m_Relic;
			if (relic == null) return null;
			var parts = new List<string> { relic.GetTitle() };
			Note(entry.transform, entry.m_GainedKingdomLevel ? entry.stringGainedKingdomLevel.GetLocalizedString() : null, parts);
			return string.Join(", ", parts);
		}

		// A first-time unlock shows only once the game has counted it ("Unlock" turns on).
		private static void Note(Transform entry, string note, List<string> parts) {
			var unlock = entry.Find("Unlock");
			if (note != null && unlock != null && unlock.gameObject.activeInHierarchy) parts.Add(TextUtil.StripRichText(note));
		}

		private static string Read(Transform t) {
			if (t == null || !t.gameObject.activeSelf) return null;
			var tmp = t.GetComponent<TMP_Text>();
			if (tmp != null) return TextUtil.StripRichText(tmp.text)?.Trim();
			var text = t.GetComponent<Text>();
			return text != null ? TextUtil.StripRichText(text.text)?.Trim() : null;
		}
	}
}
