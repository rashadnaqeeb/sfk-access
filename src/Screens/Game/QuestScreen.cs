using System.Collections.Generic;
using System.Linq;
using SFKAccess.UI;
using SFKAccess.UI.Controls;
using SFKAccess.UI.Graph;
using SuperFantasyKingdom;
using SuperFantasyKingdom.Clickable;
using SuperFantasyKingdom.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SFKAccess.Screens.Game {
	/// <summary>
	/// A quest giver's page (<see cref="UIOverlayQuest"/>): the giver's words, the task with its
	/// progress (or a dungeon's floors), the rewards, and the button that completes the quest or
	/// sends units into a dungeon. The rewards are pictures with numbers in the game; here they
	/// are named from the quest's own data.
	/// </summary>
	public sealed class QuestScreen: OverlayView<UIOverlayQuest> {
		public override string Key => "game.quest";
		public override int Layer => Layers.Popup + 1;

		internal static void Register() => OverlayScreen.Specific.Add(typeof(UIOverlayQuest));

		protected override bool IsShown(UIOverlayQuest q) {
			var om = OverlayManager.Instance;
			return q.gameObject.activeInHierarchy && om != null && om.canvasGroup.interactable && OverlayScreen.Open(om) == q && Page(q) != null;
		}

		protected override object Subject(UIOverlayQuest q) => Page(q);

		protected override string Title(UIOverlayQuest q) {
			var header = OverlayScreen.Header(q);
			return header != null ? TextUtil.StripRichText(header.text) : null;
		}

		protected override void Close(UIOverlayQuest q) {
			var om = OverlayManager.Instance;
			if (om != null && om.CanCloseOverlay()) om.Cancel();
		}

		// The page the game made for this quest ("OverlayQuest(Clone)"); the one it replaced
		// lingers until the frame ends.
		private static Transform Page(UIOverlayQuest q) {
			Transform found = null;
			foreach (Transform child in q.transform)
				if (child.gameObject.activeInHierarchy && child.name.StartsWith("OverlayQuest", System.StringComparison.Ordinal)) found = child;
			return found;
		}

		protected override void Build(GraphBuilder b, UIOverlayQuest q) {
			var page = Page(q);
			if (page == null) return;
			b.BeginStop("quest");
			Text(b, page, "Fluff/Text");
			Text(b, page, "Task/Text");
			var bar = page.Find("Experience/ExperienceBar/Amount")?.GetComponent<Text>();
			if (bar != null)
				b.Line(bar, () => {
					string[] pair = bar.text.Split('/');
					return pair.Length == 2 ? Loc.T("kingdom.board.progress", new { have = pair[0].Trim(), need = pair[1].Trim() }) : bar.text;
				});
			var floors = page.Find("Dungeon");
			if (floors != null && floors.gameObject.activeInHierarchy) new ViewReader(b).Read(floors);
			var rewards = page.Find("Rewards");
			if (rewards != null) b.Line(rewards, () => RewardsLine(q, rewards));
			var finish = page.Find("Finish/Button")?.GetComponent<Button>();
			if (finish != null) {
				b.Add(finish, () => ControlNodes.Button(finish));
				if (finish.interactable) b.SetStart(ControlNodes.Id(finish));
			}
		}

		private static void Text(GraphBuilder b, Transform page, string path) {
			var text = page.Find(path)?.GetComponent<TMP_Text>();
			if (text != null) b.Text(text);
		}

		// "Reward: 1 Shards, Evil Gaze": the heading, then each reward by name.
		private static string RewardsLine(UIOverlayQuest q, Transform rewards) {
			var heading = rewards.Find("Text/Text")?.GetComponent<TMP_Text>();
			string head = heading != null ? Cards.Text(heading)?.TrimEnd(':', ' ') : null;
			var names = new List<string>();
			var quest = Quest(q);
			var reward = quest != null ? quest.GetReward() : null;
			if (reward != null) {
				foreach (var option in reward.GetRewardOptions(real: false)) {
					string name = Rewards.Name(option);
					if (!string.IsNullOrWhiteSpace(name)) names.Add(name);
				}
			}
			else {
				// No reward of its own: the units level up; the game says so in the slot's text.
				foreach (Transform slot in rewards) {
					if (slot.name == "Text" || !slot.gameObject.activeInHierarchy) continue;
					var t = slot.Find("Text")?.GetComponent<TMP_Text>();
					string s = t != null ? Cards.Text(t) : null;
					if (s != null) names.Add(s);
				}
			}
			if (names.Count == 0) return head;
			string list = string.Join(", ", names);
			return head == null ? list : Loc.T("kingdom.quest.rewards", new { heading = head, list });
		}

		// The quest whose page this is: the one titled as the page's header.
		private static BuildingQuest Quest(UIOverlayQuest q) {
			var header = OverlayScreen.Header(q);
			string title = header != null ? header.text : null;
			if (string.IsNullOrEmpty(title)) return null;
			return Object.FindObjectsOfType<BuildingQuest>(true).FirstOrDefault(x => x.GetTitle() == title);
		}
	}
}
