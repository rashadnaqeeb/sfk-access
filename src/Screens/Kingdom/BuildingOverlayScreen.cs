using System.Collections.Generic;
using SFKAccess.Screens.Game;
using SFKAccess.UI;
using SFKAccess.UI.Controls;
using SFKAccess.UI.Graph;
using SuperFantasyKingdom;
using SuperFantasyKingdom.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SFKAccess.Screens.Kingdom {
	/// <summary>
	/// A building's panel (<see cref="UIOverlayVariable"/>), opened by Enter on a building: the
	/// parts the building has, one under the other (storage, deposits, production, workers,
	/// upgrades, crafting, a shop's goods...). The game draws each part from a prefab
	/// "OverlayElement..." into the panel.
	///
	/// Each part is a Tab stop, named by its heading where it has one. Amounts the game shows as a
	/// number beside a resource's picture are read with the resource's name ("4 Wood"). The jobs
	/// are a stepper: Left and Right press the game's minus and plus. Anything else in a part is
	/// read as it stands.
	/// </summary>
	public sealed class BuildingOverlayScreen : OverlayView<UIOverlayVariable> {
		public override string Key => "kingdom.building";
		public override int Layer => Layers.Popup + 1;

		internal static void Register() => OverlayScreen.Specific.Add(typeof(UIOverlayVariable));

		protected override bool IsShown(UIOverlayVariable v) {
			var om = OverlayManager.Instance;
			// The overlays share one object: shown only while the manager holds this one open.
			return v.gameObject.activeInHierarchy && om != null && om.canvasGroup.interactable && OverlayScreen.Open(om) == v;
		}

		// One panel object serves every building in turn: a new title is a new building.
		protected override object Subject(UIOverlayVariable v) => v.GetInstanceID() + "|" + Title(v);

		protected override string Title(UIOverlayVariable v) {
			var header = OverlayScreen.Header(v);
			return header != null ? TextUtil.StripRichText(header.text) : null;
		}

		protected override void Build(GraphBuilder b, UIOverlayVariable v) {
			var parts = v.transform;
			int index = 0;
			foreach (Transform part in parts) {
				if (!part.gameObject.activeInHierarchy) continue;
				b.BeginStop("part:" + index++);
				Part(b, part);
			}
		}

		private static void Part(GraphBuilder b, Transform part) {
			string kind = Kind(part);
			if (kind == "Tutorial") { Tutorial(b, part); return; }
			if (kind == "Worker") { Jobs(b, part); return; }

			var heading = Heading(part);
			string label = heading != null ? TextUtil.StripRichText(HeadingText(heading)) : null;
			if (label != null) b.PushContext(label);
			var reader = new ViewReader(b);
			if (heading != null) reader.Skip(heading.transform.parent == part ? heading.transform : heading.transform.parent);
			reader.On<UIBuildingOverlayElementStorageResource>(r => b.Line(r, () => Stored(r)));
			// A choice laid out as in the building menu (the castle's repair, an upgrade): its
			// name, cost and what it does.
			foreach (var button in part.GetComponentsInChildren<Button>(false)) {
				if (button.transform.Find("TextName") == null) continue;
				var choice = button;
				reader.Use(choice, ControlNodes.Button(choice, () => BuildingSelectionScreen.Name(choice))
					.WithValue(() => BuildingSelectionScreen.Cost(choice))
					.WithText(() => BuildingSelectionScreen.Name(choice), () => BuildingSelectionScreen.Details(choice)));
			}
			Unaffordable(reader, part);
			Task(b, reader, part);
			Trade(reader, part);
			Recipes(b, reader, part);
			Queue(b, reader, part);
			Demolish(reader, part);
			Products(b, reader, part);
			IconRows(b, reader, part);
			reader.Read(part);
			if (label != null) b.PopContext();
		}

		// "OverlayElementStorage(Clone)" is a "Storage" part.
		private static string Kind(Transform part) {
			string name = part.name;
			const string prefix = "OverlayElement";
			if (!name.StartsWith(prefix, System.StringComparison.Ordinal)) return name;
			name = name.Substring(prefix.Length);
			int clone = name.IndexOf("(Clone)", System.StringComparison.Ordinal);
			return clone >= 0 ? name.Substring(0, clone) : name;
		}

		// A part's heading: a child whose name ends in "H1" ("StorageH1", "ProductionH1").
		// Most are TextMeshPro; the queue's is a legacy Text.
		private static Component Heading(Transform part) {
			foreach (Transform child in part) {
				if (!child.gameObject.activeInHierarchy || !child.name.EndsWith("H1", System.StringComparison.Ordinal)) continue;
				Component text = child.GetComponentInChildren<TMP_Text>(false);
				if (text == null) text = child.GetComponentInChildren<Text>(false);
				if (text != null && !string.IsNullOrWhiteSpace(HeadingText(text))) return text;
			}
			return null;
		}

		private static string HeadingText(Component heading) =>
			heading is TMP_Text tmp ? tmp.text : heading is Text legacy ? legacy.text : null;

		// The tutorial page about this building: a picture button.
		private static void Tutorial(GraphBuilder b, Transform part) {
			var button = part.GetComponentInChildren<Button>(false);
			if (button != null) b.Add(button, () => ControlNodes.Button(button, () => Loc.T("kingdom.building.tutorial")));
		}

		// The jobs at the building: the game's minus and plus around the number.
		private static void Jobs(GraphBuilder b, Transform part) {
			var name = part.Find("Jobs")?.GetComponent<TMP_Text>();
			var amount = part.Find("Amount/Text")?.GetComponent<Text>();
			var less = part.Find("Amount/Less")?.GetComponent<Button>();
			var more = part.Find("Amount/More")?.GetComponent<Button>();
			if (amount == null || less == null || more == null) {
				new ViewReader(b).Read(part);
				return;
			}
			b.Stepper(() => Loc.T("kingdom.building.jobs", new { job = name != null ? TextUtil.StripRichText(name.text) : "" }),
				() => amount.text, less, more);
		}

		// A stored or collectable resource: "Wood 3 of 5".
		private static string Stored(UIBuildingOverlayElementStorageResource r) {
			string title = ResourceManager.Instance != null ? TextUtil.StripRichText(ResourceManager.Instance.GetResourcesTitle(r.m_ResourceType)) : r.m_ResourceType.ToString();
			string amount = r.transform.Find("Text")?.GetComponent<Text>()?.text ?? "";
			return r.m_MaxAmount > 0
				? Loc.T("kingdom.building.stored", new { name = title, amount, max = r.m_MaxAmount })
				: Loc.T("kingdom.building.amount", new { name = title, amount });
		}

		// A plain button beside costs (an upgrade): when it cannot be pressed, which resources are
		// short ("you have 2 Boards").
		private static void Unaffordable(ViewReader reader, Transform part) {
			foreach (var button in part.GetComponentsInChildren<Button>(false)) {
				if (button.transform.Find("TextName") != null || button.transform.Find("Coins") != null) continue;
				if (button.GetComponentInChildren<TMP_Text>(false) == null && button.GetComponentInChildren<Text>(false) == null) continue;
				var b = button;
				reader.Use(b, ControlNodes.Button(b).WithValue(() => b.interactable ? null : Short(part)));
			}
		}

		private static string Short(Transform part) {
			var resources = ResourceManager.Instance;
			if (resources == null) return null;
			var parts = new List<string>();
			foreach (var image in part.GetComponentsInChildren<Image>(false)) {
				if (image.name != "Icon" || image.sprite == null) continue;
				var row = image.transform.parent;
				if (row == null || row.GetComponent<UIBuildingOverlayElementStorageResource>() != null) continue;
				var type = ResourceIcons.TypeOf(image.sprite);
				string text = AmountText(row);
				if (type == null || text == null || !int.TryParse(TextUtil.StripRichText(text).Trim(), out int need)) continue;
				int have = resources.GetResourceAvailableAmount(type.Value);
				if (have < need) parts.Add(Loc.T("kingdom.buildsel.short", new { resource = ResourceIcons.Title(type.Value), have }));
			}
			return parts.Count == 0 ? null : string.Join(", ", parts);
		}

		// What a workshop is busy with: "Producing: Boards, 40%", or "Waiting for resources:
		// Boards" followed by what is missing.
		private static void Task(GraphBuilder b, ViewReader reader, Transform part) {
			var demanding = part.Find("Demanding");
			if (demanding == null) return;
			var product = demanding.Find("Product");
			var description = demanding.Find("Description");
			var bar = demanding.Find("ProgressBar");
			if (description != null) reader.Skip(description.gameObject);
			if (bar != null) reader.Skip(bar.gameObject);
			if (product == null) return;
			reader.At(product, () => b.Line(product, () => {
				var icon = product.Find("Icon")?.GetComponent<Image>();
				string name = icon != null ? ResourceIcons.Name(icon.sprite) : null;
				string state = null;
				if (description != null)
					foreach (Transform t in description)
						if (t.gameObject.activeSelf) { state = t.GetComponent<Text>()?.text; break; }
				string line = Loc.T("kingdom.building.task", new { state, product = name });
				var progress = bar != null && bar.gameObject.activeSelf ? bar.Find("BG/Progress") : null;
				return progress == null ? line : Loc.T("kingdom.building.task_progress", new { line, percent = Mathf.RoundToInt(Mathf.Clamp01(progress.localScale.x) * 100f) });
			}));
		}

		// A trading post's offer: "Sell 5 Wood for 10 Coins".
		private static void Trade(ViewReader reader, Transform part) {
			foreach (var button in part.GetComponentsInChildren<Button>(false)) {
				var sold = button.transform.Find("Resource")?.GetComponent<TMP_Text>();
				var coins = button.transform.Find("Coins")?.GetComponent<TMP_Text>();
				if (sold == null || coins == null) continue;
				reader.Use(button, ControlNodes.Button(button, () => Loc.T("kingdom.building.trade", new {
					sold = TextUtil.StripRichText(sold.text), coins = TextUtil.StripRichText(coins.text) })));
			}
		}

		// A workshop's recipes: "2 Wood into 1 Boards, 10s". The one in use says so; another is a
		// button that switches to it.
		private static void Recipes(GraphBuilder b, ViewReader reader, Transform part) {
			var list = part.Find("Recipes");
			if (list == null) return;
			foreach (Transform recipe in list) {
				if (!recipe.gameObject.activeInHierarchy) continue;
				var r = recipe;
				var no = r.Find("Switch/Button/No")?.GetComponent<Button>();
				var yes = r.Find("Switch/Button/Yes");
				if (no != null && no.gameObject.activeInHierarchy)
					reader.At(r, () => b.Add(no, () => ControlNodes.Button(no, () => Recipe(r))));
				else if (yes != null && yes.gameObject.activeInHierarchy)
					reader.At(r, () => b.Line(r, () => Loc.T("kingdom.building.recipe_current", new { recipe = Recipe(r) })));
				else
					reader.At(r, () => b.Line(r, () => Recipe(r)));
			}
		}

		private static string Recipe(Transform recipe) {
			var ingredients = new List<string>();
			foreach (Transform child in recipe) {
				if (!child.gameObject.activeInHierarchy || child.name == "Result" || child.name == "Time" || child.name == "Switch") continue;
				string row = child.Find("Icon") != null ? IconRow(child) : null;
				if (!string.IsNullOrWhiteSpace(row)) ingredients.Add(row);
			}
			string result = IconRow(recipe.Find("Result"));
			string time = recipe.Find("Time/Text")?.GetComponent<Text>()?.text;
			string line = Loc.T("kingdom.building.recipe", new { ingredients = string.Join(", ", ingredients), result });
			return string.IsNullOrWhiteSpace(time) ? line : line + ", " + time;
		}

		// The goods waiting to be made, five slots: a filled one is a button that takes it off.
		private static void Queue(GraphBuilder b, ViewReader reader, Transform part) {
			var queue = part.Find("Queue");
			if (queue == null) return;
			reader.At(queue, () => {
				int empty = 0;
				foreach (Transform slot in queue) {
					var icon = slot.Find("Icon")?.GetComponent<Image>();
					var button = slot.GetComponent<Button>();
					if (icon == null || !icon.gameObject.activeInHierarchy || button == null) { empty++; continue; }
					string name = ResourceIcons.Name(icon.sprite);
					b.Add(button, () => ControlNodes.Button(button, () => Loc.T("kingdom.building.queued", new { name })));
				}
				if (empty > 0) b.Line(queue, () => Localization.Plurals.Text("kingdom.building.queue_free", empty, new { count = empty }));
			});
		}

		// The demolish button is a picture.
		private static void Demolish(ViewReader reader, Transform part) {
			var button = part.Find("Demolish")?.GetComponent<Button>();
			if (button != null) reader.Use(button, ControlNodes.Button(button, () => Loc.T("kingdom.building.demolish")));
		}

		// What the building makes: "1 Wood every 10s".
		private static void Products(GraphBuilder b, ViewReader reader, Transform part) {
			var list = part.Find("Productions");
			if (list == null) return;
			foreach (Transform product in list) {
				var p = product;
				reader.At(p, () => b.Line(p, () => Product(p)));
			}
		}

		private static string Product(Transform product) {
			string made = IconRow(product.Find("Result"));
			string time = product.Find("Time")?.GetComponent<Text>()?.text;
			return string.IsNullOrWhiteSpace(time) ? made : Loc.T("kingdom.building.every", new { made, time });
		}

		// Any other number with a resource's picture beside it: costs, ingredients, results.
		private static void IconRows(GraphBuilder b, ViewReader reader, Transform part) {
			var seen = new HashSet<Transform>();
			foreach (var image in part.GetComponentsInChildren<Image>(false)) {
				if (image.name != "Icon" || image.sprite == null) continue;
				var row = image.transform.parent;
				if (row == null || !seen.Add(row) || row.GetComponent<UIBuildingOverlayElementStorageResource>() != null) continue;
				if (AmountText(row) == null) continue;
				var r = row;
				reader.At(r, () => b.Line(r, () => IconRow(r)));
			}
		}

		/// <summary>"4 Wood": the number in a row and the resource its picture shows.</summary>
		internal static string IconRow(Transform row) {
			if (row == null) return null;
			var icon = row.Find("Icon")?.GetComponent<Image>();
			string amount = AmountText(row);
			string what = icon != null ? ResourceIcons.Name(icon.sprite) : null;
			if (string.IsNullOrWhiteSpace(amount)) return what;
			return what == null ? amount : Loc.T("kingdom.building.cost", new { amount = TextUtil.StripRichText(amount), resource = what });
		}

		private static string AmountText(Transform row) {
			foreach (var path in new[] { "Amount/Text", "Amount", "Text" }) {
				var t = row.Find(path);
				if (t == null || !t.gameObject.activeInHierarchy) continue;
				var legacy = t.GetComponent<Text>();
				if (legacy != null) return legacy.text;
				var tmp = t.GetComponent<TMP_Text>();
				if (tmp != null) return tmp.text;
			}
			return null;
		}

		protected override void Close(UIOverlayVariable v) {
			var om = OverlayManager.Instance;
			if (om != null && om.CanCloseOverlay()) om.Cancel();
		}
	}
}
