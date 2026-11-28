namespace Transfontor.Core;

public sealed class FontManager
{
    public IReadOnlyList<FontDefinition> Fonts { get; } =
    [
        new("monospace", "Monospace"),
        new("double-struck", "Double-Struck"),
        new("bold", "Bold"),
        new("small-capitals", "Small Capitals"),
        new("script", "Script"),
        new("fraktur", "Fraktur"),
        new("sans-serif-bold", "Sans-Serif Bold"),
        new("sans-serif-bold-italic", "Sans-Serif Bold Italic"),
        new("sans-serif-italic", "Sans-Serif Italic"),
        new("italic", "Italic"),
        new("bold-script", "Bold Script")
    ];

    public FontDefinition? Find(string id) =>
        Fonts.FirstOrDefault(font => string.Equals(font.Id, id, StringComparison.Ordinal));
}
