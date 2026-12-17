using System.Collections.Generic;
using System.Linq;
using SFKAccess.Input;
using Xunit;

namespace SFKAccess.Tests {
	/// <summary>Which categories may share a key, and who gives way when a new default key is one the
	/// player has given to another action.</summary>
	public class KeyClashesTests {
		private static KeyClashes.ActionKeys Keys(string action, InputCategory category, bool changed, bool essential, params string[] chords)
			=> new KeyClashes.ActionKeys { Action = action, Category = category, Changed = changed, Essential = essential, Chords = chords.ToList() };

		private static string[] GiveWay(params KeyClashes.ActionKeys[] all)
			=> KeyClashes.GiveWay(all).Select(l => l.action + " " + l.chord).ToArray();

		[Theory]
		[InlineData(InputCategory.UI, InputCategory.UI, true)]
		[InlineData(InputCategory.Map, InputCategory.Map, true)]
		[InlineData(InputCategory.UI, InputCategory.Map, false)]
		[InlineData(InputCategory.Global, InputCategory.UI, true)]
		[InlineData(InputCategory.Global, InputCategory.Map, true)]
		public void CategoriesThatCanBothBeLiveClash(InputCategory a, InputCategory b, bool clash) {
			Assert.Equal(clash, KeyClashes.Clash(a, b));
			Assert.Equal(clash, KeyClashes.Clash(b, a));
		}

		[Fact]
		public void ANewDefaultGivesWayToThePlayersKey() {
			Assert.Equal(new[] { "new P" }, GiveWay(
				Keys("new", InputCategory.Map, false, false, "P"),
				Keys("mine", InputCategory.Map, true, false, "P")));
		}

		[Fact]
		public void OnlyTheSharedKeyIsLost() {
			var added = Keys("new", InputCategory.Map, false, false, "P", "F5");
			Assert.Equal(new[] { "new P" }, GiveWay(added, Keys("mine", InputCategory.Global, true, false, "P")));
			Assert.Equal(new[] { "F5" }, added.Chords);
		}

		[Fact]
		public void AnotherScopeAndTwoDefaultsAreLeftAlone() {
			Assert.Empty(GiveWay(
				Keys("map", InputCategory.Map, false, false, "Enter"),
				Keys("menu", InputCategory.UI, true, true, "Enter")));
			Assert.Empty(GiveWay(
				Keys("a", InputCategory.Map, false, false, "P"),
				Keys("b", InputCategory.Map, false, false, "P")));
		}

		[Fact]
		public void AFixedActionKeepsEveryKey() {
			var press = Keys("press", InputCategory.UI, false, false, "Enter", "NumpadEnter");
			press.Fixed = true;
			Assert.Equal(new[] { "mine Enter" }, GiveWay(press, Keys("mine", InputCategory.Global, true, false, "Enter")));
		}

		[Fact]
		public void AnEssentialActionKeepsItsLastKey() {
			Assert.Equal(new[] { "mine Escape" }, GiveWay(
				Keys("back", InputCategory.UI, false, true, "Escape"),
				Keys("mine", InputCategory.Global, true, false, "Escape")));
			Assert.Empty(GiveWay(
				Keys("back", InputCategory.UI, false, true, "Escape"),
				Keys("menu", InputCategory.Global, true, true, "Escape")));
		}
	}
}
