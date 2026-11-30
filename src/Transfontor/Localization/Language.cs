namespace Transfontor.Localization;

/// <param name="Code">言語コード (settings.json に保存する値)。</param>
/// <param name="NativeName">プルダウンに表示する、その言語自身での名前。</param>
public sealed record Language(string Code, string NativeName);
