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
public sealed record TriggerDefinition(string Id, string Label, Modifier Modifiers, MouseButtons Button)
{
    public static IReadOnlyList<TriggerDefinition> All { get; } =
    [
        new("alt-right", "Alt + 右クリック", Modifier.Alt, MouseButtons.Right),
        new("ctrl-alt-right", "Ctrl + Alt + 右クリック", Modifier.Ctrl | Modifier.Alt, MouseButtons.Right),
        new("ctrl-shift-right", "Ctrl + Shift + 右クリック", Modifier.Ctrl | Modifier.Shift, MouseButtons.Right),
        new("alt-middle", "Alt + 中クリック", Modifier.Alt, MouseButtons.Middle),
        new("ctrl-middle", "Ctrl + 中クリック", Modifier.Ctrl, MouseButtons.Middle)
    ];

    public static TriggerDefinition Default => All[0];

    public static TriggerDefinition Find(string? id) =>
        All.FirstOrDefault(trigger => trigger.Id == id) ?? Default;
}
