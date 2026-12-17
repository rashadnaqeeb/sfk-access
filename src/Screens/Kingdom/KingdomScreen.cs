using SFKAccess.Input;
using SFKAccess.Map;
using SuperFantasyKingdom;
using UnityEngine;

namespace SFKAccess.Screens.Kingdom {
	/// <summary>
	/// The kingdom during a run: the base screen everything in a run sits on. The map cursor has
	/// the keyboard; Tab enters the HUD. The behaviour is <see cref="MapScreen"/>'s, the parts
	/// <see cref="KingdomMap"/>'s.
	/// </summary>
	public sealed class KingdomScreen: MapScreen {
		public KingdomScreen()
			: base(KingdomMap.Hud, KingdomMap.Modes, KingdomMap.Keys, InputCategory.Map, InputCategory.MapMode) { }

		public override string Key => "kingdom.map";

		protected override string ArrivalName => Loc.T("map.kingdom.name");

		public override bool IsActive() => KingdomMap.Loaded;

		protected override object MapIdentity => KingdomMap.Loaded ? RaceManager.Instance : null;

		protected override CameraFollow Camera => KingdomMap.Camera;

		// The cursor moves the game's camera itself, through the game's own glide.
		protected override Transform CameraRig => null;
		protected override bool CameraTaken => true;
		protected override bool CameraLocked => true;

		// An overlay, a conversation or the pause menu covers the map, read or not.
		protected override bool GameCovered {
			get {
				var overlays = OverlayManager.Instance;
				var pause = PauseMenuManger.Instance;
				var dialogue = DialogueManager.Instance;
				return (overlays != null && overlays.IsOpen()) || (pause != null && pause.IsOpen())
					|| (dialogue != null && dialogue.IsInDialogue());
			}
		}

		protected override bool InputLocked {
			get {
				var camera = GameCamera.Instance;
				return camera != null && camera.IsCutscene();
			}
		}

		// What the game's skip key does (GameInputManager.Skip): a boss's entrance, the camera's
		// flight, a guest's walk.
		protected override void SkipCutscene() {
			var boss = SuperFantasyKingdom.Spawner.BossSpawner.Instance;
			if (boss != null && boss.IsInAnimation()) { boss.Skip(); return; }
			var camera = GameCamera.Instance;
			if (camera != null && camera.Skip()) GameManager.Instance.TriggerAfterGameLoaded();
			var world = WorldManager.Instance;
			var guest = world != null ? world.GetGuest() : null;
			if (guest != null && guest.IsLoaded() && guest.Skip()) GameManager.Instance.TriggerAfterGameLoaded();
		}

		// The game's settings button in the corner opens its menu, as Escape does in the game.
		protected override void OpenGameMenu() {
			var pause = PauseMenuManger.Instance;
			if (pause != null && !pause.IsOpen()) pause.Open();
		}
	}
}
