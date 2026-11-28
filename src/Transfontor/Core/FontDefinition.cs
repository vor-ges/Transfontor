namespace Transfontor.Core;

/// <param name="Id">変換スタイルの ID。</param>
/// <param name="Name">メニューに表示する名前 (グループ内ではグループ名を除いた名前)。</param>
/// <param name="Group">所属グループ名。null ならグループなしでメニュー直下に出す。</param>
public sealed record FontDefinition(string Id, string Name, string? Group = null);
