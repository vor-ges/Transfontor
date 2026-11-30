using System.Globalization;
using Transfontor.Input;
using Transfontor.Localization;

namespace Transfontor.Tests;

public class LocalizerTests
{
    [Fact]
    public void SupportsTheSevenRequestedLanguages()
    {
        Assert.Equal(
            ["en", "ja", "de", "ko", "zh-Hans", "zh-Hant", "tr"],
            Localizer.Languages.Select(language => language.Code));
    }

    [Fact]
    public void EveryLanguageDefinesEveryEnglishKey()
    {
        var english = Strings.Table["en"].Keys.ToHashSet();
        foreach (var language in Localizer.Languages)
        {
            Assert.True(Strings.Table.ContainsKey(language.Code), $"missing table: {language.Code}");
            var missing = english.Except(Strings.Table[language.Code].Keys).ToList();
            Assert.True(missing.Count == 0, $"{language.Code} is missing: {string.Join(", ", missing)}");
        }
    }

    [Fact]
    public void EveryTriggerHasATranslationInEveryLanguage()
    {
        foreach (var language in Localizer.Languages)
        {
            foreach (var trigger in TriggerDefinition.All)
            {
                Assert.True(
                    Strings.Table[language.Code].ContainsKey($"trigger.{trigger.Id}"),
                    $"{language.Code}: trigger.{trigger.Id}");
            }
        }
    }

    [Theory]
    [InlineData("en-US", "en")]
    [InlineData("fr-FR", "en")]
    [InlineData("ja-JP", "ja")]
    [InlineData("de-AT", "de")]
    [InlineData("ko-KR", "ko")]
    [InlineData("tr-TR", "tr")]
    [InlineData("zh-CN", "zh-Hans")]
    [InlineData("zh-Hans", "zh-Hans")]
    [InlineData("zh-SG", "zh-Hans")]
    [InlineData("zh-TW", "zh-Hant")]
    [InlineData("zh-HK", "zh-Hant")]
    [InlineData("zh-Hant", "zh-Hant")]
    public void DetectsLanguageFromCulture(string culture, string expected)
    {
        Assert.Equal(expected, Localizer.Detect(new CultureInfo(culture)));
    }

    [Fact]
    public void SwitchingLanguageChangesTextAndRaisesEvent()
    {
        var raised = 0;
        void Handler() => raised++;
        Localizer.LanguageChanged += Handler;
        try
        {
            Localizer.SetLanguage("de");
            Assert.Equal("Sprache", Localizer.Get("settings.language"));
            Localizer.SetLanguage("ja");
            Assert.Equal("言語", Localizer.Get("settings.language"));
            Assert.Equal(2, raised);
        }
        finally
        {
            Localizer.LanguageChanged -= Handler;
            Localizer.SetLanguage("en");
        }
    }

    [Fact]
    public void UnknownKeyFallsBackToTheKeyItself()
    {
        Assert.Equal("no.such.key", Localizer.Get("no.such.key"));
    }
}
