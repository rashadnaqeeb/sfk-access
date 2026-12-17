using System.Collections.Generic;
using System.Linq;
using SFKAccess.Map;
using SuperFantasyKingdom;
using SuperFantasyKingdom.Buildings;
using UnityEngine;

namespace SFKAccess.Events {
	/// <summary>
	/// The fighting and the building, from the game's own static events: monsters arriving (said
	/// together, "Clown x6", with where the first came), a boss, monsters reaching the kingdom, the
	/// wall struck or broken, units falling, and buildings finished. The game's alert already says
	/// when the fight is won.
	/// </summary>
	internal static class CombatEvents {
		// loc-used: events.setting.*
		public static void Register() {
			GameEvents.Kingdom("monster_spawn", "combat", "events.setting.monster_spawn", e => {
				var wave = new Wave();
				e.On<MonsterBase>(h => CombatManager.OnMonsterSpawn += h, h => CombatManager.OnMonsterSpawn -= h, monster => {
					if (monster == null || monster is Boss) return;
					wave.Add(ThingNames.Of(monster), Tile(monster), Time.unscaledTimeAsDouble);
				});
				e.Every(0.25, () => {
					if (!wave.Due(Time.unscaledTimeAsDouble)) return;
					e.Say(wave.Text(), wave.Place);
					wave.Clear();
				});
			}, priority: 1);

			GameEvents.Kingdom("boss", "combat", "events.setting.boss", e => {
				e.On<Boss>(h => CombatManager.OnBossSpawn += h, h => CombatManager.OnBossSpawn -= h, boss => {
					if (boss != null) e.Say(Loc.T("events.combat.boss", new { name = TextUtil.StripRichText(boss.GetName()) }), Tile(boss));
				});
				e.On<Boss>(h => CombatManager.OnBossDeath += h, h => CombatManager.OnBossDeath -= h, boss => {
					if (boss != null) e.Say(Loc.T("events.combat.boss_dead", new { name = TextUtil.StripRichText(boss.GetName()) }));
				});
			});

			GameEvents.Kingdom("monster_reached", "combat", "events.setting.monster_reached", e =>
				e.On<MonsterBase>(h => CombatManager.OnMonsterReached += h, h => CombatManager.OnMonsterReached -= h, monster => {
					if (monster != null) e.Say(Loc.T("events.combat.reached", new { name = ThingNames.Of(monster) }), Tile(monster));
				}), repeatSeconds: 3);

			GameEvents.Kingdom("monster_death", "combat", "events.setting.monster_death", e =>
				e.On<MonsterBase, Entity>(h => CombatManager.OnMonsterDeath += h, h => CombatManager.OnMonsterDeath -= h, (monster, _) => {
					if (monster == null) return;
					int left = CombatManager.Instance != null ? CombatManager.Instance.CurrentMonstersAmount() : 0;
					e.Say(Localization.Plurals.Text("events.combat.killed", left, new { name = ThingNames.Of(monster), count = left }));
				}), on: false);

			GameEvents.Kingdom("unit_death", "combat", "events.setting.unit_death", e =>
				e.On<UnitBase>(h => UnitManager.OnUnitDeath += h, h => UnitManager.OnUnitDeath -= h, unit => {
					if (unit != null) e.Say(Loc.T("events.combat.unit_dead", new { name = TextUtil.StripRichText(unit.GetName()) }), Tile(unit));
				}));

			// The hero's health falling past a half and a quarter. The warning comes again only
			// after the hero has healed well above the mark.
			GameEvents.Kingdom("hero_health", "combat", "events.setting.hero_health", e => {
				int warned = 0; // 0 none, 1 half, 2 quarter
				e.Every(0.25, () => {
					var hero = UnitManager.Instance != null ? UnitManager.Instance.GetHero() : null;
					var health = hero != null ? hero.GetHealth() : null;
					if (health == null || health.GetMaxHealth() <= 0f || hero.IsDead()) { warned = 0; return; }
					float share = health.GetHitpoints() / health.GetMaxHealth();
					string name = TextUtil.StripRichText(hero.GetName());
					if (share <= 0.25f && warned < 2) { warned = 2; e.Say(Loc.T("events.combat.hero_quarter", new { name })); }
					else if (share <= 0.5f && warned < 1) { warned = 1; e.Say(Loc.T("events.combat.hero_half", new { name })); }
					else if (share > 0.65f) warned = 0;
					else if (share > 0.4f && warned == 2) warned = 1;
				});
			});

			GameEvents.Kingdom("wall", "combat", "events.setting.wall", e => {
				e.On<float>(h => WallManager.OnWallDamageTaken += h, h => WallManager.OnWallDamageTaken -= h, _ =>
					e.Say(Loc.T("events.combat.wall_hit")));
				e.On(h => WallManager.OnWallDestroyed += h, h => WallManager.OnWallDestroyed -= h, () =>
					e.Say(Loc.T("events.combat.wall_down")));
			}, repeatSeconds: 10);

			GameEvents.Kingdom("building_built", "buildings", "events.setting.building_built", e =>
				e.On<BuildingCity, bool>(h => CityManager.OnBuildingBuilt += h, h => CityManager.OnBuildingBuilt -= h, (building, again) => {
					if (building == null || again) return;
					e.Say(Loc.T("events.building.built", new { name = TextUtil.StripRichText(building.GetTitle()) }), Tile(building));
				}));
		}

		/// <summary>Monsters arriving close together, said as one line once the arrivals pause:
		/// "Monsters from the north: Mechanic x3, Clown".</summary>
		private sealed class Wave {
			private readonly List<KeyValuePair<string, int>> _names = new List<KeyValuePair<string, int>>();
			private double _first, _last;
			public Vector2Int Place { get; private set; }

			public void Add(string name, Vector2Int tile, double now) {
				if (string.IsNullOrEmpty(name)) return;
				if (_names.Count == 0) {
					_first = now;
					Place = tile;
				}
				_last = now;
				int at = _names.FindIndex(p => p.Key == name);
				if (at < 0) _names.Add(new KeyValuePair<string, int>(name, 1));
				else _names[at] = new KeyValuePair<string, int>(name, _names[at].Value + 1);
			}

			// Said a second after the last arrival, or after four seconds of a steady stream.
			public bool Due(double now) => _names.Count > 0 && (now - _last >= 1 || now - _first >= 4);

			public string Text() {
				var parts = _names.Select(p => p.Value == 1 ? p.Key : Loc.T("events.combat.spawn_count", new { name = p.Key, count = p.Value }));
				string list = string.Join(", ", parts);
				// No direction: the owner found it noise. The place stays on the history's line, for
				// its jump key.
				// loc-used: events.combat.spawn, events.combat.spawn_many
				bool one = _names.Count == 1 && _names[0].Value == 1;
				return Loc.T(one ? "events.combat.spawn" : "events.combat.spawn_many", new { names = list });
			}

			public void Clear() => _names.Clear();
		}

		private static Vector2Int Tile(Component thing) => MapGrid.TileOf(thing.transform.position);
	}
}
