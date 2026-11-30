using Transfontor.Localization;

namespace Transfontor.Input;

[Flags]
public enum Modifier
{
    None = 0,
    Ctrl = 1,
    Alt = 2,
    Shift = 4
}

/// <summary>メニューを呼び出すマウス操作の定義。</summary>
public sealed record TriggerDefinition(string Id, Modifier Modifiers, MouseButtons Button)
{
    public static IReadOnlyList<TriggerDefinition> All { get; } =
    [
        new("alt-right", Modifier.Alt, MouseButtons.Right),
        new("ctrl-alt-right", Modifier.Ctrl | Modifier.Alt, MouseButtons.Right),
        new("ctrl-shift-right", Modifier.Ctrl | Modifier.Shift, MouseButtons.Right),
        new("alt-middle", Modifier.Alt, MouseButtons.Middle),
        new("ctrl-middle", Modifier.Ctrl, MouseButtons.Middle)
    ];

    /// <summary>現在の表示言語での名前。</summary>
    public string Label => Localizer.Get($"trigger.{Id}");

    public static TriggerDefinition Default => All[0];

    public static TriggerDefinition Find(string? id) =>
        All.FirstOrDefault(trigger => trigger.Id == id) ?? Default;
}
