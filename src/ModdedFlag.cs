using SuperFantasyKingdom;

namespace SFKAccess {
	/// <summary>
	/// The game marks itself modded when it finds BepInEx among the loaded assemblies
	/// (<see cref="AchievementManager"/>'s Awake), and a modded game checks no achievements at all:
	/// no Steam achievements, no leaderboard score, and none of the game's own achievements, which
	/// unlock units and permanent bonuses. An access mod changes nothing of the game's rules, so,
	/// on the owner's word, the mark is taken off each time the game sets it.
	///
	/// The test rig (a dev build with the dev-mute marker) keeps the mark: tests fake resources and
	/// runs, and must not reach the owner's Steam achievements or the public leaderboard.
	/// </summary>
	internal static class ModdedFlag {
#if DEBUG
		private static readonly bool OnRig = System.IO.File.Exists(System.IO.Path.Combine(Main.ModDir, Dev.DevServer.MuteMarker));
#else
		private static readonly bool OnRig = false;
#endif

		internal static void Tick() {
			if (OnRig) return;
			var achievements = AchievementManager.Instance;
			if (achievements != null && achievements.m_IsModded) achievements.m_IsModded = false;
		}
	}
}
