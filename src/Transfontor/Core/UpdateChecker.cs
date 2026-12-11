using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Transfontor.Core;

public enum UpdateCheckStatus
{
    UpToDate,
    UpdateAvailable,
    Failed
}

public sealed record UpdateCheckResult(
    UpdateCheckStatus Status,
    string LatestVersion,
    string DownloadUrl
);

/// <summary>GitHub の最新リリースを解析した結果。テスト対象はこの解析。</summary>
public sealed record UpdateInfo(
    Version Version,
    string PageUrl,
    string? InstallerUrl,
    string? InstallerName,
    string? InstallerSha256)
{
    /// <summary>"0.4.0" 形式。</summary>
    public string VersionText => $"{Version.Major}.{Version.Minor}.{Version.Build}";
}

/// <summary>
/// GitHub Releases の最新版と比較するアップデート確認（統一版）。
/// 自動ダウンロードや自動インストールは行わず、新しい版がある場合は
/// ダウンロード先（検証済みのインストーラー直接リンク、無ければ Release ページ）を返す。
/// 資産の選別は厳密に行う: Transfontor で始まる .exe で、自リポジトリの
/// releases/download 配下の URL だけを受け付け、Setup を含むものを優先する。
/// バージョンの基準は AppInfo だけ（表示・比較とも）。
/// </summary>
public static partial class UpdateChecker
{
    private static string LatestReleaseApiUrl =>
        $"https://api.github.com/repos/{AppInfo.Repository}/releases/latest";

    private static string ReleasesPageUrl =>
        $"https://github.com/{AppInfo.Repository}/releases";

    public static string CurrentVersionText => AppInfo.VersionText;

    // Transfontor で始まる .exe だけをインストーラー候補にする
    // (ファイル名をそのままパスに使う将来の用途に備え、文字種も絞る)。
    [GeneratedRegex(@"^Transfontor[A-Za-z0-9._\-]*\.exe$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex InstallerNamePattern();

    [GeneratedRegex(@"^[0-9a-fA-F]{64}$")]
    private static partial Regex Sha256Pattern();

    // HttpClient は遅延生成にする。静的初期化の順序に依存しないため
    // (生成時に AppInfo.VersionText を読む)。
    private static readonly Lazy<HttpClient> HttpLazy = new(CreateHttpClient);

    private static HttpClient Http => HttpLazy.Value;

    private static HttpClient CreateHttpClient()
    {
        var http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        http.DefaultRequestHeaders.UserAgent.Add(
            new ProductInfoHeaderValue("Transfontor", AppInfo.VersionText));
        http.DefaultRequestHeaders.Accept.Add(
            new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        return http;
    }

    public static async Task<UpdateCheckResult> CheckAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await Http.GetAsync(LatestReleaseApiUrl, cancellationToken)
                .ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
                return Failed();

            var json = await response.Content
                .ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            var info = ParseRelease(json);

            var status = IsNewer(info.Version, AppInfo.Version)
                ? UpdateCheckStatus.UpdateAvailable
                : UpdateCheckStatus.UpToDate;
            return new UpdateCheckResult(
                status, info.VersionText, info.InstallerUrl ?? info.PageUrl);
        }
        // 自分でキャンセルしたときだけ投げ直す。HttpClient のタイムアウトも
        // TaskCanceledException (OperationCanceledException の派生) で来るため、
        // トークン未キャンセルのものは失敗として扱わないと、遅い回線では
        // 失敗表示が出ずにボタンだけ戻る。
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch
        {
            return Failed();
        }
    }

    private static UpdateCheckResult Failed() =>
        new(UpdateCheckStatus.Failed, CurrentVersionText, ReleasesPageUrl);

    public static UpdateInfo ParseRelease(string json, string repository = AppInfo.Repository)
    {
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        var tag = root.GetProperty("tag_name").GetString()
            ?? throw new InvalidDataException("tag_name is missing");
        var version = ParseVersion(tag);

        var releasesPage = $"https://github.com/{repository}/releases";
        var page = root.TryGetProperty("html_url", out var html) ? html.GetString() : null;
        // 自リポジトリ配下のページだけを受け付ける (他リポジトリのページも一覧に落とす)。
        if (page is null || !page.StartsWith($"https://github.com/{repository}/", StringComparison.OrdinalIgnoreCase))
        {
            page = releasesPage;
        }

        // 自分のリポジトリのリリース資産だけを受け付ける。
        var downloadPrefix = $"https://github.com/{repository}/releases/download/";
        var candidates = new List<(string Name, string Url, string? Sha256)>();
        if (root.TryGetProperty("assets", out var assets) && assets.ValueKind == JsonValueKind.Array)
        {
            foreach (var asset in assets.EnumerateArray())
            {
                var name = asset.TryGetProperty("name", out var n) ? n.GetString() : null;
                var url = asset.TryGetProperty("browser_download_url", out var u) ? u.GetString() : null;
                if (name is null || url is null
                    || !InstallerNamePattern().IsMatch(name)
                    || !url.StartsWith(downloadPrefix, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                candidates.Add((name, url, ParseDigest(asset)));
            }
        }

        // "Setup" を含むものを優先 (単体 exe よりインストーラーを選ぶ)。
        var ordered = candidates
            .OrderByDescending(candidate => candidate.Name.Contains("Setup", StringComparison.OrdinalIgnoreCase))
            .ToList();
        if (ordered.Count == 0)
        {
            return new UpdateInfo(version, page, null, null, null);
        }

        var best = ordered[0];
        return new UpdateInfo(version, page, best.Url, best.Name, best.Sha256);
    }

    /// <summary>
    /// GitHub が資産に付ける "sha256:&lt;hex&gt;" 形式のダイジェスト。無ければ null。
    /// 現行のブラウザで開く方式では検証には使わず、解析結果として保持するだけ
    /// (アプリ内ダウンロードに移行する場合の検証材料)。
    /// </summary>
    private static string? ParseDigest(JsonElement asset)
    {
        if (!asset.TryGetProperty("digest", out var digest) || digest.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        var text = digest.GetString();
        const string prefix = "sha256:";
        if (text is null || !text.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var hex = text[prefix.Length..];
        return Sha256Pattern().IsMatch(hex) ? hex : null;
    }

    /// <summary>"v0.4.0" / "0.4.0-beta.1" などのタグを Version にする。</summary>
    public static Version ParseVersion(string tag)
    {
        var text = tag.Trim().TrimStart('v', 'V');
        var end = text.IndexOfAny(['-', '+']);
        if (end >= 0)
        {
            text = text[..end];
        }

        if (!Version.TryParse(text, out var version))
        {
            throw new FormatException($"Unrecognized version tag: {tag}");
        }
        return Normalize(version);
    }

    public static bool IsNewer(Version latest, Version current) =>
        Normalize(latest) > Normalize(current);

    // 0.3.0 と 0.3.0.0 を同じ版として比較するため、未指定の桁を 0 にそろえる。
    private static Version Normalize(Version version) =>
        new(version.Major, version.Minor, Math.Max(version.Build, 0), Math.Max(version.Revision, 0));
}
