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
