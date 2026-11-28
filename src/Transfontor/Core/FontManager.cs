namespace Transfontor.Core;

public sealed class FontManager
{
    // 並び順がそのままメニューの並び順になる。Group が同じものは連続して書くこと。
    public IReadOnlyList<FontDefinition> Fonts { get; } =
    [
        new("bold", "Bold", "Serif"),
        new("italic", "Italic", "Serif"),
        new("bold-italic", "Bold Italic", "Serif"),

        new("sans-serif", "Regular", "Sans-Serif"),
        new("sans-serif-bold", "Bold", "Sans-Serif"),
        new("sans-serif-italic", "Italic", "Sans-Serif"),
        new("sans-serif-bold-italic", "Bold Italic", "Sans-Serif"),

        new("script", "Regular", "Script"),
        new("bold-script", "Bold", "Script"),
        new("chancery", "Chancery", "Script"),

        new("fraktur", "Regular", "Fraktur"),
        new("bold-fraktur", "Bold", "Fraktur"),

        new("monospace", "Monospace"),
        new("double-struck", "Double-Struck"),

        new("circled", "Regular", "Circled"),
        new("negative-circled", "Negative", "Circled"),

        new("squared", "Regular", "Squared"),
        new("negative-squared", "Negative", "Squared"),

        new("parenthesized", "Parenthesized"),
        new("small-capitals", "Small Capitals"),
        new("fullwidth", "Fullwidth"),

        new("superscript", "Superscript", "Super/Sub"),
        new("subscript", "Subscript", "Super/Sub")
    ];

    public IReadOnlyList<FontGroup> Groups { get; }

    public FontManager()
    {
        Groups = BuildGroups(Fonts);
    }

    public FontDefinition? Find(string id) =>
        Fonts.FirstOrDefault(font => string.Equals(font.Id, id, StringComparison.Ordinal));

    private static List<FontGroup> BuildGroups(IReadOnlyList<FontDefinition> fonts)
    {
        var groups = new List<FontGroup>();
        foreach (var font in fonts)
        {
            if (font.Group is null)
            {
                groups.Add(new FontGroup(font.Name, [font]));
                continue;
            }

            var index = groups.FindIndex(group => group.Name == font.Group);
            if (index < 0)
            {
                groups.Add(new FontGroup(font.Group, [font]));
            }
            else
            {
                groups[index] = groups[index] with { Fonts = [.. groups[index].Fonts, font] };
            }
        }
        return groups;
    }
}
