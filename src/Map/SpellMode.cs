using SFKAccess.Input;
using SuperFantasyKingdom;
using UnityEngine;

namespace SFKAccess.Map {
	/// <summary>
	/// The king's spell, while the game holds one ready (C): Enter casts it at the cursor's tile, E
	/// and Q switch to the next or previous spell, Escape puts it away. The mode follows the
	/// game's state rather than the key: it starts when the game readies a spell however that
	/// happened, and ends when the spell is cast or put away.
	///
	/// A combat spell is cast on the battlefield, a city spell in the kingdom: the game decides by
	/// where the camera is, and the camera follows the cursor. Each spell says which it is, and a
	/// cast refused for the wrong place says where to go.
	/// </summary>
	internal sealed class SpellMode: MapMode {
		private SpellType _said = SpellType.None;

		/// <summary>Enter or leave the mode as the game readies or drops a spell. Each frame.</summary>
		internal static void Follow() {
			var spells = SpellManager.Instance;
			bool active = spells != null && spells.IsSpellActive();
			var current = KingdomMap.Modes.Current as SpellMode;
			if (active && current == null) KingdomMap.Modes.Enter(new SpellMode());
			else if (!active && current != null) KingdomMap.Modes.Leave(current);
			else if (current != null) {
				if (current._castAt >= 0 && Time.frameCount >= current._castAt) current.CastNow(spells);
				else current.SayIfChanged();
			}
		}

		public override void OnEnter() => SayIfChanged();

		private void SayIfChanged() {
			var spells = SpellManager.Instance;
			if (spells == null || spells.m_CurrentlyActive == _said) return;
			_said = spells.m_CurrentlyActive;
			KingdomMap.Speak(Describe(spells));
		}

		// "Fireball, combat spell, 2 charges, 3 faith. Click on the battlefield to cast."
		private static string Describe(SpellManager spells) {
			var spell = spells.GetSpell(spells.m_CurrentlyActive);
			if (spell == null) return null;
			string name = TextUtil.StripRichText(spell.GetTitle());
			string kind = Loc.T(spell.IsCombatSpell() ? "map.spell.combat" : "map.spell.city");
			string charges = Localization.Plurals.Text("map.spell.charges", spell.GetCharges(), new { count = spell.GetCharges() });
			string message = spells.spellMessage != null ? TextUtil.StripRichText(spells.spellMessage.text) : null;
			string line = Loc.T("map.spell.ready", new { name, kind, charges });
			int cost = spells.GetSpellCost(spell);
			if (cost > 0) line = Loc.T("map.spell.cost", new { text = line, cost });
			return string.IsNullOrWhiteSpace(message) ? line : line + ". " + message;
		}

		public override bool OnKey(string actionKey) {
			var spells = SpellManager.Instance;
			if (spells == null) return false;
			switch (actionKey) {
				case KingdomMap.Actions.Activate:
					Cast(spells);
					return true;
				case "map.workers.add":
					spells.Cancel();
					spells.NextSpell();
					spells.Trigger();
					return true;
				case "map.workers.remove":
					spells.Cancel();
					spells.PrevSpell();
					spells.Trigger();
					return true;
			}
			return false;
		}

		// The battlefield as the game bounds it (SpellManager.Update), in world units.
		private static bool OnBattlefield(Vector3 world) => world.y > -5f && world.y < 17f && world.x < 20f && world.x > -20f;

		private int _castAt = -1;

		// A spell on a building or a deposit takes the one the mouse rests on: the cursor's.
		private static void Aim(Vector2Int tile) {
			if (CityManager.Instance != null) CityManager.Instance.m_HighlightedBuilding = Workers.At(tile);
			if (DepositManager.Instance == null) return;
			SuperFantasyKingdom.ResourceDeposit deposit = null;
			foreach (var thing in MapThings.At(tile))
				if (thing is SuperFantasyKingdom.ResourceDeposit d) { deposit = d; break; }
			DepositManager.Instance.SetHighlightedDeposit(deposit);
		}

		private void Cast(SpellManager spells) {
			var spell = spells.GetSpell(spells.m_CurrentlyActive);
			if (spell == null) return;
			// Say why before the game's error sound, which is all it gives.
			if (spell.GetCharges() <= 0) { KingdomMap.Speak(Loc.T("map.spell.no_charges")); return; }
			if (spell.IsCasting()) { KingdomMap.Speak(Loc.T("map.spell.cooldown")); return; }
			var world = MapGrid.WorldOf(KingdomMap.Cursor.Position);
			if (spell.IsCombatSpell() != OnBattlefield(world)) {
				KingdomMap.Speak(Loc.T(spell.IsCombatSpell() ? "map.spell.need_battlefield" : "map.spell.need_kingdom"));
				return;
			}
			Aim(KingdomMap.Cursor.Position);
			if (!spell.CanBeActivated() || !spell.CanBeCasted()) { KingdomMap.Speak(Loc.T("map.spell.cannot")); return; }
			// The game tells the battlefield by where the camera is, and the camera glides after the
			// cursor: put it there now, and cast once the game has looked again.
			GameCamera.Instance?.SetPosition(world);
			_castAt = Time.frameCount + 2;
		}

		private void CastNow(SpellManager spells) {
			_castAt = -1;
			var spell = spells.GetSpell(spells.m_CurrentlyActive);
			var click = GameActions.Find("Game/GameClick");
			if (spell == null || click == null) return;
			if (spell.IsCombatSpell() != spells.IsOnBattlefield()) { KingdomMap.Speak(Loc.T("map.spell.cannot")); return; }
			Aim(KingdomMap.Cursor.Position);
			string name = TextUtil.StripRichText(spell.GetTitle());
			spells.Click(click);
			KingdomMap.Speak(Loc.T("map.spell.cast", new { name }));
		}

		public override bool OnCancel() {
			SpellManager.Instance?.Cancel();
			return false;
		}

		public override void OnLeave(MapModeEnd end) {
			if (end == MapModeEnd.Cancelled) KingdomMap.Speak(Loc.T("map.spell.cancelled"));
			// The game may still hold the spell when the mode is dropped from outside.
			if (end != MapModeEnd.Finished && SpellManager.Instance != null && SpellManager.Instance.IsSpellActive())
				SpellManager.Instance.Cancel(manual: false);
		}
	}
}
