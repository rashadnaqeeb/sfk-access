using SFKAccess.Map;
using SFKAccess.Screens.Hud;
using SFKAccess.UI;
using SFKAccess.UI.Controls;
using SFKAccess.UI.Graph;
using SuperFantasyKingdom;
using SuperFantasyKingdom.UI;
using UnityEngine;
using UnityEngine.UI;

namespace SFKAccess.Screens.Kingdom {
	/// <summary>
	/// The Tab stops of the kingdom's HUD, in the order the screen shows them: the resources along
	/// the top, the clock with the day and the time controls, the hero's panel, the current
	/// tutorial task, then every screen a key opens. A stop the game hides (the HUD is put away while an overlay is open) is
	/// absent.
	/// </summary>
	internal static class HudStops {
		public static void Register(MapHud hud) {
			hud.Add("kingdom.hud.resources", 10, Resources);
			hud.Add("kingdom.hud.clock", 20, Clock);
			hud.Add("kingdom.hud.hero", 30, Hero);
			hud.Add("kingdom.hud.task", 40, Task);
			hud.Add("kingdom.hud.screens", 50, Screens);
		}

		private static Transform Ui => UIManager.Instance != null ? UIManager.Instance.transform.Find("UI") : null;

		private static bool Shown(Transform t) => t != null && t.gameObject.activeInHierarchy;

		// Every counter along the top: kingdom, taxes, workers, the race's resources, food, stars,
		// glory. The food panel's dropdown holds the kinds of food; they are read too.
		private static void Resources(GraphBuilder b) {
			var header = Ui != null ? Ui.Find("HeaderNEW") : null;
			if (!Shown(header)) return;
			b.PushContext(Loc.T("kingdom.hud.resources"));
			foreach (var amount in header.GetComponentsInChildren<UIResourceAmount>(false))
				HudLines.TrackedLine(b, amount);
			b.PopContext();
		}

		// The day, the time of day, and the clock's buttons: speed, roads, the geologist's flag.
		private static void Clock(GraphBuilder b) {
			var clock = Ui != null ? Ui.Find("UpperRight/Clock") : null;
			if (!Shown(clock)) return;
			b.PushContext(Loc.T("kingdom.hud.clock"));
			b.AddItem(ControlId.Structural("hud:time"), GraphNodes.Text(TimeOfDay));
			var day = clock.GetComponentInChildren<UIClockButtonDay>(false);
			if (day != null) Button(b, day, () => ThingNames.Text(day.stringDayX) ?? DayText(day));
			var speed = clock.GetComponentInChildren<UIClockButtonTimeToggle>(false);
			if (speed != null) Button(b, speed, () => SpeedLabel(speed));
			var road = clock.GetComponentInChildren<UIClockButtonRoad>(false);
			if (road != null) Button(b, road, () => ThingNames.Text(UIManager.Instance.IsInRoadMode() ? road.cancel : road.expand));
			var flag = clock.GetComponentInChildren<UIClockButtonFlag>(false);
			if (flag != null) Button(b, flag, () => ThingNames.Text(FlagManager.Instance != null && FlagManager.Instance.IsInFlagMode() ? flag.stringCancel : flag.stringGeologist));
			// Today's weather and what it does; tomorrow's once the wizard's tower forecasts it.
			// loc-used: kingdom.hud.weather, kingdom.hud.forecast
			if (SuperFantasyKingdom.Weather.WeatherManager.Instance != null)
				b.Line("hud:weather", () => Weather("kingdom.hud.weather", SuperFantasyKingdom.Weather.WeatherManager.Instance.GetCurrentWeather()));
			var forecast = clock.GetComponentInChildren<UIClockButtonForecast>(false);
			if (forecast != null) b.Line(forecast, () => Weather("kingdom.hud.forecast", forecast.GetWeatherTomorrow()));
			b.PopContext();
		}

		private static void Button(GraphBuilder b, Component owner, System.Func<string> label) {
			var button = owner.GetComponent<Button>();
			if (button == null || !button.gameObject.activeInHierarchy) return;
			b.Add(button, () => ControlNodes.Button(button, label));
		}

		private static string Weather(string key, SuperFantasyKingdom.Weather.WeatherTypes type) {
			var data = Helper.Instance != null ? Helper.Instance.GetWeatherData(type) : null;
			if (data == null || AlertManager.Instance == null) return null;
			string text = AlertManager.Instance.GetWeatherMessage(data).Replace("\n", ". ");
			return Loc.T(key, new { weather = TextUtil.StripRichText(text) });
		}

		private static string DayText(UIClockButtonDay day) {
			try {
				return TextUtil.StripRichText(day.stringDayX.GetLocalizedString(day.textDay.text));
			} catch {
				return day.textDay.text;
			}
		}

		// What the speed button does next, as its tooltip says.
		private static string SpeedLabel(UIClockButtonTimeToggle t) {
			var game = GameManager.Instance;
			if (game == null) return null;
			float speed = game.GetGameSpeed();
			if (game.IsGamePaused()) return ThingNames.Text(t.stringResume);
			if (speed.Equals(1f)) return ThingNames.Text(t.stringFast);
			if (speed.Equals(2f)) return ThingNames.Text(t.stringVeryFast);
			return ThingNames.Text(t.stringPause);
		}

