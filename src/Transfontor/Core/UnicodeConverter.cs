using System.Text;

namespace Transfontor.Core;

public sealed class UnicodeConverter
{
    private const int NoDigits = -1;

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

    // 上付き: 大文字が存在しない文字 (C F Q S X Y Z) は小文字の上付きで代用する。Q/q は該当文字なし。
    private static readonly IReadOnlyDictionary<int, int> Superscript = new Dictionary<int, int>
    {
        ['a'] = 0x1D43, ['b'] = 0x1D47, ['c'] = 0x1D9C, ['d'] = 0x1D48, ['e'] = 0x1D49,
        ['f'] = 0x1DA0, ['g'] = 0x1D4D, ['h'] = 0x02B0, ['i'] = 0x2071, ['j'] = 0x02B2,
        ['k'] = 0x1D4F, ['l'] = 0x02E1, ['m'] = 0x1D50, ['n'] = 0x207F, ['o'] = 0x1D52,
        ['p'] = 0x1D56, ['r'] = 0x02B3, ['s'] = 0x02E2, ['t'] = 0x1D57, ['u'] = 0x1D58,
        ['v'] = 0x1D5B, ['w'] = 0x02B7, ['x'] = 0x02E3, ['y'] = 0x02B8, ['z'] = 0x1DBB,
        ['A'] = 0x1D2C, ['B'] = 0x1D2E, ['D'] = 0x1D30, ['E'] = 0x1D31, ['G'] = 0x1D33,
        ['H'] = 0x1D34, ['I'] = 0x1D35, ['J'] = 0x1D36, ['K'] = 0x1D37, ['L'] = 0x1D38,
        ['M'] = 0x1D39, ['N'] = 0x1D3A, ['O'] = 0x1D3C, ['P'] = 0x1D3E, ['R'] = 0x1D3F,
        ['T'] = 0x1D40, ['U'] = 0x1D41, ['V'] = 0x2C7D, ['W'] = 0x1D42,
        ['0'] = 0x2070, ['1'] = 0x00B9, ['2'] = 0x00B2, ['3'] = 0x00B3, ['4'] = 0x2074,
        ['5'] = 0x2075, ['6'] = 0x2076, ['7'] = 0x2077, ['8'] = 0x2078, ['9'] = 0x2079,
        ['+'] = 0x207A, ['-'] = 0x207B, ['='] = 0x207C, ['('] = 0x207D, [')'] = 0x207E
    };

    // 下付き: Unicode に存在する文字だけ (a e h i j k l m n o p r s t u v x)。
    // b c d f g q w y z は該当文字がないため、そのまま残す。
    private static readonly IReadOnlyDictionary<int, int> Subscript = new Dictionary<int, int>
    {
        ['a'] = 0x2090, ['e'] = 0x2091, ['o'] = 0x2092, ['x'] = 0x2093, ['h'] = 0x2095,
        ['k'] = 0x2096, ['l'] = 0x2097, ['m'] = 0x2098, ['n'] = 0x2099, ['p'] = 0x209A,
        ['s'] = 0x209B, ['t'] = 0x209C, ['i'] = 0x1D62, ['r'] = 0x1D63, ['u'] = 0x1D64,
        ['v'] = 0x1D65, ['j'] = 0x2C7C,
        ['0'] = 0x2080, ['1'] = 0x2081, ['2'] = 0x2082, ['3'] = 0x2083, ['4'] = 0x2084,
        ['5'] = 0x2085, ['6'] = 0x2086, ['7'] = 0x2087, ['8'] = 0x2088, ['9'] = 0x2089,
        ['+'] = 0x208A, ['-'] = 0x208B, ['='] = 0x208C, ['('] = 0x208D, [')'] = 0x208E
    };

    // 静的フィールドは記述順に初期化されるため、上の表より後ろに置くこと。
    // 各スタイルは「コードポイント → 変換後の文字列 (null なら変換せずそのまま)」の関数で表す。
    private static readonly IReadOnlyDictionary<string, Func<int, string?>> Mappers = CreateMappers();

    public string Convert(string text, string styleId)
    {
        ArgumentNullException.ThrowIfNull(text);

        if (!Mappers.TryGetValue(styleId, out var mapper))
        {
            throw new ArgumentException($"Unknown font style: {styleId}", nameof(styleId));
        }

        var result = new StringBuilder(text.Length);
        foreach (var rune in text.EnumerateRunes())
        {
            result.Append(mapper(rune.Value) ?? rune.ToString());
        }
        return result.ToString();
    }

