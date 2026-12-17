using System;
using System.IO;
using SFKAccess.Input;
using SFKAccess.Modularity;
using SFKAccess.Screens;

namespace SFKAccess {
	/// <summary>
	/// The module entry: the host creates it, calls Load once, Tick every frame, and Dispose before a
	/// reload swaps in the next generation. Load may also run again on this same assembly after
	/// Dispose (the loader rolls back to the old generation when a new build fails to start), so
	/// Dispose undoes every hook into the game and the host.
	///
	/// Each area registers through its own class, beside its code.
	/// </summary>
	public sealed class ModuleMain: IModModule {
		// Focus mode engages on the first frame it can (the game's input may not exist at load).
		private static bool _bootFocusPending;
#if DEBUG
		// True once this assembly's Load has completed at least once.
		private static bool _startedBefore;
#endif

		/// <summary>Where the mod's settings.json lives: survives a redeploy of the plugin folder.</summary>
		private static string SettingsDir => Path.Combine(BepInEx.Paths.ConfigPath, "SFKAccess");

		public void Load() {
			// Exceptions propagate on purpose: the loader disposes a module whose Load threw and keeps
			// the previous generation running.
			_bootFocusPending = true;

			// 1. Strings first: everything after may resolve a label.
			Localization.LocalizationManager.Initialize();

			// 2. Input actions. Before settings, so the saved key bindings load onto them. The mod's
			// keys stand down while the player types in a game text field.
			InputManager.TypingInGameField = () => UI.Controls.GameState.TypingInField;
			CoreInput.Register();
			Screens.Mod.ModRegistration.RegisterInput();
			Screens.Kingdom.KingdomRegistration.RegisterInput();
			Events.EventsRegistration.RegisterInput();

			// 3. The settings tree, then load the saved values over the defaults.
			CoreSettings.Register();
			var speech = Speech.SpeechManager.NewCategory();
			Speech.SpeechManager.RegisterSettings(speech);
			Settings.ModSettings.Root.Add(speech);
			Screens.Kingdom.KingdomRegistration.RegisterSettings();
			Events.EventsRegistration.RegisterSettings();
			Screens.Mod.ModRegistration.RegisterSettings();
			CoreSettings.RegisterBindings(); // after every area's input, so every action gets a row
			Settings.ModSettings.Initialize(SettingsDir);
			Screens.Mod.KeyRebinding.GiveWay();

			// 4. Speech, after settings so the saved speech choices apply.
			Speech.SpeechManager.Initialize();

			// 4b. Game events: their switches have loaded.
			Events.EventsRegistration.Start();

			// 5. Screens. None is active while a scene loads.
			ScreenManager.Suspended = () => UI.Controls.GameState.Loading;
			Screens.Title.TitleRegistration.RegisterScreens();
			Screens.Game.GameRegistration.RegisterScreens();
			Screens.Common.CommonRegistration.RegisterScreens();
			Screens.Kingdom.KingdomRegistration.RegisterScreens();
			Screens.Tavern.TavernRegistration.RegisterScreens();
			Screens.Mod.ModRegistration.RegisterScreens();
			Main.Log.Log("ScreenManager: " + ScreenManager.Registered.Count + " screens, "
				+ InputManager.Actions.Count + " input actions registered.");

#if DEBUG
			// 6. Dev routes (inert unless the dev server started).
			Dev.DevModuleRoutes.Register();
			Dev.DevGameRoutes.Register();
			// A test hook for the loader's rollback: with this marker in the plugin folder a build
			// that has never started refuses to, as a build with a broken Load would. A generation
			// that has run before still starts, so the rollback to it can be watched.
			if (!_startedBefore && File.Exists(Path.Combine(Main.ModDir, "dev-fail-load")))
				throw new InvalidOperationException("dev-fail-load marker present: failing Load on purpose");
			_startedBefore = true;
#endif
			// The first load of a launch says the mod is there, long before the game's first screen.
			// A reload stays quiet.
			if (ModuleLoader.Generation == 0) Tts.Speak(Loc.T("mod.menu.version", new { name = Main.Name, version = Main.Version }));
			Main.Log.Log("module loaded");
		}

		public void Tick() {
			if (_bootFocusPending) {
				FocusMode.Set(true);
				if (FocusMode.Active) _bootFocusPending = false; // silent: Load has already said the mod is there
			}

			Stage("hitches", Hitches.FrameStart); // first: times the mod's tick, notes a long last frame
			// Each stage is contained: one that throws must not take the others down with it (a bad
			// screen must not silence the keys, and the keys must not stop the screens).
			Stage("localization", Localization.LocalizationManager.Tick); // pick up a game language change
			Stage("focus", FocusMode.Tick);
			Stage("modded flag", ModdedFlag.Tick);
			Stage("input", InputManager.Tick);
			Stage("screens", ScreenManager.Tick);
			Stage("map", Map.KingdomMap.Tick);
			Stage("events", Events.EventsRegistration.Tick);
			Stage("typeahead", UI.Navigation.TickTypeahead); // typed letters, after dispatch
			Stage("typed text", TypedText.EndFrame);         // drop characters nothing read this frame
#if DEBUG
			Stage("mute", Speech.SpeechManager.MuteWatch);
			Stage("game sound mute", Audio.GameSound.MuteWatch);
			Stage("dev keys", Dev.DevGameRoutes.Tick);       // last: a key queued now is seen by next frame's poll
#endif
			Stage("audio", Audio.Cues.Tick);
			Stage("speech", Speech.SpeechManager.Flush); // last: everything said this frame, as one line
			Stage("hitches end", Hitches.FrameEnd);
		}

		private static void Stage(string what, Action run) {
			try {
#if DEBUG
				if (Dev.AllocMeter.On) {
					if (what == "hitches") Dev.AllocMeter.Frame();
					Dev.AllocMeter.Stage(what, run);
					return;
				}
#endif
				run();
			} catch (Exception e) {
				LogOnce.Error("[tick] " + what, e); // a stage that throws every frame is logged once
			}
		}

		/// <summary>Undo everything Load did, each step guarded so one failure cannot skip the rest,
		/// and leave every static empty so Load can run again.</summary>
		public void Dispose() {
			Step("focus", FocusMode.Reset);
#if DEBUG
			Step("dev routes", Dev.DevModuleRoutes.Unregister);
			Step("dev game routes", Dev.DevGameRoutes.Unregister);
			Step("game sound mute", Audio.GameSound.Unmute);
#endif
			Step("mod menu", Screens.Mod.ModRegistration.Dispose);
			Step("kingdom", Screens.Kingdom.KingdomRegistration.Dispose);
			Step("events", Events.EventsRegistration.Dispose);
			Step("cues", Audio.Cues.Dispose);
			Step("screens", ScreenManager.Reset);
			Step("navigation", UI.Navigation.Reset);
			Step("input", InputManager.Reset);
			Step("settings", Settings.ModSettings.Reset);
			Step("announcer", CoreSettings.Reset);
			Step("speech", Speech.SpeechManager.Shutdown);
			LogOnce.Reset();
		}

		private static void Step(string what, Action undo) {
			try { undo(); } catch (Exception e) { Main.Log?.Error("[dispose] " + what + ": " + e); }
		}
	}
}
