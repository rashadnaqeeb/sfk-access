using System;
using HarmonyLib;
using SuperFantasyKingdom;
using SuperFantasyKingdom.UI;
using TMPro;
using UnityEngine;

namespace SFKAccess.Events {
	/// <summary>
	/// The kingdom's events. The game says most of what happens in one place: the alert that slides
	/// in at the top right (<c>AlertManager.DisplayMessage</c>: sunrise, midday, sunset, nightfall,
	/// the weather, a unit levelling up, a wall breaking, victory). The rest is pictures that come
	/// and go: the new day's caption, the tutorial's task, the "Enter the tavern!" button once the
	/// night is clear, and the warning when the night cannot start.
	/// </summary>
	internal static class KingdomEvents {
		private static Harmony _harmony;

		/// <summary>One alert of the game's, as shown.</summary>
		internal struct Alert {
			public string Title;
			public string Message;
		}

		/// <summary>Raised by the patch on the game's alert.</summary>
		private static event Action<Alert> AlertShown;

		// loc-used: events.setting.*
		public static void Register() {
			GameEvents.Kingdom("alerts", "game", "events.setting.alerts", e =>
				e.On<Alert>(h => AlertShown += h, h => AlertShown -= h, alert => {
					string title = TextUtil.StripRichText(alert.Title);
					string message = TextUtil.StripRichText(alert.Message);
					if (string.IsNullOrWhiteSpace(message)) e.Say(title);
					else if (string.IsNullOrWhiteSpace(title)) e.Say(message);
					else e.Say(Loc.T("events.alert", new { title, message }));
				}));

			// The caption over a new day ("Day 2"), with the boss it warns of on a boss's eve. The
			// game loads the kingdom anew each morning and shows the caption while it loads, before
			// anything can be said: it is said once the day has settled in, from the caption's text.
			GameEvents.Kingdom("day", "time", "events.setting.day", e => {
				bool said = e.Resumed;
				e.Every(0.25, () => {
					if (said || e.Starting) return;
					said = true;
					var caption = UnityEngine.Object.FindObjectOfType<UINewDayCaption>(true);
					if (caption == null || caption.text == null || string.IsNullOrEmpty(caption.text.text)) return;
					string boss = caption.textBoss != null && caption.textBoss.gameObject.activeSelf ? caption.textBoss.text : null;
					e.Say(Join(caption.text.text, boss));
				});
			});

			// The taxes every building pays each morning (TaxManager.BeforeMorningStart): coins fly
			// to the counters with a sound and nothing on screen says how much. The game pays each
			// building its fixed morning amount, so the sum is taken the same way once the day has
			// settled, and said after the day's caption.
			GameEvents.Kingdom("morning_taxes", "time", "events.setting.morning_taxes", e => {
				bool said = e.Resumed;
				e.Every(0.25, () => {
					if (said || e.Starting) return;
					said = true;
					string taxes = MorningTaxes();
					if (taxes != null) e.Say(Loc.T("events.morning_taxes", new { taxes }));
				});
			});

			// A guest walking in: the camera follows them for a few seconds before they speak.
			// Escape skips the walk.
			GameEvents.Kingdom("guest", "game", "events.setting.guest", e => {
				// The game names the guest at once and marks it arrived when the camera turns to it.
				Guest watching = null;
				bool arrived = false;
				e.Every(0.25, () => {
					var world = WorldManager.Instance;
					var guest = world != null ? world.GetGuest() : null;
					if (guest == null) { watching = null; return; }
					if (guest != watching) { watching = guest; arrived = guest.IsLoaded(); }
					if (arrived || !guest.IsLoaded()) return;
					arrived = true;
					var actor = guest.GetDialogueCollection() != null ? guest.GetDialogueCollection().GetActor() : null;
					string name = actor != null && actor.stringTitle != null ? TextUtil.StripRichText(actor.stringTitle.GetLocalizedString()) : null;
					e.Say(string.IsNullOrWhiteSpace(name) ? Loc.T("events.guest.someone") : Loc.T("events.guest.arrives", new { name }));
				});
			});

			// The task the tutorial sets, at the bottom left. Said when it changes; the game hides
			// and shows the same task around its popups, which is not a new task.
			GameEvents.Kingdom("tutorial_task", "tutorial", "events.setting.tutorial_task", e => {
				string last = null;
				e.Every(0.25, () => {
					var tutorial = TutorialManager.Instance;
					if (tutorial == null || tutorial.taskText == null) return;
					bool visible = tutorial.taskContainer != null && tutorial.taskContainer.gameObject.activeInHierarchy;
					string text = visible ? tutorial.taskText.text : null;
					if (string.IsNullOrEmpty(text) || text == last) return;
					if (e.Starting && !e.Resumed) return; // the first task is said once the day has settled
					bool first = last == null;
					last = text;
					if (first && e.Resumed) return;
					e.Say(Loc.T("events.tutorial.task", new { task = TextUtil.StripRichText(text) }));
				});
			});

			// The night is clear and the game waits for the player to go to the tavern.
			GameEvents.Kingdom("tavern", "time", "events.setting.tavern", e => {
				bool was = e.Resumed && TavernButtonShown();
				e.Every(0.25, () => {
					bool now = TavernButtonShown();
					if (now && !was) {
						string label = TavernButtonText();
						e.Say(Loc.T("events.tavern.ready", new {
							label = string.IsNullOrWhiteSpace(label) ? Loc.T("events.tavern.enter") : label,
							key = Input.InputManager.KeyOf("map.game.tavern"),
						}));
					}
					was = now;
				});
			});

			// Evening has run out and the night cannot start: monsters are still about, or there
			// is no tavern to spend it in.
			GameEvents.Kingdom("night_hold", "time", "events.setting.night_hold", e =>
				e.On<int>(h => DaytimeManager.OnNightHold += h, h => DaytimeManager.OnNightHold -= h, _ => e.Defer(() => {
					if (CityManager.Instance != null && CityManager.Instance.GetTavern() == null) {
						string warning = WarningText();
						e.Say(string.IsNullOrWhiteSpace(warning) ? Loc.T("events.night.no_tavern") : warning);
						return;
					}
					int monsters = CombatManager.Instance != null ? CombatManager.Instance.CurrentMonstersAmount() : 0;
					if (monsters > 0) e.Say(Localization.Plurals.Text("events.night.monsters", monsters, new { count = monsters }));
				})));
		}

