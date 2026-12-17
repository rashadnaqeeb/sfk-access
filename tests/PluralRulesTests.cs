using System.Collections.Generic;
using SFKAccess.Localization;
using Xunit;

namespace SFKAccess.Tests {
	/// <summary>The plural form each language gives a count.</summary>
	public class PluralRulesTests {
		[Theory]
		[InlineData("en", 1, "one")] [InlineData("en", 0, "other")] [InlineData("en", 2, "other")] [InlineData("en", 21, "other")]
		[InlineData("de", 1, "one")] [InlineData("de", 5, "other")]
		[InlineData("es", 1, "one")] [InlineData("es-mx", 3, "other")]
		[InlineData("fr", 0, "one")] [InlineData("fr", 1, "one")] [InlineData("fr", 2, "other")]
		[InlineData("pt-br", 0, "one")] [InlineData("pt-br", 1, "one")] [InlineData("pt-br", 2, "other")]
		[InlineData("ru", 1, "one")] [InlineData("ru", 21, "one")] [InlineData("ru", 101, "one")] [InlineData("ru", 11, "many")]
		[InlineData("ru", 2, "few")] [InlineData("ru", 4, "few")] [InlineData("ru", 22, "few")] [InlineData("ru", 12, "many")]
		[InlineData("ru", 14, "many")] [InlineData("ru", 5, "many")] [InlineData("ru", 0, "many")] [InlineData("ru", 111, "many")]
		[InlineData("pl", 1, "one")] [InlineData("pl", 21, "many")] [InlineData("pl", 2, "few")] [InlineData("pl", 24, "few")]
		[InlineData("pl", 12, "many")] [InlineData("pl", 5, "many")] [InlineData("pl", 0, "many")] [InlineData("pl", 112, "many")]
		[InlineData("uk", 1, "one")] [InlineData("uk", 21, "one")] [InlineData("uk", 11, "many")] [InlineData("uk", 3, "few")]
		[InlineData("uk", 13, "many")] [InlineData("uk", 33, "few")] [InlineData("uk", 5, "many")] [InlineData("uk", 0, "many")]
		[InlineData("cs-cz", 1, "one")] [InlineData("cs-cz", 2, "few")] [InlineData("cs-cz", 4, "few")] [InlineData("cs-cz", 5, "other")]
		[InlineData("cs-cz", 0, "other")] [InlineData("cs-cz", 21, "other")] [InlineData("cs-cz", 22, "other")]
		[InlineData("it", 0, "other")] [InlineData("it", 1, "one")] [InlineData("it", 2, "other")]
		[InlineData("hu-hu", 1, "other")] [InlineData("hu-hu", 3, "other")] [InlineData("tr-tr", 1, "other")] [InlineData("tr-tr", 3, "other")]
		[InlineData("ja-jp", 1, "other")] [InlineData("ko-kr", 1, "other")] [InlineData("ko-kr", 5, "other")]
		[InlineData("pt-pt", 0, "other")] [InlineData("pt-pt", 1, "one")] [InlineData("zh-cn", 1, "other")] [InlineData("zh-tw", 5, "other")]
		[InlineData("xx", 1, "one")] [InlineData("xx", 2, "other")]
		public void Each_language_picks_by_its_own_rule(string language, int count, string category)
			=> Assert.Equal(category, PluralRules.Category(language, count));

		[Fact]
		public void Each_language_lists_the_forms_an_entry_holds() {
			Assert.Equal(new[] { "one", "other" }, PluralRules.Categories("en"));
			Assert.Equal(new[] { "one", "other" }, PluralRules.Categories("fr"));
			Assert.Equal(new[] { "one", "few", "many" }, PluralRules.Categories("ru"));
			Assert.Equal(new[] { "one", "few", "many" }, PluralRules.Categories("pl"));
			Assert.Equal(new[] { "one", "few", "many" }, PluralRules.Categories("uk"));
			Assert.Equal(new[] { "one", "few", "other" }, PluralRules.Categories("cs-cz"));
			Assert.Equal(new[] { "one", "other" }, PluralRules.Categories("it"));
			foreach (string language in new[] { "zh-cn", "zh-tw", "ja-jp", "ko-kr", "hu-hu", "tr-tr" })
				Assert.Equal(new[] { "other" }, PluralRules.Categories(language));
		}

		[Fact]
		public void A_form_the_entry_lacks_is_none() {
			var russian = new Dictionary<string, string> { ["one"] = "{count} месторождение", ["few"] = "{count} месторождения" };
			Assert.Equal("{count} месторождения", PluralRules.Pick(russian, "ru", 3));
			Assert.Null(PluralRules.Pick(russian, "ru", 5));
			Assert.Null(PluralRules.Pick(null, "en", 2));
		}
	}
}
