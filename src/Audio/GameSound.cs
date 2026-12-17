#if DEBUG
using FMODUnity;

namespace SFKAccess.Audio {
	/// <summary>
	/// Dev only: keeps the game's own sound silent while the host's audio mute is on. The host
	/// mutes Unity's audio, but this game plays its sound through FMOD, which Unity's volume does
	/// not reach. The test rig is silent anyway (its Wine prefix has no audio driver); this is the
	/// second barrier, and the one that works where the owner plays.
	/// </summary>
	public static class GameSound {
		private static bool _muted;

		/// <summary>Per frame: follow <see cref="Main.AudioMuted"/>. FMOD may start after the mod.</summary>
		public static void MuteWatch() {
			if (Main.AudioMuted == _muted || !RuntimeManager.IsInitialized) return;
			RuntimeManager.MuteAllEvents(Main.AudioMuted);
			_muted = Main.AudioMuted;
		}

		/// <summary>Give the game its sound back (module unload).</summary>
		public static void Unmute() {
			if (!_muted) return;
			if (RuntimeManager.IsInitialized) RuntimeManager.MuteAllEvents(false);
			_muted = false;
		}
	}
}
#endif