		// loc-used: kingdom.time.*
		private static string TimeOfDay() {
			var time = DaytimeManager.Instance;
			if (time == null) return null;
			string phase = Loc.T("kingdom.time." + time.GetDaytimePhase().ToString().ToLowerInvariant());
			string speed = GameManager.Instance != null && GameManager.Instance.IsGamePaused()
				? Loc.T("kingdom.time.paused") : Loc.T("kingdom.time.speed", new { speed = GameManager.Instance != null ? GameManager.Instance.GetGameSpeed() : 1f });
			return Loc.T("kingdom.time.line", new { phase, percent = Mathf.RoundToInt(time.CurrentPercentage() * 100f), speed });
		}

		// The hero's panel: name and level, attack, health, shield, experience.
		private static void Hero(GraphBuilder b) {
			var upper = Ui != null ? Ui.Find("UpperLeft") : null;
			if (!Shown(upper) || UnitManager.Instance == null || UnitManager.Instance.GetHero() == null) return;
			b.PushContext(Loc.T("kingdom.hud.hero"));
			var unit = upper.GetComponentInChildren<UIUnitButton>(false);
			var button = unit != null ? unit.GetComponent<Button>() : null;
			System.Func<string> name = () => {
				var h = UnitManager.Instance.GetHero();
				return h == null ? null : Loc.T("kingdom.hud.hero.name", new { name = h.GetName(), level = h.GetLevel() });
			};
			// Clicking the hero opens the hero's sheet: Space does the same.
			if (button != null) b.Add(button, () => {
				var node = ControlNodes.Button(button, name);
				node.OnSheet = node.OnActivate;
				return node;
			});
			else b.AddItem(ControlId.Structural("hud:hero"), GraphNodes.Text(name));
			if (unit != null && unit.attackText != null)
				b.AddItem(ControlId.Structural("hud:hero.attack"), GraphNodes.Text(() => Loc.T("kingdom.hud.hero.attack", new { amount = unit.attackText.text })));
			b.AddItem(ControlId.Structural("hud:hero.health"), GraphNodes.Text(HeroHealth));
			b.AddItem(ControlId.Structural("hud:hero.xp"), GraphNodes.Text(HeroExperience));
			b.PopContext();
		}

		private static string HeroHealth() {
			var health = UnitManager.Instance?.GetHero()?.GetHealth();
			if (health == null) return null;
			string line = Loc.T("kingdom.hud.hero.health", new { amount = Mathf.CeilToInt(health.GetHitpoints()), max = Mathf.CeilToInt(health.GetMaxHealth()) });
			return health.GetMaxShield() > 0f
				? line + ", " + Loc.T("kingdom.hud.hero.shield", new { amount = Mathf.CeilToInt(health.GetShieldAmountAbs()), max = Mathf.CeilToInt(health.GetMaxShield()) })
				: line;
		}

		private static string HeroExperience() {
			var hero = UnitManager.Instance?.GetHero();
			if (hero == null || Helper.Instance == null) return null;
			int need = Mathf.CeilToInt(Helper.Instance.GetRequiredExperienceHero(hero.GetLevel()) - hero.GetExperience());
			return Loc.T("kingdom.hud.hero.xp", new { amount = need, level = hero.GetLevel() + 1 });
		}

		// The task the tutorial asks for now; Enter opens its page, as T does.
		private static void Task(GraphBuilder b) {
			var task = Ui != null ? Ui.Find("BottomLeft/Tutorial") : null;
			if (!Shown(task)) return;
			var button = task.GetComponent<Button>();
			var label = task.GetComponentInChildren<TMPro.TMP_Text>(false);
			if (button == null) return;
			b.Add(button, () => ControlNodes.Button(button, () => label != null ? TextUtil.StripRichText(label.text) : null));
		}

		// Every screen a key opens from the map, so none is reached by its key alone: Enter does what
		// the key does, and the line says the key, for the player to learn it. The game has no buttons
		// for its own (units, laws, relics, calendar), so these press its keys.
		private static readonly string[] ScreenKeys = {
			"map.game.inspect", "map.formation", "map.game.units", "map.game.laws", "map.game.relics",
			"map.game.calendar", "map.game.tavern",
		};

		// loc-used: kingdom.hud.screens
		private static void Screens(GraphBuilder b) {
			b.PushContext(Loc.T("kingdom.hud.screens"));
			foreach (string key in ScreenKeys) {
				var action = Input.InputManager.Find(key);
				if (action == null) continue;
				b.AddItem(ControlId.Structural("kingdom:screens:" + key),
					GraphNodes.Button(() => action.DisplayLabel, action.InvokePerformed)
						.With(new NodeAnnouncement(() => Input.InputManager.KeyOf(key))));
			}
			b.PopContext();
		}
	}
}
