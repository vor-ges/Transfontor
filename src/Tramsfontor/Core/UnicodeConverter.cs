using System.Text;

namespace Tramsfontor.Core;

public sealed class UnicodeConverter
{
    // Unicode の数学英数字記号ブロックには「穴」(未割り当て) があり、
    // 該当文字は BMP 側 (Letterlike Symbols など) に別コードで存在する。
    private static readonly IReadOnlyDictionary<string, int[]> Styles =
        new Dictionary<string, int[]>(StringComparer.Ordinal)
        {
            ["monospace"] = Build(0x1D670),
            ["double-struck"] = Build(0x1D538,
                ('C', 0x2102), ('H', 0x210D), ('N', 0x2115), ('P', 0x2119),
                ('Q', 0x211A), ('R', 0x211D), ('Z', 0x2124)),
            ["bold"] = Build(0x1D400),
            ["script"] = Build(0x1D49C,
                ('B', 0x212C), ('E', 0x2130), ('F', 0x2131), ('H', 0x210B),
                ('I', 0x2110), ('L', 0x2112), ('M', 0x2133), ('R', 0x211B),
                ('e', 0x212F), ('g', 0x210A), ('o', 0x2134)),
            ["fraktur"] = Build(0x1D504,
                ('C', 0x212D), ('H', 0x210C), ('I', 0x2111), ('R', 0x211C), ('Z', 0x2128)),
            ["sans-serif-bold"] = Build(0x1D5D4),
            ["sans-serif-bold-italic"] = Build(0x1D63C),
            ["sans-serif-italic"] = Build(0x1D608),
            ["italic"] = Build(0x1D434, ('h', 0x210E)),
            ["bold-script"] = Build(0x1D4D0)
        };

    private static readonly IReadOnlyDictionary<char, char> SmallCapitals =
        new Dictionary<char, char>
        {
            ['A'] = 'ᴀ', ['B'] = 'ʙ', ['C'] = 'ᴄ', ['D'] = 'ᴅ',
            ['E'] = 'ᴇ', ['F'] = 'ꜰ', ['G'] = 'ɢ', ['H'] = 'ʜ',
            ['I'] = 'ɪ', ['J'] = 'ᴊ', ['K'] = 'ᴋ', ['L'] = 'ʟ',
            ['M'] = 'ᴍ', ['N'] = 'ɴ', ['O'] = 'ᴏ', ['P'] = 'ᴘ',
            ['Q'] = 'ǫ', ['R'] = 'ʀ', ['S'] = 'ꜱ', ['T'] = 'ᴛ',
            ['U'] = 'ᴜ', ['V'] = 'ᴠ', ['W'] = 'ᴡ', ['X'] = 'x',
            ['Y'] = 'ʏ', ['Z'] = 'ᴢ'
        };

    private static readonly IReadOnlyDictionary<string, int> DigitStarts =
        new Dictionary<string, int>(StringComparer.Ordinal)
        {
            ["monospace"] = 0x1D7F6,
            ["double-struck"] = 0x1D7D8,
            ["bold"] = 0x1D7CE,
            ["sans-serif-bold"] = 0x1D7EC
        };

    public string Convert(string text, string styleId)
    {
        ArgumentNullException.ThrowIfNull(text);

        if (styleId == "small-capitals")
        {
            return string.Concat(text.Select(character =>
                char.IsAsciiLetterLower(character)
                    ? SmallCapitals[char.ToUpperInvariant(character)]
                    : character));
        }

        if (!Styles.TryGetValue(styleId, out var style))
        {
            throw new ArgumentException($"Unknown font style: {styleId}", nameof(styleId));
        }

        var result = new StringBuilder(text.Length);
        foreach (var rune in text.EnumerateRunes())
        {
            if (rune.Value is >= 'A' and <= 'Z')
            {
                result.Append(char.ConvertFromUtf32(style[rune.Value - 'A']));
            }
            else if (rune.Value is >= 'a' and <= 'z')
            {
                result.Append(char.ConvertFromUtf32(style[26 + rune.Value - 'a']));
            }
            else if (rune.Value is >= '0' and <= '9'
                && DigitStarts.TryGetValue(styleId, out var digitStart))
            {
                result.Append(char.ConvertFromUtf32(digitStart + rune.Value - '0'));
            }
            else
            {
                result.Append(rune.ToString());
            }
        }
        return result.ToString();
    }

    private static int[] Build(int start, params (char Letter, int CodePoint)[] overrides)
    {
        var map = new int[52];
        for (var index = 0; index < map.Length; index++)
        {
            map[index] = start + index;
        }

        foreach (var (letter, codePoint) in overrides)
        {
            var index = letter is >= 'A' and <= 'Z' ? letter - 'A' : 26 + letter - 'a';
            map[index] = codePoint;
        }
        return map;
    }
}
