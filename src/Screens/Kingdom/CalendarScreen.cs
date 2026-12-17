using System.Collections.Generic;
using SFKAccess.Screens.Game;
using SFKAccess.UI;
using SFKAccess.UI.Controls;
using SFKAccess.UI.Graph;
using SuperFantasyKingdom;
using SuperFantasyKingdom.UI;
using UnityEngine;
using UnityEngine.UI;

namespace SFKAccess.Screens.Kingdom {
	/// <summary>
	/// The calendar (<see cref="UICalendar"/>, Shift+K): the run's 28 days as four weeks, a row
	/// each, and a last day once reached. The game names a day only in the tooltip its square shows under the mouse: the
	/// day, and on a boss's day the boss and the guest who comes, or the visitor of that day. Each
	/// day reads that text here, with "today" on the current one; the tooltip is not said again.
	/// </summary>
	public sealed class CalendarScreen: OverlayView<UICalendar> {
		public override string Key => "kingdom.calendar";
		public override int Layer => Layers.Popup + 1;

		internal static void Register() => OverlayScreen.Specific.Add(typeof(UICalendar));

		protected override bool IsShown(UICalendar c) {
			var om = OverlayManager.Instance;
			// The overlays share one object: shown only while the manager holds this one open.
			return c.gameObject.activeInHierarchy && om != null && om.canvasGroup.interactable && OverlayScreen.Open(om) == c;
		}

		protected override object Subject(UICalendar c) => c;

		protected override string Title(UICalendar c) => Map.ThingNames.Text(c.stringCalendar);

		// The weeks as the rows of a grid: the week's name, then its seven days, so Up and Down go
		// to the same day of the week before or after. The last day, once reached, is a row of its own.
		private const string Key_ = "calendar:";

		protected override void Build(GraphBuilder b, UICalendar c) {
			b.BeginStop("days");
			if (c.textCycle != null) b.Text(c.textCycle);
			int today = DaytimeManager.Instance != null ? DaytimeManager.Instance.CurrentDay() : 0;
			var sheet = new GraphSheet(b, Key_);
			sheet.Region(null);
			int rows = 0;
			for (int week = 0; week * 7 < c.calendarDays.childCount; week++) {
				var cells = new NodeVtable[7];
				for (int d = 0; d < 7; d++) {
					int i = week * 7 + d;
					if (i >= c.calendarDays.childCount) break;
					var square = c.calendarDays.GetChild(i);
					var button = square.GetComponent<Button>();
					if (button == null || !square.gameObject.activeInHierarchy) continue;
					int day = i + 1;
					cells[d] = ControlNodes.Button(button, () => Day(c, day, today)).NoDescription();
					if (day == today) b.SetStart(Cell(rows, d + 1));
				}
				int number = week + 1;
				sheet.Row(GraphNodes.Text(() => Loc.T("kingdom.calendar.week", new { number })), null, cells);
				rows++;
			}
			if (c.lastDay != null && c.lastDay.activeInHierarchy) {
				var button = c.lastDay.GetComponentInChildren<Button>();
				if (button != null) {
					sheet.Line(ControlNodes.Button(button, () => Day(c, 29, today)).NoDescription());
					if (today > 28) b.SetStart(Cell(rows, 0));
				}
			}
			sheet.Finish();
			b.SetRegion(null);
		}

		// A cell of the grid, keyed by place (GraphSheet's key for a row with no object of its own).
		private static ControlId Cell(int row, int column) => ControlId.Structural(Key_ + "r" + row + "c" + column);

		// The tooltip's text (UICalendar.OnEnterDay), on one line.
		private static string Day(UICalendar c, int day, int today) {
			var parts = new List<string> { Text(c.stringDayX, day == 29 ? "X" : day.ToString()) };
			var data = RaceDataManager.Instance;
			if (day == 7 || day == 14 || day == 21 || day == 28) {
				parts.Add(Text(c.stringBoss));
				int guest = day == 7 ? data.GetGuestWeek1() : day == 14 ? data.GetGuestWeek2() : day == 21 ? data.GetGuestWeek3() : data.GetGuestWeek4();
				// The guest invited for that boss day at a guest's house (BuildingWorldGuest); the game
				// says "None" when nobody is.
				parts.Add(guest == 0 ? Loc.T("kingdom.calendar.no_guest")
					: Loc.T("kingdom.calendar.guest", new { name = TextUtil.StripRichText(DialogueManager.Instance.GetActor((Actors)guest).stringTitle.GetLocalizedString()) }));
			}
			else if (day == 2) parts.Add(Text(c.stringHermit));
			else if (day == 5 && data.HasRaceEventFlag(RaceEvent.MerchantHelped)) parts.Add(Text(c.stringMerchant));
			else if (day == 6 && data.HasRaceEventFlag(RaceEvent.MonsterHunterMet)) parts.Add(Text(c.stringMonsterHunter));
			else if (day == 9 && data.HasRaceEventFlag(RaceEvent.WitchDoctorMet)) parts.Add(Text(c.stringWitchDoctor));
			else if (day == 12 && data.HasRaceEventFlag(RaceEvent.GnomesHelped)) parts.Add(Text(c.stringGnomes));
			else if (day == 19 && data.HasRaceEventFlag(RaceEvent.DemolisherUnlocked)) parts.Add(Text(c.stringDemolisher));
			else if (day == 16 && data.HasRaceEventFlag(RaceEvent.GateOpened)) parts.Add(Text(c.stringCaravan));
			else if (day == 13 && data.HasRaceEventFlag(RaceEvent.BuilderUnlocked)) parts.Add(Text(c.stringBuilder));
			else if (day == 23 && data.HasRaceEventFlag(RaceEvent.WizardUnlocked)) parts.Add(Text(c.stringWizard));
			else if (day == 26 && data.HasRaceEventFlag(RaceEvent.ResearcherUnlocked)) parts.Add(Text(c.stringResearcher));
			if (day == today) parts.Add(Loc.T("kingdom.calendar.today"));
			parts.RemoveAll(string.IsNullOrWhiteSpace);
			return string.Join(", ", parts);
		}

		private static string Text(UnityEngine.Localization.LocalizedString s, params object[] args) {
			if (s == null) return null;
			try {
				return TextUtil.StripRichText(args.Length > 0 ? s.GetLocalizedString(args) : s.GetLocalizedString());
			} catch {
				return null;
			}
		}

		protected override void Close(UICalendar c) {
			var om = OverlayManager.Instance;
			if (om != null && om.CanCloseOverlay()) om.Cancel();
		}
	}
}
