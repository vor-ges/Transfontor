using System.Text.Json;

namespace Transfontor.Configuration;

public sealed class AppSettings
{
    public string TriggerId { get; set; } = "alt-right";

    /// <summary>表示言語のコード。null なら OS の表示言語に合わせる。</summary>
    public string? Language { get; set; }
}

public sealed class SettingsManager
{
    private static readonly string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "Transfontor",
        "settings.json");

    public AppSettings Load()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath)) ?? new AppSettings();
            }
        }
        catch
        {
            // 壊れた設定は無視して既定値で起動する。
        }
        return new AppSettings();
    }

    public void Save(AppSettings settings)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch
        {
            // 保存失敗は致命的ではない。
        }
    }
}
