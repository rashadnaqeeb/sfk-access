using SuperFantasyKingdom;
using SuperFantasyKingdom.Spawner;
using SuperFantasyKingdom.UI;
using UnityEngine;

namespace SFKAccess.Map {
	/// <summary>
	/// Rushing the day's waves: from day 21 of a best run on, the geologist's key (G) with the
	/// camera over the battlefield sends the remaining monsters at once for a little glory. A first
	/// press rushes, a second turns auto-rush on (every day), a third turns it off (and calls the
	/// rush back if no fight has begun). The game shows the state only as a green number.
	/// </summary>
	public static class Rush {
		private static UIRushWave _wave;

		/// <summary>Whether rushing is offered now: a working day after day 21, the camera on the
		/// battlefield.</summary>
		public static bool Offered {
			get {
				if (_wave == null) _wave = Object.FindObjectOfType<UIRushWave>(true);
				var spells = SpellManager.Instance;
				return _wave != null && _wave.m_Running && spells != null && spells.IsOnBattlefield() && MonsterSpawner.Instance != null;
			}
		}

		/// <summary>"Rushing, +1.2% glory", "Auto-rush on, ...", "Not rushing, +1.5% glory if rushed".</summary>
		public static string Line() {
			var spawner = MonsterSpawner.Instance;
			if (spawner == null) return null;
			float bonus = spawner.GetBonusGlory();
			string amount = Loc.T("map.rush.bonus", new { bonus = Mathf.Max(0f, bonus > 0f ? bonus : spawner.GetPotentialBonusGlory()).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) });
			if (spawner.DoAutoRush()) return Loc.T("map.rush.auto", new { amount });
			if (spawner.DidRush()) return Loc.T("map.rush.on", new { amount });
			int count = spawner.GetMonstersToSpawn();
			return Localization.Plurals.Text("map.rush.off", count, new { amount, count });
		}
	}
}
