using SuperFantasyKingdom;
using SuperFantasyKingdom.Buildings;
using SuperFantasyKingdom.UI;

namespace SFKAccess.Map {
	/// <summary>
	/// Jobs at the building under the cursor, as the game's mouse wheel sets them over a
	/// building (its E and Q act on the building the mouse rests on). E opens one more job, Q
	/// closes one; the line after says the building's jobs and the kingdom's busy workers. While
	/// a spell is being aimed the same keys pick the next or previous spell, as in the game.
	/// </summary>
	internal static class Workers {
		public static void Add() => Change(+1, "Game/AssignWorker");
		public static void Remove() => Change(-1, "Game/RemoveWorker");

		private static void Change(int direction, string gamePath) {
			if (!KingdomMap.Loaded) return;
			if (!UIManager.Instance.IsWorldInteractable()) { KingdomMap.Speak(Loc.T("map.activate.refused")); return; }
			if (SpellManager.Instance != null && SpellManager.Instance.IsSpellActive()) { Input.GameActions.Press(gamePath); return; }
			var building = At(KingdomMap.Cursor.Position);
			if (building == null || building.GetMaxWorkers() <= 0) { KingdomMap.Speak(Loc.T("map.workers.none")); return; }
			// What the game's handler does for the hovered building (GameInputManager.AssignWorker).
			if (direction > 0) GameInputManager.AssignWorker(building);
			else GameInputManager.RemoveWorker(building);
			JobManager.Instance.TestT(building);
			JobManager.Instance.CheckAllJobs();
			KingdomMap.Speak(Line(building));
		}

		/// <summary>Z: the building under the cursor goes first for workers, or no longer does
		/// (the game's priority mode, once unlocked).</summary>
		public static void Priority() => Mark(guard: false);

		/// <summary>X: the king's pet guards the building under the cursor, or no longer does.</summary>
		public static void Guard() => Mark(guard: true);

		private static void Mark(bool guard) {
			if (!KingdomMap.Loaded) return;
			var city = CityManager.Instance;
			if (!UIManager.Instance.IsWorldInteractable()) { KingdomMap.Speak(Loc.T("map.activate.refused")); return; }
			if (guard ? !city.CanUseGuardMode() : !city.CanUsePriorityMode()) { KingdomMap.Speak(Loc.T(guard ? "map.guard.locked" : "map.priority.locked")); return; }
			var building = At(KingdomMap.Cursor.Position);
			if (building == null || !building.CanBePrioritized()) { KingdomMap.Speak(Loc.T("map.priority.none")); return; }
			if (guard) city.ChangeBanCarrier(building);
			else city.ChangePriority(building);
			KingdomMap.Speak(guard ? GuardLine() : PriorityLine());
		}

		// loc-used: map.priority.*, map.guard.*
		private static string PriorityLine() {
			var type = CityManager.Instance.m_Priority;
			if (type == BuildingType.Castle) return Loc.T("map.priority.off");
			var b = CityManager.Instance.GetBuilding(type);
			return Loc.T("map.priority.on", new { name = b != null ? b.GetTitle() : type.ToString() });
		}

		private static string GuardLine() {
			var type = CityManager.Instance.m_BanCarrier;
			if (type == BuildingType.Castle) return Loc.T("map.guard.off");
			var b = CityManager.Instance.GetBuilding(type);
			return Loc.T("map.guard.on", new { name = b != null ? b.GetTitle() : type.ToString() });
		}

		/// <summary>The town building on a tile, or null.</summary>
		public static BuildingCity At(UnityEngine.Vector2Int tile) {
			foreach (var thing in MapThings.At(tile)) {
				var overlay = thing as UIBuildingOverlay;
				var building = overlay != null ? overlay.GetComponent<BuildingCity>() ?? overlay.building as BuildingCity : null;
				if (building != null) return building;
			}
			return null;
		}

		/// <summary>A town building's jobs as the game's inspection mode shows them: "2 of 4 jobs,
		/// 1 working". Null for anything without jobs.</summary>
		public static string Jobs(UnityEngine.Component thing) {
			var overlay = thing as UIBuildingOverlay;
			var building = overlay != null ? overlay.GetComponent<BuildingCity>() ?? overlay.building as BuildingCity : null;
			if (building == null || building.GetMaxWorkers() <= 0) return null;
			int max = building.AssignJobsIndividually() ? 9 : building.GetMaxWorkers();
			return Loc.T("map.workers.jobs", new { jobs = building.GetPossibleWorkers(), max, working = building.GetCurrentlyWorking() });
		}

		/// <summary>W: the game's inspection mode (held Alt there), as a list (<see cref="InspectionScreen"/>).
		/// Turning the mode on and off again also counts for the tutorial's task that asks for it.</summary>
		public static void Inspect() {
			var city = CityManager.Instance;
			if (city == null || JobManager.Instance == null) return;
			if (UIManager.Instance != null && UIManager.Instance.IsWorldInteractable() && GameManager.Instance.IsGameRunning()) {
				city.ActivateWorkerOverlay();
				city.DeactivateWorkerOverlay();
			}
			Screens.ScreenManager.Current?.PushChild(new InspectionScreen());
		}

		/// <summary>"2 of 4 jobs, 3 of 5 workers busy".</summary>
		public static string Line(BuildingCity building) {
			int max = building.AssignJobsIndividually() ? 9 : building.GetMaxWorkers();
			bool carriers = building.CanCarrierWork();
			int busy = CityManager.Instance.GetTotalAssignedJobs(carriers);
			int all = carriers ? JobManager.Instance.GetCarrierAmount() : JobManager.Instance.GetWorkerAmount();
			return Loc.T(carriers ? "map.workers.line.carriers" : "map.workers.line", new { jobs = building.GetPossibleWorkers(), max, busy, all });
		}
	}
}
