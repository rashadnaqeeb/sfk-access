namespace SFKAccess.Localization {
	/// <summary>A length of time in words: "2 minutes 30 seconds".</summary>
	public static class Durations {
		/// <summary>Hours, minutes and seconds, leaving out the parts that are zero.</summary>
		public static string Words(int hours, int minutes, int seconds) {
			string hoursPart = Plurals.Text("common.time.hours", hours, new { count = hours });
			string minutesPart = Plurals.Text("common.time.minutes", minutes, new { count = minutes });
			string secondsPart = Plurals.Text("common.time.seconds", seconds, new { count = seconds });
			string rest = minutes == 0 ? secondsPart
				: seconds == 0 ? minutesPart
				: Loc.T("common.time.both", new { minutes = minutesPart, seconds = secondsPart });
			if (hours == 0) return rest;
			return minutes == 0 && seconds == 0 ? hoursPart : Loc.T("common.time.with_hours", new { hours = hoursPart, rest });
		}
	}
}
