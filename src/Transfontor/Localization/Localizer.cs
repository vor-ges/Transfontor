using System.Globalization;

namespace Transfontor.Localization;

public static class Localizer
{
    public const string Fallback = "en";

    public static IReadOnlyList<Language> Languages { get; } =
    [
        new("en", "English"),
        new("ja", "日本語"),
        new("de", "Deutsch"),
        new("ko", "한국어"),
        new("zh-Hans", "简体中文"),
        new("zh-Hant", "繁體中文"),
        new("tr", "Türkçe")
    ];

    public static string Current { get; private set; } = Fallback;

    /// <summary>言語が切り替わった。UI スレッドで発火する。</summary>
    public static event Action? LanguageChanged;

    /// <summary>未対応・未指定 (null) の場合は OS の表示言語から選ぶ。</summary>
    public static void SetLanguage(string? code)
    {
        var resolved = Languages.Any(language => language.Code == code)
            ? code!
            : Detect(CultureInfo.CurrentUICulture);

        if (resolved == Current)
        {
            return;
        }

        Current = resolved;
        LanguageChanged?.Invoke();
    }

    public static string Detect(CultureInfo culture)
    {
        switch (culture.TwoLetterISOLanguageName)
        {
            case "ja": return "ja";
            case "de": return "de";
            case "ko": return "ko";
            case "tr": return "tr";
            case "zh":
                var name = culture.Name;
                var traditional = name.Contains("Hant", StringComparison.OrdinalIgnoreCase)
                    || name.EndsWith("-TW", StringComparison.OrdinalIgnoreCase)
                    || name.EndsWith("-HK", StringComparison.OrdinalIgnoreCase)
                    || name.EndsWith("-MO", StringComparison.OrdinalIgnoreCase);
                return traditional ? "zh-Hant" : "zh-Hans";
            default: return Fallback;
        }
    }

    /// <summary>現在の言語の文字列。なければ英語、それもなければキー自体を返す。</summary>
    public static string Get(string key) =>
        Lookup(Current, key) ?? Lookup(Fallback, key) ?? key;

    public static string Format(string key, params object[] args) =>
        string.Format(CultureInfo.CurrentCulture, Get(key), args);

    private static string? Lookup(string code, string key) =>
        Strings.Table.TryGetValue(code, out var table) && table.TryGetValue(key, out var value)
            ? value
            : null;
}
