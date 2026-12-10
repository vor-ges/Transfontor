using System.Net.Http;
using System.Reflection;
using System.Text.Json;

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

/// <summary>
/// GitHub Releases の最新版と比較するアップデート確認。
/// 自動ダウンロードや自動インストールは行わず、新しい版がある場合は
/// ダウンロード先（インストーラーの直接リンク、無ければ Release ページ）を返す。
/// </summary>
public static class UpdateChecker
{
    private const string LatestReleaseApiUrl =
        "https://api.github.com/repos/vor-ges/Transfontor/releases/latest";
    private const string ReleasesPageUrl =
        "https://github.com/vor-ges/Transfontor/releases";

    // 静的初期化子は宣言順に実行されるため、CurrentVersion を先に宣言し、
    // HttpClient は遅延生成にする（生成時に CurrentVersionText を読むため）
    public static Version CurrentVersion { get; } = Normalize(
        Assembly.GetExecutingAssembly().GetName().Version ?? new Version(0, 0, 0));

    public static string CurrentVersionText => CurrentVersion.ToString(3);

    private static readonly Lazy<HttpClient> HttpLazy = new(CreateHttpClient);

    private static HttpClient Http => HttpLazy.Value;

    private static HttpClient CreateHttpClient()
    {
        var http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd($"Transfontor/{CurrentVersionText}");
        http.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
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

            await using var stream = await response.Content
                .ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
            using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken)
                .ConfigureAwait(false);
            var root = document.RootElement;

            string tag = root.TryGetProperty("tag_name", out var tagElement)
                ? tagElement.GetString() ?? string.Empty
                : string.Empty;
            if (!TryParseVersion(tag, out var latest))
                return Failed();

            string downloadUrl = FindInstallerUrl(root) ?? GetString(root, "html_url") ?? ReleasesPageUrl;
            var status = latest > CurrentVersion
                ? UpdateCheckStatus.UpdateAvailable
                : UpdateCheckStatus.UpToDate;
            return new UpdateCheckResult(status, latest.ToString(3), downloadUrl);
        }
        catch (OperationCanceledException)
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

    private static string? FindInstallerUrl(JsonElement root)
    {
        if (!root.TryGetProperty("assets", out var assets) ||
            assets.ValueKind != JsonValueKind.Array)
            return null;

        foreach (var asset in assets.EnumerateArray())
        {
            string name = GetString(asset, "name") ?? string.Empty;
            if (name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                return GetString(asset, "browser_download_url");
        }
        return null;
    }

    private static string? GetString(JsonElement element, string propertyName) =>
        element.TryGetProperty(propertyName, out var value) &&
        value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    private static bool TryParseVersion(string tag, out Version version)
    {
        version = new Version(0, 0, 0);
        string text = tag.Trim();
        if (text.StartsWith('v') || text.StartsWith('V'))
            text = text[1..];
        // プレリリース表記（-beta 等）は比較対象から外す
        int dash = text.IndexOf('-');
        if (dash >= 0)
            text = text[..dash];
        if (!Version.TryParse(text, out var parsed))
            return false;
        version = Normalize(parsed);
        return true;
    }

    private static Version Normalize(Version version) =>
        new(version.Major, version.Minor, Math.Max(version.Build, 0));
}
