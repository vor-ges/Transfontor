namespace Transfontor.Core;

/// <summary>メニュー第 1 階層の項目。Fonts が 1 つだけなら、サブメニューを作らず直接選べる。</summary>
public sealed record FontGroup(string Name, IReadOnlyList<FontDefinition> Fonts)
{
    /// <summary>グループ名を表示するときの見本スタイル (先頭のフォント)。</summary>
    public FontDefinition Preview => Fonts[0];

    public bool HasSubMenu => Fonts.Count > 1;
}
