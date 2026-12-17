using System;
using SFKAccess.Input;
using SuperFantasyKingdom;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SFKAccess.Map {
	/// <summary>
	/// The kingdom map's shared parts: the cursor, the HUD's Tab stops, map modes, map keys, and
	/// what Enter does on a tile. Everything here is registered at load and forgotten when the
	/// module loads again.
	///
	/// The map's keys, beside the cursor's and the scanner's, press the game's own key functions
	/// (<see cref="GameActions"/>): its pause and speeds, road mode, the tutorial, the king's
	/// spell, the drink, the geologist's flag, the guard and priority modes, the units, laws and
	/// relics lists, the calendar. Their keys are the game's, except where the cursor needs one:
	/// the game's relics key (I) is O, its calendar key (K) is Shift+K.
	/// </summary>
	public static class KingdomMap {
		public static readonly TileCursor Cursor = new TileCursor();
		public static readonly MapHud Hud = new MapHud();
		public static readonly MapModes Modes = new MapModes();
		public static readonly MapKeys Keys = new MapKeys(InputCategory.Map, InputCategory.MapMode, Modes);
		internal static readonly CameraFollow Camera = new CameraFollow(planeXZ: false);

		/// <summary>The map screen, once registered.</summary>
		public static MapScreen Screen { get; internal set; }

		/// <summary>True while a run's kingdom is loaded and playing (not loading, not unloading).</summary>
		public static bool Loaded {
			get {
				var game = GameManager.Instance;
				return game != null && RaceManager.Instance != null && CityManager.Instance != null
					&& game.IsGameLoaded() && !game.IsUnloading() && !UI.Controls.GameState.Loading;
			}
		}

		// ---- Enter on a tile ----

		private static readonly MapActivators<Component> _activators = new MapActivators<Component>();

		/// <summary>Register what Enter does on some kind of thing. Handlers run in ascending order
		/// until one answers true; the core's own (order 1000) clicks the thing as the mouse would.</summary>
		public static void AddActivator(int order, Func<Component, bool> handler) => _activators.Add(order, handler);

		/// <summary>Enter on the cursor's tile: the first thing there that takes a click. Where
		/// things overlap, the one the scanner is on, if it is here: the one just jumped to.</summary>
		public static void Activate() {
			if (!Loaded) return;
			var tile = Cursor.Position;
			if (MapGrid.Fogged(tile)) { Speak(Loc.T("map.tile.fog")); return; }
			var things = MapThings.At(tile);
			// An item lies on top of whatever is under it: it goes first, then the scanner's choice.
			if (things.Count > 1) {
				var item = things.Find(t => t is DragItem);
				if (item != null && things.Remove(item)) things.Insert(0, item);
			}
			if (things.Count > 1 && Scanner.KingdomScanner.Instance.Nav?.CurrentEntry?.Data is Component chosen
				&& chosen != null && things.Remove(chosen))
				things.Insert(0, chosen);
			foreach (var thing in things) {
				if (!MapThings.Clickable(thing)) continue;
				_activators.Run(thing);
				return;
			}
			Speak(Loc.T("map.activate.nothing"));
		}

		private static bool ClickThing(Component thing) {
			if (!UIManager.Instance.IsWorldInteractable()) {
				Speak(Loc.T("map.activate.refused"));
				return true;
			}
			// The game refuses with an error sound alone: in the forced pause before the first
			// tavern, only plots take clicks.
			if (thing is SuperFantasyKingdom.Clickable.ClickableSprite sprite && sprite.CannotBeClicked()) {
				Speak(Loc.T("map.activate.refused"));
				return true;
			}
			bool spot = MapThings.IsFlagSpot(thing);
			MapThings.Click(thing);
			if (spot) Speak(Loc.T("map.flag.placed"));
			return true;
		}

		/// <summary>I on a tile: the tooltips the game shows when the mouse rests on what is there
		/// (a deposit's amount left, a building's title), all of them, spoken at once.</summary>
		public static void SayInfo() {
			if (!Loaded) return;
			Speak(TooltipsAt(Cursor.Position) ?? Loc.T("map.info.none"));
		}

		/// <summary>The tooltips of everything on a tile, each once, as one line. Null for none.</summary>
		public static string TooltipsAt(UnityEngine.Vector2Int tile) {
			var said = new System.Collections.Generic.List<string>();
			foreach (var thing in MapThings.At(tile)) {
				var text = UI.Tooltips.TooltipReader.Describe(UI.Tooltips.TooltipReader.Read(thing));
				if (text != null && !said.Contains(text)) said.Add(text);
			}
			return said.Count == 0 ? null : string.Join(". ", said);
		}

		// ---- the keys ----

		public static class Actions {
			public const string Up = "map.cursor.up";
			public const string Down = "map.cursor.down";
			public const string Left = "map.cursor.left";
			public const string Right = "map.cursor.right";
			public const string SkipUp = "map.cursor.skipUp";
			public const string SkipDown = "map.cursor.skipDown";
			public const string SkipLeft = "map.cursor.skipLeft";
			public const string SkipRight = "map.cursor.skipRight";
			public const string Coordinates = "map.cursor.coordinates";
			public const string Home = "map.cursor.home";
			public const string HomeWay = "map.cursor.homeWay";
			public const string Activate = "map.tile.activate";
			public const string Info = "map.tile.info";
		}

		internal static void RegisterInput() {
			Reset();
			Keys.Register(Actions.Up, "map.bind.cursor.move", () => Cursor.Step(Vector2Int.up)).Fixed().AddBinding(Key.UpArrow).Repeating();
			Keys.Register(Actions.Down, "map.bind.cursor.move", () => Cursor.Step(Vector2Int.down)).Fixed().AddBinding(Key.DownArrow).Repeating();
			Keys.Register(Actions.Left, "map.bind.cursor.move", () => Cursor.Step(Vector2Int.left)).Fixed().AddBinding(Key.LeftArrow).Repeating();
			Keys.Register(Actions.Right, "map.bind.cursor.move", () => Cursor.Step(Vector2Int.right)).Fixed().AddBinding(Key.RightArrow).Repeating();
			Keys.Register(Actions.SkipUp, "map.bind.cursor.skip", () => Cursor.Skip(Vector2Int.up)).Fixed().AddBinding(Key.UpArrow, ctrl: true);
			Keys.Register(Actions.SkipDown, "map.bind.cursor.skip", () => Cursor.Skip(Vector2Int.down)).Fixed().AddBinding(Key.DownArrow, ctrl: true);
			Keys.Register(Actions.SkipLeft, "map.bind.cursor.skip", () => Cursor.Skip(Vector2Int.left)).Fixed().AddBinding(Key.LeftArrow, ctrl: true);
			Keys.Register(Actions.SkipRight, "map.bind.cursor.skip", () => Cursor.Skip(Vector2Int.right)).Fixed().AddBinding(Key.RightArrow, ctrl: true);

			Keys.Register(Actions.Coordinates, "map.bind.cursor.coordinates",
				() => { if (Loaded) Speak(TileReadout.Coordinates(Cursor.Position)); }).AddBinding(Key.K);
			Keys.Register(Actions.Home, "map.bind.cursor.home", () => Scanner.KingdomScanner.Instance.JumpCursor(new Scanner.ScanPos(0, 0))).AddBinding(Key.H);
			Keys.Register(Actions.HomeWay, "map.bind.cursor.homeWay", () => Scanner.KingdomScanner.Instance.SayWay(new Scanner.ScanPos(0, 0))).AddBinding(Key.H, alt: true);
			Keys.Register(Actions.Activate, "map.bind.tile.activate", Activate).AddBinding(Key.Enter).AddBinding(Key.NumpadEnter);
			Keys.Register(Actions.Info, "map.bind.tile.info", SayInfo).AddBinding(Key.I);
			Keys.Register("map.workers.add", "map.bind.workers.add", Workers.Add).AddBinding(Key.E).Repeating();
			Keys.Register("map.workers.remove", "map.bind.workers.remove", Workers.Remove).AddBinding(Key.Q).Repeating();
			GameActions.Same("Game/AssignWorker", "map.workers.add");
			GameActions.Same("Game/RemoveWorker", "map.workers.remove");

			// The game's own keys, pressed for the player.
			Forward("pause", "Game/PauseToggle", TimeNow).AddBinding(Key.Space);
			Forward("speed1", "Game/NormalGameSpeed", TimeNow).HelpAs("map.bind.game.speed").AddBinding(Key.Digit1).AddBinding(Key.Numpad1);
			Forward("speed2", "Game/FastGameSpeed", TimeNow).HelpAs("map.bind.game.speed").AddBinding(Key.Digit2).AddBinding(Key.Numpad2);
			Forward("speed3", "Game/VeryFastGameSpeed", TimeNow).HelpAs("map.bind.game.speed").AddBinding(Key.Digit3).AddBinding(Key.Numpad3);
			Forward("speed", "Game/ChangeGameSpeed", TimeNow).AddBinding(Key.F);
			Forward("road", "Game/RoadMode", RoadModeNow).AddBinding(Key.R);
			Forward("tutorial", "Game/Tutorial").AddBinding(Key.T);
			Forward("geologist", "Game/Geologist", FlagModeNow).AddBinding(Key.G);
			Forward("king", "Game/King").AddBinding(Key.C);
			Forward("drink", "Game/Drink").AddBinding(Key.V);
			// The game's Z and X act on the building the mouse rests on: here, the cursor's.
			Keys.Register("map.game.inspect", "map.bind.game.inspect", Workers.Inspect).AddBinding(Key.W);
			GameActions.Same("Game/WorkerMenu", "map.game.inspect");
			Keys.Register("map.formation", "map.bind.formation", () => {
				Screens.Kingdom.FormationScreen.Requested = true;
			}).AddBinding(Key.A);
			Keys.Register("map.game.priority", "map.bind.game.priority", Workers.Priority).AddBinding(Key.Z);
			Keys.Register("map.game.guard", "map.bind.game.guard", Workers.Guard).AddBinding(Key.X);
			GameActions.Same("Game/PriorityMode", "map.game.priority");
			GameActions.Same("Game/GuardMode", "map.game.guard");
			Forward("units", "Game/AllUnits").AddBinding(Key.U);
			Forward("laws", "Game/AllLaws").AddBinding(Key.L);
			Forward("relics", "Game/AllRelics").AddBinding(Key.O);
			Forward("calendar", "Game/Calendar").AddBinding(Key.K, shift: true);
			// The game ends the day only when nothing is left to do first, and says why with an
			// error sound alone (GameManager.EndDay): the reason is said instead of pressing.
			GameActions.Same("Game/EnterTavern", "map.game.tavern");
			Keys.Register("map.game.tavern", "map.bind.game.tavern", () => {
				string why = TavernRefused();
				if (why != null) Speak(why);
				else GameActions.Press("Game/EnterTavern");
			}).AddBinding(Key.Enter, shift: true);

			// Pause from inside panels and popups, where Space reads details.
			InputManager.Register("map.game.pauseAnywhere", "map.bind.game.pauseAnywhere", InputCategory.MapAnywhere, () => {
				if (GameActions.Press("Game/PauseToggle")) SayLater(TimeNow);
			}).AddBinding(Key.Space, alt: true);
			GameActions.Same("Game/PauseToggle", "map.game.pause");
		}

		// Why the game would not end the day now, or null (GameInputManager.EnterTavern, then
		// GameManager.EndDay).
		private static string TavernRefused() {
			if (CombatManager.Instance != null && CombatManager.Instance.IsCombat()) return Loc.T("map.tavern.refused.combat");
			if (WorldManager.Instance != null && WorldManager.Instance.HasChestToCollect()) return Loc.T("map.tavern.refused.chest");
			var faith = FaithManager.Instance;
			if (faith != null && (faith.IsInWorshipperMode() || faith.IsInExtraSpecialistMode())) return Loc.T("map.tavern.refused.placing");
			if (GridManager.Instance != null && GridManager.Instance.IsInSelectButtonMode()) return Loc.T("map.tavern.refused.placing");
			return null;
		}

		// loc-used: map.bind.game.*
		private static Input.InputAction Forward(string name, string gamePath, Func<string> after = null) {
			string key = "map.game." + name;
			GameActions.Same(gamePath, key);
			return Keys.Register(key, "map.bind.game." + name, () => {
				if (GameActions.Press(gamePath) && after != null) SayLater(after);
			});
		}

		// The game shows what a key changed only in pictures (the clock, the map's buttons): the
		// change is said once the game has taken the press (the virtual key lands next frame).
		private static int _sayAt = -1;
		private static Func<string> _say;

		private static void SayLater(Func<string> what) {
			_say = what;
			_sayAt = Time.frameCount + 3;
		}

		internal static void Tick() {
			if (Loaded) SpellMode.Follow();
			if (_sayAt < 0 || Time.frameCount < _sayAt) return;
			_sayAt = -1;
			var what = _say;
			_say = null;
			if (!Loaded || what == null) return;
			string text = what();
			if (!string.IsNullOrWhiteSpace(text)) Speak(text);
		}

		private static string TimeNow() {
			var game = GameManager.Instance;
			if (game == null) return null;
			return game.IsGamePaused() ? Loc.T("kingdom.time.paused") : Loc.T("kingdom.time.speed", new { speed = game.GetGameSpeed() });
		}

		private static string RoadModeNow() =>
			UIManager.Instance != null && UIManager.Instance.IsInRoadMode() ? Loc.T("map.mode.road.on") : Loc.T("map.mode.road.off");

		// The game's own line for the flag ("Pick a spot for the geologist").
		private static string FlagModeNow() {
			// Over the battlefield the same key rushes the waves.
			if (Rush.Offered) return Rush.Line();
			var flags = FlagManager.Instance;
			if (flags == null) return null;
			if (!flags.m_InFlagMode) return Loc.T("map.mode.flag.off");
			string message = flags.textMessage != null ? TextUtil.StripRichText(flags.textMessage.text) : null;
			return string.IsNullOrWhiteSpace(message) ? Loc.T("map.mode.flag.on") : message;
		}

		internal static void RegisterScreens() {
			AddActivator(100, Screens.Kingdom.FormationScreen.GiveItem);
			AddActivator(1000, ClickThing);
		}

		internal static void Speak(string text) => Tts.Speak(text, interrupt: true);

		private static void Reset() {
			Modes.Drop();
			Hud.Clear();
			Cursor.ClearListeners();
			Camera.Stop();
			_activators.Clear();
			MapSettings.Reset();
			Screen = null;
		}
	}
}
