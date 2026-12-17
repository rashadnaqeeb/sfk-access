using System;
using HarmonyLib;
using SuperFantasyKingdom;
using SuperFantasyKingdom.Tavern;

namespace SFKAccess.Events {
	/// <summary>
	/// The tavern's events: each unit at the table as it sits, is served, eats and drinks, the
	/// units all seated, a unit levelling up at the table (a panel that shows and goes by itself),
	/// and the feast over. What each part of the night shows is read on
	/// the tavern's screen.
	/// </summary>
	internal static class TavernEvents {
		private static Harmony _harmony;

		/// <summary>Raised by the patch on the level-up panel: the unit, its level before.</summary>
		private static event Action<TavernLevelUp> LevelUpShown;

		/// <summary>Raised by the patch on the promotion's purchase: the unit, and whether it rose a
		/// rank (false: the coins were too few).</summary>
		private static event Action<UnitBase, bool> Promoted;

		/// <summary>Raised by the patches on a table's seat, as the meal goes: a unit sat down with
		/// its plate, was served a beer, ate (its food, the experience, whether it came back to
		/// life), drank.</summary>
		private static event Action<TavernSeat> SatDown;
		private static event Action<TavernSeat> ServedBeer;
		private static event Action<Meal> Ate;
		private static event Action<Unit> Drank;

		// loc-used: events.setting.*
		public static void Register() {
			GameEvents.Tavern("tavern_level_up", "tavern", "events.setting.tavern_level_up", e =>
				e.On<TavernLevelUp>(h => LevelUpShown += h, h => LevelUpShown -= h, panel => {
					var unit = panel.m_Unit;
					if (unit == null) return;
					string text = Loc.T("events.tavern.level_up", new {
						name = unit.GetName(),
						level = unit.GetLevel() + 1,
						attack = panel.m_AttackToAdd,
						health = panel.m_HealthToAdd,
					});
					if (panel.m_ShieldToAdd > 0) text = Loc.T("events.tavern.level_up_shield", new { text, shield = panel.m_ShieldToAdd });
					e.Say(text);
				}));

			// Buying a rank ends the night at once (the scene changes), so the purchase is said here.
			GameEvents.Tavern("tavern_promotion", "tavern", "events.setting.tavern_promotion", e =>
				e.On<UnitBase, bool>(h => Promoted += h, h => Promoted -= h, (unit, rose) => {
					if (unit == null) return;
					e.Say(rose
						? Loc.T("events.tavern.promoted", new { name = TextUtil.StripRichText(unit.GetName()), rank = unit.GetRank() })
						: Loc.T("events.tavern.promotion_coins"));
				}));

			// Each unit at the table, as it happens: seated with its plate, a beer, the meal and the
			// experience it gives. A skipped meal (the game's Skip) is not said unit by unit.
			GameEvents.Tavern("tavern_table", "tavern", "events.setting.tavern_table", e => {
				e.On<TavernSeat>(h => SatDown += h, h => SatDown -= h, seat => {
					var unit = seat.m_Unit;
					if (unit == null) return;
					e.Say(seat.m_Food == ResourceType.None
						? Loc.T("events.tavern.sits_hungry", new { name = Name(unit) })
						: Loc.T("events.tavern.sits", new { name = Name(unit), food = Screens.Tavern.TavernScreen.Food(seat.m_Food) }));
				});
				e.On<TavernSeat>(h => ServedBeer += h, h => ServedBeer -= h, seat => {
					if (seat.m_Unit != null) e.Say(Loc.T("events.tavern.beer", new { name = Name(seat.m_Unit) }));
				});
				e.On<Meal>(h => Ate += h, h => Ate -= h, meal =>
					e.Say(Loc.T(meal.Dead ? "events.tavern.revived" : "events.tavern.eats",
						new { name = Name(meal.Unit), food = Screens.Tavern.TavernScreen.Food(meal.Food), xp = meal.Xp })));
				e.On<Unit>(h => Drank += h, h => Drank -= h, unit => e.Say(Loc.T("events.tavern.drinks", new { name = Name(unit) })));
			});

			// The instance events of the tavern's managers, subscribed once the scene has made them.
			GameEvents.Tavern("tavern_feast", "tavern", "events.setting.tavern_feast", e => {
				TavernUnits units = null;
				TavernFoodManager food = null;
				e.Every(0.25, () => {
					if (units == null && TavernUnits.Instance != null) {
						units = TavernUnits.Instance;
						var u = units;
						e.On<int>(h => u.AfterQueue += h, h => u.AfterQueue -= h, _ => e.Say(Loc.T("events.tavern.seated")));
					}
					if (food == null && TavernFoodManager.Instance != null) {
						food = TavernFoodManager.Instance;
						var f = food;
						e.On<int>(h => f.AfterFeasting += h, h => f.AfterFeasting -= h, _ => e.Say(Loc.T("events.tavern.fed")));
					}
				});
			}, repeatSeconds: 60); // the game ends the feast again when the part closes
		}

