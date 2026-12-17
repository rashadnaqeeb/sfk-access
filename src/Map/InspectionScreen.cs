using System.Collections.Generic;
using SFKAccess.Screens;
using SFKAccess.UI;
using SFKAccess.UI.Graph;
using SuperFantasyKingdom;
using SuperFantasyKingdom.Buildings;

namespace SFKAccess.Map {
	/// <summary>
	/// The game's inspection mode (held Alt there) as a list, on W: the kingdom's busy workers and
	/// carriers, then one line per building with jobs, read live. Enter on a building puts the map
	/// cursor on it. A child of the map's screen; Escape closes it.
	/// </summary>
	internal sealed class InspectionScreen: Screen {
		public override string Key => "map.inspection";
		public override string ScreenName => Loc.T("map.inspection.title");
		public override bool IsActive() => false; // only ever a child screen
		public override bool IsModWindow => true;

		public override IEnumerable<ElementAction> GetActions() {
			yield return new ElementAction(ActionIds.Back, () => Close());
		}

		private void Close() => ParentScreen?.RemoveChild(this);

		public override void Build(GraphBuilder b) {
			var city = CityManager.Instance;
			var jobs = JobManager.Instance;
			if (city == null || jobs == null) return;
			b.AddItem(ControlId.Structural("inspect:workers"), GraphNodes.Text(() => Loc.T("map.workers.inspect", new {
				workers = city.GetTotalAssignedJobs(false), allWorkers = jobs.GetWorkerAmount(),
				carriers = city.GetTotalAssignedJobs(true), allCarriers = jobs.GetCarrierAmount(),
			})));
			foreach (var building in city.GetBuildings()) {
				if (building == null || building.GetMaxWorkers() <= 0) continue;
				var at = building;
				b.AddItem(ControlId.Structural("inspect:" + at.GetInstanceID()), GraphNodes.Button(() => Line(at), () => Go(at)));
			}
		}

		private static string Line(BuildingCity building) {
			if (building == null) return null;
			int max = building.AssignJobsIndividually() ? 9 : building.GetMaxWorkers();
			return Loc.T("map.workers.inspect.building", new {
				name = TextUtil.StripRichText(building.GetTitle()),
				jobs = building.GetPossibleWorkers(), max, working = building.GetCurrentlyWorking(),
			});
		}

		// Close the list and put the cursor on the building: the first of its tiles that reads as it.
		private void Go(BuildingCity building) {
			if (building == null) return;
			var tile = MapThings.TileOf(building);
			foreach (var t in MapThings.Footprint(building))
				if (Workers.At(t) == building) { tile = t; break; }
			Close();
			KingdomMap.Cursor.JumpTo(tile);
		}
	}
}
