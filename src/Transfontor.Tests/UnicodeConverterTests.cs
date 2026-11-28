using System.Globalization;
using Transfontor.Core;

namespace Transfontor.Tests;

public class UnicodeConverterTests
{
    [Theory]
    [InlineData("monospace", "ABC xyz", "𝙰𝙱𝙲 𝚡𝚢𝚣")]
    [InlineData("bold", "Hello", "𝐇𝐞𝐥𝐥𝐨")]
    [InlineData("small-capitals", "Hello 日本", "Hᴇʟʟᴏ 日本")]
    [InlineData("italic", "A-z", "𝐴-𝑧")]
    [InlineData("italic", "h", "\u210E")]
    [InlineData("script", "Bo", "\u212C\u2134")]
    [InlineData("fraktur", "CHIRZ", "\u212D\u210C\u2111\u211C\u2128")]
    [InlineData("double-struck", "CHNPQRZ", "\u2102\u210D\u2115\u2119\u211A\u211D\u2124")]
    public void ConvertsSupportedCharacters(string style, string input, string expected)
    {
        var converter = new UnicodeConverter();
        Assert.Equal(expected, converter.Convert(input, style));
    }

    [Theory]
    [InlineData("bold-italic", "Ab", "\U0001D468\U0001D483")]
    [InlineData("bold-fraktur", "Ab", "\U0001D56C\U0001D587")]
    [InlineData("sans-serif", "Ab1", "\U0001D5A0\U0001D5BB\U0001D7E3")]
    [InlineData("circled", "Aa1", "\u24B6\u24D0\u2460")]
    [InlineData("circled", "0", "\u24EA")]
    [InlineData("negative-circled", "Ab0", "\U0001F150\U0001F151\u24FF")]
    [InlineData("negative-circled", "9", "\u277E")]
    [InlineData("parenthesized", "Ab1", "\u249C\u249D\u2474")]
    [InlineData("squared", "Ab", "\U0001F130\U0001F131")]
    [InlineData("negative-squared", "Ab", "\U0001F170\U0001F171")]
    [InlineData("fullwidth", "Ab1!", "\uFF21\uFF42\uFF11\uFF01")]
    [InlineData("fullwidth", "a b", "\uFF41 \uFF42")]
    [InlineData("superscript", "Abc1", "\u1D2C\u1D47\u1D9C\u00B9")]
    [InlineData("superscript", "Cq", "\u1D9Cq")]
    [InlineData("subscript", "ae1", "\u2090\u2091\u2081")]
    [InlineData("subscript", "Ab", "\u2090b")]
    public void ConvertsNewStyles(string style, string input, string expected)
    {
        var converter = new UnicodeConverter();
        Assert.Equal(expected, converter.Convert(input, style));
    }

    [Fact]
    public void ChanceryAddsVariationSelectorAfterCapitals()
    {
        var converter = new UnicodeConverter();
        Assert.Equal("\U0001D49C\uFE00\U0001D4B7", converter.Convert("Ab", "chancery"));
    }

    [Fact]
    public void PreservesUnsupportedCharacters()
    {
        var converter = new UnicodeConverter();
        Assert.Equal("漢字 !", converter.Convert("漢字 !", "bold"));
    }

    [Fact]
    public void EveryStyleMapsEveryLetterToAnAssignedCharacter()
    {
        const string letters = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz";
        var converter = new UnicodeConverter();
        foreach (var font in new FontManager().Fonts)
        {
            foreach (var letter in letters)
            {
                var converted = converter.Convert(letter.ToString(), font.Id);
                var category = CharUnicodeInfo.GetUnicodeCategory(converted, 0);
                Assert.True(category != UnicodeCategory.OtherNotAssigned,
                    $"{font.Id}: '{letter}' -> unassigned");
            }
        }
    }
}