		public static void Install() {
			if (_harmony != null) return;
			var harmony = new Harmony(SFKAccess.Main.Guid + ".tavern." + Guid.NewGuid().ToString("N"));
			try {
				harmony.Patch(AccessTools.Method(typeof(TavernLevelUp), nameof(TavernLevelUp.Init)),
					postfix: new HarmonyMethod(typeof(TavernEvents), nameof(LevelUpPostfix)));
				harmony.Patch(AccessTools.Method(typeof(TavernPromotion), "Select"),
					prefix: new HarmonyMethod(typeof(TavernEvents), nameof(SelectPrefix)),
					postfix: new HarmonyMethod(typeof(TavernEvents), nameof(SelectPostfix)));
				harmony.Patch(AccessTools.Method(typeof(TavernSeat), nameof(TavernSeat.SetFood)),
					postfix: new HarmonyMethod(typeof(TavernEvents), nameof(SetFoodPostfix)));
				harmony.Patch(AccessTools.Method(typeof(TavernSeat), nameof(TavernSeat.SetDrink)),
					postfix: new HarmonyMethod(typeof(TavernEvents), nameof(SetDrinkPostfix)));
				harmony.Patch(AccessTools.Method(typeof(TavernSeat), nameof(TavernSeat.Eat)),
					prefix: new HarmonyMethod(typeof(TavernEvents), nameof(EatPrefix)),
					postfix: new HarmonyMethod(typeof(TavernEvents), nameof(EatPostfix)));
				harmony.Patch(AccessTools.Method(typeof(TavernSeat), nameof(TavernSeat.Drink)),
					prefix: new HarmonyMethod(typeof(TavernEvents), nameof(DrinkPrefix)),
					postfix: new HarmonyMethod(typeof(TavernEvents), nameof(DrinkPostfix)));
				_harmony = harmony;
			} catch (Exception e) {
				SFKAccess.Main.Log?.Error("[events] the tavern's level-up panel could not be patched: " + e);
				try { harmony.UnpatchSelf(); } catch { }
			}
		}

		public static void Dispose() {
			try { _harmony?.UnpatchSelf(); } catch (Exception e) { SFKAccess.Main.Log?.Error("[events] unpatch threw: " + e); }
			_harmony = null;
			LevelUpShown = null;
			SatDown = null;
			ServedBeer = null;
			Ate = null;
			Drank = null;
			Promoted = null;
		}

		private static void SelectPrefix(UnitBase unit, out int __state) {
			__state = -1;
			try {
				if (unit != null) __state = unit.GetRank();
			} catch (Exception e) {
				LogOnce.Error("[events] tavern promotion", e);
			}
		}

		private static void SelectPostfix(UnitBase unit, int __state) {
			try {
				if (unit != null && __state >= 0) Promoted?.Invoke(unit, unit.GetRank() > __state);
			} catch (Exception e) {
				LogOnce.Error("[events] tavern promotion", e);
			}
		}

		// Runs in the game's code: never throws.
		private static string Name(UnitBase unit) => TextUtil.StripRichText(unit.GetName());

		// The unit sits down and its plate is set (TavernUnit puts it in the seat, then the food).
		// The seats clear their plates with no unit when the scene starts: not said.
		private static void SetFoodPostfix(TavernSeat __instance) {
			try {
				if (__instance.m_Unit != null) SatDown?.Invoke(__instance);
			} catch (Exception e) { LogOnce.Error("[events] tavern seat", e); }
		}

		private static void SetDrinkPostfix(TavernSeat __instance, ResourceType resourceType) {
			try {
				if (__instance.m_Unit != null && resourceType != ResourceType.None) ServedBeer?.Invoke(__instance);
			} catch (Exception e) { LogOnce.Error("[events] tavern drink", e); }
		}

		// What the plate holds and gives, read before the meal clears it; the experience as the
		// game adds it (TavernSeat.SetXPToGo): the food's value, the unit's boost, and one more at a party.
		private struct Meal { public Unit Unit; public ResourceType Food; public int Xp; public bool Dead; }

		private static void EatPrefix(TavernSeat __instance, bool skip, out Meal __state) {
			__state = default(Meal);
			try {
				var unit = __instance.m_Unit;
				if (skip || __instance.m_Eaten || unit == null || __instance.m_Food == ResourceType.None) return;
				var foods = TavernFoodManager.Instance;
				var party = TavernPartyManager.Instance;
				int xp = (foods != null ? foods.GetFoodValue(__instance.m_Food, unit.GetRace()) : 0) + unit.GetBoost()
					+ (party != null && party.IsParty() ? 1 : 0);
				__state = new Meal { Unit = unit, Food = __instance.m_Food, Xp = xp, Dead = unit.IsDead() };
			} catch (Exception e) { LogOnce.Error("[events] tavern meal", e); }
		}

		private static void EatPostfix(bool __result, Meal __state) {
			try {
				if (__result && __state.Unit != null) Ate?.Invoke(__state);
			} catch (Exception e) { LogOnce.Error("[events] tavern meal", e); }
		}

		private static void DrinkPrefix(TavernSeat __instance, bool skip, out Unit __state) {
			__state = !skip && !__instance.m_Done && __instance.m_Drink != ResourceType.None ? __instance.m_Unit : null;
		}

		private static void DrinkPostfix(bool __result, Unit __state) {
			try {
				if (__result && __state != null) Drank?.Invoke(__state);
			} catch (Exception e) { LogOnce.Error("[events] tavern drink", e); }
		}

		private static void LevelUpPostfix(TavernLevelUp __instance) {
			try {
				LevelUpShown?.Invoke(__instance);
			} catch (Exception e) {
				LogOnce.Error("[events] tavern level up", e);
			}
		}
	}
}
