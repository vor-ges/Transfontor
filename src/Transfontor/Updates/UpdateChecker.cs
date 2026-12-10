using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Transfontor.Updates;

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

public static partial class UpdateChecker
{
    private static readonly HttpClient Http = CreateClient();

    // Transfontor で始まる .exe だけをインストーラー候補にする (ファイル名をそのままパスに使うため、文字種も絞る)。
    [GeneratedRegex(@"^Transfontor[A-Za-z0-9._\-]*\.exe$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex InstallerNamePattern();

    [GeneratedRegex(@"^[0-9a-fA-F]{64}$")]
    private static partial Regex Sha256Pattern();

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("Transfontor", AppInfo.VersionText));
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        return client;
    }

    /// <summary>GitHub の最新リリース (プレリリース・下書きを除く) を取得する。</summary>
    public static async Task<UpdateInfo> GetLatestAsync(CancellationToken cancellationToken = default)
    {
        var url = $"https://api.github.com/repos/{AppInfo.Repository}/releases/latest";
        using var response = await Http.GetAsync(url, cancellationToken);
        response.EnsureSuccessStatusCode();
        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        return ParseRelease(json);
    }

    public static UpdateInfo ParseRelease(string json, string repository = AppInfo.Repository)
    {
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        var tag = root.GetProperty("tag_name").GetString()
            ?? throw new InvalidDataException("tag_name is missing");
        var version = ParseVersion(tag);

        var releasesPage = $"https://github.com/{repository}/releases";
        var page = root.TryGetProperty("html_url", out var html) ? html.GetString() : null;
        if (page is null || !page.StartsWith("https://github.com/", StringComparison.OrdinalIgnoreCase))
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

    /// <summary>GitHub が資産に付ける "sha256:&lt;hex&gt;" 形式のダイジェスト。無ければ null。</summary>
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

    /// <summary>
    /// インストーラーを一時フォルダにダウンロードし、ダイジェストがあれば SHA-256 を検証して、パスを返す。
    /// 検証に失敗したらファイルを削除して例外を投げる。
    /// </summary>
    public static async Task<string> DownloadInstallerAsync(
        UpdateInfo update, IProgress<int>? progress, CancellationToken cancellationToken)
    {
        if (update.InstallerUrl is null || update.InstallerName is null)
        {
            throw new InvalidOperationException("The release has no installer asset.");
        }

        var directory = Path.Combine(Path.GetTempPath(), "Transfontor-Update");
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, update.InstallerName);

        try
        {
            using var response = await Http.GetAsync(
                update.InstallerUrl, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            response.EnsureSuccessStatusCode();
            var total = response.Content.Headers.ContentLength;

            await using (var source = await response.Content.ReadAsStreamAsync(cancellationToken))
            await using (var target = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                var buffer = new byte[81920];
                long received = 0;
                var lastPercent = -1;
                int read;
                while ((read = await source.ReadAsync(buffer, cancellationToken)) > 0)
                {
                    await target.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
                    received += read;
                    if (total is > 0)
                    {
                        var percent = (int)(received * 100 / total.Value);
                        if (percent != lastPercent)
                        {
                            lastPercent = percent;
                            progress?.Report(percent);
                        }
                    }
                }
            }

            if (update.InstallerSha256 is not null)
            {
                string actual;
                await using (var stream = File.OpenRead(path))
                {
                    actual = Convert.ToHexString(await SHA256.HashDataAsync(stream, cancellationToken));
                }

                if (!actual.Equals(update.InstallerSha256, StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidDataException("The downloaded installer does not match its SHA-256 digest.");
                }
            }

            return path;
        }
        catch
        {
            try { File.Delete(path); } catch { /* 後始末の失敗は無視 */ }
            throw;
        }
    }
}
