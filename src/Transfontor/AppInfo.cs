namespace Transfontor;

public static class AppInfo
{
    /// <summary>配布元の GitHub リポジトリ ("owner/repo")。更新確認はここの最新リリースを見る。</summary>
    public const string Repository = "vor-ges/Transfontor";

    /// <summary>csproj の &lt;Version&gt; から埋め込まれたバージョン。表示・比較の基準はここだけ。</summary>
    public static Version Version { get; } =
        typeof(AppInfo).Assembly.GetName().Version ?? new Version(0, 0, 0, 0);

    /// <summary>"0.3.0" 形式。</summary>
    public static string VersionText => $"{Version.Major}.{Version.Minor}.{Math.Max(Version.Build, 0)}";
}
