using SFKAccess.UI;
using SFKAccess.UI.Controls;
using SFKAccess.UI.Graph;
using SuperFantasyKingdom;
using UnityEngine.UI;

namespace SFKAccess.Screens.Game {
	/// <summary>
	/// A conversation: one line at a time from a speaker, with Continue and Skip. The game types
	/// each line out letter by letter; the screen says the whole line at once, named by its speaker,
	/// and starts afresh on each new line.
	///
	/// Enter on the line goes on, as a click on the box does: it first finishes the typing (the
	/// game's <see cref="DialogueBox.AdvanceToEnd"/>, what a click while typing does) and then
	/// presses Continue, so one press moves to the next line.
	/// </summary>
	public sealed class DialogueScreen: ViewScreen<DialogueManager> {
		public override string Key => "game.dialogue";
		public override int Layer => Layers.Popup;

		protected override DialogueManager Locate() => DialogueManager.Instance;

		protected override bool IsShown(DialogueManager dm) {
			var box = dm.dialogueBox;
			// The box stays in the scene after a conversation; it is switched off when it ends.
			return box != null && dm.IsInDialogue() && box.gameObject.activeInHierarchy
				&& (OverlayManager.Instance == null || !OverlayManager.Instance.IsOpen());
		}

		protected override object Subject(DialogueManager dm) => dm.dialogueBox.m_Text;

		protected override string Title(DialogueManager dm) {
			var box = dm.dialogueBox;
			return box.banner != null && box.banner.gameObject.activeInHierarchy ? TextUtil.StripRichText(box.title.text) : null;
		}

		protected override void Build(GraphBuilder b, DialogueManager dm) {
			var box = dm.dialogueBox;
			var skip = UIManager.Instance != null ? UIManager.Instance.skipControls : null;
			var next = skip != null ? skip.Find("Continue")?.GetComponent<Button>() : null;
			var skipAll = skip != null ? skip.Find("Skip")?.GetComponent<Button>() : null;

			var line = GraphNodes.Text(() => TextUtil.StripRichText(box.m_Text));
			line.OnActivate = () => Advance(box, next);
			b.AddItem(ControlId.Structural("dialogue:line"), line);
			if (next != null) b.Add(next, () => {
				var node = ControlNodes.Button(next);
				node.OnActivate = () => Advance(box, next);
				return node;
			});
			b.Button(skipAll);
		}

		// Finish the typing, then go on.
		private static void Advance(DialogueBox box, Button next) {
			if (!box.m_WaitForPlayer && box.m_AllowPlayerControl) box.AdvanceToEnd();
			if (next != null) ControlNodes.Click(next);
		}
	}
}
