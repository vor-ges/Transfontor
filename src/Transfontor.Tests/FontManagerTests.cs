using Transfontor.Core;

namespace Transfontor.Tests;

public class FontManagerTests
{
    [Fact]
    public void FontIdsAreUnique()
    {
        var ids = new FontManager().Fonts.Select(font => font.Id).ToList();
        Assert.Equal(ids.Count, ids.Distinct().Count());
    }

    [Fact]
    public void EveryFontIsInExactlyOneGroup()
    {
        var manager = new FontManager();
        var grouped = manager.Groups.SelectMany(group => group.Fonts).Select(font => font.Id).ToList();
        Assert.Equal(manager.Fonts.Count, grouped.Count);
        Assert.Equal(manager.Fonts.Select(font => font.Id).Order(), grouped.Order());
    }

    [Fact]
    public void GroupsPreserveMenuOrderAndMembers()
    {
        var groups = new FontManager().Groups;
        var sans = Assert.Single(groups, group => group.Name == "Sans-Serif");
        Assert.True(sans.HasSubMenu);
        Assert.Equal(
            ["sans-serif", "sans-serif-bold", "sans-serif-italic", "sans-serif-bold-italic"],
            sans.Fonts.Select(font => font.Id));

        var monospace = Assert.Single(groups, group => group.Name == "Monospace");
        Assert.False(monospace.HasSubMenu);
    }

    [Fact]
    public void EveryFontIdHasAConverterStyle()
    {
        var converter = new UnicodeConverter();
        foreach (var font in new FontManager().Fonts)
        {
            converter.Convert("Abc", font.Id); // 未定義 ID なら ArgumentException
        }
    }
}
