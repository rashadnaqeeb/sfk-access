using System.Collections.Generic;
using SFKAccess.UI.Controls;
using SFKAccess.UI.Graph;
using SuperFantasyKingdom;
using SuperFantasyKingdom.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SFKAccess.Screens.Game {
	/// <summary>
	/// The game's cards, wherever an overlay shows them (the army, a choice of recruits, relics,
	/// items, spells, buildings, resources, the hero's power-ups): one node per card, named by its
	/// title, with what the picture shows as its value (a unit's level, attack, health and shield;
	/// a resource's amount) and its text, or a unit's abilities, on Space. Enter clicks the card.
	/// </summary>
	internal static class Cards {
		/// <summary>What a card says: its name, what its picture shows, and its text.</summary>
		internal sealed class Text3 {
			public System.Func<string> Name, Value, Details;
			public System.Action Sheet; // Space: the game's own details window
		}

		/// <summary>Have the reader declare every card it meets this way.</summary>
		public static ViewReader Hook(ViewReader reader, GraphBuilder b) => reader
			.On<UICard>(card => {
				var text = Of(card);
				if (text != null) Add(b, card, text.Name, text.Value, text.Details, text.Sheet);
			});

		/// <summary>The words of any of the game's cards.</summary>
		internal static Text3 Of(UICard card) {
			switch (card) {
				case UICardUnit unit: return new Text3 { Name = () => Text(unit.title), Value = () => UnitStats(unit), Details = () => UnitDetails(unit), Sheet = unit.Details };
				case UICardRelic relic: return Titled(relic.title, relic.description);
				case UICardItem item: return Titled(item.title, item.description);
				case UICardSpell spell: return Titled(spell.title, spell.description);
				case UICardBuilding building: return Titled(building.title, building.description);
				case UICardHeroPowerUp power: return Titled(power.title, power.description);
				case UICardBoss boss: return new Text3 { Name = () => Text(boss.title) };
				case UICardResource resource: return new Text3 { Name = () => ResourceText(resource) };
			}
			// A kind not known here: everything it says.
			return new Text3 { Name = () => {
				var parts = new List<string>();
				foreach (var t in card.GetComponentsInChildren<TMP_Text>(false)) {
					string s = Text(t);
					if (s != null) parts.Add(s);
				}
				return parts.Count == 0 ? null : string.Join(", ", parts);
			} };
		}

		private static Text3 Titled(TMP_Text title, TMP_Text description) =>
			new Text3 { Name = () => Text(title), Details = () => Text(description) };

		private static string ResourceText(UICardResource card) {
			string amount = card.amount != null ? TextUtil.StripRichText(card.amount.text) : null;
			string what = card.icon != null ? Kingdom.ResourceIcons.Name(card.icon.sprite) : null;
			if (string.IsNullOrWhiteSpace(what)) return amount;
			return Loc.T("kingdom.buildsel.cost", new { amount, resource = what });
		}

		private static void Add(GraphBuilder b, Component card, System.Func<string> name, System.Func<string> value, System.Func<string> details, System.Action sheet) {
			if (!card.gameObject.activeInHierarchy) return;
			var button = card.GetComponentInChildren<Button>(false);
			Component target = button != null ? (Component)button : card;
			NodeVtable node = button != null
				? ControlNodes.Button(button, name)
				: UI.GraphNodes.Text(name);
			if (value != null) node = node.WithValue(value, live: false);
			if (details != null) node = node.WithText(name, details);
			node.OnSheet = sheet;
			b.AddItem(ControlNodes.Id(target), node);
		}

		// "level 2, attack 6, health 12, shield 16": the numbers around a unit's picture.
		private static string UnitStats(UICardUnit card) {
			var parts = new List<string>();
			Stat(parts, card, "Level", "tavern.unit.level", "level");
			Stat(parts, card, "Attack", "tavern.unit.attack", "value");
			Stat(parts, card, "Life", "tavern.unit.health", "value");
			Stat(parts, card, "Defense", "tavern.unit.shield", "value");
			return parts.Count == 0 ? null : string.Join(", ", parts);
		}

		private static void Stat(List<string> parts, UICardUnit card, string name, string key, string arg) {
			Transform place = null;
			foreach (var t in card.GetComponentsInChildren<Transform>(false))
				if (t.name == name) { place = t; break; }
			var text = place != null ? place.GetComponentInChildren<TMP_Text>(false) : null;
			string s = text != null ? TextUtil.StripRichText(text.text) : null;
			if (string.IsNullOrWhiteSpace(s)) return;
			parts.Add(arg == "level" ? Loc.T(key, new { level = s }) : Loc.T(key, new { value = s }));
		}

		// The card's own text, else the unit's fighting ability.
		private static string UnitDetails(UICardUnit card) {
			string own = Text(card.description);
			if (!string.IsNullOrWhiteSpace(own)) return own;
			var unit = card.m_Unit;
			if (unit == null) return null;
			try {
				var ability = unit.GetCombatAbility();
				return ability != null ? TextUtil.StripRichText(ability.GetDescription()) : null;
			} catch {
				return null;
			}
		}

		internal static string Text(TMP_Text text) {
			if (text == null || !text.gameObject.activeInHierarchy) return null;
			string s = TextUtil.StripRichText(text.text);
			return string.IsNullOrWhiteSpace(s) ? null : s;
		}
	}
}
