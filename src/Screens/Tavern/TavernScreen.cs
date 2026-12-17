using System.Collections.Generic;
using SFKAccess.UI;
using SFKAccess.UI.Controls;
using SFKAccess.UI.Graph;
using SuperFantasyKingdom;
using SuperFantasyKingdom.Tavern;
using SuperFantasyKingdom.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SFKAccess.Screens.Tavern {
	/// <summary>
	/// The tavern, where a run spends each night (its own scene, <see cref="TavernManager"/>). It
	/// goes through four parts, each a screen of its own here:
	/// <list type="bullet">
	/// <item>The day's statistics: kills, deaths, the glory they earned, and the damage meter,
	/// which shows each unit's damage, kills, healing or defence.</item>
	/// <item>The feast: the units take their seats and eat, gaining experience, then sleep. The
	/// game picks their food.</item>
	/// <item>The summary: each unit's level, stats and experience after the meal.</item>
	/// <item>The promotion: up to two units offered a rank for coins. One may be bought, then the
	/// next day starts.</item>
	/// </list>
	/// The game moves on with the right mouse button (no key); here a Continue button at the end of
	/// each part does what that click does.
	/// </summary>
	public sealed class TavernScreen: ViewScreen<TavernManager> {
		private enum Part { None, Statistics, Feast, Summary, Promotion, Evolution }

		public override string Key => "tavern";
		public override int Layer => Layers.Panel;

		protected override TavernManager Locate() => TavernManager.Instance;

		protected override bool IsShown(TavernManager m) {
			if (m == null || !m.isActiveAndEnabled) return false;
			var pause = PauseMenuManger.Instance;
			if (pause != null && pause.InMenu()) return false;
			return Of(m) != Part.None;
		}

		protected override object Subject(TavernManager m) => Of(m);

		protected override string Title(TavernManager m) {
			switch (Of(m)) {
				case Part.Statistics: return Loc.T("tavern.statistics");
				case Part.Feast: return Loc.T("tavern.feast");
				case Part.Summary:
					var title = m.summary.title;
					return title != null && !string.IsNullOrWhiteSpace(title.text) ? TextUtil.StripRichText(title.text) : Loc.T("tavern.summary");
				case Part.Promotion:
				case Part.Evolution: return Loc.T("tavern.promotion");
			}
			return null;
		}

		private static Part Of(TavernManager m) {
			var promotion = Promotion(m);
			if (promotion != null && promotion.gameObject.activeInHierarchy) {
				var evo = promotion.m_EvoScreen;
				return evo != null && evo.gameObject.activeInHierarchy ? Part.Evolution : Part.Promotion;
			}
			var summary = m.summary;
			if (summary != null && summary.summaryContainer != null && summary.summaryContainer.gameObject.activeInHierarchy && !summary.m_Done)
				return Part.Summary;
			if (m.feast != null && m.feast.gameObject.activeInHierarchy) return Part.Feast;
			// The statistics count up by themselves first; they are read once the game waits for
			// the player (the damage meter shown).
			if (m.statistics != null && m.statistics.gameObject.activeInHierarchy && !m.statistics.m_Done
				&& m.statistics.m_ElementDisplay >= 4) return Part.Statistics;
			return Part.None;
		}

		// The promotion's screen, beside the summary in the scene.
		private static TavernPromotion Promotion(TavernManager m) {
			if (m.summary == null || m.summary.transform.parent == null) return null;
			var upgrade = m.summary.transform.parent.Find("Canvas/Upgrade");
			return upgrade != null ? upgrade.GetComponent<TavernPromotion>() : null;
		}

		protected override void Build(GraphBuilder b, TavernManager m) {
			switch (Of(m)) {
				case Part.Statistics: Statistics(b, m.statistics); break;
				case Part.Feast: Feast(b, m.feast); break;
				case Part.Summary: Summary(b, m.summary); break;
				case Part.Promotion: Promote(b, Promotion(m)); break;
				case Part.Evolution: Evolution(b, Promotion(m)); break;
			}
		}

		// ---- The day's statistics ----

		private static void Statistics(GraphBuilder b, TavernStatistics s) {
			b.BeginStop("day");
			b.Text(s.textDay);
			if (s.splash != null && s.splash.gameObject.activeInHierarchy) b.Text(s.textSplash);
			b.Line("tavern:kills", () => Pair(s.textKillsTitle, s.textKills));
			b.Line("tavern:deaths", () => Pair(Label(s.textDeaths.transform.parent, "Deaths"), s.textDeaths));
			b.Line("tavern:glory", () => Pair(s.textGloryTitle, s.textGlory));

			var meter = s.transform.Find("DamageMeterContainer");
			if (meter != null && meter.gameObject.activeInHierarchy) {
				b.BeginStop("meter");
				var control = meter.Find("DamageMeterControl");
				var title = control != null ? control.Find("Title")?.GetComponent<TMP_Text>() : null;
				if (control != null) {
					// One row, Left and Right between them: a tab picks its page on arrival, so in
					// a column Down walked through every page before reaching the rows.
					b.StartRow();
					MeterTab(b, control, "Damage", s.stringDamage, title);
					MeterTab(b, control, "Kills", s.stringKills, title);
					MeterTab(b, control, "Heal", s.stringHeal, title);
					MeterTab(b, control, "Defend", s.stringDefense, title);
					b.EndRow();
					var value = control.Find("Value")?.GetComponent<Button>();
					if (value != null && value.gameObject.activeInHierarchy)
						b.Add(value, () => ControlNodes.Button(value, () => Loc.T("tavern.meter.switch")));
				}
				var content = meter.Find("DamageMeter/ViewPort/Content");
				if (content != null)
					foreach (Transform row in content) {
						if (!row.gameObject.activeInHierarchy) continue;
						var r = row;
						b.Line(r, () => Whole(Pair(Label(r, "Name"), Label(r, "Value"))));
					}
			}

			Continue(b, () => s.Skip());
		}

		// The meter writes every number with two decimals (TavernStatistics: "10.00", "50.00%"),
		// kills too: a whole number is said without them.
		private static readonly System.Text.RegularExpressions.Regex EmptyDecimals =
			new System.Text.RegularExpressions.Regex(@"[.,]00(?=%?$)");

		private static string Whole(string value) => value == null ? null : EmptyDecimals.Replace(value.Trim(), "");

		// One way to read the meter; selected while the meter's title says it.
		private static void MeterTab(GraphBuilder b, Transform control, string name, UnityEngine.Localization.LocalizedString text, TMP_Text title) {
			var button = control.Find(name)?.GetComponent<Button>();
			if (button == null || !button.gameObject.activeInHierarchy) return;
			string label = Map.ThingNames.Text(text);
			b.Tab(button, () => title != null && TextUtil.StripRichText(title.text) == label, () => label);
		}

		// ---- The feast ----

		private static void Feast(GraphBuilder b, TavernFeast f) {
			b.BeginStop("feast");
			b.Line("tavern:seating", () => Step(Loc.T("tavern.feast.seating"), f.checkSeating));
			b.Line("tavern:eating", () => Step(Loc.T("tavern.feast.eating"), f.checkEating));
			b.Line("tavern:sleeping", () => Step(Loc.T("tavern.feast.sleeping"), f.checkSleeping));
			if (f.textXp != null) b.Line("tavern:food", () => Loc.T("tavern.feast.food", new { food = FoodValues(f.textXp.text) }));
			if (f.textCookedMeat != null) b.Line("tavern:meat", () => Loc.T("tavern.feast.meat", new {
				cooked = f.textCookedMeat.text,
				gourmet = f.textGourmetMeat != null ? f.textGourmetMeat.text : "0",
			}));

			b.BeginStop("seats");
			int seated = 0;
			foreach (var seat in Object.FindObjectsOfType<TavernSeat>()) {
				var unit = seat.GetUnit();
				if (unit == null) continue;
				var s = seat;
				b.AddItem(ControlId.Referenced(seat, "seat"), GraphNodes.Text(() => SeatLine(s)));
				seated++;
			}
			if (seated == 0) b.Line("tavern:noseats", () => Loc.T("tavern.feast.empty"));

			Continue(b, () => FeastStep(f));
			b.Add(f, () => GraphNodes.Button(() => Loc.T("tavern.feast.skip"), () => f.Next(skip: true)));
		}

		// "<sprite name=ResourceFish> 2<sprite name=IconXP>" for each food: "Fish 2 XP, ...".
		private static readonly System.Text.RegularExpressions.Regex FoodValue = new System.Text.RegularExpressions.Regex(
			@"<sprite name=""?(\w+)""?>\s*(\d+)\s*<sprite name=""?IconXP""?>");

		private static string FoodValues(string text) {
			if (string.IsNullOrEmpty(text)) return null;
			var parts = new List<string>();
			foreach (System.Text.RegularExpressions.Match m in FoodValue.Matches(text))
				parts.Add(Loc.T("tavern.feast.value", new { food = TextUtil.IconName(m.Groups[1].Value) ?? m.Groups[1].Value, xp = m.Groups[2].Value }));
			return parts.Count > 0 ? string.Join(", ", parts) : TextUtil.StripRichText(text);
		}

		private static string Step(string name, Transform check) =>
			check != null && check.gameObject.activeInHierarchy ? Loc.T("tavern.feast.done", new { step = name }) : name;

		// "Archer, Fish, eaten": the unit, the food it ordered (the game picks it), and whether
		// it has eaten yet.
		private static string SeatLine(TavernSeat seat) {
			var unit = seat.GetUnit();
			if (unit == null) return null;
			var meal = seat.m_Food != ResourceType.None ? seat.m_Food : unit.GetLastMeal();
			string name = TextUtil.StripRichText(unit.GetName());
			if (meal == ResourceType.None) return name;
			string line = Loc.T("tavern.feast.seat", new { name, food = Food(meal) });
			return seat.m_Eaten ? Loc.T("tavern.feast.eaten", new { line }) : line;
		}

		// The tavern's foods by the game's own names; another resource by its title.
		// loc-used: tavern.food.*
		internal static string Food(ResourceType type) {
			switch (type) {
				case ResourceType.Raw: case ResourceType.Cooked: case ResourceType.Gourmet:
				case ResourceType.Fish: case ResourceType.Bread: case ResourceType.Berry: case ResourceType.Beer:
					return Loc.T("tavern.food." + type.ToString().ToLowerInvariant());
			}
			return Kingdom.ResourceIcons.Title(type);
		}

		// What the game's click on the feast does: seat the units, then speed them up, then start
		// the meal, then finish it, then go to sleep.
		private static void FeastStep(TavernFeast f) {
			var units = TavernUnits.Instance;
			var food = TavernFoodManager.Instance;
			if (f.m_IsDoneFeasting) {
				f.Next();
				return;
			}
			if (units != null && !units.DidQueueStart()) {
				food.StartSeating();
				f.imageSeating.enabled = true;
				units.StartQueue();
				return;
			}
			if (units != null && !units.IsQueueDone()) {
				units.FinishQueue();
				food.WalkAway();
				return;
			}
			if (food != null && !food.HasFeastingStarted()) {
				f.imageEating.enabled = true;
				food.StartFeasting();
				return;
			}
			if (TavernLevelUp.Instance != null) TavernLevelUp.Instance.Abort();
			TavernManager.Instance.SetSpeedUp(speedUp: true);
			food.FinishFeasting();
		}

		// ---- The summary ----

		private static void Summary(GraphBuilder b, TavernSummary s) {
			b.BeginStop("units");
			if (s.m_TavernUnitSummaries != null)
				foreach (var card in s.m_TavernUnitSummaries) {
					if (card == null || !card.gameObject.activeInHierarchy) continue;
					var c = card;
					b.AddItem(ControlId.Referenced(card, "unit"), GraphNodes.Text(() => UnitLine(c)));
				}
			Continue(b, () => s.Continue(skip: true));
		}

		// "Archer, level 2, attack 32 +2, health 30 +5, experience 1 of 4, ate Fish, level up".
		// The stats show only on a card whose unit levelled up, with what it gained.
		private static string UnitLine(TavernUnitSummary card) {
			var parts = new List<string>();
			Add(parts, card.title);
			string level = Shown(card.level);
			if (level != null) parts.Add(Loc.T("tavern.unit.level", new { level }));
			string attack = Gain(card.attack), health = Gain(card.health), shield = Gain(card.defense);
			if (attack != null) parts.Add(Loc.T("tavern.unit.attack", new { value = attack }));
			if (health != null) parts.Add(Loc.T("tavern.unit.health", new { value = health }));
			if (shield != null) parts.Add(Loc.T("tavern.unit.shield", new { value = shield }));
			var bar = card.GetComponentInChildren<TavernUnitSummaryExperienceBar>(true);
			var xp = bar != null ? bar.GetComponentInChildren<TMP_Text>(true) : null;
			string amount = Shown(xp);
			if (amount != null) {
				var split = amount.Split('/');
				parts.Add(split.Length == 2
					? Loc.T("tavern.unit.xp", new { value = split[0].Trim(), max = split[1].Trim() })
					: amount);
			}
			var meal = card.GetUnit() != null ? card.GetUnit().GetLastMeal() : ResourceType.None;
			if (meal != ResourceType.None) parts.Add(Loc.T("tavern.unit.ate", new { food = Food(meal) }));
			if (card.levelUpIcon != null && card.levelUpIcon.activeInHierarchy) parts.Add(Loc.T("tavern.unit.levelled"));
			return string.Join(", ", parts);
		}

		private static string Shown(TMP_Text text) {
			if (text == null || !text.gameObject.activeInHierarchy) return null;
			string s = TextUtil.StripRichText(text.text);
			return string.IsNullOrWhiteSpace(s) ? null : s;
		}

		// "32<color=yellow>+2</color>": the value and what was gained, "32 +2".
		private static string Gain(TMP_Text text) {
			string s = Shown(text);
			return s?.Replace("+", " +");
		}

		// ---- The promotion ----

		private static void Promote(GraphBuilder b, TavernPromotion p) {
			b.BeginStop("purse");
			b.Line("tavern:coins", () => p.coinsText != null ? Loc.T("tavern.promotion.coins", new { count = p.coinsText.text }) : null);
			if (p.faithText != null && p.faithText.gameObject.activeInHierarchy)
				b.Line("tavern:faith", () => Loc.T("tavern.promotion.faith", new { count = p.faithText.text }));

			b.BeginStop("offers");
			var cards = new List<UICardUnit>();
			if (p.cardContainer != null)
				foreach (Transform child in p.cardContainer) {
					var card = child.GetComponent<UICardUnit>();
					if (card != null && child.gameObject.activeInHierarchy) cards.Add(card);
				}
			var buttons = new List<Button>();
			if (p.buyButtonContainer != null)
				foreach (Transform child in p.buyButtonContainer) {
					var button = child.GetComponent<Button>();
					if (button != null && child.gameObject.activeInHierarchy) buttons.Add(button);
				}
			for (int i = 0; i < buttons.Count; i++) {
				var button = buttons[i];
				var card = i < cards.Count ? cards[i] : null;
				b.Add(button, () => {
					var node = ControlNodes.Button(button, () => CardName(card))
						.WithValue(() => Cost(button))
						.WithText(() => CardName(card), () => CardDetails(card));
					if (card != null) node.OnSheet = card.Details;
					return node;
				});
			}
			if (buttons.Count == 0) b.Line("tavern:nooffers", () => Loc.T("tavern.promotion.none"));

			if (p.exitButton != null && p.exitButton.gameObject.activeInHierarchy)
				b.Add(p.exitButton, () => ControlNodes.Button(p.exitButton, () => ControlLabels.Of(p.exitButton) ?? Loc.T("tavern.promotion.exit")));
		}

		private static string CardName(UICardUnit card) {
			if (card == null) return null;
			string name = card.title != null ? TextUtil.StripRichText(card.title.text) : null;
			string level = card.level != null && card.level.gameObject.activeInHierarchy ? TextUtil.StripRichText(card.level.text) : null;
			return string.IsNullOrWhiteSpace(level) ? name : name + ", " + Loc.T("tavern.unit.level", new { level });
		}

		private static string CardDetails(UICardUnit card) {
			if (card == null || card.description == null) return null;
			return TextUtil.StripRichText(card.description.text);
		}

		private static string Cost(Button button) {
			var amount = button.transform.Find("Amount");
			if (amount == null) return null;
			var text = amount.GetComponent<TMP_Text>();
			string s = text != null ? text.text : amount.GetComponent<Text>()?.text;
			return string.IsNullOrWhiteSpace(s) ? null : Loc.T("tavern.promotion.cost", new { cost = TextUtil.StripRichText(s) });
		}

		private static void Evolution(GraphBuilder b, TavernPromotion p) {
			b.BeginStop("evolution");
			var evo = p.m_EvoScreen;
			foreach (var text in evo.GetComponentsInChildren<TMP_Text>(false)) b.Text(text);
			Continue(b, () => p.Click());
		}

		// ---- Shared ----

		private static void Continue(GraphBuilder b, System.Action run) {
			b.BeginStop("continue");
			b.AddItem(ControlId.Structural("tavern:continue"), GraphNodes.Button(() => Loc.T("tavern.continue"), run));
		}

		private static void Add(List<string> parts, TMP_Text text) {
			if (text == null || !text.gameObject.activeInHierarchy) return;
			string s = TextUtil.StripRichText(text.text);
			if (!string.IsNullOrWhiteSpace(s)) parts.Add(s);
		}

		private static string Pair(Component title, Component value) {
			string t = TextOf(title), v = TextOf(value);
			if (string.IsNullOrWhiteSpace(t)) return v;
			if (string.IsNullOrWhiteSpace(v)) return t;
			return Loc.T("tavern.pair", new { name = TextUtil.WithoutColon(t), value = v });
		}

		private static string TextOf(Component c) {
			if (c == null || !c.gameObject.activeInHierarchy) return null;
			if (c is TMP_Text tmp) return TextUtil.StripRichText(tmp.text);
			if (c is Text text) return TextUtil.StripRichText(text.text);
			return null;
		}

		private static Component Label(Transform under, string name) {
			if (under == null) return null;
			var t = under.Find(name);
			if (t == null) return null;
			return (Component)t.GetComponent<TMP_Text>() ?? t.GetComponent<Text>();
		}

		// Escape opens the game's menu, as in the game.
		protected override void Close(TavernManager m) {
			var pause = PauseMenuManger.Instance;
			if (pause != null && !pause.InMenu()) pause.Open();
		}
	}
}