		/// <summary>Patch the game's alert. On module load, after the settings.</summary>
		public static void Install() {
			if (_harmony != null) return;
			var harmony = new Harmony(SFKAccess.Main.Guid + ".events." + Guid.NewGuid().ToString("N"));
			try {
				harmony.Patch(AccessTools.Method(typeof(AlertManager), nameof(AlertManager.DisplayMessage)),
					postfix: new HarmonyMethod(typeof(KingdomEvents), nameof(AlertPostfix)));
				_harmony = harmony;
			} catch (Exception e) {
				SFKAccess.Main.Log?.Error("[events] the game's alerts could not be patched; they are not announced: " + e);
				try { harmony.UnpatchSelf(); } catch { }
			}
		}

		public static void Dispose() {
			try { _harmony?.UnpatchSelf(); } catch (Exception e) { SFKAccess.Main.Log?.Error("[events] unpatch threw: " + e); }
			_harmony = null;
			AlertShown = null;
		}

		// Runs in the game's code: never throws.
		private static void AlertPostfix(string title, string message) {
			try {
				AlertShown?.Invoke(new Alert { Title = title, Message = message });
			} catch (Exception e) {
				LogOnce.Error("[events] alert", e);
			}
		}

		private static string Join(string first, string second) {
			first = TextUtil.StripRichText(first);
			second = TextUtil.StripRichText(second);
			if (string.IsNullOrWhiteSpace(second)) return first;
			return Loc.T("events.joined", new { first, second });
		}

		// What the buildings paid this morning, by resource, in the order first met: "2 Coins,
		// 2 Faith". Null when nothing was paid.
		private static string MorningTaxes() {
			var city = CityManager.Instance;
			if (city == null) return null;
			var order = new System.Collections.Generic.List<ResourceType>();
			var sums = new System.Collections.Generic.Dictionary<ResourceType, int>();
			foreach (var building in city.GetBuildings()) {
				if (building == null) continue;
				int amount = building.GetMorningTaxAmount();
				if (amount <= 0) continue;
				var type = building.GetTaxesResourceType();
				if (!sums.ContainsKey(type)) { sums[type] = 0; order.Add(type); }
				sums[type] += amount;
			}
			if (order.Count == 0) return null;
			var parts = new System.Collections.Generic.List<string>();
			foreach (var type in order)
				parts.Add(Loc.T("events.morning_taxes.part", new { amount = sums[type], name = Screens.Kingdom.ResourceIcons.Title(type) }));
			return string.Join(", ", parts);
		}

		private static bool TavernButtonShown() {
			var time = DaytimeManager.Instance;
			return time != null && time.tavernEnter != null && time.tavernEnter.activeInHierarchy;
		}

		private static string TavernButtonText() {
			var time = DaytimeManager.Instance;
			var text = time != null && time.tavernEnter != null ? time.tavernEnter.GetComponentInChildren<TMP_Text>(true) : null;
			return text != null ? TextUtil.StripRichText(text.text) : null;
		}

		private static string WarningText() {
			var time = DaytimeManager.Instance;
			if (time == null || time.tavernWarning == null) return null;
			var parts = new System.Collections.Generic.List<string>();
			foreach (var text in time.tavernWarning.GetComponentsInChildren<TMP_Text>(true)) {
				string s = TextUtil.StripRichText(text.text);
				if (!string.IsNullOrWhiteSpace(s) && !parts.Contains(s)) parts.Add(s);
			}
			return parts.Count == 0 ? null : string.Join(". ", parts);
		}
	}
}