    private static IReadOnlyDictionary<string, Func<int, string?>> CreateMappers()
    {
        // Unicode の数学英数字記号ブロックには「穴」(未割り当て) があり、
        // 該当文字は BMP 側 (Letterlike Symbols など) に別コードで存在する。
        var script = MathAlphabet(0x1D49C, NoDigits,
            ('B', 0x212C), ('E', 0x2130), ('F', 0x2131), ('H', 0x210B),
            ('I', 0x2110), ('L', 0x2112), ('M', 0x2133), ('R', 0x211B),
            ('e', 0x212F), ('g', 0x210A), ('o', 0x2134));

        return new Dictionary<string, Func<int, string?>>(StringComparer.Ordinal)
        {
            // 数学英数字
            ["bold"] = MathAlphabet(0x1D400, 0x1D7CE),
            ["italic"] = MathAlphabet(0x1D434, NoDigits, ('h', 0x210E)),
            ["bold-italic"] = MathAlphabet(0x1D468, NoDigits),
            ["sans-serif"] = MathAlphabet(0x1D5A0, 0x1D7E2),
            ["sans-serif-bold"] = MathAlphabet(0x1D5D4, 0x1D7EC),
            ["sans-serif-italic"] = MathAlphabet(0x1D608, NoDigits),
            ["sans-serif-bold-italic"] = MathAlphabet(0x1D63C, NoDigits),
            ["script"] = script,
            ["bold-script"] = MathAlphabet(0x1D4D0, NoDigits),
            // Chancery は Unicode に専用文字がなく、筆記体の大文字に異体字セレクタ (U+FE00)を付けて表す。
            // 対応していないフォント/アプリでは Script と同じ見た目になる。
            ["chancery"] = code =>
            {
                var mapped = script(code);
                return mapped is not null && IsUpper(code) ? mapped + "\uFE00" : mapped;
            },
            ["fraktur"] = MathAlphabet(0x1D504, NoDigits,
                ('C', 0x212D), ('H', 0x210C), ('I', 0x2111), ('R', 0x211C), ('Z', 0x2128)),
            ["bold-fraktur"] = MathAlphabet(0x1D56C, NoDigits),
            ["monospace"] = MathAlphabet(0x1D670, 0x1D7F6),
            ["double-struck"] = MathAlphabet(0x1D538, 0x1D7D8,
                ('C', 0x2102), ('H', 0x210D), ('N', 0x2115), ('P', 0x2119),
                ('Q', 0x211A), ('R', 0x211D), ('Z', 0x2124)),

            // 囲み文字 (大文字・小文字を同じ文字で表すものは CaseInsensitive)
            ["circled"] = code =>
                IsUpper(code) ? Cp(0x24B6 + code - 'A')
                : IsLower(code) ? Cp(0x24D0 + code - 'a')
                : code == '0' ? Cp(0x24EA)
                : IsDigit(code) ? Cp(0x2460 + code - '1')
                : null,
            ["negative-circled"] = CaseInsensitive(0x1F150,
                code => code == '0' ? Cp(0x24FF) : IsDigit(code) ? Cp(0x2776 + code - '1') : null),
            ["parenthesized"] = CaseInsensitive(0x249C,
                code => code is >= '1' and <= '9' ? Cp(0x2474 + code - '1') : null),
            ["squared"] = CaseInsensitive(0x1F130, null),
            ["negative-squared"] = CaseInsensitive(0x1F170, null),

            // その他
            ["fullwidth"] = code => code is >= 0x21 and <= 0x7E ? Cp(code + 0xFEE0) : null,
            ["small-capitals"] = code => IsLower(code) ? SmallCapitals[char.ToUpperInvariant((char)code)].ToString() : null,
            ["superscript"] = FromTable(Superscript),
            ["subscript"] = FromTable(Subscript)
        };
    }

    private static bool IsUpper(int code) => code is >= 'A' and <= 'Z';
    private static bool IsLower(int code) => code is >= 'a' and <= 'z';
    private static bool IsDigit(int code) => code is >= '0' and <= '9';
    private static string Cp(int codePoint) => char.ConvertFromUtf32(codePoint);

    private static Func<int, string?> MathAlphabet(int start, int digitStart, params (char Letter, int CodePoint)[] overrides)
    {
        var table = new int[52];
        for (var index = 0; index < table.Length; index++)
        {
            table[index] = start + index;
        }
        foreach (var (letter, codePoint) in overrides)
        {
            table[letter is >= 'A' and <= 'Z' ? letter - 'A' : 26 + letter - 'a'] = codePoint;
        }

        return code =>
            IsUpper(code) ? Cp(table[code - 'A'])
            : IsLower(code) ? Cp(table[26 + code - 'a'])
            : digitStart >= 0 && IsDigit(code) ? Cp(digitStart + code - '0')
            : null;
    }

    /// <summary>大文字・小文字とも同じ 26 文字の連続領域に変換する。</summary>
    private static Func<int, string?> CaseInsensitive(int start, Func<int, string?>? digits) =>
        code => IsUpper(code) || IsLower(code)
            ? Cp(start + char.ToUpperInvariant((char)code) - 'A')
            : digits?.Invoke(code);

    /// <summary>表引き。大文字の項目がなければ小文字の項目で代用する。</summary>
    private static Func<int, string?> FromTable(IReadOnlyDictionary<int, int> table) =>
        code =>
        {
            if (table.TryGetValue(code, out var mapped))
            {
                return Cp(mapped);
            }
            return IsUpper(code) && table.TryGetValue(code + 32, out mapped) ? Cp(mapped) : null;
        };
}
